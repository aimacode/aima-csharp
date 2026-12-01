using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.cellworld;
using aima.core.gametheory;
using aima.core.probability.example;
using aima.core.probability.mdp;
using aima.core.probability.mdp.impl;
using aima.core.probability.mdp.search;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 17 (Making Complex Decisions).
     *
     * @author Donato Meoli
     */
    public class Exercises17Test
    {
        private static void AssertClose(double expected, double actual, double delta)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        private static readonly CellWorldAction[] MOVES =
        {
            CellWorldAction.Up, CellWorldAction.Down, CellWorldAction.Left, CellWorldAction.Right
        };

        // the 4x3 world of Figure 17.1 with the living reward r, or a
        // 3x3 world with r in the upper left corner
        private static CellWorld<double> World4x3(double r)
        {
            CellWorld<double> cw = new CellWorld<double>(4, 3, r);
            cw.removeCell(2, 2);
            cw.getCellAt(4, 3).setContent(1.0);
            cw.getCellAt(4, 2).setContent(-1.0);
            return cw;
        }

        private static MarkovDecisionProcess<Cell<double>, CellWorldAction> CellMDP(CellWorld<double> cw,
            params Cell<double>[] terminals)
        {
            HashSet<Cell<double>> end = new HashSet<Cell<double>>(terminals);
            ISet<CellWorldAction> moves = new HashSet<CellWorldAction>(MOVES);
            ISet<CellWorldAction> none = new HashSet<CellWorldAction>();
            return new MDP<Cell<double>, CellWorldAction>(cw.getCells(), cw.getCellAt(1, 1),
                s => end.Contains(s) ? none : moves,
                MDPFactory.createTransitionProbabilityFunctionForFigure17_1(cw),
                MDPFactory.createRewardFunctionForFigure17_1());
        }

        private static MarkovDecisionProcess<Cell<double>, CellWorldAction> MDP4x3(CellWorld<double> cw)
        {
            return CellMDP(cw, cw.getCellAt(4, 3), cw.getCellAt(4, 2));
        }

        private static double Q<S, A>(MarkovDecisionProcess<S, A> mdp, S s, A a, Dictionary<S, double> U)
        {
            double sum = 0;
            foreach (S s1 in mdp.states())
            {
                sum += mdp.transitionProbability(s1, s, a) * U[s1];
            }
            return sum;
        }

        // for each nonterminal state, the actions within tol of the best
        // according to U, as a string to compare policies
        private static string OptimalActions<S, A>(MarkovDecisionProcess<S, A> mdp, Dictionary<S, double> U, double tol)
        {
            List<string> parts = new List<string>();
            foreach (S s in mdp.states())
            {
                if (mdp.actions(s).Count == 0)
                {
                    continue;
                }
                double best = mdp.actions(s).Max(a => Q(mdp, s, a, U));
                parts.Add(s + ":" + string.Join("|", mdp.actions(s).Where(a => Q(mdp, s, a, U) >= best - tol)
                    .Select(a => a.ToString()).OrderBy(x => x, StringComparer.Ordinal)));
            }
            return string.Join(" ", parts);
        }

        private static A Greedy<S, A>(MarkovDecisionProcess<S, A> mdp, S s, Dictionary<S, double> U)
        {
            A best = default(A);
            double bestQ = double.NegativeInfinity;
            foreach (A a in mdp.actions(s))
            {
                double q = Q(mdp, s, a, U);
                if (q > bestQ)
                {
                    best = a;
                    bestQ = q;
                }
            }
            return best;
        }

        // the next state of a simulated step
        private static S Sample<S, A>(MarkovDecisionProcess<S, A> mdp, S s, A a, Random random)
        {
            double r = random.NextDouble(), cumulative = 0;
            S last = s;
            foreach (S s1 in mdp.states())
            {
                double p = mdp.transitionProbability(s1, s, a);
                if (p > 0)
                {
                    cumulative += p;
                    last = s1;
                    if (r < cumulative)
                    {
                        return s1;
                    }
                }
            }
            return last;
        }

        // the distribution over the cells after the actions from (1,1), the
        // terminal states being absorbing, against a seeded simulation
        private static void PropagateAndSimulate(params CellWorldAction[] plan)
        {
            CellWorld<double> cw = World4x3(-0.04);
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(cw);
            Dictionary<Cell<double>, double> p = mdp.states().ToDictionary(s => s, s => 0.0);
            p[cw.getCellAt(1, 1)] = 1;
            foreach (CellWorldAction a in plan)
            {
                Dictionary<Cell<double>, double> next = mdp.states().ToDictionary(s => s, s => 0.0);
                foreach (Cell<double> s in mdp.states())
                {
                    if (mdp.actions(s).Count == 0)
                    {
                        next[s] += p[s];
                        continue;
                    }
                    foreach (Cell<double> s1 in mdp.states())
                    {
                        next[s1] += p[s] * mdp.transitionProbability(s1, s, a);
                    }
                }
                p = next;
            }
            AssertClose(1.0, p.Values.Sum(), 1e-12);

            Random random = new Random(17);
            int runs = 20000;
            Dictionary<Cell<double>, int> counts = mdp.states().ToDictionary(s => s, s => 0);
            for (int run = 0; run < runs; run++)
            {
                Cell<double> s = cw.getCellAt(1, 1);
                foreach (CellWorldAction a in plan)
                {
                    if (mdp.actions(s).Count > 0)
                    {
                        s = Sample(mdp, s, a, random);
                    }
                }
                counts[s]++;
            }
            foreach (Cell<double> s in mdp.states())
            {
                AssertClose(p[s], (double)counts[s] / runs, 0.015);
            }
        }

        // 17-Making-Complex-Decision/ex_1
        [Fact]
        public void Ch17Ex1UpUpRightRightRight()
        {
            PropagateAndSimulate(CellWorldAction.Up, CellWorldAction.Up, CellWorldAction.Right, CellWorldAction.Right,
                CellWorldAction.Right);
        }

        // 17-Making-Complex-Decision/ex_2
        [Fact]
        public void Ch17Ex2RightRightRightUpUp()
        {
            PropagateAndSimulate(CellWorldAction.Right, CellWorldAction.Right, CellWorldAction.Right, CellWorldAction.Up,
                CellWorldAction.Up);
        }

        // 17-Making-Complex-Decision/ex_3
        [Fact]
        public void Ch17Ex3OccupancyOfAPolicyForPositiveRewards()
        {
            CellWorld<double> cw = World4x3(0.5);
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(cw);
            Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.9).valueIteration(mdp, 1e-8);
            List<Cell<double>> states = mdp.states().ToList();
            int n = states.Count;
            // the transition matrix of the greedy policy, terminals absorbing
            double[,] P = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                if (mdp.actions(states[i]).Count == 0)
                {
                    P[i, i] = 1;
                    continue;
                }
                CellWorldAction a = Greedy(mdp, states[i], U);
                for (int j = 0; j < n; j++)
                {
                    P[i, j] = mdp.transitionProbability(states[j], states[i], a);
                }
            }
            // the occupancy, by iterating the lazy chain (P + I) / 2 from
            // the uniform distribution over the nonterminal states
            double[] pi = states.Select(s => mdp.actions(s).Count == 0 ? 0.0 : 1.0 / 9).ToArray();
            for (int k = 0; k < 5000; k++)
            {
                double[] next = new double[n];
                for (int i = 0; i < n; i++)
                {
                    next[i] += 0.5 * pi[i];
                    for (int j = 0; j < n; j++)
                    {
                        next[j] += 0.5 * pi[i] * P[i, j];
                    }
                }
                pi = next;
            }
            AssertClose(1.0, pi.Sum(), 1e-9);
            Assert.All(pi, x => Assert.True(x >= 0));
            for (int j = 0; j < n; j++)
            {
                double piP = 0;
                for (int i = 0; i < n; i++)
                {
                    piP += pi[i] * P[i, j];
                }
                AssertClose(pi[j], piP, 1e-9);
            }
            // with a positive reward the agent never ends the game
            AssertClose(0.0, pi[states.IndexOf(cw.getCellAt(4, 3))] + pi[states.IndexOf(cw.getCellAt(4, 2))], 1e-12);
        }

        private static string OptimalPolicy4x3(double r)
        {
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(World4x3(r));
            Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.99999).valueIteration(mdp, 1e-8);
            return OptimalActions(mdp, U, 1e-6);
        }

        // 17-Making-Complex-Decision/ex_7
        [Fact]
        public void Ch17Ex7LivingRewardThresholds()
        {
            List<double> grid = Enumerable.Range(0, 30).Select(i => -1.5 + 0.05 * i).ToList();
            List<string> policies = grid.Select(OptimalPolicy4x3).ToList();
            List<double> thresholds = new List<double>();
            for (int i = 0; i + 1 < grid.Count; i++)
            {
                if (policies[i] == policies[i + 1])
                {
                    continue;
                }
                // bisection: lo keeps the policy of the left grid point
                double lo = grid[i], hi = grid[i + 1];
                while (hi - lo > 1e-7)
                {
                    double mid = (lo + hi) / 2;
                    if (OptimalPolicy4x3(mid) == policies[i])
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid;
                    }
                }
                Assert.Equal(policies[i], OptimalPolicy4x3(lo));
                Assert.NotEqual(policies[i], OptimalPolicy4x3(hi));
                thresholds.Add((lo + hi) / 2);
            }
            Assert.True(thresholds.Count >= 2);
        }

        // the 3x3 world: r in the upper left corner, +10 in the upper right
        // (terminal), -1 elsewhere
        private static MarkovDecisionProcess<Cell<double>, CellWorldAction> MDP3x3(double r)
        {
            CellWorld<double> cw = new CellWorld<double>(3, 3, -1);
            cw.getCellAt(1, 3).setContent(r);
            cw.getCellAt(3, 3).setContent(10.0);
            return CellMDP(cw, cw.getCellAt(3, 3));
        }

        // 17-Making-Complex-Decision/ex_10
        [Fact]
        public void Ch17Ex10ThreeByThreeWorld()
        {
            foreach (double r in new[] { -100.0, -3.0, 0.0, 3.0 })
            {
                MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP3x3(r);
                Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.99).valueIteration(mdp, 1e-8);
                Policy<Cell<double>, CellWorldAction> pi = new PolicyIteration<Cell<double>, CellWorldAction>(
                    new ModifiedPolicyEvaluation<Cell<double>, CellWorldAction>(2000, 0.99), new Random(10)).policyIteration(mdp);
                foreach (Cell<double> s in mdp.states())
                {
                    if (mdp.actions(s).Count == 0)
                    {
                        continue;
                    }
                    double best = Q(mdp, s, Greedy(mdp, s, U), U);
                    AssertClose(best, Q(mdp, s, pi.action(s), U), 1e-4);
                }
            }
        }

        // the 101x3 world: from S, Up and Down lead to the first cell of the
        // upper (+50, then -1) and of the lower row (-50, then +1), whose
        // cells lead deterministically to the right up to the last one
        private static MarkovDecisionProcess<string, string> World101x3()
        {
            HashSet<string> states = new HashSet<string> { "S" };
            Dictionary<string, string> right = new Dictionary<string, string>();
            for (int i = 1; i <= 100; i++)
            {
                states.Add("U" + i);
                states.Add("D" + i);
                right["U" + i] = "U" + (i + 1);
                right["D" + i] = "D" + (i + 1);
            }
            return new MDP<string, string>(states, "S",
                s => s == "S" ? new HashSet<string> { "Up", "Down" }
                    : s == "U100" || s == "D100" ? new HashSet<string>() : new HashSet<string> { "Right" },
                (s1, s, a) =>
                {
                    string next = s == "S" ? (a == "Up" ? "U1" : "D1") : right.GetValueOrDefault(s);
                    return s1 == next ? 1.0 : 0.0;
                },
                s => s == "S" ? 0 : s == "U1" ? 50 : s == "D1" ? -50 : s[0] == 'U' ? -1 : 1);
        }

        // the utility of the first cell of a row: first, then other 99 times
        private static double Row(double first, double other, double gamma)
        {
            double u = first;
            for (int k = 1; k <= 99; k++)
            {
                u += Math.Pow(gamma, k) * other;
            }
            return u;
        }

        // 17-Making-Complex-Decision/ex_11
        [Fact]
        public void Ch17Ex11UpOrDown()
        {
            MarkovDecisionProcess<string, string> mdp = World101x3();
            // the discount at which Up and Down are worth the same
            double lo = 0.5, hi = 0.9999;
            while (hi - lo > 1e-12)
            {
                double mid = (lo + hi) / 2;
                if (Row(50, -1, mid) > Row(-50, 1, mid))
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            double switchGamma = (lo + hi) / 2;
            foreach (double gamma in new[] { switchGamma - 0.01, switchGamma + 0.01, 0.9 })
            {
                Dictionary<string, double> U = new ValueIteration<string, string>(gamma).valueIteration(mdp, 1e-6);
                AssertClose(Row(50, -1, gamma), U["U1"], 1e-6);
                AssertClose(Row(-50, 1, gamma), U["D1"], 1e-6);
                string choice = Greedy(mdp, "S", U);
                Assert.Equal(gamma < switchGamma ? "Up" : "Down", choice);
            }
        }

        // 17-Making-Complex-Decision/ex_12
        [Fact]
        public void Ch17Ex12ThreeStatePolicyIteration()
        {
            MarkovDecisionProcess<int, string> mdp = new MDP<int, string>(new HashSet<int> { 1, 2, 3 }, 1,
                s => s == 3 ? new HashSet<string>() : new HashSet<string> { "a", "b" },
                (s1, s, a) =>
                {
                    if (s == 3)
                    {
                        return 0;
                    }
                    if (a == "a")
                    {
                        return s1 == s ? 0.2 : s1 == 3 - s ? 0.8 : 0;
                    }
                    return s1 == s ? 0.9 : s1 == 3 ? 0.1 : 0;
                },
                s => s == 1 ? -1 : s == 2 ? -2 : 0);
            double gamma = 0.999;
            Policy<int, string> pi = new PolicyIteration<int, string>(new ModifiedPolicyEvaluation<int, string>(5000, gamma))
                .policyIteration(mdp, new Dictionary<int, string> { [1] = "b", [2] = "b" });
            Dictionary<int, double> U = new ValueIteration<int, string>(gamma).valueIteration(mdp, 1e-8);
            Assert.Equal("b", pi.action(1));
            Assert.Equal("a", pi.action(2));
            Assert.Equal(Greedy(mdp, 1, U), pi.action(1));
            Assert.Equal(Greedy(mdp, 2, U), pi.action(2));
            // U1 = -1 + 0.9 gamma U1, U2 = -2 + gamma (0.8 U1 + 0.2 U2), i.e.
            // -10 and -12.5 without discount
            double u1 = -1 / (1 - 0.9 * gamma), u2 = (-2 + 0.8 * gamma * u1) / (1 - 0.2 * gamma);
            AssertClose(u1, U[1], 1e-6);
            AssertClose(u2, U[2], 1e-6);
            AssertClose(-10, u1, 0.1);
            AssertClose(-12.5, u2, 0.15);
        }

        // 17-Making-Complex-Decision/ex_13
        [Fact]
        public void Ch17Ex13SimulatedRewardsMatchTheUtilities()
        {
            CellWorld<double> cw = CellWorldFactory.createCellWorldForFig17_1();
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDPFactory.createMDPForFigure17_3(cw);
            Policy<Cell<double>, CellWorldAction> pi = new PolicyIteration<Cell<double>, CellWorldAction>(
                new ModifiedPolicyEvaluation<Cell<double>, CellWorldAction>(50, 1.0), new Random(0)).policyIteration(mdp);
            Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(1.0).valueIteration(mdp, 0.0001);
            Random random = new Random(13);
            foreach (Cell<double> start in mdp.states())
            {
                int runs = 4000;
                double total = 0;
                for (int run = 0; run < runs; run++)
                {
                    Cell<double> s = start;
                    total += mdp.reward(s);
                    while (mdp.actions(s).Count > 0)
                    {
                        s = Sample(mdp, s, pi.action(s), random);
                        total += mdp.reward(s);
                    }
                }
                AssertClose(U[start], total / runs, 0.06);
            }
        }

        private static double[][] Transpose(double[][] m)
        {
            return Enumerable.Range(0, m[0].Length).Select(j => m.Select(row => row[j]).ToArray()).ToArray();
        }

        // 17-Making-Complex-Decision/ex_18
        [Fact]
        public void Ch17Ex18DominantStrategiesAreEquilibria()
        {
            Random random = new Random(18);
            int found = 0;
            for (int trial = 0; trial < 200; trial++)
            {
                int m = 2 + trial % 2, n = 2 + trial / 2 % 2;
                double[][] p1 = Enumerable.Range(0, m).Select(i => Enumerable.Range(0, n).Select(j => (double)random.Next(10)).ToArray()).ToArray();
                double[][] p2 = Enumerable.Range(0, m).Select(i => Enumerable.Range(0, n).Select(j => (double)random.Next(10)).ToArray()).ToArray();
                int? row = NormalFormGame.dominantStrategy(p1);
                int? col = NormalFormGame.dominantStrategy(Transpose(p2));
                if (row.HasValue && col.HasValue)
                {
                    found++;
                    Assert.Contains((row.Value, col.Value), NormalFormGame.pureNashEquilibria(p1, p2));
                }
            }
            Assert.True(found > 0);
            // a coordination game has equilibria and no dominant strategy
            double[][] coordination = { new double[] { 2, 0 }, new double[] { 0, 1 } };
            Assert.Equal(2, NormalFormGame.pureNashEquilibria(coordination, coordination).Count);
            Assert.Null(NormalFormGame.dominantStrategy(coordination));
            Assert.Null(NormalFormGame.dominantStrategy(Transpose(coordination)));
        }

        // the mixed strategy of the row player guarantees the value against
        // every column, and that of the column player concedes no more
        private static void AssertOptimalStrategies(double[][] payoff, double expectedValue)
        {
            var solution = NormalFormGame.solveZeroSumGame(payoff);
            AssertClose(expectedValue, solution.value, 1e-9);
            AssertClose(1.0, solution.rowStrategy.Sum(), 1e-9);
            AssertClose(1.0, solution.colStrategy.Sum(), 1e-9);
            for (int j = 0; j < payoff[0].Length; j++)
            {
                double against = Enumerable.Range(0, payoff.Length).Sum(i => solution.rowStrategy[i] * payoff[i][j]);
                Assert.True(against >= solution.value - 1e-9);
            }
            for (int i = 0; i < payoff.Length; i++)
            {
                double against = Enumerable.Range(0, payoff[0].Length).Sum(j => solution.colStrategy[j] * payoff[i][j]);
                Assert.True(against <= solution.value + 1e-9);
            }
        }

        // 17-Making-Complex-Decision/ex_19
        [Fact]
        public void Ch17Ex19RockPaperScissorsFireWater()
        {
            double[][] payoff =
            {
                new double[] { 0, -1, 1, -1, 1 },
                new double[] { 1, 0, -1, -1, 1 },
                new double[] { -1, 1, 0, -1, 1 },
                new double[] { 1, 1, 1, 0, -1 },
                new double[] { -1, -1, -1, 1, 0 }
            };
            // the game is symmetric: the payoff matrix is skew-symmetric
            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    AssertClose(-payoff[j][i], payoff[i][j], 0);
                }
            }
            AssertOptimalStrategies(payoff, 0);
        }

        // 17-Making-Complex-Decision/ex_20
        [Fact]
        public void Ch17Ex20ThreeFingerMorra()
        {
            // the even player wins the total if it is even, and pays it if odd
            double[][] payoff = Enumerable.Range(1, 3).Select(i => Enumerable.Range(1, 3)
                .Select(j => (i + j) % 2 == 0 ? (double)(i + j) : -(double)(i + j)).ToArray()).ToArray();
            AssertOptimalStrategies(payoff, 0);
        }

        // 17-Making-Complex-Decision/ex_22
        [Fact]
        public void Ch17Ex22FedAndPoliticians()
        {
            // rows: politicians contract, do nothing, expand; columns: the Fed
            double[][] pol = { new double[] { 1, 4, 6 }, new double[] { 2, 5, 9 }, new double[] { 3, 7, 8 } };
            double[][] fed = { new double[] { 7, 9, 6 }, new double[] { 8, 5, 4 }, new double[] { 3, 2, 1 } };
            List<(int row, int col)> equilibria = NormalFormGame.pureNashEquilibria(pol, fed);
            Assert.NotEmpty(equilibria);
            foreach ((int row, int col) e in equilibria)
            {
                for (int k = 0; k < 3; k++)
                {
                    Assert.True(pol[e.row][e.col] >= pol[k][e.col]);
                    Assert.True(fed[e.row][e.col] >= fed[e.row][k]);
                }
            }
            var survivors = NormalFormGame.iteratedDominance(pol, fed);
            Assert.Single(survivors.rows);
            Assert.Single(survivors.cols);
            Assert.Single(equilibria);
            Assert.Equal(survivors.rows[0], equilibria[0].row);
            Assert.Equal(survivors.cols[0], equilibria[0].col);
            // politicians expand, the Fed contracts
            Assert.Equal((2, 0), (survivors.rows[0], survivors.cols[0]));
        }
    }
}
