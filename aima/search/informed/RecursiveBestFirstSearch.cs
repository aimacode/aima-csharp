using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.22 (3rd
     * Edition: Figure 3.26).<br>
     * <br>
     * 
     * <pre>
     * function RECURSIVE-BEST-FIRST-SEARCH(problem) returns a solution or failure
     *   solution, fvalue &lt;- RBFS(problem, NODE(problem.INITIAL), infinity)
     *   return solution
     * 
     * function RBFS(problem, node, f_limit) returns a solution or failure, and a new f-cost limit
     *   if problem.IS-GOAL(node.STATE) then return node
     *   successors &lt;- LIST(EXPAND(node))
     *   if successors is empty then return failure, infinity
     *   for each s in successors do // update f with value from previous search
     *     s.f &lt;- max(s.PATH-COST + h(s), node.f))
     *   while true do
     *     best &lt;- the node in successors with lowest f-value
     *     if best.f &gt; f_limit then return failure, best.f
     *     alternative &lt;- the second-lowest f-value among successors
     *     result, best.f &lt;- RBFS(problem, best, min(f_limit, alternative))
     *     if result != failure then return result, best.f
     * </pre>
     * 
     * Figure 3.22 The algorithm for recursive best-first search.<br>
     * <br>
     * This version additionally provides an option to avoid loops. States on the
     * current path are stored in a hash set if the loop avoidance option is
     * enabled.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Mike Stampone
     * @author Ruediger Lunde
     */
    public class RecursiveBestFirstSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_MAX_RECURSIVE_DEPTH = "maxRecursiveDepth";
        public const String METRIC_PATH_COST = "pathCost";

        private const double INFINITY = double.MaxValue;

        private readonly EvaluationFunction evalFn;
        private readonly bool avoidLoops;
        private readonly NodeExpander nodeExpander;

        // stores the states on the current path if avoidLoops is true.
        private readonly HashSet<Object> explored = new HashSet<Object>();
        private readonly Metrics metrics = new Metrics();

        public RecursiveBestFirstSearch(EvaluationFunction evalFn) : this(evalFn, false)
        {

        }

        /** Constructor which allows to enable the loop avoidance strategy. */
        public RecursiveBestFirstSearch(EvaluationFunction evalFn, bool avoidLoops)
            : this(evalFn, avoidLoops, new NodeExpander())
        {

        }

        public RecursiveBestFirstSearch(EvaluationFunction evalFn, bool avoidLoops, NodeExpander nodeExpander)
        {
            this.evalFn = evalFn;
            this.avoidLoops = avoidLoops;
            this.nodeExpander = nodeExpander;
        }

        // function RECURSIVE-BEST-FIRST-SEARCH(problem) returns a solution, or
        // failure
        public List<agent.Action> search(Problem p)
        {
            explored.Clear();
            clearMetrics();
            // RBFS(problem, MAKE-NODE(INITIAL-STATE[problem]), infinity)
            Node n = nodeExpander.createRootNode(p.getInitialState());
            SearchResult sr = rbfs(p, n, evalFn.f(n), INFINITY, 0);
            if (sr.hasSolution())
            {
                Node s = sr.getSolutionNode();
                metrics.set(METRIC_PATH_COST, s.PathCost);
                return SearchUtils.getSequenceOfActions(s);
            }
            return SearchUtils.failure();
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
            metrics.set(METRIC_MAX_RECURSIVE_DEPTH, 0);
            metrics.set(METRIC_PATH_COST, 0.0);
        }

        // function RBFS(problem, node, f_limit) returns a solution, or failure
        // and a new f-cost limit
        private SearchResult rbfs(Problem p, Node node, double node_f, double fLimit, int recursiveDepth)
        {
            updateMetrics(recursiveDepth);

            // if problem.GOAL-TEST(node.STATE) then return SOLUTION(node)
            if (SearchUtils.isGoalState(p, node))
            {
                return getResult(null, node, fLimit);
            }

            // successors <- LIST(EXPAND(node))
            List<Node> successors = expandNode(node, p);

            // if successors is empty then return failure, infinity
            if (successors.Count == 0)
            {
                return getResult(node, null, INFINITY);
            }

            // for each s in successors do
            // update f with value from previous search, if any
            double[] f = new double[successors.Count];
            for (int s = 0; s < successors.Count; s++)
            {
                // s.f <- max(s.g + s.h, node.f)
                f[s] = Math.Max(evalFn.f(successors[s]), node_f);
            }

            // repeat
            while (true)
            {
                // best <- the lowest f-value node in successors
                int bestIndex = getBestFValueIndex(f);
                // if best.f > f_limit then return failure, best.f; a best.f of
                // infinity means that every successor failed, which would
                // otherwise loop forever under the infinite limit of the root
                if (f[bestIndex] > fLimit || f[bestIndex] == INFINITY)
                {
                    return getResult(node, null, f[bestIndex]);
                }
                // alternative <- the second-lowest f-value among successors
                int altIndex = getNextBestFValueIndex(f, bestIndex);
                // result, best.f <- RBFS(problem, best, min(f_limit, alternative))
                SearchResult sr = rbfs(p, successors[bestIndex], f[bestIndex], Math.Min(fLimit, f[altIndex]),
                    recursiveDepth + 1);
                f[bestIndex] = sr.getFCostLimit();
                // if result != failure then return result
                if (sr.hasSolution())
                {
                    return getResult(node, sr.getSolutionNode(), sr.getFCostLimit());
                }
            }
        }

        // the lowest f-value node
        private static int getBestFValueIndex(double[] f)
        {
            int lidx = 0;
            double lowestSoFar = INFINITY;
            for (int i = 0; i < f.Length; i++)
            {
                if (f[i] < lowestSoFar)
                {
                    lowestSoFar = f[i];
                    lidx = i;
                }
            }
            return lidx;
        }

        // the second-lowest f-value
        private static int getNextBestFValueIndex(double[] f, int bestIndex)
        {
            // Array may only contain 1 item (i.e. no alternative),
            // therefore default to bestIndex initially
            int lidx = bestIndex;
            double lowestSoFar = INFINITY;
            for (int i = 0; i < f.Length; i++)
            {
                if (i != bestIndex && f[i] < lowestSoFar)
                {
                    lowestSoFar = f[i];
                    lidx = i;
                }
            }
            return lidx;
        }

        private List<Node> expandNode(Node node, Problem problem)
        {
            List<Node> result = nodeExpander.expand(node, problem);
            metrics.incrementInt(METRIC_NODES_EXPANDED);
            if (avoidLoops)
            {
                explored.Add(node.State);
                result = result.Where(n => !explored.Contains(n.State)).ToList();
            }
            return result;
        }

        private SearchResult getResult(Node currNode, Node solutionNode, double fCostLimit)
        {
            if (avoidLoops && currNode != null)
            {
                explored.Remove(currNode.State);
            }
            return new SearchResult(solutionNode, fCostLimit);
        }

        /**
         * Increases the maximum recursive depth if the specified depth is greater
         * than the current maximum.
         */
        private void updateMetrics(int recursiveDepth)
        {
            int maxRdepth = metrics.getInt(METRIC_MAX_RECURSIVE_DEPTH);
            if (recursiveDepth > maxRdepth)
            {
                metrics.set(METRIC_MAX_RECURSIVE_DEPTH, recursiveDepth);
            }
        }

        private class SearchResult
        {
            private readonly Node solNode;
            private readonly double fCostLimit;

            public SearchResult(Node solutionNode, double fCostLimit)
            {
                this.solNode = solutionNode;
                this.fCostLimit = fCostLimit;
            }

            public bool hasSolution()
            {
                return solNode != null;
            }

            public Node getSolutionNode()
            {
                return solNode;
            }

            public double getFCostLimit()
            {
                return fCostLimit;
            }
        }
    }
}
