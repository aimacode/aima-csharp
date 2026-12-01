using System;
using System.Collections.Generic;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using aima.test.adversarial;
using Xunit;

namespace aima.test
{
    /**
     * The game-playing algorithms of aima-python's games module missing before.
     *
     * @author Donato Meoli
     */
    public class GamesExtrasTest
    {
        /**
         * The game trees of Figure 5.12 of the book (3rd and 4th Edition): MAX moves
         * a1 or a2, a chance node follows with outcomes of probability 0.9 and 0.1,
         * and then MIN chooses between two leaves. The leaves are given in the order
         * a1/0.9, a1/0.1, a2/0.9, a2/0.1, two for each MIN node.
         */
        private class Figure512Game : StochasticGame<string, string, string, int>
        {
            public const string MAX = "MAX";
            public const string MIN = "MIN";
            public const string CHANCE = "CHANCE";

            private readonly double[] leaves;

            public Figure512Game(params double[] leaves)
            {
                this.leaves = leaves;
            }

            public string getInitialState()
            {
                return "A";
            }

            public string[] getPlayers()
            {
                return new[] { MAX, MIN };
            }

            public string getPlayer(string state)
            {
                if (state == "A")
                {
                    return MAX;
                }
                return state.Length == 3 ? MIN : CHANCE;
            }

            public List<string> getActions(string state)
            {
                if (state == "A")
                {
                    return new List<string> { "a1", "a2" };
                }
                return state.Length == 3 ? new List<string> { "l", "r" } : new List<string>();
            }

            public string getResult(string state, string action)
            {
                // A -> X1, X2 (chance nodes); Mij -> Mijl, Mijr (leaves)
                return state == "A" ? "X" + action[1] : state + action;
            }

            public bool isTerminal(string state)
            {
                return state.Length == 4;
            }

            public double getUtility(string state, string player)
            {
                int i = state[1] - '1';
                int j = state[2] - '1';
                int k = state[3] == 'l' ? 0 : 1;
                double value = leaves[i * 4 + j * 2 + k];
                return player == MAX ? value : -value;
            }

            public bool isChanceNode(string state)
            {
                return state == "X1" || state == "X2";
            }

            public List<int> getChances(string state)
            {
                return new List<int> { 1, 2 };
            }

            public string getOutcome(string state, int chance)
            {
                return "M" + state[1] + chance;
            }

            public double getProbability(string state, int chance)
            {
                return chance == 1 ? 0.9 : 0.1;
            }
        }

        // EXPECTIMINIMAX

        [Fact]
        public void ExpectiminimaxOfFigure512()
        {
            var left = new Figure512Game(2, 2, 3, 3, 1, 1, 4, 4);
            var search = new ExpectiminimaxSearch<string, string, string, int>(left);
            Assert.Equal("a1", search.makeDecision("A"));
            Assert.Equal(2.1, search.expectiminimax("X1", Figure512Game.MAX), 9);
            Assert.Equal(1.3, search.expectiminimax("X2", Figure512Game.MAX), 9);
        }

        [Fact]
        public void ExpectiminimaxIsNotPreservedByAnOrderPreservingTransformation()
        {
            // the leaves of Figure 5.12 (right) are in the same order, but the best move changes
            var right = new Figure512Game(20, 20, 30, 30, 1, 1, 400, 400);
            var search = new ExpectiminimaxSearch<string, string, string, int>(right);
            Assert.Equal("a2", search.makeDecision("A"));
            Assert.Equal(21.0, search.expectiminimax("X1", Figure512Game.MAX), 9);
            Assert.Equal(40.9, search.expectiminimax("X2", Figure512Game.MAX), 9);
        }

        [Fact]
        public void ExpectiminimaxMinimizesInTheNodesOfMin()
        {
            var game = new Figure512Game(2, 5, 3, 7, 1, 9, 4, 8);
            var search = new ExpectiminimaxSearch<string, string, string, int>(game);
            Assert.Equal("a1", search.makeDecision("A"));
            Assert.Equal(2.1, search.expectiminimax("X1", Figure512Game.MAX), 9);
            // MIN itself takes the leaf worth least to MAX
            Assert.Equal("l", search.makeDecision("M21"));
            Assert.Throws<ArgumentException>(() => search.makeDecision("X1"));
        }

        [Fact]
        public void PlayingAStochasticGame()
        {
            var game = new Figure512Game(2, 5, 3, 7, 1, 9, 4, 8);
            var random = new Random(7);
            for (int i = 0; i < 20; i++)
            {
                double utility = GamePlay.playStochasticGame(game, random,
                    new ExpectiminimaxSearch<string, string, string, int>(game),
                    new ExpectiminimaxSearch<string, string, string, int>(game));
                // MAX plays a1, and MIN then takes the least leaf of M11 or M12
                Assert.Contains(utility, new[] { 2.0, 3.0 });
            }
        }

        // alpha-beta search cut off at a depth

        [Fact]
        public void AlphaBetaCutoffSearchDeepEnoughIsAlphaBetaSearch()
        {
            var game = new Figure52Game();
            var search = new AlphaBetaCutoffSearch<string, string, string>(game, 3, (s, p) => 0);
            Assert.Equal("a1", search.makeDecision("A"));
            Assert.Equal("b1", search.makeDecision("B"));
            Assert.Equal("c1", search.makeDecision("C"));
            Assert.Equal("d3", search.makeDecision("D"));
        }

        [Fact]
        public void AlphaBetaCutoffSearchEvaluatesTheStatesAtTheCutoff()
        {
            var game = new Figure52Game();
            // at depth 0 the children of A are evaluated, and D looks best
            var search = new AlphaBetaCutoffSearch<string, string, string>(game, 0, (s, p) => s == "D" ? 10 : 0);
            Assert.Equal("a3", search.makeDecision("A"));
            Assert.Equal(3, search.getMetrics().getInt(AlphaBetaCutoffSearch<string, string, string>.METRICS_NODES_EXPANDED));
            // a cutoff test of its own replaces the depth limit
            var custom = new AlphaBetaCutoffSearch<string, string, string>(game,
                (s, d) => game.isTerminal(s) || s == "B", (s, p) => 100);
            Assert.Equal("a1", custom.makeDecision("A"));
        }

        [Fact]
        public void AlphaBetaCutoffSearchOnTicTacToe()
        {
            var game = new TicTacToeGame();
            var state = new TicTacToeState("X-- O-O --X");
            foreach (int depth in new[] { 1, 9 })
            {
                var search = new AlphaBetaCutoffSearch<TicTacToeState, XYLocation, string>(game, depth,
                    (s, p) => TicTacToeGame.UTILITY_DRAW);
                Assert.Equal(new XYLocation(1, 1), search.makeDecision(state));
            }
        }

        // players

        [Fact]
        public void RandomPlayerChoosesALegalMove()
        {
            var game = new TicTacToeGame();
            var player = new RandomPlayer<TicTacToeState, XYLocation, string>(game, new Random(3));
            var state = new TicTacToeState("X-- O-O --X");
            for (int i = 0; i < 20; i++)
            {
                Assert.Contains(player.makeDecision(state), game.getActions(state));
            }
        }

        [Fact]
        public void PlayingFigure52WithAlphaBetaPlayers()
        {
            var game = new Figure52Game();
            Assert.Equal(3.0, GamePlay.playGame(game,
                new AlphaBetaSearch<string, string, string>(game), new AlphaBetaSearch<string, string, string>(game)));
        }

        [Fact]
        public void AlphaBetaNeverLosesAtTicTacToe()
        {
            var game = new TicTacToeGame();
            var alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(game);
            Assert.Equal(TicTacToeGame.UTILITY_DRAW, GamePlay.playGame(game, alphaBeta, alphaBeta));
            var random = new Random(11);
            for (int i = 0; i < 5; i++)
            {
                var randomPlayer = new RandomPlayer<TicTacToeState, XYLocation, string>(game, random);
                Assert.True(GamePlay.playGame(game, alphaBeta, randomPlayer) >= TicTacToeGame.UTILITY_DRAW);
                Assert.True(GamePlay.playGame(game, randomPlayer, alphaBeta) <= TicTacToeGame.UTILITY_DRAW);
            }
        }

        // edge cases

        [Fact]
        public void SearchesRejectATerminalState()
        {
            var figure512 = new Figure512Game(2, 5, 3, 7, 1, 9, 4, 8);
            Assert.Throws<ArgumentException>(() =>
                new ExpectiminimaxSearch<string, string, string, int>(figure512).makeDecision("M11l"));
            var game = new TicTacToeGame();
            var won = new TicTacToeState("XXXOO----");
            Assert.Throws<ArgumentException>(() => new AlphaBetaCutoffSearch<TicTacToeState, XYLocation, string>(
                game, 2, (s, p) => 0).makeDecision(won));
            Assert.Throws<ArgumentException>(() =>
                new RandomPlayer<TicTacToeState, XYLocation, string>(game, new Random(1)).makeDecision(won));
        }

        [Fact]
        public void ExpectiminimaxOfALeafIsItsUtility()
        {
            var game = new Figure512Game(2, 5, 3, 7, 1, 9, 4, 8);
            var search = new ExpectiminimaxSearch<string, string, string, int>(game);
            Assert.Equal(5.0, search.expectiminimax("M11r", Figure512Game.MAX));
            Assert.Equal(-5.0, search.expectiminimax("M11r", Figure512Game.MIN));
        }

        [Fact]
        public void PlayersWithASingleLegalMove()
        {
            var game = new TicTacToeGame();
            var state = new TicTacToeState("XOXXOOOX-");
            Assert.Equal(new XYLocation(2, 2),
                new RandomPlayer<TicTacToeState, XYLocation, string>(game, new Random(2)).makeDecision(state));
            Assert.Equal(new XYLocation(2, 2), new AlphaBetaCutoffSearch<TicTacToeState, XYLocation, string>(
                game, 0, (s, p) => 0).makeDecision(state));
        }

        [Fact]
        public void PlayGameNeedsAPlayerForEachPlayerOfTheGame()
        {
            var game = new Figure52Game();
            Assert.Throws<ArgumentException>(() =>
                GamePlay.playGame(game, new AlphaBetaSearch<string, string, string>(game)));
        }

        [Fact]
        public void TicTacToeEdgeCases()
        {
            var game = new TicTacToeGame();
            var won = new TicTacToeState("XXXOO----");
            Assert.Empty(game.getActions(won));
            Assert.Equal(TicTacToeGame.UTILITY_LOSS, game.getUtility(won, TicTacToeState.O));
            Assert.Equal(9, game.getActions(game.getInitialState()).Count);
            Assert.Throws<ArgumentException>(() => game.getUtility(game.getInitialState(), TicTacToeState.X));
            Assert.Throws<ArgumentException>(() => new TicTacToeState("X-X-"));
            Assert.Throws<ArgumentException>(() => new TicTacToeState("OO-------"));
            Assert.Throws<ArgumentException>(() => new TicTacToeState("X--------").mark(new XYLocation(0, 0)));
        }
    }
}
