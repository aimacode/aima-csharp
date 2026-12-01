using System;
using aima.core.environment.tictactoe;
using aima.core.util;
using Xunit;

namespace aima.test.adversarial
{
    /// <summary>
    ///     Behaviour that every <see cref="aima.core.search.adversarial.AdversarialSearch{S, A}" /> must have.
    /// </summary>
    /// @author Federico Stella
    public class AdversarialSearchTest
    {
        private readonly TicTacToeGame game = new TicTacToeGame();

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void ChoosesA1InFigure52(string search)
        {
            Assert.Equal("a1", TestSearches.forFigure52(search).makeDecision("A"));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void TakesAnImmediateWin(string search)
        {
            // X to move: (2, 0) completes the top row.
            TicTacToeState state = new TicTacToeState("XX- OO- ---");
            Assert.Equal(new XYLocation(2, 0), TestSearches.forTicTacToe(search).makeDecision(state));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void BlocksTheOpponentsWin(string search)
        {
            // O to move: X threatens the bottom row, and (2, 2) is the last empty cell in ACTIONS.
            TicTacToeState state = new TicTacToeState("--- -O- XX-");
            Assert.Equal(new XYLocation(2, 2), TestSearches.forTicTacToe(search).makeDecision(state));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void DrawsTicTacToeAgainstItself(string search)
        {
            var player = TestSearches.forTicTacToe(search);
            TicTacToeState state = game.getInitialState();
            while (!game.isTerminal(state))
            {
                state = game.getResult(state, player.makeDecision(state));
            }
            Assert.Equal(TicTacToeGame.UTILITY_DRAW, game.getUtility(state, TicTacToeState.X));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void RejectsTerminalStates(string search)
        {
            var player = TestSearches.forTicTacToe(search);
            Assert.Throws<ArgumentException>(() => player.makeDecision(new TicTacToeState("XXX OO- ---")));
            Assert.Throws<ArgumentException>(() => player.makeDecision(new TicTacToeState("XOX XOO OXX")));
            Assert.Throws<ArgumentException>(() => TestSearches.forFigure52(search).makeDecision("b1"));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void RejectsANullGame(string search)
        {
            Assert.Throws<ArgumentNullException>(
                () => TestSearches.create<string, string, string>(search, null, -20, 20));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void ResetsTheMetricsForEachDecision(string search)
        {
            var player = TestSearches.forFigure52(search);
            Assert.Equal(0, player.getMetrics().getInt(TestSearches.NODES_EXPANDED));

            player.makeDecision("A");
            int first = player.getMetrics().getInt(TestSearches.NODES_EXPANDED);
            player.makeDecision("A");

            Assert.True(first > 0);
            Assert.Equal(first, player.getMetrics().getInt(TestSearches.NODES_EXPANDED));
        }

        [Theory]
        [MemberData(nameof(TestSearches.All), MemberType = typeof(TestSearches))]
        public void PlaysTheOnlyLegalMove(string search)
        {
            // X to move with (2, 2) the last empty cell, which does not win
            TicTacToeState state = new TicTacToeState("XOX XOO OX-");
            Assert.Equal(new XYLocation(2, 2), TestSearches.forTicTacToe(search).makeDecision(state));
        }
    }
}
