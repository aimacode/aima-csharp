using aima.core.search.framework.problem;

namespace aima.core.environment.nqueens
{
    /**
     * Goal test for the n-queens problem: n queens on the board, none of which
     * attacks another.
     * 
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class NQueensGoalTest : GoalTest
    {
        public bool isGoalState(Object state)
        {
            NQueensBoard board = (NQueensBoard)state;
            return board.getNumberOfQueensOnBoard() == board.getSize()
                && board.getNumberOfAttackingPairs() == 0;
        }
    }
}
