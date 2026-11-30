using System.Text;
using aima.core.util;

namespace aima.core.environment.tictactoe
{
    /**
     * A state of the tic-tac-toe game: the board, the player to move and the
     * utility (1: win for X, 0: win for O, 0.5: draw, -1: not terminal).
     * 
     * @author Ravi Mohan
     * @author R. Lunde
     */
    public class TicTacToeState
    {
        public const String O = "O";
        public const String X = "X";
        public const String EMPTY = "-";

        private readonly String[] board;
        private String playerToMove;
        // 1: win for X, 0: win for O, 0.5: draw
        private double utility = -1;

        public TicTacToeState()
        {
            board = new String[] { EMPTY, EMPTY, EMPTY, EMPTY, EMPTY, EMPTY, EMPTY, EMPTY, EMPTY };
            playerToMove = X;
        }

        /**
         * Creates the state with the specified board (row by row) and player to
         * move.
         */
        public TicTacToeState(String[] board, String playerToMove)
        {
            this.board = (String[])board.Clone();
            // the utility is computed as if the other player had just moved
            this.playerToMove = playerToMove == X ? O : X;
            analyzeUtility();
            this.playerToMove = playerToMove;
        }

        private TicTacToeState(TicTacToeState other)
        {
            board = (String[])other.board.Clone();
            playerToMove = other.playerToMove;
            utility = other.utility;
        }

        public TicTacToeState clone()
        {
            return new TicTacToeState(this);
        }

        public String getPlayerToMove()
        {
            return playerToMove;
        }

        public bool isEmpty(int col, int row)
        {
            return board[getAbsPosition(col, row)] == EMPTY;
        }

        public String getValue(int col, int row)
        {
            return board[getAbsPosition(col, row)];
        }

        public double getUtility()
        {
            return utility;
        }

        public void mark(XYLocation action)
        {
            mark(action.getXCoOrdinate(), action.getYCoOrdinate());
        }

        public void mark(int col, int row)
        {
            if (utility == -1 && getValue(col, row) == EMPTY)
            {
                board[getAbsPosition(col, row)] = playerToMove;
                analyzeUtility();
                playerToMove = playerToMove == X ? O : X;
            }
        }

        private void analyzeUtility()
        {
            if (lineThroughBoard())
            {
                utility = playerToMove == X ? 1 : 0;
            }
            else if (getNumberOfMarkedPositions() == 9)
            {
                utility = 0.5;
            }
        }

        public bool lineThroughBoard()
        {
            return isAnyRowComplete() || isAnyColumnComplete() || isAnyDiagonalComplete();
        }

        private bool isAnyRowComplete()
        {
            for (int row = 0; row < 3; row++)
            {
                String val = getValue(0, row);
                if (val != EMPTY && val == getValue(1, row) && val == getValue(2, row))
                {
                    return true;
                }
            }
            return false;
        }

        private bool isAnyColumnComplete()
        {
            for (int col = 0; col < 3; col++)
            {
                String val = getValue(col, 0);
                if (val != EMPTY && val == getValue(col, 1) && val == getValue(col, 2))
                {
                    return true;
                }
            }
            return false;
        }

        private bool isAnyDiagonalComplete()
        {
            String val = getValue(0, 0);
            if (val != EMPTY && val == getValue(1, 1) && val == getValue(2, 2))
            {
                return true;
            }
            val = getValue(0, 2);
            return val != EMPTY && val == getValue(1, 1) && val == getValue(2, 0);
        }

        public int getNumberOfMarkedPositions()
        {
            return board.Count(v => v != EMPTY);
        }

        /** Returns the unmarked positions, column by column. */
        public List<XYLocation> getUnMarkedPositions()
        {
            List<XYLocation> result = new List<XYLocation>();
            for (int col = 0; col < 3; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    if (isEmpty(col, row))
                    {
                        result.Add(new XYLocation(col, row));
                    }
                }
            }
            return result;
        }

        public override bool Equals(Object anObj)
        {
            return anObj is TicTacToeState other && GetType() == anObj.GetType()
                && board.SequenceEqual(other.board);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (String v in board)
            {
                hash = hash * 31 + (v == X ? 1 : v == O ? 2 : 0);
            }
            return hash;
        }

        public override String ToString()
        {
            StringBuilder builder = new StringBuilder();
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    builder.Append(getValue(col, row)).Append(' ');
                }
                builder.Append('\n');
            }
            return builder.ToString();
        }

        private static int getAbsPosition(int col, int row)
        {
            return row * 3 + col;
        }
    }
}
