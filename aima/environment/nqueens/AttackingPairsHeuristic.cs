using aima.core.search.framework;

namespace aima.core.environment.nqueens
{
    /**
     * Estimates the distance to goal by the number of attacking pairs of queens on
     * the board.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class AttackingPairsHeuristic : HeuristicFunction
    {
        public double h(Object state)
        {
            return ((NQueensBoard)state).getNumberOfAttackingPairs();
        }
    }
}
