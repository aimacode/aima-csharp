using System.Text;
using aima.core.util;

namespace aima.core.environment.tictactoe
{
    /// <summary>
    ///     An immutable state of a tic-tac-toe game. X always moves first.
    /// </summary>
    /// <remarks>
    ///     Actions are <see cref="XYLocation" />s, where x is the column and y is the row,
    ///     both from 0 to 2.
    ///     <para />
    ///     @author Federico Stella
    /// </remarks>
    /// @author Federico Stella
    /// @author Donato Meoli
    public class TicTacToeState
    {
        public const string X = "X";
        public const string O = "O";
        public const string EMPTY = "-";

        private readonly string[] board;

        /// <summary>
        ///     Creates the empty board, with X to move.
        /// </summary>
        public TicTacToeState() : this("---------")
        {
        }

        /// <summary>
        ///     Creates a state from the 9 cells of the board, row by row, using
        ///     <c>X</c>, <c>O</c> and <c>-</c> for empty cells (e.g. <c>"XO--X---O"</c>).
        ///     Whitespace is ignored. The player to move is derived from the number of marks.
        /// </summary>
        public TicTacToeState(string cells)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }
            board = cells.Where(c => !char.IsWhiteSpace(c)).Select(c => c.ToString()).ToArray();
            if (board.Length != 9 || board.Any(c => c != X && c != O && c != EMPTY))
            {
                throw new ArgumentException("A board has 9 cells, each one 'X', 'O' or '-'.", nameof(cells));
            }
            int xs = board.Count(c => c == X);
            int os = board.Count(c => c == O);
            if (xs != os && xs != os + 1)
            {
                throw new ArgumentException("X moves first and the players alternate.", nameof(cells));
            }
        }

        private TicTacToeState(string[] board)
        {
            this.board = board;
        }

        /// <summary>
        ///     The player who has the move.
        /// </summary>
        public string getPlayerToMove()
        {
            return board.Count(c => c == X) > board.Count(c => c == O) ? O : X;
        }

        /// <summary>
        ///     The mark at the given column and row: <see cref="X" />, <see cref="O" /> or <see cref="EMPTY" />.
        /// </summary>
        public string getValue(int col, int row)
        {
            if (col < 0 || col > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(col));
            }
            if (row < 0 || row > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }
            return board[row * 3 + col];
        }

        public bool isEmpty(int col, int row)
        {
            return getValue(col, row) == EMPTY;
        }

        /// <summary>
        ///     The empty cells, row by row.
        /// </summary>
        public List<XYLocation> getUnmarkedPositions()
        {
            List<XYLocation> result = new List<XYLocation>();
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (isEmpty(col, row))
                    {
                        result.Add(new XYLocation(col, row));
                    }
                }
            }
            return result;
        }

        /// <summary>
        ///     Returns the state after the player to move marks the given empty cell.
        ///     This state is not modified.
        /// </summary>
        public TicTacToeState mark(XYLocation location)
        {
            int col = location.getXCoOrdinate();
            int row = location.getYCoOrdinate();
            if (!isEmpty(col, row))
            {
                throw new ArgumentException("The cell is not empty.", nameof(location));
            }
            if (hasWinner())
            {
                throw new InvalidOperationException("The game is over.");
            }
            string[] newBoard = (string[])board.Clone();
            newBoard[row * 3 + col] = getPlayerToMove();
            return new TicTacToeState(newBoard);
        }

        /// <summary>
        ///     True if the player has three marks in a row, column or diagonal.
        /// </summary>
        public bool hasWon(string player)
        {
            for (int i = 0; i < 3; i++)
            {
                if (lineOf(player, 0, i, 1, 0) || lineOf(player, i, 0, 0, 1))
                {
                    return true;
                }
            }
            return lineOf(player, 0, 0, 1, 1) || lineOf(player, 2, 0, -1, 1);
        }

        public bool hasWinner()
        {
            return hasWon(X) || hasWon(O);
        }

        public bool isBoardFull()
        {
            return board.All(c => c != EMPTY);
        }

        public override bool Equals(object obj)
        {
            return obj is TicTacToeState other && board.SequenceEqual(other.board);
        }

        public override int GetHashCode()
        {
            return string.Concat(board).GetHashCode();
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    sb.Append(getValue(col, row));
                    sb.Append(col < 2 ? " " : "\n");
                }
            }
            return sb.ToString();
        }

        private bool lineOf(string player, int col, int row, int dCol, int dRow)
        {
            for (int i = 0; i < 3; i++)
            {
                if (board[(row + i * dRow) * 3 + col + i * dCol] != player)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
