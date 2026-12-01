using System.Collections.Generic;
using System.Linq;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;

namespace aima.test.adversarial
{
    /// <summary>
    ///     Helpers shared by the adversarial search tests.
    /// </summary>
    /// @author Federico Stella
    public static class TestSearches
    {
        public const string MINIMAX = "MinimaxSearch";
        public const string ALPHA_BETA = "AlphaBetaSearch";
        public const string ITERATIVE_DEEPENING_MINIMAX = "IterativeDeepeningMinimaxSearch";
        public const string ITERATIVE_DEEPENING_ALPHA_BETA = "IterativeDeepeningAlphaBetaSearch";

        public const string NODES_EXPANDED = "nodesExpanded";
        public const string MAX_DEPTH = "maxDepth";

        public static IEnumerable<object[]> All()
        {
            yield return new object[] { MINIMAX };
            yield return new object[] { ALPHA_BETA };
            yield return new object[] { ITERATIVE_DEEPENING_MINIMAX };
            yield return new object[] { ITERATIVE_DEEPENING_ALPHA_BETA };
        }

        public static AdversarialSearch<S, A> create<S, A, P>(string name, Game<S, A, P> game,
            double utilMin, double utilMax, long timeLimitMillis = 0)
        {
            switch (name)
            {
                case MINIMAX:
                    return new MinimaxSearch<S, A, P>(game);
                case ALPHA_BETA:
                    return new AlphaBetaSearch<S, A, P>(game);
                case ITERATIVE_DEEPENING_MINIMAX:
                    return new IterativeDeepeningMinimaxSearch<S, A, P>(game, utilMin, utilMax, timeLimitMillis);
                case ITERATIVE_DEEPENING_ALPHA_BETA:
                    return new IterativeDeepeningAlphaBetaSearch<S, A, P>(game, utilMin, utilMax, timeLimitMillis);
                default:
                    throw new System.ArgumentException(name);
            }
        }

        public static AdversarialSearch<TicTacToeState, XYLocation> forTicTacToe(string name, long timeLimitMillis = 0)
        {
            return create(name, new TicTacToeGame(), TicTacToeGame.UTILITY_LOSS, TicTacToeGame.UTILITY_WIN, timeLimitMillis);
        }

        public static AdversarialSearch<string, string> forFigure52(string name)
        {
            return create(name, new Figure52Game(), -20, 20);
        }

        /// <summary>
        ///     Every distinct non-terminal tic-tac-toe position after the given number of moves.
        /// </summary>
        public static List<TicTacToeState> ticTacToePositionsAfter(int moves)
        {
            TicTacToeGame game = new TicTacToeGame();
            List<TicTacToeState> states = new List<TicTacToeState> { game.getInitialState() };
            for (int i = 0; i < moves; i++)
            {
                states = states.SelectMany(s => game.getActions(s).Select(a => game.getResult(s, a))).Distinct().ToList();
            }
            return states.Where(s => !game.isTerminal(s)).ToList();
        }
    }
}
