using System.Text;

namespace aima.core.environment.connectfour
{
    /// <summary>
    ///     An immutable state of a Connect Four game. Blue always moves first.
    /// </summary>
    /// <remarks>
    ///     Players drop discs into columns; a disc falls to the lowest empty row. Rows are
    ///     numbered from the bottom (row 0) and columns from the left (column 0).
    ///     <para />
    ///     @author Federico Stella
    /// </remarks>
    /// @author Federico Stella
    public class ConnectFourState
    {
        public const string BLUE = "B";
        public const string RED = "R";
        public const string EMPTY = "-";

        public const int DEFAULT_ROWS = 6;
        public const int DEFAULT_COLS = 7;
        public const int CONNECT = 4;

        private static readonly (int dRow, int dCol)[] Directions = { (0, 1), (1, 0), (1, 1), (1, -1) };

        private readonly int rows;
        private readonly int cols;
        private readonly string[] board;

        /// <summary>
        ///     Creates the empty standard board, 6 rows by 7 columns, with Blue to move.
        /// </summary>
        public ConnectFourState() : this(DEFAULT_ROWS, DEFAULT_COLS)
        {
        }

        /// <summary>
        ///     Creates an empty board of the given size, with Blue to move.
        /// </summary>
        public ConnectFourState(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0)
            {
                throw new ArgumentOutOfRangeException(rows <= 0 ? nameof(rows) : nameof(cols), "The board size must be positive.");
            }
            this.rows = rows;
            this.cols = cols;
            board = Enumerable.Repeat(EMPTY, rows * cols).ToArray();
        }

        /// <summary>
        ///     Creates a state from the cells of the board as it is drawn: the top row first,
        ///     using <c>B</c>, <c>R</c> and <c>-</c> for empty cells. Whitespace is ignored.
        ///     The player to move is derived from the number of discs.
        /// </summary>
        public ConnectFourState(int rows, int cols, string cells) : this(rows, cols)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }
            string[] drawn = cells.Where(c => !char.IsWhiteSpace(c)).Select(c => c.ToString()).ToArray();
            if (drawn.Length != rows * cols || drawn.Any(c => c != BLUE && c != RED && c != EMPTY))
            {
                throw new ArgumentException($"A board has {rows * cols} cells, each one 'B', 'R' or '-'.", nameof(cells));
            }
            for (int i = 0; i < drawn.Length; i++)
            {
                // The first drawn row is the top one.
                board[index(rows - 1 - i / cols, i % cols)] = drawn[i];
            }
            for (int col = 0; col < cols; col++)
            {
                for (int row = 1; row < rows; row++)
                {
                    if (!isEmpty(row, col) && isEmpty(row - 1, col))
                    {
                        throw new ArgumentException("Discs cannot float above empty cells.", nameof(cells));
                    }
                }
            }
            int blues = board.Count(c => c == BLUE);
            int reds = board.Count(c => c == RED);
            if (blues != reds && blues != reds + 1)
            {
                throw new ArgumentException("Blue moves first and the players alternate.", nameof(cells));
            }
        }

        private ConnectFourState(int rows, int cols, string[] board)
        {
            this.rows = rows;
            this.cols = cols;
            this.board = board;
        }

        public int getRows()
        {
            return rows;
        }

        public int getCols()
        {
            return cols;
        }

        /// <summary>
        ///     The player who has the move.
        /// </summary>
        public string getPlayerToMove()
        {
            return board.Count(c => c == BLUE) > board.Count(c => c == RED) ? RED : BLUE;
        }

        /// <summary>
        ///     The disc at the given cell: <see cref="BLUE" />, <see cref="RED" /> or <see cref="EMPTY" />.
        ///     Row 0 is the bottom row.
        /// </summary>
        public string getValue(int row, int col)
        {
            if (row < 0 || row >= rows)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }
            if (col < 0 || col >= cols)
            {
                throw new ArgumentOutOfRangeException(nameof(col));
            }
            return board[index(row, col)];
        }

        public bool isEmpty(int row, int col)
        {
            return getValue(row, col) == EMPTY;
        }

        /// <summary>
        ///     True if a disc can still be dropped into the column.
        /// </summary>
        public bool isColumnOpen(int col)
        {
            return isEmpty(rows - 1, col);
        }

        /// <summary>
        ///     The columns that are not full, from left to right.
        /// </summary>
        public List<int> getOpenColumns()
        {
            return Enumerable.Range(0, cols).Where(isColumnOpen).ToList();
        }

        /// <summary>
        ///     Returns the state after the player to move drops a disc into the column.
        ///     This state is not modified.
        /// </summary>
        public ConnectFourState dropDisc(int col)
        {
            if (col < 0 || col >= cols)
            {
                throw new ArgumentOutOfRangeException(nameof(col));
            }
            if (!isColumnOpen(col))
            {
                throw new ArgumentException("The column is full.", nameof(col));
            }
            if (hasWinner())
            {
                throw new InvalidOperationException("The game is over.");
            }
            int row = 0;
            while (!isEmpty(row, col))
            {
                row++;
            }
            string[] newBoard = (string[])board.Clone();
            newBoard[index(row, col)] = getPlayerToMove();
            return new ConnectFourState(rows, cols, newBoard);
        }

        /// <summary>
        ///     True if the player has four discs in a row, horizontally, vertically or diagonally.
        /// </summary>
        public bool hasWon(string player)
        {
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    foreach ((int dRow, int dCol) in Directions)
                    {
                        if (lineOf(player, row, col, dRow, dCol))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public bool hasWinner()
        {
            return hasWon(BLUE) || hasWon(RED);
        }

        public bool isBoardFull()
        {
            return board.All(c => c != EMPTY);
        }

        public override bool Equals(object obj)
        {
            return obj is ConnectFourState other && rows == other.rows && cols == other.cols
                && board.SequenceEqual(other.board);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(rows, cols, string.Concat(board));
        }

        /// <summary>
        ///     The board as it is drawn, the top row first.
        /// </summary>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            for (int row = rows - 1; row >= 0; row--)
            {
                for (int col = 0; col < cols; col++)
                {
                    sb.Append(getValue(row, col));
                    sb.Append(col < cols - 1 ? " " : "\n");
                }
            }
            return sb.ToString();
        }

        private int index(int row, int col)
        {
            return row * cols + col;
        }

        private bool lineOf(string player, int row, int col, int dRow, int dCol)
        {
            for (int i = 0; i < CONNECT; i++)
            {
                int r = row + i * dRow;
                int c = col + i * dCol;
                if (r < 0 || r >= rows || c < 0 || c >= cols || board[index(r, c)] != player)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
