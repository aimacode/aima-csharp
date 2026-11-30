using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.5.5 (3rd
     * Edition: section 3.5.3).<br>
     * <br>
     * 
     * <pre>
     * function SMA*(problem, memory) returns a solution node or failure
     *   root &lt;- NODE(problem.INITIAL)
     *   tree &lt;- a tree holding root as its only node
     *   while true do
     *     n &lt;- the newest node of tree with the lowest PRIORITY, among the goal nodes
     *          and the nodes with a successor not in tree
     *     if there is no such n or PRIORITY(n) = infinity then return failure
     *     if problem.IS-GOAL(n.STATE) then return n
     *     if tree holds memory nodes then
     *       worst &lt;- the oldest leaf of tree other than root and n with the highest f
     *       if there is no such worst then // tree is one path that fills the memory
     *         n.f &lt;- infinity; mark every successor of n as generated; BACKUP(n.PARENT)
     *         continue
     *       remove worst from tree
     *       worst.PARENT.FORGOTTEN[worst.ACTION] &lt;- worst.f
     *       BACKUP(worst.PARENT)
     *     s &lt;- NEXT-SUCCESSOR(n) // a new one, else the forgotten one with the lowest f
     *     if problem.IS-GOAL(s.STATE) then s.f &lt;- max(n.f, g(s) + h(s))
     *     else if DEPTH(s) &gt;= memory - 1 or s has no successors then s.f &lt;- infinity
     *     else s.f &lt;- max(n.f, g(s) + h(s), the f remembered for s, if any)
     *     add s to tree as a child of n
     *     BACKUP(n)
     * 
     * function PRIORITY(n) returns the f of the next successor n would generate
     *   if n is a goal or n has successors never generated then return n.f
     *   return the lowest value in n.FORGOTTEN
     * 
     * function BACKUP(n)
     *   while n is not null and every successor of n has been generated do
     *     f &lt;- the lowest f among the children of n in tree and the values in n.FORGOTTEN
     *     if f = n.f then return
     *     n.f &lt;- f
     *     n &lt;- n.PARENT
     * </pre>
     * 
     * SMA* (simplified memory-bounded A*) proceeds like A* until the search tree
     * holds memory nodes; then it drops the worst leaf and backs its f-value up
     * to the parent, which regenerates the forgotten subtree only when every
     * other path looks worse. It expands the newest best leaf and deletes the
     * oldest worst leaf, so the two never coincide. It returns the best solution
     * reachable within the memory. The book describes the algorithm in words
     * only; this implementation follows sma_star_search of aima-python.
     * 
     * @author Donato Meoli
     */
    public class SMAStarSearch : SearchForActions
    {
        public const String METRIC_NODES_GENERATED = "nodesGenerated";
        public const String METRIC_PATH_COST = "pathCost";

        private readonly HeuristicFunction hf;
        private readonly int memory;
        private readonly NodeExpander nodeExpander = new NodeExpander();
        private readonly Metrics metrics = new Metrics();
        private Problem problem;
        private long clock;

        /**
         * Constructs an SMA* search with the specified heuristic function and
         * the maximum number of nodes the search tree can hold.
         */
        public SMAStarSearch(HeuristicFunction hf, int memory)
        {
            this.hf = hf;
            this.memory = memory;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /** Returns the goal node of the best solution within the memory, or null. */
        public Node findNode(Problem p)
        {
            problem = p;
            clock = 0;
            metrics.set(METRIC_NODES_GENERATED, 0);
            metrics.set(METRIC_PATH_COST, 0);
            // root <- NODE(problem.INITIAL)
            SmaNode root = make(nodeExpander.createRootNode(p.getInitialState()), null, 0, null);
            // tree <- a tree holding root as its only node
            List<SmaNode> tree = new List<SmaNode> { root };
            while (true)
            {
                // n <- the newest node of tree with the lowest PRIORITY, among the
                // goal nodes and the nodes with a successor not in tree
                SmaNode n = null;
                foreach (SmaNode x in tree)
                {
                    if ((!x.isComplete() || x.goal)
                        && (n == null || priority(x) < priority(n) || priority(x) == priority(n) && x.time > n.time))
                    {
                        n = x;
                    }
                }
                // if there is no such n or PRIORITY(n) = infinity then return failure
                if (n == null || double.IsPositiveInfinity(priority(n)))
                {
                    return null;
                }
                // if problem.IS-GOAL(n.STATE) then return n
                if (n.goal)
                {
                    metrics.set(METRIC_PATH_COST, n.node.PathCost);
                    return n.node;
                }
                // if tree holds memory nodes then
                if (tree.Count >= memory)
                {
                    // worst <- the oldest leaf of tree other than root and n with
                    // the highest f
                    SmaNode worst = null;
                    foreach (SmaNode x in tree)
                    {
                        if (x.children.Count == 0 && x != root && x != n
                            && (worst == null || x.f > worst.f || x.f == worst.f && x.time < worst.time))
                        {
                            worst = x;
                        }
                    }
                    // if there is no such worst then (tree is one path that fills
                    // the memory)
                    if (worst == null)
                    {
                        // n.f <- infinity; mark every successor of n as generated;
                        // BACKUP(n.PARENT)
                        n.f = double.PositiveInfinity;
                        n.pending.Clear();
                        n.forgotten.Clear();
                        backup(n.parent);
                        continue;
                    }
                    // remove worst from tree
                    tree.Remove(worst);
                    SmaNode parent = worst.parent;
                    parent.children.Remove(worst);
                    // worst.PARENT.FORGOTTEN[worst.ACTION] <- worst.f
                    parent.forgotten.Add((worst.node.Action, worst.f));
                    // BACKUP(worst.PARENT)
                    backup(parent);
                }
                // s <- NEXT-SUCCESSOR(n): a new one, else the forgotten one with
                // the lowest f
                agent.Action action;
                double? remembered = null;
                if (n.pending.Count > 0)
                {
                    action = n.pending[0];
                    n.pending.RemoveAt(0);
                }
                else
                {
                    int best = 0;
                    for (int i = 1; i < n.forgotten.Count; i++)
                    {
                        if (n.forgotten[i].f < n.forgotten[best].f)
                        {
                            best = i;
                        }
                    }
                    action = n.forgotten[best].action;
                    remembered = n.forgotten[best].f;
                    n.forgotten.RemoveAt(best);
                }
                Object state = p.getResultFunction().result(n.node.State, action);
                double stepCost = p.getStepCostFunction().c(n.node.State, action, state);
                SmaNode s = make(nodeExpander.createNode(state, n.node, action, stepCost), n, n.f, remembered);
                // add s to tree as a child of n
                n.children.Add(s);
                tree.Add(s);
                // BACKUP(n)
                backup(n);
            }
        }

        public NodeExpander getNodeExpander()
        {
            return nodeExpander;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        private SmaNode make(Node node, SmaNode parent, double parentF, double? remembered)
        {
            SmaNode result = new SmaNode(node, parent, clock++);
            result.pending.AddRange(problem.getActionsFunction().actions(node.State));
            result.goal = SearchUtils.isGoalState(problem, node);
            metrics.incrementInt(METRIC_NODES_GENERATED);
            double g = node.PathCost;
            if (result.goal)
            {
                // s.f <- max(n.f, g(s) + h(s))
                result.f = Math.Max(parentF, g + hf.h(node.State));
            }
            else if (result.depth >= memory - 1 || result.pending.Count == 0)
            {
                // it cannot lead to a solution that fits in memory
                result.f = double.PositiveInfinity;
            }
            else
            {
                // s.f <- max(n.f, g(s) + h(s), the f remembered for s, if any)
                result.f = Math.Max(Math.Max(parentF, g + hf.h(node.State)), remembered ?? 0);
            }
            return result;
        }

        // the f of the next successor node would generate
        private static double priority(SmaNode n)
        {
            if (n.pending.Count > 0 || n.goal)
            {
                return n.f;
            }
            return n.forgotten.Min(e => e.f);
        }

        // once all its successors are generated, a node is worth the best
        private static void backup(SmaNode n)
        {
            while (n != null && n.pending.Count == 0)
            {
                double f = double.PositiveInfinity;
                foreach (SmaNode c in n.children)
                {
                    f = Math.Min(f, c.f);
                }
                foreach (var e in n.forgotten)
                {
                    f = Math.Min(f, e.f);
                }
                if (f == n.f)
                {
                    return;
                }
                n.f = f;
                n = n.parent;
            }
        }

        private class SmaNode
        {
            public readonly Node node;
            public readonly SmaNode parent;
            public readonly long time;
            public readonly int depth;
            // successors currently in memory
            public readonly List<SmaNode> children = new List<SmaNode>();
            // actions not tried yet
            public readonly List<agent.Action> pending = new List<agent.Action>();
            // backed-up f of the dropped successors, by action
            public readonly List<(agent.Action action, double f)> forgotten = new List<(agent.Action action, double f)>();
            public double f;
            public bool goal;

            public SmaNode(Node node, SmaNode parent, long time)
            {
                this.node = node;
                this.parent = parent;
                this.time = time;
                depth = parent == null ? 0 : parent.depth + 1;
            }

            // all the successors of the node are in memory
            public bool isComplete()
            {
                return pending.Count == 0 && forgotten.Count == 0;
            }
        }
    }
}
