using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.gametheory;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 18 (multiagent
     * decision making).
     *
     * @author Donato Meoli
     */
    public class Exercises4e18Test
    {
        private static bool near(double x, double y, double tol = 1e-9)
        {
            return Math.Abs(x - y) <= tol;
        }

        private static double[][] transpose(double[][] M)
        {
            return Enumerable.Range(0, M[0].Length).Select(j => M.Select(r => r[j]).ToArray()).ToArray();
        }

        private static List<(int, int)> outcomes(double[][] A)
        {
            return Enumerable.Range(0, A.Length).SelectMany(i => Enumerable.Range(0, A[0].Length).Select(j => (i, j))).ToList();
        }

        private static bool paretoEfficient(double[][] A, double[][] B, (int, int) o)
        {
            (int oi, int oj) = o;
            return !outcomes(A).Any(x => A[x.Item1][x.Item2] >= A[oi][oj] && B[x.Item1][x.Item2] >= B[oi][oj]
                && (A[x.Item1][x.Item2], B[x.Item1][x.Item2]) != (A[oi][oj], B[oi][oj]));
        }

        private static List<(int, int)> maximizers(double[][] A, double[][] B, Func<double, double, double> welfare)
        {
            double best = outcomes(A).Max(x => welfare(A[x.Item1][x.Item2], B[x.Item1][x.Item2]));
            return outcomes(A).Where(x => near(welfare(A[x.Item1][x.Item2], B[x.Item1][x.Item2]), best)).ToList();
        }

        private static double expected(double[] x, double[][] M, double[] y)
        {
            return Enumerable.Range(0, x.Length).Sum(i => Enumerable.Range(0, y.Length).Sum(j => x[i] * M[i][j] * y[j]));
        }

        // 4e18-Multiagent-Decision-Making/ex_3
        // 4e/18/GLDB
        [Fact]
        public void Ch4e18Ex03SplitOrSteal()
        {
            double[][] A = { new double[] { 50, 0 }, new double[] { 100, 0 } }; // rows and columns: split, steal
            double[][] B = { new double[] { 50, 100 }, new double[] { 0, 0 } };
            // as in the authors' answer: steal is (weakly) dominant, and every outcome but
            // (split, split) is a Nash equilibrium
            Assert.Equal(1, NormalFormGame.dominantStrategy(A, false));
            Assert.Equal(1, NormalFormGame.dominantStrategy(transpose(B), false));
            Assert.Null(NormalFormGame.dominantStrategy(A));
            Assert.Equal(new[] { (0, 1), (1, 0), (1, 1) },
                NormalFormGame.pureNashEquilibria(A, B).Select(e => (e.row, e.col)).OrderBy(e => e));
            // every outcome but (steal, steal) maximizes the utilitarian social welfare
            Assert.Equal(new[] { (0, 0), (0, 1), (1, 0) }, maximizers(A, B, (a, b) => a + b));
            // the egalitarian social welfare, the utility of the worse off, is maximized only by
            // (split, split): the authors' answer adds (steal, steal), where both get 0
            Assert.Equal(new[] { (0, 0) }, maximizers(A, B, Math.Min));
        }

        // the truth of the seven statements on the 2 x 2 game (A, B)
        private static bool[] statements(double[][] A, double[][] B)
        {
            List<(int, int)> ne = NormalFormGame.pureNashEquilibria(A, B).Select(e => (e.row, e.col)).ToList();
            int? d1 = NormalFormGame.dominantStrategy(A), d2 = NormalFormGame.dominantStrategy(transpose(B));
            List<(int, int)> pe = outcomes(A).Where(o => paretoEfficient(A, B, o)).ToList();
            List<(int, int)> usw = maximizers(A, B, (a, b) => a + b);
            List<(int, int)> prod = maximizers(A, B, (a, b) => a * b);
            bool positive = A.Concat(B).All(r => r.All(x => x > 0));
            return new[]
            {
                d1 == null || ne.All(o => o.Item1 == d1),
                d1 == null || d2 == null || ne.Contains((d1.Value, d2.Value)),
                ne.All(o => d1 != null && d2 != null && o == (d1.Value, d2.Value)),
                usw.All(pe.Contains),
                pe.All(usw.Contains),
                !positive || prod.All(pe.Contains),
                !positive || pe.All(prod.Contains)
            };
        }

        private static bool[] all(IEnumerable<bool[]> rows)
        {
            bool[] result = Enumerable.Repeat(true, 7).ToArray();
            foreach (bool[] r in rows)
            {
                for (int i = 0; i < 7; i++)
                {
                    result[i] &= r[i];
                }
            }
            return result;
        }

        // 4e18-Multiagent-Decision-Making/ex_4
        // 4e/18/SWGT
        [Fact]
        public void Ch4e18Ex04StatementsOnSocialWelfare()
        {
            IEnumerable<int[]> payoffs = Enumerable.Range(0, 6561).Select(code =>
                Enumerable.Range(0, 8).Select(k => code / (int)Math.Pow(3, 7 - k) % 3 + 1).ToArray());
            bool[] small = all(payoffs.Select(p => statements(new[] { new double[] { p[0], p[1] }, new double[] { p[2], p[3] } },
                new[] { new double[] { p[4], p[5] }, new double[] { p[6], p[7] } })));
            // the statements that hold on every game with payoffs 1..3 are those that hold on
            // random games with real payoffs, and some statements fail
            Random rng = new Random(4);
            Func<double[][]> matrix = () => Enumerable.Range(0, 2)
                .Select(i => Enumerable.Range(0, 2).Select(j => 0.1 + 4.9 * rng.NextDouble()).ToArray()).ToArray();
            var games = Enumerable.Range(0, 3000).Select(i => (matrix(), matrix())).ToList();
            bool[] real = all(games.Select(g => statements(g.Item1, g.Item2)));
            Assert.Equal(small, real);
            Assert.Contains(false, small);
        }

        // the proposal of the fiercest of n pirates, by backward induction: a pirate
        // votes for it only if it gives him more gold than the next proposal (if he is
        // indifferent he votes against, for the pleasure of throwing the proposer
        // overboard)
        private static int[] pirates(int n, int gold = 100)
        {
            if (n == 1)
            {
                return new[] { gold };
            }
            int[] following = pirates(n - 1, gold);
            int votes = (n + 1) / 2 - 1;
            IEnumerable<int> bribed = Enumerable.Range(1, n - 1).OrderBy(i => following[i - 1]).Take(votes);
            int[] proposal = new int[n];
            foreach (int i in bribed)
            {
                proposal[i] = following[i - 1] + 1;
            }
            proposal[0] = gold - proposal.Sum();
            return proposal;
        }

        // 4e18-Multiagent-Decision-Making/ex_5
        // 4e/18/PIRT
        [Fact]
        public void Ch4e18Ex05ThePirateGame()
        {
            // as in the authors' answer, for 5, 4, 3, 2 and 1 pirates
            Assert.Equal(new[] { 98, 0, 1, 0, 1 }, pirates(5));
            Assert.Equal(new[] { 99, 0, 1, 0 }, pirates(4));
            Assert.Equal(new[] { 99, 0, 1 }, pirates(3));
            Assert.Equal(new[] { 100, 0 }, pirates(2));
        }

        // 4e18-Multiagent-Decision-Making/ex_6
        // 4e/18/FBPK
        [Fact]
        public void Ch4e18Ex06ThePenaltyKick()
        {
            double[][] first =
            {
                new double[] { 65, 80, 85 }, new double[] { 50, 55, 90 }, new double[] { 90, 55, 50 }, new double[] { 85, 80, 65 }
            };
            (double value, double[] S, double[] G) = NormalFormGame.solveZeroSumGame(first);
            // as in the authors' answer: [0.5 LC, 0.5 RC] against [0.5 L, 0.5 R], outcome 75
            Assert.True(near(value, 75, 1e-6));
            Assert.All(Enumerable.Range(0, 4), i => Assert.True(near(S[i], new[] { 0.5, 0, 0, 0.5 }[i], 1e-6)));
            Assert.All(Enumerable.Range(0, 3), j => Assert.True(near(G[j], new[] { 0.5, 0, 0.5 }[j], 1e-6)));
            double[][] second =
            {
                new double[] { 67, 80, 85 }, new double[] { 60, 60, 94 }, new double[] { 94, 60, 60 }, new double[] { 85, 80, 67 }
            };
            (value, S, G) = NormalFormGame.solveZeroSumGame(second);
            Assert.Equal(76.19, Math.Round(value, 2));
            // both players use three actions, and the strategies of the authors' answer, rounded
            // to 2 digits, guarantee the value within the rounding
            Assert.True(S.Count(x => x > 1e-6) >= 3 && G.Count(x => x > 1e-6) == 3);
            double[] rowAnswer = { 0.58, 0, 0.19, 0.23 }, colAnswer = { 0.48, 0.04, 0.48 };
            Assert.True(Enumerable.Range(0, 3).Min(j => Enumerable.Range(0, 4).Sum(i => rowAnswer[i] * second[i][j])) > value - 0.5);
            Assert.True(Enumerable.Range(0, 4).Max(i => Enumerable.Range(0, 3).Sum(j => second[i][j] * colAnswer[j])) < value + 0.5);
        }

        private static GameTree<string> leaf(params double[] payoffs)
        {
            return GameTree<string>.leaf(payoffs);
        }

        // the leaf reached when each player follows the actions of its strategy in order
        private static double[] play(GameTree<string> tree, string first, string second)
        {
            var choices = new[] { first, second };
            var next = new[] { 0, 0 };
            while (!tree.isLeaf())
            {
                int player = tree.getPlayer();
                string action = choices[player][next[player]++].ToString();
                tree = tree.getMoves().First(m => m.action == action).subtree;
            }
            return tree.getPayoffs();
        }

        // 4e18-Multiagent-Decision-Making/ex_7
        // 4e/18/XFPS
        [Fact]
        public void Ch4e18Ex07AnExtensiveFormGameAndItsNormalForm()
        {
            GameTree<string> tree = GameTree<string>.decision(0, ("A", leaf(2, 0)), ("B", GameTree<string>.decision(1,
                ("C", leaf(3, 1)), ("D", GameTree<string>.decision(0, ("E", leaf(0, 0)), ("F", leaf(1, 2)))))));
            // the normal form: rows AE, AF, BE, BF, columns C, D
            string[] rows = { "AE", "AF", "BE", "BF" }, columns = { "C", "D" };
            double[][] A = rows.Select(r => columns.Select(c => play(tree, r, c)[0]).ToArray()).ToArray();
            double[][] B = rows.Select(r => columns.Select(c => play(tree, r, c)[1]).ToArray()).ToArray();
            // the equilibria found are exactly the profiles of mutual best responses
            var equilibria = NormalFormGame.pureNashEquilibria(A, B);
            assertPureEquilibria(A, B, equilibria.Select(e => (e.row, e.col)));
            // the plan of backward induction is subgame perfect, and gives the payoffs it returns
            (double[] payoffs, Dictionary<IList<string>, string> strategy) = ExtensiveFormGame.backwardInduction(tree);
            assertSubgamePerfect(tree, strategy, new List<string>());
            Assert.Equal(follow(tree, strategy, new List<string>()), payoffs);
            // and, in the normal form, it is a Nash equilibrium
            string row = strategy[new List<string>()] + strategy[new List<string> { "B", "D" }];
            string column = strategy[new List<string> { "B" }];
            Assert.Contains(equilibria, e => rows[e.row] == row && columns[e.col] == column);
        }

        // the equilibria found are exactly the profiles where each player plays a best response
        private static void assertPureEquilibria(double[][] A, double[][] B, IEnumerable<(int, int)> equilibria)
        {
            var best = outcomes(A).Where(o => A[o.Item1][o.Item2] == A.Max(r => r[o.Item2])
                && B[o.Item1][o.Item2] == B[o.Item1].Max()).ToList();
            var found = equilibria.ToList();
            Assert.Equal(found.Count, found.Distinct().Count());
            Assert.Equal(best.OrderBy(o => o), found.OrderBy(o => o));
        }

        // the payoffs of playing strategy from node, reached by history
        private static double[] follow(GameTree<string> node, Dictionary<IList<string>, string> strategy, List<string> history)
        {
            var h = new List<string>(history);
            while (!node.isLeaf())
            {
                string action = strategy[h];
                node = node.getMoves().First(m => m.action == action).subtree;
                h = new List<string>(h) { action };
            }
            return node.getPayoffs();
        }

        // at each decision node, the action of strategy is a best one for its player
        private static void assertSubgamePerfect(GameTree<string> node, Dictionary<IList<string>, string> strategy, List<string> history)
        {
            if (node.isLeaf())
                return;
            int player = node.getPlayer();
            Assert.Contains(node.getMoves(), m => m.action == strategy[history]);
            double value = follow(node, strategy, history)[player];
            foreach (var m in node.getMoves())
            {
                var h = new List<string>(history) { m.action };
                Assert.True(follow(m.subtree, strategy, h)[player] <= value);
                assertSubgamePerfect(m.subtree, strategy, h);
            }
        }

        // 4e18-Multiagent-Decision-Making/ex_8
        // 4e/18/XFTP
        [Fact]
        public void Ch4e18Ex08TheVetoGame()
        {
            var u = new Dictionary<string, double[]> { { "a", new double[] { 3, 1 } }, { "b", new double[] { 2, 2 } }, { "c", new double[] { 1, 3 } } };
            string[] outcomes = { "a", "b", "c" };
            GameTree<string> tree = GameTree<string>.decision(0, outcomes.Select(veto => (veto, GameTree<string>.decision(1,
                outcomes.Where(o => o != veto).Select(o => (o, leaf(u[o]))).ToArray()))).ToArray());
            (double[] payoffs, Dictionary<IList<string>, string> strategy) = ExtensiveFormGame.backwardInduction(tree);
            // as in the authors' answer: veto c, then b, with payoffs (2, 2)
            Assert.Equal("c", strategy[new List<string>()]);
            Assert.Equal("b", strategy[new List<string> { "c" }]);
            Assert.Equal(new double[] { 2, 2 }, payoffs);
        }

        // 4e18-Multiagent-Decision-Making/ex_9
        // 4e/18/PIRI
        [Fact]
        public void Ch4e18Ex09AGameWithoutPureEquilibria()
        {
            double[][] A = { new double[] { 0, 4, 5 }, new double[] { 5, 0, 4 }, new double[] { 4, 5, 0 } };
            double[][] B = { new double[] { 0, 5, 4 }, new double[] { 4, 0, 5 }, new double[] { 5, 4, 0 } };
            assertPureEquilibria(A, B, NormalFormGame.pureNashEquilibria(A, B).Select(e => (e.row, e.col)));
            List<(double[] row, double[] col)> equilibria = NormalFormGame.mixedNashEquilibria(A, B);
            Assert.NotEmpty(equilibria);
            foreach ((double[] x, double[] y) in equilibria)
            {
                // x and y are distributions, each a best response to the other, so that each
                // player is indifferent among the actions it plays
                Assert.True(x.All(p => p >= -1e-9) && near(x.Sum(), 1) && y.All(p => p >= -1e-9) && near(y.Sum(), 1));
                double[] row = Enumerable.Range(0, 3).Select(i => Enumerable.Range(0, 3).Sum(j => A[i][j] * y[j])).ToArray();
                double[] column = Enumerable.Range(0, 3).Select(j => Enumerable.Range(0, 3).Sum(i => x[i] * B[i][j])).ToArray();
                Assert.All(Enumerable.Range(0, 3).Where(i => x[i] > 1e-9), i => Assert.True(near(row[i], row.Max())));
                Assert.All(Enumerable.Range(0, 3).Where(j => y[j] > 1e-9), j => Assert.True(near(column[j], column.Max())));
                // the value of each player is the expected payoff of the two strategies
                Assert.True(near(expected(x, A, y), row.Max()) && near(expected(x, B, y), column.Max()));
            }
        }

        // 4e18-Multiagent-Decision-Making/ex_10
        // 4e/18/TURO
        [Fact]
        public void Ch4e18Ex10TurfOrRose()
        {
            double[][] A = { new double[] { 1, 0 }, new double[] { 0, 2 } }; // Avi, rows and columns: Turf, Rose
            double[][] B = { new double[] { 5, 0 }, new double[] { 0, 1 } }; // Bailey
            Assert.Equal(new[] { (0, 0), (1, 1) }, NormalFormGame.pureNashEquilibria(A, B).Select(e => (e.row, e.col)).OrderBy(e => e));
            var mixed = NormalFormGame.mixedNashEquilibria(A, B).Where(e => 0 < e.row[0] && e.row[0] < 1).ToList();
            Assert.Single(mixed);
            (double[] x, double[] y) = mixed[0];
            // as in the authors' answer: Avi T with 1/6, Bailey T with 2/3, payoffs 2/3 and 5/6
            Assert.True(near(x[0], 1.0 / 6) && near(y[0], 2.0 / 3));
            Assert.True(near(expected(x, A, y), 2.0 / 3) && near(expected(x, B, y), 5.0 / 6));
        }

        private static string name(IEnumerable<int> coalition)
        {
            return string.Concat(coalition.OrderBy(i => i));
        }

        // every monotone game on n players with values 0 and 1 and v(N) = 1
        private static IEnumerable<Dictionary<string, double>> simpleGames(int n)
        {
            List<List<int>> coalitions = Enumerable.Range(0, 1 << n)
                .Select(mask => Enumerable.Range(0, n).Where(i => (mask >> i & 1) == 1).ToList()).ToList();
            for (int bits = 0; bits < 1 << coalitions.Count; bits++)
            {
                var v = Enumerable.Range(0, coalitions.Count).ToDictionary(k => name(coalitions[k]), k => (double)(bits >> k & 1));
                bool monotone = coalitions.All(c => coalitions.All(d => !c.All(d.Contains) || v[name(c)] <= v[name(d)]));
                if (v[name(Enumerable.Range(0, n))] == 1 && v[""] == 0 && monotone)
                {
                    yield return v;
                }
            }
        }

        // 4e18-Multiagent-Decision-Making/ex_11
        // 4e/18/CGNE
        [Fact]
        public void Ch4e18Ex11SimpleGamesWithAnEmptyCore()
        {
            int[] players = { 0, 1, 2 };
            var grid = Enumerable.Range(0, 7).SelectMany(a => Enumerable.Range(0, 7 - a).Select(b => new[] { a / 6.0, b / 6.0, (6 - a - b) / 6.0 }))
                .ToList();
            int empty = 0;
            foreach (Dictionary<string, double> v in simpleGames(3))
            {
                var game = new CooperativeGame<int>(players, C => v[name(C)]);
                // isCoreEmpty agrees with a search of the payoff vectors on a grid
                bool found = grid.Any(p => game.isInCore(players.ToDictionary(i => i, i => p[i])));
                Assert.Equal(!found, game.isCoreEmpty());
                empty += found ? 0 : 1;
            }
            Assert.True(empty > 0);
        }

        private static Func<ISet<int>, double> weightedVoting(double q, double[] weights)
        {
            return C => C.Sum(i => weights[i]) >= q ? 1 : 0;
        }

        // 4e18-Multiagent-Decision-Making/ex_12
        // 4e/18/WVCG
        [Fact]
        public void Ch4e18Ex12WeightedVotingGames()
        {
            foreach ((double q, double[] weights, double[] values) in new[]
                     {
                         (13.0, new double[] { 7, 7, 3, 3 }, new[] { 1.0 / 3, 1.0 / 3, 1.0 / 6, 1.0 / 6 }),
                         (10.0, new double[] { 3, 3, 3, 3, 1, 1 }, new[] { 13.0 / 60, 13.0 / 60, 13.0 / 60, 13.0 / 60, 1.0 / 15, 1.0 / 15 })
                     })
            {
                List<int> players = Enumerable.Range(0, weights.Length).ToList();
                Func<ISet<int>, double> v = weightedVoting(q, weights);
                var game = new CooperativeGame<int>(players, v);
                Dictionary<int, double> phi = game.shapleyValue();
                // as in the authors' answer
                Assert.All(players, i => Assert.True(near(phi[i], values[i])));
                // the authors' answer does not describe the cores: both are empty, since no
                // player is in every winning coalition
                Assert.True(game.isCoreEmpty());
                Assert.All(players, i => Assert.Equal(1, v(new HashSet<int>(players.Where(j => j != i)))));
            }
        }

        // 4e18-Multiagent-Decision-Making/ex_13
        // 4e/18/CGOT
        [Fact]
        public void Ch4e18Ex13TheSingletonGameIsNotAWeightedVotingGame()
        {
            Func<ISet<int>, double> singleton = C => C.Count == 1 ? 1 : 0;
            var coalitions = new[] { new HashSet<int>(), new HashSet<int> { 0 }, new HashSet<int> { 1 }, new HashSet<int> { 0, 1 } };
            // no quota and weights in -5..5 give the singleton game
            foreach (int q in Enumerable.Range(-5, 11))
            {
                foreach (int w1 in Enumerable.Range(-5, 11))
                {
                    foreach (int w2 in Enumerable.Range(-5, 11))
                    {
                        Func<ISet<int>, double> v = weightedVoting(q, new double[] { w1, w2 });
                        Assert.Contains(coalitions, C => v(C) != singleton(C));
                    }
                }
            }
        }

        // 4e18-Multiagent-Decision-Making/ex_14
        // 4e/18/LOWG
        [Fact]
        public void Ch4e18Ex14TheLandownerAndTheWorkers()
        {
            foreach ((int n, Func<int, double> f) in new (int, Func<int, double>)[]
                     {
                         (3, k => k * k), (4, k => 2 * k), (3, k => Math.Sqrt(k))
                     })
            {
                List<string> players = new[] { "L" }.Concat(Enumerable.Range(0, n).Select(i => "w" + i)).ToList();
                Dictionary<string, double> phi = new CooperativeGame<string>(players, C => C.Contains("L") ? f(C.Count - 1) : 0)
                    .shapleyValue();
                double landowner = Enumerable.Range(0, n + 1).Sum(f) / (n + 1);
                // as in the authors' answer
                Assert.True(near(phi["L"], landowner));
                Assert.All(Enumerable.Range(0, n), i => Assert.True(near(phi["w" + i], (f(n) - landowner) / n)));
            }
            Dictionary<string, double> square = new CooperativeGame<string>(new[] { "L", "w0", "w1", "w2" },
                C => C.Contains("L") ? Math.Pow(C.Count - 1, 2) : 0).shapleyValue();
            Assert.True(near(square["L"], 3.5));
            Assert.Equal(1.8333, Math.Round(square["w0"], 4));
        }
    }
}
