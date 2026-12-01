using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.connectfour;
using Xunit;

namespace aima.test.connectfour
{
    /**
     * @author Federico Stella
     */
    public class ConnectFourStateTest
    {
        [Fact]
        public void TheDefaultBoardIsSixRowsBySevenColumns()
        {
            ConnectFourState state = new ConnectFourState();
            Assert.Equal(6, state.getRows());
            Assert.Equal(7, state.getCols());
            Assert.Equal(ConnectFourState.BLUE, state.getPlayerToMove());
        }

        [Fact]
        public void BoardsAreReadTopRowFirstAndRowZeroIsTheBottom()
        {
            ConnectFourState state = new ConnectFourState(3, 4,
                "----" +
                "R---" +
                "BB--");

            Assert.Equal(ConnectFourState.BLUE, state.getValue(0, 0));
            Assert.Equal(ConnectFourState.BLUE, state.getValue(0, 1));
            Assert.Equal(ConnectFourState.RED, state.getValue(1, 0));
            Assert.True(state.isEmpty(2, 0));
            Assert.Equal(ConnectFourState.RED, state.getPlayerToMove());
        }

        [Theory]
        [InlineData("BB")]
        [InlineData("---- ---- BX--")]
        [InlineData("---- B--- ----")]
        [InlineData("---- ---- RR--")]
        [InlineData("---- ---- BBB-")]
        public void InvalidBoardsAreRejected(string cells)
        {
            Assert.Throws<ArgumentException>(() => new ConnectFourState(3, 4, cells));
        }

        [Fact]
        public void NonPositiveSizesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectFourState(0, 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectFourState(6, -1));
        }

        [Fact]
        public void DiscsFallToTheLowestEmptyRow()
        {
            ConnectFourState state = new ConnectFourState().dropDisc(3).dropDisc(3).dropDisc(3);

            Assert.Equal(ConnectFourState.BLUE, state.getValue(0, 3));
            Assert.Equal(ConnectFourState.RED, state.getValue(1, 3));
            Assert.Equal(ConnectFourState.BLUE, state.getValue(2, 3));
            Assert.True(state.isEmpty(3, 3));
        }

        [Fact]
        public void DroppingADiscReturnsANewStateAndKeepsThisOne()
        {
            ConnectFourState state = new ConnectFourState();
            state.dropDisc(0);
            Assert.True(state.isEmpty(0, 0));
        }

        [Fact]
        public void FullColumnsAreClosed()
        {
            ConnectFourState state = new ConnectFourState(2, 3,
                "R--" +
                "B--");

            Assert.False(state.isColumnOpen(0));
            Assert.Equal(new[] { 1, 2 }, state.getOpenColumns());
            Assert.Throws<ArgumentException>(() => state.dropDisc(0));
        }

        [Fact]
        public void DroppingIsRejectedOutsideTheBoardOrAfterTheGameIsOver()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectFourState().dropDisc(7));
            ConnectFourState won = new ConnectFourState(6, 7,
                "-------" +
                "-------" +
                "-------" +
                "-------" +
                "RRR----" +
                "BBBB---");
            Assert.Throws<InvalidOperationException>(() => won.dropDisc(6));
        }

        [Theory]
        [InlineData("horizontal",
            "-------" +
            "-------" +
            "-------" +
            "-------" +
            "RRR----" +
            "BBBB---")]
        [InlineData("vertical",
            "-------" +
            "-------" +
            "B------" +
            "BR-----" +
            "BR-----" +
            "BR-----")]
        [InlineData("rising diagonal",
            "-------" +
            "-------" +
            "---B---" +
            "--BB---" +
            "-BRR---" +
            "BRRR---")]
        [InlineData("falling diagonal",
            "-------" +
            "-------" +
            "---B---" +
            "---BB--" +
            "---RRB-" +
            "---RRRB")]
        public void FourInALineWins(string line, string cells)
        {
            ConnectFourState state = new ConnectFourState(6, 7, cells);

            Assert.True(state.hasWon(ConnectFourState.BLUE), line);
            Assert.False(state.hasWon(ConnectFourState.RED), line);
            Assert.True(state.hasWinner(), line);
        }

        [Fact]
        public void ThreeInALineDoesNotWin()
        {
            ConnectFourState state = new ConnectFourState(6, 7,
                "-------" +
                "-------" +
                "-------" +
                "-------" +
                "RRR----" +
                "BBB----");
            Assert.False(state.hasWinner());
        }

        [Fact]
        public void FiveInALineWins()
        {
            ConnectFourState state = new ConnectFourState(6, 7,
                "-------" +
                "-------" +
                "-------" +
                "-------" +
                "RRR-R--" +
                "BBBBB--");
            Assert.True(state.hasWon(ConnectFourState.BLUE));
        }

        [Fact]
        public void AHorizontalLineCannotWrapIntoTheNextRow()
        {
            // Cells (0, 5), (0, 6), (1, 0) and (1, 1) are consecutive in row-major order.
            ConnectFourState state = new ConnectFourState(6, 7,
                "-------" +
                "-------" +
                "-------" +
                "-------" +
                "BB-----" +
                "RRR--BB");
            Assert.False(state.hasWinner());
        }

        [Fact]
        public void ADiagonalCannotWrapIntoTheNextRow()
        {
            // (0, 4), (1, 5), (2, 6) continue at (3, 7), which is (4, 0) in row-major order.
            ConnectFourState state = new ConnectFourState(6, 7,
                "-------" +
                "B------" +
                "R------" +
                "R-----B" +
                "B----BB" +
                "R---BRR");
            Assert.False(state.hasWon(ConnectFourState.BLUE));
        }

        [Fact]
        public void ALineInTheTopRowAndRightColumnWins()
        {
            ConnectFourState state = new ConnectFourState(2, 7,
                "---BBBB" +
                "R--RRBR");
            Assert.True(state.hasWon(ConnectFourState.BLUE));
        }

        [Fact]
        public void AVerticalLineReachingTheTopRowWins()
        {
            ConnectFourState state = new ConnectFourState(4, 7,
                "------B" +
                "------B" +
                "------B" +
                "RRR---B");
            Assert.True(state.hasWon(ConnectFourState.BLUE));
        }

        [Fact]
        public void HasWonAgreesWithEveryPossibleLineOnRandomBoards()
        {
            // The 69 possible lines of four on the standard board, listed independently of ConnectFourState.
            List<(int row, int col)[]> lines = new List<(int row, int col)[]>();
            for (int row = 0; row < 6; row++)
            {
                for (int col = 0; col < 7; col++)
                {
                    if (col <= 3)
                    {
                        lines.Add(new[] { (row, col), (row, col + 1), (row, col + 2), (row, col + 3) });
                    }
                    if (row <= 2)
                    {
                        lines.Add(new[] { (row, col), (row + 1, col), (row + 2, col), (row + 3, col) });
                    }
                    if (row <= 2 && col <= 3)
                    {
                        lines.Add(new[] { (row, col), (row + 1, col + 1), (row + 2, col + 2), (row + 3, col + 3) });
                    }
                    if (row <= 2 && col >= 3)
                    {
                        lines.Add(new[] { (row, col), (row + 1, col - 1), (row + 2, col - 2), (row + 3, col - 3) });
                    }
                }
            }
            Assert.Equal(69, lines.Count);

            // Random boards: random column heights, half of them full, then the discs coloured at random with
            // the counts of a real game. Unlike random games, they reach the rare lines too.
            Random random = new Random(42);
            HashSet<int> linesThatWon = new HashSet<int>();
            for (int b = 0; b < 10000; b++)
            {
                int[] heights = Enumerable.Range(0, 7).Select(_ => random.Next(2) == 0 ? 6 : random.Next(6)).ToArray();
                int discs = heights.Sum();
                string[] colours = Enumerable.Repeat(ConnectFourState.BLUE, (discs + 1) / 2)
                    .Concat(Enumerable.Repeat(ConnectFourState.RED, discs / 2))
                    .OrderBy(_ => random.Next()).ToArray();
                string[,] cells = new string[6, 7];
                int next = 0;
                for (int col = 0; col < 7; col++)
                {
                    for (int row = 0; row < 6; row++)
                    {
                        cells[row, col] = row < heights[col] ? colours[next++] : ConnectFourState.EMPTY;
                    }
                }
                string drawn = string.Concat(Enumerable.Range(0, 6).Reverse()
                    .SelectMany(row => Enumerable.Range(0, 7).Select(col => cells[row, col])));
                ConnectFourState state = new ConnectFourState(6, 7, drawn);

                foreach (string player in new[] { ConnectFourState.BLUE, ConnectFourState.RED })
                {
                    List<int> wins = Enumerable.Range(0, lines.Count)
                        .Where(i => lines[i].All(cell => cells[cell.row, cell.col] == player)).ToList();
                    Assert.Equal(wins.Count > 0, state.hasWon(player));
                    linesThatWon.UnionWith(wins);
                }
            }

            // Every line, including those along the edges and in the corners, has been seen winning.
            Assert.Equal(lines.Count, linesThatWon.Count);
        }

        [Fact]
        public void AFullBoardWithoutFourInALineHasNoWinner()
        {
            ConnectFourState state = new ConnectFourState(6, 7,
                "RRBBRRB" +
                "RRBBRRB" +
                "BBRRBBR" +
                "RRBBRRB" +
                "BBRRBBR" +
                "BBRRBBR");

            Assert.True(state.isBoardFull());
            Assert.Empty(state.getOpenColumns());
            Assert.False(state.hasWinner());
        }

        [Fact]
        public void EqualBoardsAreEqualStatesWithEqualHashCodes()
        {
            ConnectFourState a = new ConnectFourState(3, 4).dropDisc(1).dropDisc(1);
            ConnectFourState b = new ConnectFourState(3, 4, "---- -R-- -B--");

            Assert.Equal(a, b);
            Assert.Equal(a.GetHashCode(), b.GetHashCode());
            Assert.NotEqual(a, new ConnectFourState(3, 4, "---- ---- -BR-"));
            Assert.NotEqual(new ConnectFourState(3, 4), new ConnectFourState(4, 3));
        }

        [Fact]
        public void ToStringShowsTheBoardTopRowFirst()
        {
            Assert.Equal("- - -\nB R -\n", new ConnectFourState(2, 3).dropDisc(0).dropDisc(1).ToString());
        }
    }
}
