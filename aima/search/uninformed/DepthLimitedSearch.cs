using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.12 (3rd
     * Edition: Figure 3.17).<br>
     * <br>
     * 
     * <pre>
     * function DEPTH-LIMITED-SEARCH(problem, l) returns a node or failure or cutoff
     *   frontier &lt;- a LIFO queue (stack) with NODE(problem.INITIAL) as an element
     *   result &lt;- failure
     *   while not IS-EMPTY(frontier) do
     *     node &lt;- POP(frontier)
     *     if problem.IS-GOAL(node.STATE) then return node
     *     if DEPTH(node) &gt; l then
     *       result &lt;- cutoff
     *     else if not IS-CYCLE(node) do
     *       for each child in EXPAND(problem, node) do
     *         add child to frontier
     *   return result
     * </pre>
     * 
     * Figure 3.12 Iterative deepening and depth-limited tree-like search. It
     * returns one of three different types of values: either a solution node; or
     * failure, when it has exhausted all nodes and proved there is no solution at
     * any depth; or cutoff, to mean there might be a solution at a deeper depth
     * than l.<br>
     * <br>
     * As in the 3rd edition (and in aima-python), the nodes at depth l are
     * goal-tested but not expanded, i.e., the cutoff test is DEPTH(node) &gt;= l,
     * so that DEPTH-LIMITED-SEARCH(problem, 0) only tests the initial state.
     * IS-CYCLE(node) checks whether the state of the node appears among its
     * ancestors.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     * @author Mike Stampone
     */
    public class DepthLimitedSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_PATH_COST = "pathCost";

        /** The node returned to signal a cutoff. */
        public static readonly Node CUTOFF = new Node("cutoff");

        private readonly int limit;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();

        public DepthLimitedSearch(int limit) : this(limit, new NodeExpander())
        {

        }

        public DepthLimitedSearch(int limit, NodeExpander nodeExpander)
        {
            this.limit = limit;
            this.nodeExpander = nodeExpander;
        }

        public int getLimit()
        {
            return limit;
        }

        /**
         * Returns a list of actions to the goal if the goal was found, a list
         * containing a single NoOp Action if already at the goal, or an empty
         * list in case of failure or cutoff.
         */
        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null && !isCutoffResult(node)
                ? SearchUtils.getSequenceOfActions(node)
                : SearchUtils.failure();
        }

        /**
         * Returns a solution node, the {@link #CUTOFF} node, or null (failure).
         */
        // function DEPTH-LIMITED-SEARCH(problem, l) returns a node or failure or
        // cutoff
        public Node findNode(Problem p)
        {
            clearMetrics();
            // frontier <- a LIFO queue (stack) with NODE(problem.INITIAL) as an element
            Stack<Node> frontier = new Stack<Node>();
            frontier.Push(nodeExpander.createRootNode(p.getInitialState()));
            // result <- failure
            Node result = null;
            // while not IS-EMPTY(frontier) do
            while (frontier.Count > 0)
            {
                // node <- POP(frontier)
                Node node = frontier.Pop();
                // if problem.IS-GOAL(node.STATE) then return node
                if (SearchUtils.isGoalState(p, node))
                {
                    metrics.set(METRIC_PATH_COST, node.PathCost);
                    return node;
                }
                // if DEPTH(node) > l then result <- cutoff
                if (depth(node) >= limit)
                {
                    result = CUTOFF;
                }
                // else if not IS-CYCLE(node) do
                else if (!isCycle(node))
                {
                    // for each child in EXPAND(problem, node) do
                    // add child to frontier
                    metrics.incrementInt(METRIC_NODES_EXPANDED);
                    foreach (Node child in nodeExpander.expand(node, p))
                    {
                        frontier.Push(child);
                    }
                }
            }
            // return result
            return result;
        }

        public bool isCutoffResult(Node node)
        {
            return node == CUTOFF;
        }

        public NodeExpander getNodeExpander()
        {
            return nodeExpander;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        private static int depth(Node node)
        {
            int d = 0;
            for (Node n = node.Parent; n != null; n = n.Parent)
            {
                d++;
            }
            return d;
        }

        private static bool isCycle(Node node)
        {
            for (Node n = node.Parent; n != null; n = n.Parent)
            {
                if (n.State.Equals(node.State))
                {
                    return true;
                }
            }
            return false;
        }

        private void clearMetrics()
        {
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_PATH_COST, 0);
        }
    }
}
