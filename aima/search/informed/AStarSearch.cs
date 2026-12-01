using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.5.2
     * (3rd Edition: page 93).<br>
     * <br>
     * The most widely known form of best-first search is called A* search. It
     * evaluates nodes by combining g(n), the cost to reach the node, and h(n),
     * the cost to get from the node to the goal: f(n) = g(n) + h(n).
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class AStarSearch : BestFirstSearch
    {
        /**
         * Constructs an A* search from a specified search execution strategy
         * (e.g., TreeSearch, GraphSearch) and a heuristic function.
         */
        public AStarSearch(QueueSearch impl, HeuristicFunction hf) : base(impl, new AStarEvaluationFunction(hf))
        {

        }
    }
}
