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
    public class MinimaxSearchTest
    {
        private readonly MinimaxSearch<string, string, string> figure52 =
            new MinimaxSearch<string, string, string>(new Figure52Game());

        private readonly TicTacToeGame game = new TicTacToeGame();

        [Fact]
        public void ValuesMatchFigure52()
        {
            // Computed on a new search, before any decision.
            Assert.Equal(3.0, figure52.maxValue("A", Figure52Game.MAX));
            Assert.Equal(3.0, figure52.minValue("B", Figure52Game.MAX));
            Assert.Equal(2.0, figure52.minValue("C", Figure52Game.MAX));
            Assert.Equal(2.0, figure52.minValue("D", Figure52Game.MAX));
        }

        [Fact]
        public void ExpandsTheWholeTreeOfFigure52()
        {
            figure52.makeDecision("A");
            // B, C, D and their 9 leaves.
            Assert.Equal(12, figure52.getMetrics().getInt(MinimaxSearch<string, string, string>.METRICS_NODES_EXPANDED));
        }

        [Fact]
        public void PerfectTicTacToeIsADraw()
        {
            MinimaxSearch<TicTacToeState, XYLocation, string> search = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);
            Assert.Equal(TicTacToeGame.UTILITY_DRAW, search.maxValue(game.getInitialState(), TicTacToeState.X));
        }

        [Fact]
        public void BreaksTiesInFavourOfTheFirstAction()
        {
            // Every first move of tic-tac-toe is a draw, and (0, 0) comes first in ACTIONS.
            MinimaxSearch<TicTacToeState, XYLocation, string> search = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);
            Assert.Equal(new XYLocation(0, 0), search.makeDecision(game.getInitialState()));
        }

        [Fact]
        public void ValueOfATerminalStateIsItsUtility()
        {
            Assert.Equal(-14.0, figure52.minValue("d1", Figure52Game.MIN));
            Assert.Equal(1, figure52.getMetrics().getInt(MinimaxSearch<string, string, string>.METRICS_NODES_EXPANDED));
        }
    }
}
