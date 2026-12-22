using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 5 (adversarial
     * search and games).
     *
     * @author Donato Meoli
     */
    public class Exercises4e05Test
    {
        // a tree of branching factor B and depth D whose leaves, left to right,
        // carry the given values; MAX moves first and every utility is counted
        private class UniformTree : Game<int[], int, string>
        {
            private readonly int B, D;
            private readonly int[] leaves;
            public int count;

            public UniformTree(int B, int D, int[] leaves)
            {
                this.B = B;
                this.D = D;
                this.leaves = leaves;
            }

            public int[] getInitialState()
            {
                return new int[0];
            }

            public string[] getPlayers()
            {
                return new[] { "MAX", "MIN" };
            }

            public string getPlayer(int[] state)
            {
                return state.Length % 2 == 0 ? "MAX" : "MIN";
            }

            public List<int> getActions(int[] state)
            {
                return state.Length == D ? new List<int>() : Enumerable.Range(0, B).ToList();
            }

            public int[] getResult(int[] state, int action)
            {
                return state.Append(action).ToArray();
            }

            public bool isTerminal(int[] state)
            {
                return state.Length == D;
            }

            public double getUtility(int[] state, string player)
            {
                count++;
                int index = 0;
                foreach (int a in state)
                {
                    index = index * B + a;
                }
                return leaves[index];
            }
        }

        private static int evaluatedLeaves(int B, int D, int[] leaves)
        {
            UniformTree game = new UniformTree(B, D, leaves);
            new AlphaBetaSearch<int[], int, string>(game).makeDecision(game.getInitialState());
            return game.count;
        }

        private static IEnumerable<int[]> permutations(int[] items, int k = 0)
        {
            if (k == items.Length)
            {
                yield return (int[])items.Clone();
                yield break;
            }
            for (int i = k; i < items.Length; i++)
            {
                int[] next = (int[])items.Clone();
                int chosen = next[i];
                for (int j = i; j > k; j--)
                {
                    next[j] = next[j - 1];
                }
                next[k] = chosen;
                foreach (int[] p in permutations(next, k + 1))
                {
                    yield return p;
                }
            }
        }

        private static readonly Dictionary<(int, int), List<int>> COUNTS = new Dictionary<(int, int), List<int>>();

        // leaves evaluated by alpha-beta for every ordering of the leaf values 0..B^D-1
        private static List<int> allCounts(int B, int D)
        {
            lock (COUNTS)
            {
                if (!COUNTS.ContainsKey((B, D)))
                {
                    int n = (int)Math.Pow(B, D);
                    COUNTS[(B, D)] = permutations(Enumerable.Range(0, n).ToArray())
                        .Select(p => evaluatedLeaves(B, D, p)).ToList();
                }
                return COUNTS[(B, D)];
            }
        }

        // the same tree with the children of every node sorted best first for the
        // player to move (MAX descending, MIN ascending), as leaf values left to right
        private static int[] bestFirst(int B, int D, int[] leaves)
        {
            return subtree(B, D, leaves, 0, 0).Item2.ToArray();
        }

        private static (int, List<int>) subtree(int B, int D, int[] leaves, int depth, int offset)
        {
            if (depth == D)
            {
                return (leaves[offset], new List<int> { leaves[offset] });
            }
            int size = (int)Math.Pow(B, D - depth - 1);
            List<(int, List<int>)> children = Enumerable.Range(0, B)
                .Select(i => subtree(B, D, leaves, depth + 1, offset + i * size)).ToList();
            children = depth % 2 == 0
                ? children.OrderByDescending(c => c.Item1).ToList()
                : children.OrderBy(c => c.Item1).ToList();
            return (children[0].Item1, children.SelectMany(c => c.Item2).ToList());
        }

        private static int[] sample(Random rng, int n, int k)
        {
            List<int> pool = Enumerable.Range(0, n).ToList();
            int[] result = new int[k];
            for (int i = 0; i < k; i++)
            {
                int j = rng.Next(pool.Count);
                result[i] = pool[j];
                pool.RemoveAt(j);
            }
            return result;
        }

        // 4e5-Adversarial-Search-and-Games/ex_2
        // 4e/5/MMBD
        [Fact]
        public void Ch4e05Ex02TheBestFirstOrderingPrunesTheMost()
        {
            // the minimum over all orderings is reached by the best-first ordering, and it prunes
            foreach ((int B, int D) in new[] { (3, 2), (2, 3) })
            {
                int n = (int)Math.Pow(B, D);
                List<int> counts = allCounts(B, D);
                Assert.True(counts.Min() < n);
                Random rng = new Random(2);
                for (int i = 0; i < 200; i++)
                {
                    int[] leaves = sample(rng, n, n);
                    Assert.Equal(counts.Min(), evaluatedLeaves(B, D, bestFirst(B, D, leaves)));
                }
            }
        }

        // 4e5-Adversarial-Search-and-Games/ex_3
        // 4e/5/MMTD
        [Fact]
        public void Ch4e05Ex03LeavesPrunedOnATreeOfDepthTwo()
        {
            List<int> counts = allCounts(3, 2);
            Assert.Equal(4, 9 - counts.Min()); // as in the authors' answer
            Assert.Equal(0, 9 - counts.Max());
        }

        // 4e5-Adversarial-Search-and-Games/ex_4
        // 4e/5/ABTF
        [Fact]
        public void Ch4e05Ex04AlphaBetaGivesTheMinimaxDecision()
        {
            Random rng = new Random(4);
            for (int i = 0; i < 30; i++)
            {
                int[] leaves = sample(rng, 100, 9);
                UniformTree tree = new UniformTree(3, 2, leaves);
                Assert.Equal(new MinimaxSearch<int[], int, string>(tree).makeDecision(tree.getInitialState()),
                    new AlphaBetaSearch<int[], int, string>(tree).makeDecision(tree.getInitialState()));
            }
            // the number of evaluated leaves depends on the order of the children
            HashSet<int> counts = new HashSet<int>(allCounts(3, 2));
            Assert.True(counts.Count > 1);
            // and alpha-beta never evaluates more leaves than minimax
            Assert.True(counts.Max() <= 9);
        }

        // 4e5-Adversarial-Search-and-Games/ex_6
        // 4e/5/MCTG
        [Fact]
        public void Ch4e05Ex06MonteCarloTreeSearchDoesNotLoseAtTicTacToe()
        {
            TicTacToeGame ttt = new TicTacToeGame();
            Random random = new Random(6);
            for (int i = 0; i < 2; i++)
            {
                var mcts = new MonteCarloTreeSearch<TicTacToeState, XYLocation, string>(ttt, 1000, random);
                var alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(ttt);
                // the utility for X: 1 a win, 0.5 a draw, 0 a loss
                Assert.True(GamePlay.playGame(ttt, mcts, alphaBeta) >= TicTacToeGame.UTILITY_DRAW);
                Assert.True(GamePlay.playGame(ttt, alphaBeta, mcts) <= TicTacToeGame.UTILITY_DRAW);
            }
        }

        private static readonly Func<int, int, (int, int)>[] SYMMETRIES =
        {
            (x, y) => (x, y), (x, y) => (2 - x, y), (x, y) => (x, 2 - y), (x, y) => (2 - x, 2 - y),
            (x, y) => (y, x), (x, y) => (2 - y, x), (x, y) => (y, 2 - x), (x, y) => (2 - y, 2 - x)
        };

        // tic-tac-toe that counts the expanded states and, if symmetric is set,
        // offers one move for each class of moves that the symmetries of the
        // board make equivalent
        private class CountingTicTacToe : Game<TicTacToeState, XYLocation, string>
        {
            private readonly TicTacToeGame game = new TicTacToeGame();
            private readonly bool symmetric;
            public int expanded;

            public CountingTicTacToe(bool symmetric)
            {
                this.symmetric = symmetric;
            }

            public TicTacToeState getInitialState()
            {
                return game.getInitialState();
            }

            public string[] getPlayers()
            {
                return game.getPlayers();
            }

            public string getPlayer(TicTacToeState state)
            {
                return game.getPlayer(state);
            }

            public List<XYLocation> getActions(TicTacToeState state)
            {
                expanded++;
                List<XYLocation> moves = game.getActions(state);
                if (!symmetric)
                {
                    return moves;
                }
                var fixing = SYMMETRIES.Where(s => Enumerable.Range(0, 9).All(c =>
                {
                    (int x, int y) = s(c % 3, c / 3);
                    return state.getValue(x, y) == state.getValue(c % 3, c / 3);
                })).ToList();
                List<XYLocation> result = new List<XYLocation>();
                HashSet<(int, int)> seen = new HashSet<(int, int)>();
                foreach (XYLocation m in moves)
                {
                    (int, int) cell = (m.getXCoOrdinate(), m.getYCoOrdinate());
                    if (!seen.Contains(cell))
                    {
                        result.Add(m);
                        foreach (var s in fixing)
                        {
                            seen.Add(s(cell.Item1, cell.Item2));
                        }
                    }
                }
                return result;
            }

            public TicTacToeState getResult(TicTacToeState state, XYLocation action)
            {
                return game.getResult(state, action);
            }

            public bool isTerminal(TicTacToeState state)
            {
                return game.isTerminal(state);
            }

            public double getUtility(TicTacToeState state, string player)
            {
                return game.getUtility(state, player);
            }
        }

        private static readonly Dictionary<string, double> TTT_VALUES = new Dictionary<string, double>();

        private static string board(TicTacToeState state)
        {
            return string.Concat(Enumerable.Range(0, 9).Select(c => state.getValue(c % 3, c / 3)));
        }

        // minimax value of a tic-tac-toe state for X, memoized on the board
        private static double tttValue(TicTacToeGame game, TicTacToeState state)
        {
            string key = board(state);
            lock (TTT_VALUES)
            {
                if (TTT_VALUES.TryGetValue(key, out double known))
                {
                    return known;
                }
            }
            double value;
            if (game.isTerminal(state))
            {
                value = game.getUtility(state, TicTacToeState.X);
            }
            else
            {
                List<double> values = game.getActions(state).Select(m => tttValue(game, game.getResult(state, m)))
                    .ToList();
                value = state.getPlayerToMove() == TicTacToeState.X ? values.Max() : values.Min();
            }
            lock (TTT_VALUES)
            {
                TTT_VALUES[key] = value;
            }
            return value;
        }

        // 4e5-Adversarial-Search-and-Games/ex_13
        // 4e/5/LIMG
        [Fact]
        public void Ch4e05Ex13SymmetriesExpandFewerStates()
        {
            CountingTicTacToe full = new CountingTicTacToe(false), reduced = new CountingTicTacToe(true);
            TicTacToeState state = full.getResult(full.getInitialState(), new XYLocation(0, 0));
            XYLocation move = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(full).makeDecision(state);
            XYLocation reducedMove =
                new AlphaBetaSearch<TicTacToeState, XYLocation, string>(reduced).makeDecision(state);

            // the same value with fewer expanded states, as in the authors' answer
            TicTacToeGame game = new TicTacToeGame();
            Assert.Equal(tttValue(game, game.getResult(state, move)), tttValue(game, game.getResult(state, reducedMove)));
            Assert.True(reduced.expanded < full.expanded);
        }

        // 4e5-Adversarial-Search-and-Games/ex_14
        // 4e/5/MENA
        [Fact]
        public void Ch4e05Ex14MenaceLearnsToStopLosing()
        {
            TicTacToeGame game = new TicTacToeGame();
            Random rng = new Random(14);
            var boxes = new Dictionary<string, Dictionary<int, int>>();

            Func<TicTacToeState, XYLocation> menaceMove = state =>
            {
                List<XYLocation> moves = game.getActions(state);
                string key = board(state);
                if (!boxes.TryGetValue(key, out Dictionary<int, int> beads))
                {
                    beads = moves.ToDictionary(m => m.getYCoOrdinate() * 3 + m.getXCoOrdinate(), m => 4);
                    boxes[key] = beads;
                }
                if (beads.Values.All(b => b == 0))
                {
                    // an empty box is restocked
                    foreach (int c in beads.Keys.ToList())
                    {
                        beads[c] = 1;
                    }
                }
                int total = beads.Values.Sum();
                int r = rng.Next(total);
                foreach (XYLocation m in moves)
                {
                    r -= beads[m.getYCoOrdinate() * 3 + m.getXCoOrdinate()];
                    if (r < 0)
                    {
                        return m;
                    }
                }
                throw new InvalidOperationException();
            };

            Func<TicTacToeState, XYLocation> optimalMove = state =>
            {
                List<XYLocation> moves = game.getActions(state);
                double best = moves.Min(m => tttValue(game, game.getResult(state, m)));
                return moves.First(m => tttValue(game, game.getResult(state, m)) == best);
            };

            // the utility for X: 1 a win, 0.5 a draw, 0 a loss
            var reward = new Dictionary<double, int> { { 1, 3 }, { 0.5, 1 }, { 0, -1 } };
            List<double> results = new List<double>();
            for (int i = 0; i < 2000; i++)
            {
                TicTacToeState state = game.getInitialState();
                var history = new List<(string, int)>();
                while (!game.isTerminal(state))
                {
                    XYLocation m;
                    if (state.getPlayerToMove() == TicTacToeState.X)
                    {
                        m = menaceMove(state);
                        history.Add((board(state), m.getYCoOrdinate() * 3 + m.getXCoOrdinate()));
                    }
                    else
                    {
                        m = optimalMove(state);
                    }
                    state = game.getResult(state, m);
                }
                double outcome = game.getUtility(state, TicTacToeState.X);
                foreach ((string k, int c) in history)
                {
                    boxes[k][c] = Math.Max(0, boxes[k][c] + reward[outcome]);
                }
                results.Add(outcome);
            }
            // MENACE can never beat the optimal opponent, and it learns to stop losing
            Assert.True(results.Max() <= TicTacToeGame.UTILITY_DRAW);
            Assert.True(results.Take(50).Count(r => r == TicTacToeGame.UTILITY_LOSS) > 0);
            Assert.Equal(0, results.Skip(results.Count - 200).Count(r => r == TicTacToeGame.UTILITY_LOSS));
        }
    }
}
