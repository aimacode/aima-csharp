using System;
using aima.core.environment.tictactoe;
using aima.core.util;
using Xunit;

namespace aima.test.tictactoe
{
    /**
     * @author Federico Stella
     */
    public class TicTacToeStateTest
    {
        [Fact]
        public void BoardsAreReadRowByRowIgnoringWhitespace()
        {
            TicTacToeState state = new TicTacToeState("XO-\n-X-\n--O");

            Assert.Equal(TicTacToeState.X, state.getValue(0, 0));
            Assert.Equal(TicTacToeState.O, state.getValue(1, 0));
            Assert.Equal(TicTacToeState.X, state.getValue(1, 1));
            Assert.Equal(TicTacToeState.O, state.getValue(2, 2));
            Assert.True(state.isEmpty(2, 0));
            Assert.Equal(new TicTacToeState("XO--X---O"), state);
        }

        [Theory]
        [InlineData("XX-")]
        [InlineData("XXO OXX OXOX")]
        [InlineData("XO- -A- ---")]
        [InlineData("XXX --- ---")]
        [InlineData("OO- --- ---")]
        public void InvalidBoardsAreRejected(string cells)
        {
            Assert.Throws<ArgumentException>(() => new TicTacToeState(cells));
        }

        [Fact]
        public void XMovesFirstAndThePlayersAlternate()
        {
            Assert.Equal(TicTacToeState.X, new TicTacToeState().getPlayerToMove());
            Assert.Equal(TicTacToeState.O, new TicTacToeState("X-- --- ---").getPlayerToMove());
            Assert.Equal(TicTacToeState.X, new TicTacToeState("XO- --- ---").getPlayerToMove());
        }

        [Theory]
        [InlineData("XXX OO- ---")]
        [InlineData("OO- XXX ---")]
        [InlineData("OO- --- XXX")]
        [InlineData("XO- XO- X--")]
        [InlineData("OX- OX- -X-")]
        [InlineData("O-X O-X --X")]
        [InlineData("XO- OX- --X")]
        [InlineData("OOX -X- X--")]
        public void ThreeInARowColumnOrDiagonalWins(string cells)
        {
            TicTacToeState state = new TicTacToeState(cells);

            Assert.True(state.hasWon(TicTacToeState.X));
            Assert.False(state.hasWon(TicTacToeState.O));
            Assert.True(state.hasWinner());
        }

        [Fact]
        public void AFullBoardWithoutThreeInARowHasNoWinner()
        {
            TicTacToeState state = new TicTacToeState("XOX XOO OXX");

            Assert.True(state.isBoardFull());
            Assert.False(state.hasWinner());
        }

        [Fact]
        public void MarkingReturnsANewStateAndKeepsThisOne()
        {
            TicTacToeState state = new TicTacToeState();
            TicTacToeState next = state.mark(new XYLocation(2, 1));

            Assert.Equal(TicTacToeState.X, next.getValue(2, 1));
            Assert.True(state.isEmpty(2, 1));
        }

        [Fact]
        public void MarkingIsRejectedOnAMarkedCellOrAfterTheGameIsOver()
        {
            Assert.Throws<ArgumentException>(() => new TicTacToeState("X-- --- ---").mark(new XYLocation(0, 0)));
            Assert.Throws<InvalidOperationException>(() => new TicTacToeState("XXX OO- ---").mark(new XYLocation(2, 2)));
        }

        [Fact]
        public void CellsOutsideTheBoardAreRejected()
        {
            TicTacToeState state = new TicTacToeState();
            Assert.Throws<ArgumentOutOfRangeException>(() => state.getValue(3, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.getValue(0, -1));
        }

        [Fact]
        public void EqualBoardsAreEqualStatesWithEqualHashCodes()
        {
            TicTacToeState a = new TicTacToeState().mark(new XYLocation(0, 0)).mark(new XYLocation(1, 1));
            TicTacToeState b = new TicTacToeState("X-- -O- ---");

            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
            Assert.NotEqual(a, new TicTacToeState("X-- --- -O-"));
        }

        [Fact]
        public void ToStringShowsTheBoardRowByRow()
        {
            Assert.Equal("X - -\n- O -\n- - -\n", new TicTacToeState("X-- -O- ---").ToString());
        }
    }
}
