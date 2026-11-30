using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 3.4.5.<br>
     * <br>
     * Bidirectional search: it simultaneously searches forward from the initial
     * state and backwards from the goal state, hoping that the two searches meet
     * in the middle, as b<sup>d/2</sup> + b<sup>d/2</sup> is much less than
     * b<sup>d</sup>. This is the breadth-first version, for problems whose
     * actions all have the same cost: each iteration expands a whole level of the
     * smaller of the two frontiers, and the goal test is replaced by a check of
     * whether the state of a new node was already reached by the other search.
     * At the end of the level in which the two searches meet, the solution with
     * the fewest steps among those found is returned, which is a shortest one,
     * since every state within the depths of the two searches has been reached.
     * <br>
     * The problem must be a {@link BidirectionalProblem}, whose reverse problem
     * searches backward from the goal state; the two halves are joined as in
     * {@link BidirectionalBestFirstSearch}, which is the version for general
     * action costs (Figure 3.14).
     *
     * @author Donato Meoli
     */
    public class BidirectionalSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_PATH_COST = "pathCost";

        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();

        public BidirectionalSearch() : this(new NodeExpander())
        {

        }

        public BidirectionalSearch(NodeExpander nodeExpander)
        {
            this.nodeExpander = nodeExpander;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /**
         * Returns the node of the solution, whose parents lead back to the
         * initial state, or null if there is none.
         */
        public Node findNode(Problem p)
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_PATH_COST, 0);
            BidirectionalProblem bp = (BidirectionalProblem)p;
            Problem problemF = bp.getOriginalProblem();
            Problem problemB = bp.getReverseProblem();
            Node nodeF = nodeExpander.createRootNode(problemF.getInitialState());
            Node nodeB = nodeExpander.createRootNode(problemB.getInitialState());
            if (SearchUtils.isGoalState(problemF, nodeF))
            {
                return nodeF;
            }
            List<Node> frontierF = new List<Node> { nodeF };
            List<Node> frontierB = new List<Node> { nodeB };
            Dictionary<Object, Node> reachedF = new Dictionary<Object, Node> { [nodeF.State] = nodeF };
            Dictionary<Object, Node> reachedB = new Dictionary<Object, Node> { [nodeB.State] = nodeB };
            while (frontierF.Count > 0 && frontierB.Count > 0)
            {
                bool forward = frontierF.Count <= frontierB.Count;
                Node solution = forward
                    ? expandLevel(true, problemF, frontierF, reachedF, reachedB, problemF)
                    : expandLevel(false, problemB, frontierB, reachedB, reachedF, problemF);
                if (solution != null)
                {
                    metrics.set(METRIC_PATH_COST, solution.PathCost);
                    return solution;
                }
            }
            return null;
        }

        public NodeExpander getNodeExpander()
        {
            return nodeExpander;
        }

        public Metrics getMetrics()
        {
            metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
            return metrics;
        }

        /**
         * Expands every node of the frontier, which is replaced by the new
         * nodes, and returns the solution with the fewest steps among those
         * that meet the other search, or null if none does.
         */
        private Node expandLevel(bool forward, Problem problem, List<Node> frontier, Dictionary<Object, Node> reached,
            Dictionary<Object, Node> reached2, Problem problemF)
        {
            Node best = null;
            int bestSteps = int.MaxValue;
            List<Node> level = new List<Node>(frontier);
            frontier.Clear();
            foreach (Node node in level)
            {
                foreach (Node child in nodeExpander.expand(node, problem))
                {
                    Object s = child.State;
                    if (reached.ContainsKey(s))
                    {
                        continue;
                    }
                    reached[s] = child;
                    frontier.Add(child);
                    if (reached2.TryGetValue(s, out Node other))
                    {
                        Node solution = forward
                            ? BidirectionalBestFirstSearch.joinNodes(nodeExpander, problemF, child, other)
                            : BidirectionalBestFirstSearch.joinNodes(nodeExpander, problemF, other, child);
                        if (solution != null)
                        {
                            int steps = solution.GetPathFromRoot().Count - 1;
                            if (steps < bestSteps)
                            {
                                best = solution;
                                bestSteps = steps;
                            }
                        }
                    }
                }
            }
            return best;
        }
    }
}
