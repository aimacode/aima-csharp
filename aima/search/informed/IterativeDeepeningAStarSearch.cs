using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 3.5.5
     * (3rd Edition: Section 3.5.3, page 99).<br>
     * <br>
     * Iterative-deepening A* (IDA*) is to A* what iterative deepening is to
     * depth-first search: each iteration is a depth-first search which prunes the
     * nodes whose f = g + h exceeds the current bound, and the next bound is the
     * smallest f among the nodes pruned by the previous iteration. The search uses
     * memory linear in the depth of the solution and, with an admissible
     * heuristic, returns an optimal solution. As in aima-python
     * (iterative_deepening_astar_search), the states already on the current path
     * are not expanded again, so that the search terminates on graphs with
     * cycles.
     *
     * @author Donato Meoli
     */
    public class IterativeDeepeningAStarSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_PATH_COST = "pathCost";
        public const String METRIC_BOUND = "bound";

        private readonly HeuristicFunction hf;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();

        public IterativeDeepeningAStarSearch(HeuristicFunction hf) : this(hf, new NodeExpander())
        {

        }

        public IterativeDeepeningAStarSearch(HeuristicFunction hf, NodeExpander nodeExpander)
        {
            this.hf = hf;
            this.nodeExpander = nodeExpander;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /** Returns the goal node found, or null if there is no solution. */
        public Node findNode(Problem p)
        {
            clearMetrics();
            Node root = nodeExpander.createRootNode(p.getInitialState());
            double bound = f(root);
            while (true)
            {
                metrics.set(METRIC_BOUND, bound);
                Node result = contour(p, root, bound, out double nextBound);
                if (result != null)
                {
                    metrics.set(METRIC_PATH_COST, result.PathCost);
                    return result;
                }
                if (double.IsPositiveInfinity(nextBound))
                {
                    return null;
                }
                bound = nextBound;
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

        // Depth-first search pruned at f(node) > bound. Returns a goal node, or
        // null with the smallest f-value among the nodes which exceeded the bound.
        private Node contour(Problem p, Node node, double bound, out double minimum)
        {
            double fNode = f(node);
            if (fNode > bound)
            {
                minimum = fNode;
                return null;
            }
            if (SearchUtils.isGoalState(p, node))
            {
                minimum = fNode;
                return node;
            }
            minimum = double.PositiveInfinity;
            List<Node> children = nodeExpander.expand(node, p);
            metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
            foreach (Node child in children)
            {
                // avoid cycles along the current path
                if (isOnPath(child.State, node))
                {
                    continue;
                }
                Node result = contour(p, child, bound, out double childMinimum);
                if (result != null)
                {
                    return result;
                }
                minimum = Math.Min(minimum, childMinimum);
            }
            return null;
        }

        private static bool isOnPath(Object state, Node node)
        {
            for (Node n = node; n != null; n = n.Parent)
            {
                if (n.State.Equals(state))
                {
                    return true;
                }
            }
            return false;
        }

        private double f(Node n)
        {
            return n.PathCost + hf.h(n.State);
        }

        private void clearMetrics()
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_PATH_COST, 0.0);
            metrics.set(METRIC_BOUND, 0.0);
        }
    }
}
