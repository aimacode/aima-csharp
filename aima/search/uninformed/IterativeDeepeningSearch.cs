using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.12 (3rd
     * Edition: Figure 3.18).<br>
     * <br>
     * 
     * <pre>
     * function ITERATIVE-DEEPENING-SEARCH(problem) returns a solution node or failure
     *   for depth = 0 to infinity do
     *     result &lt;- DEPTH-LIMITED-SEARCH(problem, depth)
     *     if result != cutoff then return result
     * </pre>
     * 
     * Figure 3.12 Iterative deepening and depth-limited tree-like search.
     * Iterative deepening repeatedly applies depth-limited search with increasing
     * limits. It terminates when a solution is found or if the depth-limited
     * search returns failure, meaning that no solution exists.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     */
    public class IterativeDeepeningSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_PATH_COST = "pathCost";

        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();

        public IterativeDeepeningSearch() : this(new NodeExpander())
        {

        }

        public IterativeDeepeningSearch(NodeExpander nodeExpander)
        {
            this.nodeExpander = nodeExpander;
        }

        // function ITERATIVE-DEEPENING-SEARCH(problem) returns a solution, or
        // failure
        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /** Returns a solution node, or null if no solution exists. */
        public Node findNode(Problem p)
        {
            clearMetrics();
            // for depth = 0 to infinity do
            for (int depth = 0; ; depth++)
            {
                // result <- DEPTH-LIMITED-SEARCH(problem, depth)
                DepthLimitedSearch dls = new DepthLimitedSearch(depth, nodeExpander);
                Node result = dls.findNode(p);
                updateMetrics(dls.getMetrics());
                // if result != cutoff then return result
                if (!dls.isCutoffResult(result))
                {
                    return result;
                }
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

        private void clearMetrics()
        {
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_PATH_COST, 0);
        }

        private void updateMetrics(Metrics dlsMetrics)
        {
            metrics.set(METRIC_NODES_EXPANDED,
                metrics.getInt(METRIC_NODES_EXPANDED) + dlsMetrics.getInt(METRIC_NODES_EXPANDED));
            metrics.set(METRIC_PATH_COST, dlsMetrics.getDouble(METRIC_PATH_COST));
        }
    }
}
