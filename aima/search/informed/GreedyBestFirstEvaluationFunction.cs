using aima.core.search.framework;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.5.1
     * (3rd Edition: page 92).<br>
     * <br>
     * The evaluation function of greedy best-first search, f(n) = h(n).
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class GreedyBestFirstEvaluationFunction : EvaluationFunction
    {
        private readonly HeuristicFunction hf;

        public GreedyBestFirstEvaluationFunction(HeuristicFunction hf)
        {
            this.hf = hf;
        }

        public double f(Node n)
        {
            // f(n) = h(n)
            return hf.h(n.State);
        }
    }
}
