using aima.core.search.adversarial;
using aima.core.util;

namespace aima.core.environment.tictactoe
{
    /**
     * Provides an implementation of the tic-tac-toe game which can be used for
     * experiments with the Minimax algorithm.
     * 
     * @author Ruediger Lunde
     */
    public class TicTacToeGame : Game<TicTacToeState, XYLocation, String>
    {
        private readonly TicTacToeState initialState = new TicTacToeState();

        public TicTacToeState getInitialState()
        {
            return initialState;
        }

        public String[] getPlayers()
        {
            return new String[] { TicTacToeState.X, TicTacToeState.O };
        }

        public String getPlayer(TicTacToeState state)
        {
            return state.getPlayerToMove();
        }

        public List<XYLocation> getActions(TicTacToeState state)
        {
            return state.getUnMarkedPositions();
        }

        public TicTacToeState getResult(TicTacToeState state, XYLocation action)
        {
            TicTacToeState result = state.clone();
            result.mark(action);
            return result;
        }

        public bool isTerminal(TicTacToeState state)
        {
            return state.getUtility() != -1;
        }

        public double getUtility(TicTacToeState state, String player)
        {
            double result = state.getUtility();
            if (result == -1)
            {
                throw new ArgumentException("State is not terminal.");
            }
            return player == TicTacToeState.O ? 1 - result : result;
        }
    }
}
