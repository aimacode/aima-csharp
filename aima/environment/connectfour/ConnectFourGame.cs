using aima.core.search.adversarial;

namespace aima.core.environment.connectfour
{
    /// <summary>
    ///     Connect Four as a <see cref="Game{S, A, P}" />. An action is the column a disc is dropped into.
    /// </summary>
    /// <remarks>
    ///     The whole game tree is far too large for <see cref="MinimaxSearch{S, A, P}" /> or
    ///     <see cref="AlphaBetaSearch{S, A, P}" />, so it is meant for the iterative deepening
    ///     searches with a time limit (AIMA 3rd Edition, Section 5.4).
    ///     <para />
    ///     Following the convention of the book for chess, the utility is 1 for a win,
    ///     0 for a loss and 1/2 for a draw.
    ///     <para />
    ///     @author Federico Stella
    /// </remarks>
    /// @author Federico Stella
    public class ConnectFourGame : Game<ConnectFourState, int, string>
    {
        public const double UTILITY_WIN = 1;
        public const double UTILITY_DRAW = 0.5;
        public const double UTILITY_LOSS = 0;

        private static readonly string[] PLAYERS = { ConnectFourState.BLUE, ConnectFourState.RED };

        private readonly int rows;
        private readonly int cols;

        /// <summary>
        ///     The standard game, on a board of 6 rows by 7 columns.
        /// </summary>
        public ConnectFourGame() : this(ConnectFourState.DEFAULT_ROWS, ConnectFourState.DEFAULT_COLS)
        {
        }

        /// <summary>
        ///     A game on a board of the given size.
        /// </summary>
        public ConnectFourGame(int rows, int cols)
        {
            if (rows <= 0 || cols <= 0)
            {
                throw new ArgumentOutOfRangeException(rows <= 0 ? nameof(rows) : nameof(cols), "The board size must be positive.");
            }
            this.rows = rows;
            this.cols = cols;
        }

        public ConnectFourState getInitialState()
        {
            return new ConnectFourState(rows, cols);
        }

        public string[] getPlayers()
        {
            return (string[])PLAYERS.Clone();
        }

        public string getPlayer(ConnectFourState state)
        {
            return state.getPlayerToMove();
        }

        public List<int> getActions(ConnectFourState state)
        {
            return isTerminal(state) ? new List<int>() : state.getOpenColumns();
        }

        public ConnectFourState getResult(ConnectFourState state, int action)
        {
            return state.dropDisc(action);
        }

        public bool isTerminal(ConnectFourState state)
        {
            return state.hasWinner() || state.isBoardFull();
        }

        public double getUtility(ConnectFourState state, string player)
        {
            if (!isTerminal(state))
            {
                throw new ArgumentException("The utility is only defined for terminal states.", nameof(state));
            }
            if (state.hasWon(player))
            {
                return UTILITY_WIN;
            }
            return state.hasWinner() ? UTILITY_LOSS : UTILITY_DRAW;
        }
    }
}
