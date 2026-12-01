using System;
using aima.core.environment.tictactoe;
using aima.core.util;
using Xunit;

namespace aima.test.tictactoe
{
    /**
     * @author Federico Stella
     */
    public class TicTacToeGameTest
    {
        private readonly TicTacToeGame game = new TicTacToeGame();

        [Fact]
        public void TheInitialStateIsAnEmptyBoardWithXToMove()
        {
            TicTacToeState initial = game.getInitialState();

            Assert.Equal(new TicTacToeState("--- --- ---"), initial);
            Assert.Equal(TicTacToeState.X, game.getPlayer(initial));
            Assert.False(game.isTerminal(initial));
        }

        [Fact]
        public void ThePlayersAreXAndO()
        {
            Assert.Equal(new[] { TicTacToeState.X, TicTacToeState.O }, game.getPlayers());
        }

        [Fact]
        public void TheActionsAreTheEmptyCellsRowByRow()
        {
            Assert.Equal(
                new[] { new XYLocation(2, 0), new XYLocation(0, 1), new XYLocation(2, 2) },
                game.getActions(new TicTacToeState("XO- -XO OX-")));
        }

        [Fact]
        public void TheResultMarksTheCellForThePlayerToMove()
        {
            TicTacToeState state = game.getResult(game.getInitialState(), new XYLocation(1, 1));

            Assert.Equal(TicTacToeState.X, state.getValue(1, 1));
            Assert.Equal(TicTacToeState.O, game.getPlayer(state));
            Assert.Equal(8, game.getActions(state).Count);
        }

        [Fact]
        public void TheResultDoesNotModifyTheGivenState()
        {
            TicTacToeState initial = game.getInitialState();
            game.getResult(initial, new XYLocation(1, 1));
            Assert.Equal(TicTacToeState.EMPTY, initial.getValue(1, 1));
        }

        [Fact]
        public void TheResultRejectsAMarkedCell()
        {
            TicTacToeState state = new TicTacToeState("--- -X- ---");
            Assert.Throws<ArgumentException>(() => game.getResult(state, new XYLocation(1, 1)));
        }

        [Fact]
        public void WonAndFullBoardsAreTerminalWithoutActions()
        {
            TicTacToeState won = new TicTacToeState("XXX OO- ---");
            TicTacToeState full = new TicTacToeState("XOX XOO OXX");

            Assert.True(game.isTerminal(won));
            Assert.True(game.isTerminal(full));
            Assert.Empty(game.getActions(won));
            Assert.Empty(game.getActions(full));
        }

        [Fact]
        public void TheUtilityIsOneForTheWinnerAndZeroForTheLoser()
        {
            TicTacToeState oWins = new TicTacToeState("OOO XX- X--");
            Assert.Equal(TicTacToeGame.UTILITY_WIN, game.getUtility(oWins, TicTacToeState.O));
            Assert.Equal(TicTacToeGame.UTILITY_LOSS, game.getUtility(oWins, TicTacToeState.X));
        }

        [Fact]
        public void TheUtilityIsOneHalfForBothPlayersInADraw()
        {
            TicTacToeState draw = new TicTacToeState("XOX XOO OXX");
            Assert.Equal(TicTacToeGame.UTILITY_DRAW, game.getUtility(draw, TicTacToeState.X));
            Assert.Equal(TicTacToeGame.UTILITY_DRAW, game.getUtility(draw, TicTacToeState.O));
        }

        [Fact]
        public void TheUtilityIsUndefinedForNonTerminalStates()
        {
            Assert.Throws<ArgumentException>(() => game.getUtility(game.getInitialState(), TicTacToeState.X));
        }
    }
}
