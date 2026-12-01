using aima.core.search.framework;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.5.2
     * (3rd Edition: page 93).<br>
     * <br>
     * The evaluation function of A* search, f(n) = g(n) + h(n): the estimated
     * cost of the cheapest solution through n.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class AStarEvaluationFunction : EvaluationFunction
    {
        private readonly HeuristicFunction hf;

        public AStarEvaluationFunction(HeuristicFunction hf)
        {
            this.hf = hf;
        }

        public double f(Node n)
        {
            // f(n) = g(n) + h(n)
            return n.PathCost + hf.h(n.State);
        }
    }
}
