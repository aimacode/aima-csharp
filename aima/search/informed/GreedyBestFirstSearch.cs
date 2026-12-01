using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.5.1
     * (3rd Edition: page 92).<br>
     * <br>
     * Greedy best-first search tries to expand the node that is closest to the
     * goal, on the grounds that this is likely to lead to a solution quickly.
     * Thus, it evaluates nodes by using just the heuristic function: f(n) = h(n).
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class GreedyBestFirstSearch : BestFirstSearch
    {
        public GreedyBestFirstSearch(QueueSearch impl, HeuristicFunction hf)
            : base(impl, new GreedyBestFirstEvaluationFunction(hf))
        {

        }
    }
}
