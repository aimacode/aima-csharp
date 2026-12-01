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
    public class ConnectFourGameTest
    {
        private const string FullDrawnBoard =
            "RRBBRRB" +
            "RRBBRRB" +
            "BBRRBBR" +
            "RRBBRRB" +
            "BBRRBBR" +
            "BBRRBBR";

        private readonly ConnectFourGame game = new ConnectFourGame();

        [Fact]
        public void TheDefaultGameStartsWithAnEmptySixBySevenBoard()
        {
            ConnectFourState initial = game.getInitialState();

            Assert.Equal(new ConnectFourState(6, 7), initial);
            Assert.Equal(ConnectFourState.BLUE, game.getPlayer(initial));
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6 }, game.getActions(initial));
            Assert.False(game.isTerminal(initial));
        }

        [Fact]
        public void AGameOfAnotherSizeStartsWithABoardOfThatSize()
        {
            ConnectFourState initial = new ConnectFourGame(5, 4).getInitialState();
            Assert.Equal(5, initial.getRows());
            Assert.Equal(4, initial.getCols());
        }

        [Fact]
        public void NonPositiveSizesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectFourGame(0, 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConnectFourGame(6, 0));
        }

        [Fact]
        public void ThePlayersAreBlueAndRed()
        {
            Assert.Equal(new[] { ConnectFourState.BLUE, ConnectFourState.RED }, game.getPlayers());
        }

        [Fact]
        public void TheResultDropsADiscForThePlayerToMove()
        {
            ConnectFourState state = game.getResult(game.getInitialState(), 3);

            Assert.Equal(ConnectFourState.BLUE, state.getValue(0, 3));
            Assert.Equal(ConnectFourState.RED, game.getPlayer(state));
        }

        [Fact]
        public void TheResultDoesNotModifyTheGivenState()
        {
            ConnectFourState initial = game.getInitialState();
            game.getResult(initial, 3);
            Assert.Equal(new ConnectFourState(), initial);
        }

        [Fact]
        public void AFullColumnIsNoLongerAnAction()
        {
            ConnectFourState state = game.getInitialState();
            for (int i = 0; i < 6; i++)
            {
                state = game.getResult(state, 2);
            }

            Assert.Equal(new[] { 0, 1, 3, 4, 5, 6 }, game.getActions(state));
            Assert.Throws<ArgumentException>(() => game.getResult(state, 2));
        }

        [Fact]
        public void TheWinningMoveEndsTheGame()
        {
            ConnectFourState state = new ConnectFourState(6, 7,
                "------- ------- ------- ------- RRR---- BBB----");

            ConnectFourState won = game.getResult(state, 3);

            Assert.True(game.isTerminal(won));
            Assert.Empty(game.getActions(won));
        }

        [Fact]
        public void AFullBoardWithoutFourInALineIsADraw()
        {
            ConnectFourState draw = new ConnectFourState(6, 7, FullDrawnBoard);

            Assert.True(game.isTerminal(draw));
            Assert.Empty(game.getActions(draw));
            Assert.Equal(ConnectFourGame.UTILITY_DRAW, game.getUtility(draw, ConnectFourState.BLUE));
            Assert.Equal(ConnectFourGame.UTILITY_DRAW, game.getUtility(draw, ConnectFourState.RED));
        }

        [Fact]
        public void TheUtilityIsOneForTheWinnerAndZeroForTheLoser()
        {
            ConnectFourState blueWins = new ConnectFourState(6, 7,
                "------- ------- ------- ------- RRR---- BBBB---");
            Assert.Equal(ConnectFourGame.UTILITY_WIN, game.getUtility(blueWins, ConnectFourState.BLUE));
            Assert.Equal(ConnectFourGame.UTILITY_LOSS, game.getUtility(blueWins, ConnectFourState.RED));

            // Red, the second player, wins vertically in column 6.
            ConnectFourState redWins = new ConnectFourState(6, 7,
                "------- ------- ------R B-----R B-----R BB----R");
            Assert.Equal(ConnectFourGame.UTILITY_WIN, game.getUtility(redWins, ConnectFourState.RED));
            Assert.Equal(ConnectFourGame.UTILITY_LOSS, game.getUtility(redWins, ConnectFourState.BLUE));
        }

        [Fact]
        public void TheUtilityIsUndefinedForNonTerminalStates()
        {
            Assert.Throws<ArgumentException>(() => game.getUtility(game.getInitialState(), ConnectFourState.BLUE));
        }

        [Fact]
        public void TheRulesStayConsistentThroughoutRandomGames()
        {
            Random random = new Random(7);
            for (int g = 0; g < 500; g++)
            {
                ConnectFourState state = game.getInitialState();
                int discs = 0;
                while (!game.isTerminal(state))
                {
                    List<int> actions = game.getActions(state);
                    // The actions are exactly the columns whose top cell is empty.
                    Assert.Equal(Enumerable.Range(0, 7).Where(col => state.isEmpty(5, col)), actions);
                    Assert.Equal(discs % 2 == 0 ? ConnectFourState.BLUE : ConnectFourState.RED, game.getPlayer(state));

                    state = game.getResult(state, actions[random.Next(actions.Count)]);
                    discs++;
                }

                Assert.Empty(game.getActions(state));
                Assert.True(state.hasWinner() || discs == 42);
                double blue = game.getUtility(state, ConnectFourState.BLUE);
                double red = game.getUtility(state, ConnectFourState.RED);
                // Constant-sum: the two players' utilities always add up to 1.
                Assert.Equal(1.0, blue + red);
            }
        }
    }
}
