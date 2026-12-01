using aima.core.search.framework.problem;
using aima.core.util;

namespace aima.core.environment.nqueens
{
    /**
     * Provides useful functions for two versions of the n-queens problem. The
     * incremental formulation and the complete-state formulation share the same
     * RESULT function but use different ACTIONS functions.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ciaran O'Reilly
     */
    public class NQueensFunctionFactory
    {
        private static ActionsFunction iActionsFunction = null;
        private static ActionsFunction cActionsFunction = null;
        private static ResultFunction resultFunction = null;

        /**
         * Returns an ACTIONS function for the incremental formulation of the
         * n-queens problem.
         */
        public static ActionsFunction getIActionsFunction()
        {
            if (null == iActionsFunction)
            {
                iActionsFunction = new NQIActionsFunction();
            }
            return iActionsFunction;
        }

        /**
         * Returns an ACTIONS function for the complete-state formulation of the
         * n-queens problem.
         */
        public static ActionsFunction getCActionsFunction()
        {
            if (null == cActionsFunction)
            {
                cActionsFunction = new NQCActionsFunction();
            }
            return cActionsFunction;
        }

        /** Returns a RESULT function for the n-queens problem. */
        public static ResultFunction getResultFunction()
        {
            if (null == resultFunction)
            {
                resultFunction = new NQResultFunction();
            }
            return resultFunction;
        }

        /** Returns the incremental formulation of the n-queens problem. */
        public static Problem createIncrementalFormulationProblem(int boardSize)
        {
            return new Problem(new NQueensBoard(boardSize), getIActionsFunction(), getResultFunction(),
                new NQueensGoalTest());
        }

        /** Returns the complete-state formulation of the n-queens problem. */
        public static Problem createCompleteStateFormulationProblem(NQueensBoard initialState)
        {
            return new Problem(initialState, getCActionsFunction(), getResultFunction(), new NQueensGoalTest());
        }

        /**
         * Assumes that queens are placed column by column, starting with an empty
         * board, and provides queen placing actions for all non-attacked
         * positions of the first free column.
         */
        private class NQIActionsFunction : ActionsFunction
        {
            public HashSet<agent.Action> actions(Object state)
            {
                NQueensBoard board = (NQueensBoard)state;
                HashSet<agent.Action> actions = new HashSet<agent.Action>();
                int numQueens = board.getNumberOfQueensOnBoard();
                int boardSize = board.getSize();
                for (int i = 0; i < boardSize; i++)
                {
                    XYLocation newLocation = new XYLocation(numQueens, i);
                    if (!board.isSquareUnderAttack(newLocation))
                    {
                        actions.Add(new QueenAction(QueenAction.PLACE_QUEEN, newLocation));
                    }
                }
                return actions;
            }
        }

        /**
         * Assumes exactly one queen in each column and provides all possible
         * queen movements in vertical direction as actions.
         */
        private class NQCActionsFunction : ActionsFunction
        {
            public HashSet<agent.Action> actions(Object state)
            {
                NQueensBoard board = (NQueensBoard)state;
                HashSet<agent.Action> actions = new HashSet<agent.Action>();
                for (int i = 0; i < board.getSize(); i++)
                {
                    for (int j = 0; j < board.getSize(); j++)
                    {
                        XYLocation loc = new XYLocation(i, j);
                        if (!board.queenExistsAt(loc))
                        {
                            actions.Add(new QueenAction(QueenAction.MOVE_QUEEN, loc));
                        }
                    }
                }
                return actions;
            }
        }

        /** Supports queen placing, queen removal, and queen movement actions. */
        private class NQResultFunction : ResultFunction
        {
            public Object result(Object s, agent.Action a)
            {
                NQueensBoard board = (NQueensBoard)s;
                if (a is QueenAction qa)
                {
                    NQueensBoard newBoard = new NQueensBoard(board.getSize());
                    newBoard.setQueensAt(board.getQueenPositions());
                    if (qa.getName() == QueenAction.PLACE_QUEEN)
                    {
                        newBoard.addQueenAt(qa.getLocation());
                    }
                    else if (qa.getName() == QueenAction.REMOVE_QUEEN)
                    {
                        newBoard.removeQueenFrom(qa.getLocation());
                    }
                    else if (qa.getName() == QueenAction.MOVE_QUEEN)
                    {
                        newBoard.moveQueenTo(qa.getLocation());
                    }
                    return newBoard;
                }
                // if action is not understood or is a NoOp
                // the result will be the current state.
                return s;
            }
        }
    }
}
