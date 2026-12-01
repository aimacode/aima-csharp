using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test.adversarial
{
    /**
     * @author Federico Stella
     */
    public class IterativeDeepeningMinimaxSearchTest : IterativeDeepeningSearchTest
    {
        protected override AdversarialSearch<S, A> create<S, A, P>(Game<S, A, P> game, double utilMin, double utilMax,
            long timeLimitMillis, int maxDepth)
        {
            return new IterativeDeepeningMinimaxSearch<S, A, P>(game, utilMin, utilMax, timeLimitMillis, maxDepth);
        }

        protected override AdversarialSearch<string, string> createPreferringD(int maxDepth)
        {
            return new PreferringD(maxDepth);
        }

        [Fact]
        public void ExpandsFifteenNodesInFigure52()
        {
            IterativeDeepeningMinimaxSearch<string, string, string> search =
                new IterativeDeepeningMinimaxSearch<string, string, string>(new Figure52Game(), -20, 20, 0);

            search.makeDecision("A");

            // Depth 1 expands B, C and D; depth 2 expands them again with their 9 leaves.
            Assert.Equal(15, search.getMetrics().getInt(IterativeDeepeningMinimaxSearch<string, string, string>.METRICS_NODES_EXPANDED));
        }

        [Fact]
        public void DecidesLikeMinimaxSearchWithoutLimits()
        {
            MinimaxSearch<TicTacToeState, XYLocation, string> minimax = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);
            IterativeDeepeningMinimaxSearch<TicTacToeState, XYLocation, string> iterative =
                new IterativeDeepeningMinimaxSearch<TicTacToeState, XYLocation, string>(
                    game, TicTacToeGame.UTILITY_LOSS, TicTacToeGame.UTILITY_WIN, 0);

            // The deepest depth is exact, and ties are broken the same way.
            foreach (TicTacToeState state in TestSearches.ticTacToePositionsAfter(3))
            {
                Assert.Equal(minimax.makeDecision(state), iterative.makeDecision(state));
            }
        }

        private class PreferringD : IterativeDeepeningMinimaxSearch<string, string, string>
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
