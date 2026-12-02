using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test.adversarial
{
    /**
     * @author Federico Stella
     * @author Donato Meoli
     */
    public class AlphaBetaSearchTest
    {
        private readonly AlphaBetaSearch<string, string, string> figure52 =
            new AlphaBetaSearch<string, string, string>(new Figure52Game());

        private readonly TicTacToeGame game = new TicTacToeGame();

        [Fact]
        public void ValueMatchesFigure52()
        {
            Assert.Equal(3.0, figure52.maxValue("A", Figure52Game.MAX, double.NegativeInfinity, double.PositiveInfinity));
        }

        [Fact]
        public void PrunesAsInFigure55()
        {
            figure52.makeDecision("A");
            // c2 and c3 are pruned once c1 = 2 is found, since B is already worth 3.
            // Expanded: B, b1, b2, b3, C, c1, D, d1, d2, d3.
            Assert.Equal(10, figure52.getMetrics().getInt(AlphaBetaSearch<string, string, string>.METRICS_NODES_EXPANDED));
        }

        [Fact]
        public void PerfectTicTacToeIsADraw()
        {
            AlphaBetaSearch<TicTacToeState, XYLocation, string> search = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(game);
            Assert.Equal(TicTacToeGame.UTILITY_DRAW,
                search.maxValue(game.getInitialState(), TicTacToeState.X, double.NegativeInfinity, double.PositiveInfinity));
        }

        [Fact]
        public void DecidesLikeMinimaxSearch()
        {
            MinimaxSearch<TicTacToeState, XYLocation, string> minimax = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);
            AlphaBetaSearch<TicTacToeState, XYLocation, string> alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(game);

            foreach (TicTacToeState state in TestSearches.ticTacToePositionsAfter(3))
            {
                Assert.Equal(minimax.makeDecision(state), alphaBeta.makeDecision(state));
                Assert.True(alphaBeta.getMetrics().getInt(TestSearches.NODES_EXPANDED)
                    <= minimax.getMetrics().getInt(TestSearches.NODES_EXPANDED));
            }
        }

        [Fact]
        public void ExpandsFarFewerNodesThanMinimaxSearch()
        {
            MinimaxSearch<TicTacToeState, XYLocation, string> minimax = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);
            AlphaBetaSearch<TicTacToeState, XYLocation, string> alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(game);

            minimax.makeDecision(game.getInitialState());
            alphaBeta.makeDecision(game.getInitialState());

            Assert.True(alphaBeta.getMetrics().getInt(TestSearches.NODES_EXPANDED)
                < minimax.getMetrics().getInt(TestSearches.NODES_EXPANDED) / 10);
        }

        [Fact]
        public void BreaksTiesInFavourOfTheFirstAction()
        {
            // every first move of tic-tac-toe is a draw, and (0, 0) comes first in ACTIONS
            var search = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(game);
            Assert.Equal(new XYLocation(0, 0), search.makeDecision(game.getInitialState()));
        }

        [Fact]
        public void ValueOfATerminalStateIsItsUtility()
        {
            Assert.Equal(14.0, figure52.maxValue("d1", Figure52Game.MAX, double.NegativeInfinity,
                double.PositiveInfinity));
            Assert.Equal(1, figure52.getMetrics().getInt(AlphaBetaSearch<string, string, string>.METRICS_NODES_EXPANDED));
        }
    }
}
