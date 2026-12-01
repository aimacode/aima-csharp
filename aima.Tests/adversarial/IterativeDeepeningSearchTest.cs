using System;
using System.Diagnostics;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test.adversarial
{
    /// <summary>
    ///     Tests shared by <see cref="IterativeDeepeningMinimaxSearch{S, A, P}" /> and
    ///     <see cref="IterativeDeepeningAlphaBetaSearch{S, A, P}" />. xUnit runs them once
    ///     for each derived test class.
    /// </summary>
    /// @author Federico Stella
    public abstract class IterativeDeepeningSearchTest
    {
        protected readonly TicTacToeGame game = new TicTacToeGame();

        protected abstract AdversarialSearch<S, A> create<S, A, P>(Game<S, A, P> game, double utilMin, double utilMax,
            long timeLimitMillis, int maxDepth);

        /// <summary>
        ///     A search on Figure 5.2 whose EVAL wrongly prefers D, the worst move.
        /// </summary>
        protected abstract AdversarialSearch<string, string> createPreferringD(int maxDepth);

        private AdversarialSearch<TicTacToeState, XYLocation> forTicTacToe(long timeLimitMillis = 0, int maxDepth = 0)
        {
            return create(game, TicTacToeGame.UTILITY_LOSS, TicTacToeGame.UTILITY_WIN, timeLimitMillis, maxDepth);
        }

        private static int maxDepthOf<S, A>(AdversarialSearch<S, A> search)
        {
            return search.getMetrics().getInt(TestSearches.MAX_DEPTH);
        }

        [Fact]
        public void ReachesTheExactDecisionOfFigure52AtDepthTwo()
        {
            AdversarialSearch<string, string> search = create(new Figure52Game(), -20, 20, 0, 0);

            Assert.Equal("a1", search.makeDecision("A"));
            // Depth 1 needs EVAL for B, C and D; depth 2 reaches every leaf and is exact.
            Assert.Equal(2, maxDepthOf(search));
        }

        [Fact]
        public void UsesEvalAtTheCutoff()
        {
            AdversarialSearch<string, string> search = createPreferringD(maxDepth: 1);

            Assert.Equal("a3", search.makeDecision("A"));
            Assert.Equal(1, maxDepthOf(search));
        }

        [Fact]
        public void SearchingDeeperCorrectsAMisleadingEval()
        {
            Assert.Equal("a1", createPreferringD(maxDepth: 2).makeDecision("A"));
        }

        [Fact]
        public void StopsAtTheMaximumDepth()
        {
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe(maxDepth: 3);
            search.makeDecision(game.getInitialState());
            Assert.Equal(3, maxDepthOf(search));
        }

        [Fact]
        public void StopsAsSoonAsAWinIsFound()
        {
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe();

            Assert.Equal(new XYLocation(2, 0), search.makeDecision(new TicTacToeState("XX- OO- ---")));
            Assert.Equal(1, maxDepthOf(search));
        }

        [Fact]
        public void StopsAsSoonAsEveryMoveLoses()
        {
            // O to move, X threatens both (2, 0) and (0, 1): O loses whatever it does.
            TicTacToeState state = new TicTacToeState("XX- -O- X-O");
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe();

            Assert.Contains(search.makeDecision(state), game.getActions(state));
            Assert.Equal(2, maxDepthOf(search));
        }

        [Fact]
        public void SearchesUntilTheDecisionIsExactWithoutLimits()
        {
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe();
            MinimaxSearch<TicTacToeState, XYLocation, string> minimax = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);

            XYLocation action = search.makeDecision(game.getInitialState());

            Assert.InRange(maxDepthOf(search), 2, 9);
            Assert.Equal(TicTacToeGame.UTILITY_DRAW,
                minimax.minValue(game.getResult(game.getInitialState(), action), TicTacToeState.X));
        }

        [Fact]
        public void ChoosesAMoveWithTheMinimaxValue()
        {
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe();
            MinimaxSearch<TicTacToeState, XYLocation, string> minimax = new MinimaxSearch<TicTacToeState, XYLocation, string>(game);

            foreach (TicTacToeState state in TestSearches.ticTacToePositionsAfter(3))
            {
                string player = game.getPlayer(state);
                XYLocation action = search.makeDecision(state);
                Assert.Equal(minimax.maxValue(state, player), minimax.minValue(game.getResult(state, action), player));
            }
        }

        [Fact]
        public void ReturnsALegalActionWhenTheTimeLimitIsReached()
        {
            AdversarialSearch<TicTacToeState, XYLocation> search = forTicTacToe(timeLimitMillis: 1);
            TicTacToeState initial = game.getInitialState();

            Stopwatch watch = Stopwatch.StartNew();
            XYLocation action = search.makeDecision(initial);
            watch.Stop();

            // Depth 1 is always completed, so a legal action is returned even after the time is up.
            Assert.Contains(action, game.getActions(initial));
            Assert.True(maxDepthOf(search) >= 1);
            Assert.True(watch.ElapsedMilliseconds < 1000, $"took {watch.ElapsedMilliseconds} ms");
        }

        [Fact]
        public void RejectsInvalidUtilityBounds()
        {
            Assert.Throws<ArgumentException>(() => create(new Figure52Game(), 1, 1, 0, 0));
            Assert.Throws<ArgumentException>(() => create(new Figure52Game(), 1, 0, 0, 0));
        }

        [Fact]
        public void RejectsANegativeMaximumDepth()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => create(new Figure52Game(), -20, 20, 0, -1));
        }
    }
}
