using System;
using aima.core.environment.tictactoe;
using aima.core.environment.twoply;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class AdversarialSearchTest
    {
        private const String X = TicTacToeState.X;
        private const String O = TicTacToeState.O;
        private const String E = TicTacToeState.EMPTY;

        private readonly TwoPlyGame twoPly = new TwoPlyGame();
        private readonly TicTacToeGame ticTacToe = new TicTacToeGame();

        // X - X / O O - / - - -, X to move: X wins at (1, 0)
        private static TicTacToeState xWinsAtTheTop()
        {
            return new TicTacToeState("X-XOO----");
        }

        // X X - / O - - / - - O, O to move: O must block at (2, 0)
        private static TicTacToeState oMustBlock()
        {
            return new TicTacToeState("XX-O--X-O");
        }

        [Fact]
        public void TwoPlyGameUtilities()
        {
            var state = new TwoPlyGameState("E");
            Assert.Equal(3.0, twoPly.getUtility(state, twoPly.getPlayer(state)));
            state = new TwoPlyGameState("I");
            Assert.Equal(4.0, twoPly.getUtility(state, twoPly.getPlayer(state)));
            state = new TwoPlyGameState("K");
            Assert.Equal(14.0, twoPly.getUtility(state, twoPly.getPlayer(state)));
            Assert.Equal("A", twoPly.getInitialState().ToString());
            Assert.Equal(TwoPlyGame.MAX, twoPly.getPlayer(twoPly.getInitialState()));
        }

        // AIMA4e Figure 5.2
        [Fact]
        public void MinimaxDecisionInTheTwoPlyGame()
        {
            var search = new MinimaxSearch<TwoPlyGameState, aima.core.environment.map.MoveToAction, String>(twoPly);
            Assert.Equal("B", search.makeDecision(twoPly.getInitialState()).getToLocation());
            Assert.Equal(12, search.getMetrics().getInt(MinimaxSearch<TwoPlyGameState, aima.core.environment.map.MoveToAction, String>.METRICS_NODES_EXPANDED));
            Assert.Equal(3.0, search.maxValue(twoPly.getInitialState(), TwoPlyGame.MAX));
        }

        // AIMA4e Figure 5.5: the successors I and J of C are pruned
        [Fact]
        public void AlphaBetaDecisionInTheTwoPlyGame()
        {
            var search = new AlphaBetaSearch<TwoPlyGameState, aima.core.environment.map.MoveToAction, String>(twoPly);
            Assert.Equal("B", search.makeDecision(twoPly.getInitialState()).getToLocation());
            Assert.Equal(10, search.getMetrics().getInt(AlphaBetaSearch<TwoPlyGameState, aima.core.environment.map.MoveToAction, String>.METRICS_NODES_EXPANDED));
            Assert.Equal(3.0, search.maxValue(twoPly.getInitialState(), TwoPlyGame.MAX, double.NegativeInfinity, double.PositiveInfinity));
        }

        [Fact]
        public void TicTacToeTerminalStates()
        {
            var state = new TicTacToeState("XOOOXXXOX");
            Assert.True(ticTacToe.isTerminal(state));
            Assert.Equal(1.0, ticTacToe.getUtility(state, X));
            state = new TicTacToeState("XOOOXXXXO");
            Assert.True(ticTacToe.isTerminal(state));
            Assert.Equal(0.5, ticTacToe.getUtility(state, X));
            state = new TicTacToeState("XO-X-OX--");
            Assert.True(ticTacToe.isTerminal(state));
            Assert.Equal(1.0, ticTacToe.getUtility(state, X));
            Assert.Equal(0.0, ticTacToe.getUtility(state, O));
            Assert.False(ticTacToe.isTerminal(ticTacToe.getInitialState()));
        }

        [Fact]
        public void TicTacToeIsADraw()
        {
            var minimax = new MinimaxSearch<TicTacToeState, XYLocation, String>(ticTacToe);
            var alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, String>(ticTacToe);
            Assert.Equal(0.5, minimax.maxValue(ticTacToe.getInitialState(), TicTacToeState.X));
            int minimaxNodes = minimax.getMetrics().getInt("nodesExpanded");
            Assert.Equal(0.5, alphaBeta.maxValue(ticTacToe.getInitialState(), TicTacToeState.X, double.NegativeInfinity, double.PositiveInfinity));
            int alphaBetaNodes = alphaBeta.getMetrics().getInt("nodesExpanded");
            // the whole game tree has 549946 nodes
            Assert.Equal(549946, minimaxNodes);
            Assert.True(alphaBetaNodes < minimaxNodes);
        }

        [Fact]
        public void MinimaxAndAlphaBetaTakeTheWin()
        {
            var minimax = new MinimaxSearch<TicTacToeState, XYLocation, String>(ticTacToe);
            var alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, String>(ticTacToe);
            Assert.Equal(new XYLocation(1, 0), minimax.makeDecision(xWinsAtTheTop()));
            Assert.Equal(new XYLocation(1, 0), alphaBeta.makeDecision(xWinsAtTheTop()));
            Assert.Equal(new XYLocation(2, 0), minimax.makeDecision(oMustBlock()));
            Assert.Equal(new XYLocation(2, 0), alphaBeta.makeDecision(oMustBlock()));
        }

        [Fact]
        public void MonteCarloTreeSearchTakesTheWin()
        {
            var search = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, 2000, new Random(17));
            Assert.Equal(new XYLocation(1, 0), search.makeDecision(xWinsAtTheTop()));
        }

        [Fact]
        public void MonteCarloTreeSearchBlocks()
        {
            var search = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, 5000, new Random(23));
            Assert.Equal(new XYLocation(2, 0), search.makeDecision(oMustBlock()));
        }

        [Fact]
        public void MonteCarloTreeSearchIsReproducibleWithASeed()
        {
            TicTacToeState state = ticTacToe.getInitialState();
            var first = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, 500, new Random(3));
            var second = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, 500, new Random(3));
            Assert.Equal(first.makeDecision(state), second.makeDecision(state));
        }

        [Fact]
        public void MonteCarloTreeSearchRejectsATerminalState()
        {
            var search = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, 10, new Random(1));
            Assert.Throws<ArgumentException>(() => search.makeDecision(new TicTacToeState("XXXOO----")));
            Assert.Throws<ArgumentException>(() => search.makeDecision(new TicTacToeState("XOXXOOOXX")));
        }

        [Fact]
        public void MonteCarloTreeSearchPlaysTheOnlyLegalMove()
        {
            var state = new TicTacToeState("XOXXOOOX-");
            foreach (int iterations in new[] { 0, 1, 10 })
            {
                var search = new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(ticTacToe, iterations,
                    new Random(5));
                Assert.Equal(new XYLocation(2, 2), search.makeDecision(state));
            }
            // without iterations the first legal move is returned
            Assert.Equal(new XYLocation(0, 0), new MonteCarloTreeSearch<TicTacToeState, XYLocation, String>(
                ticTacToe, 0, new Random(5)).makeDecision(ticTacToe.getInitialState()));
        }
    }
}
