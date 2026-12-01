using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test.adversarial
{
    /**
     * @author Federico Stella
     */
    public class IterativeDeepeningAlphaBetaSearchTest : IterativeDeepeningSearchTest
    {
        protected override AdversarialSearch<S, A> create<S, A, P>(Game<S, A, P> game, double utilMin, double utilMax,
            long timeLimitMillis, int maxDepth)
        {
            return new IterativeDeepeningAlphaBetaSearch<S, A, P>(game, utilMin, utilMax, timeLimitMillis, maxDepth);
        }

        protected override AdversarialSearch<string, string> createPreferringD(int maxDepth)
        {
            return new PreferringD(maxDepth);
        }

        [Fact]
        public void ExpandsFewerNodesThanIterativeDeepeningMinimaxSearch()
        {
            TicTacToeState state = new TicTacToeState("X-- -O- ---");
            IterativeDeepeningMinimaxSearch<TicTacToeState, XYLocation, string> minimax =
                new IterativeDeepeningMinimaxSearch<TicTacToeState, XYLocation, string>(
                    game, TicTacToeGame.UTILITY_LOSS, TicTacToeGame.UTILITY_WIN, 0);
            IterativeDeepeningAlphaBetaSearch<TicTacToeState, XYLocation, string> alphaBeta =
                new IterativeDeepeningAlphaBetaSearch<TicTacToeState, XYLocation, string>(
                    game, TicTacToeGame.UTILITY_LOSS, TicTacToeGame.UTILITY_WIN, 0);

            minimax.makeDecision(state);
            alphaBeta.makeDecision(state);

            Assert.True(alphaBeta.getMetrics().getInt(TestSearches.NODES_EXPANDED)
                < minimax.getMetrics().getInt(TestSearches.NODES_EXPANDED));
        }

        private class PreferringD : IterativeDeepeningAlphaBetaSearch<string, string, string>
        {
            public PreferringD(int maxDepth) : base(new Figure52Game(), -20, 20, 0, maxDepth)
            {
            }

            protected override double eval(string state, string player)
            {
                return state == "D" ? 10 : 0;
            }
        }
    }
}
