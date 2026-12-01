using aima.core.search.adversarial;
using aima.core.util;

namespace aima.core.environment.tictactoe
{
    /// <summary>
    ///     Tic-tac-toe as a <see cref="Game{S, A, P}" />.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (3rd Edition): Figure 5.1, page 164.
    ///     <para />
    ///     Following the convention of the book for chess, the utility is 1 for a win,
    ///     0 for a loss and 1/2 for a draw.
    ///     <para />
    ///     @author Federico Stella
    /// </remarks>
    /// @author Donato Meoli
    /// @author Federico Stella
    public class TicTacToeGame : Game<TicTacToeState, XYLocation, string>
    {
        public const double UTILITY_WIN = 1;
        public const double UTILITY_DRAW = 0.5;
        public const double UTILITY_LOSS = 0;

        private static readonly string[] PLAYERS = { TicTacToeState.X, TicTacToeState.O };

        public TicTacToeState getInitialState()
        {
            return new TicTacToeState();
        }

        public string[] getPlayers()
        {
            return (string[])PLAYERS.Clone();
        }

        public string getPlayer(TicTacToeState state)
        {
            return state.getPlayerToMove();
        }

        public List<XYLocation> getActions(TicTacToeState state)
        {
            return isTerminal(state) ? new List<XYLocation>() : state.getUnmarkedPositions();
        }

        public TicTacToeState getResult(TicTacToeState state, XYLocation action)
        {
            return state.mark(action);
        }

        public bool isTerminal(TicTacToeState state)
        {
            return state.hasWinner() || state.isBoardFull();
        }

        public double getUtility(TicTacToeState state, string player)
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
