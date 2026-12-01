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
        private static Dictionary<Cell<double>, double> PropagateAndSimulate(params CellWorldAction[] plan)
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
            return p;
        }

        // the probability of each cell, as "x,y=p" with the cells in order and p rounded
        private static string Cells(Dictionary<Cell<double>, double> p, int digits)
        {
            return string.Join(" ", p.OrderBy(e => e.Key.getX()).ThenBy(e => e.Key.getY())
                .Select(e => e.Key.getX() + "," + e.Key.getY() + "=" + Math.Round(e.Value, digits)));
        }

        // 17-Making-Complex-Decision/ex_1
        [Fact]
        public void Ch17Ex1UpUpRightRightRight()
        {
            Dictionary<Cell<double>, double> p = PropagateAndSimulate(CellWorldAction.Up, CellWorldAction.Up,
                CellWorldAction.Right, CellWorldAction.Right, CellWorldAction.Right);
            // straight up and right (0.8^5) or around the bottom by four slips and a final move
            AssertClose(Math.Pow(0.8, 5) + Math.Pow(0.1, 4) * 0.8, p.First(e => e.Key.getX() == 4 && e.Key.getY() == 3).Value, 1e-12);
            // as in the community answer, in the (column, row) coordinates of the book, from (1,1)
            Assert.Equal("1,1=0.02462 1,2=0.18054 1,3=0.02524 2,1=0.02824 2,3=0.06224 3,1=0.02627 3,2=0.04443 3,3=0.17994 "
                + "4,1=0.08672 4,2=0.014 4,3=0.32776", Cells(p, 5));
        }

        // 17-Making-Complex-Decision/ex_2
        [Fact]
        public void Ch17Ex2RightRightRightUpUp()
        {
            Dictionary<Cell<double>, double> p = PropagateAndSimulate(CellWorldAction.Right, CellWorldAction.Right,
                CellWorldAction.Right, CellWorldAction.Up, CellWorldAction.Up);
            // as in the community answer, in the coordinates of the book
            Assert.Equal("1,1=0.00854 1,2=0.01076 1,3=0.0826 2,1=0.06883 2,3=0.0181 3,1=0.01547 3,2=0.0672 3,3=0.2113 "
                + "4,1=0.01344 4,2=0.49856 4,3=0.0052", Cells(p, 9));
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

            // as in the community answer: the policy it selects among the optimal actions
            // (in the coordinates of the book), and 1/5 of the time from (1,1) in each of
            // five squares
            var policy = new Dictionary<(int, int), CellWorldAction>
            {
                [(1, 1)] = CellWorldAction.Right, [(2, 1)] = CellWorldAction.Left, [(3, 1)] = CellWorldAction.Left,
                [(4, 1)] = CellWorldAction.Down, [(1, 2)] = CellWorldAction.Right, [(3, 2)] = CellWorldAction.Left,
                [(1, 3)] = CellWorldAction.Right, [(2, 3)] = CellWorldAction.Left, [(3, 3)] = CellWorldAction.Left
            };
            foreach (var entry in policy)
            {
                Cell<double> s = cw.getCellAt(entry.Key.Item1, entry.Key.Item2);
                AssertClose(Q(mdp, s, Greedy(mdp, s, U), U), Q(mdp, s, entry.Value, U), 1e-6);
            }
            double[] occupancy = states.Select(s => s.getX() == 1 && s.getY() == 1 ? 1.0 : 0.0).ToArray();
            for (int k = 0; k < 5000; k++)
            {
                double[] next = new double[n];
                for (int i = 0; i < n; i++)
                {
                    next[i] += 0.5 * occupancy[i];
                    if (mdp.actions(states[i]).Count == 0)
                    {
                        next[i] += 0.5 * occupancy[i];
                        continue;
                    }
                    for (int j = 0; j < n; j++)
                    {
                        next[j] += 0.5 * occupancy[i] * mdp.transitionProbability(states[j], states[i],
                            policy[(states[i].getX(), states[i].getY())]);
                    }
                }
                occupancy = next;
            }
            var fifth = new[] { (1, 1), (2, 1), (1, 2), (1, 3), (2, 3) };
            for (int i = 0; i < n; i++)
            {
                AssertClose(fifth.Contains((states[i].getX(), states[i].getY())) ? 0.2 : 0, occupancy[i], 1e-9);
            }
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

            // as in the community answer: the policy in (1,1), (2,1), (3,1), (4,1), (3,2)
            // inside each range of R (thresholds -1.6497, -1.5643, -0.7311, -0.4526,
            // -0.0850, -0.0448, -0.0274, -0.0221), with gamma ~ 1; each action of the
            // answer is among the optimal ones
            var table = new Dictionary<double, string>
            {
                [-1.8] = "Right Right Right Up Right", [-1.6] = "Right Right Right Up Up", [-1.1] = "Right Right Up Up Up",
                [-0.6] = "Up Right Up Up Up", [-0.27] = "Up Right Up Left Up", [-0.065] = "Up Left Up Left Up",
                [-0.036] = "Up Left Left Left Up", [-0.025] = "Up Left Left Left Left", [-0.012] = "Up Left Left Down Left"
            };
            var cells = new[] { (1, 1), (2, 1), (3, 1), (4, 1), (3, 2), (1, 2), (1, 3), (2, 3), (3, 3) };
            foreach (var entry in table)
            {
                CellWorld<double> cw = World4x3(entry.Key);
                MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(cw);
                Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.999999).valueIteration(mdp, 1e-6);
                string[] actions = (entry.Value + " Up Right Right Right").Split(' ');
                for (int i = 0; i < cells.Length; i++)
                {
                    Cell<double> s = cw.getCellAt(cells[i].Item1, cells[i].Item2);
                    CellWorldAction a = MOVES.First(m => m.ToString() == actions[i]);
                    AssertClose(Q(mdp, s, Greedy(mdp, s, U), U), Q(mdp, s, a, U), 1e-5);
                }
            }
            CellWorld<double> sixty = World4x3(-0.06);
            MarkovDecisionProcess<Cell<double>, CellWorldAction> sixtyMdp = MDP4x3(sixty);
            Dictionary<Cell<double>, double> sixtyU = new ValueIteration<Cell<double>, CellWorldAction>(0.999999).valueIteration(sixtyMdp, 1e-6);
            Assert.Equal((0.568, 0.509), (Math.Round(Q(sixtyMdp, sixty.getCellAt(3, 1), CellWorldAction.Up, sixtyU), 3),
                Math.Round(Q(sixtyMdp, sixty.getCellAt(3, 1), CellWorldAction.Left, sixtyU), 3)));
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
            // as in the community answer: the policies (top row first, each action among
            // the optimal ones) and the utilities
            var answers = new Dictionary<double, (string, double[])>
            {
                [-100] = ("> > . v > ^ > > ^", new[] { -103.16, 8.46, 10, 3.51, 7.11, 8.46, 4.37, 5.79, 6.97 }),
                [-3] = ("> > . > > ^ > > ^", new[] { 4.72, 8.46, 10, 5.56, 7.11, 8.46, 4.59, 5.79, 6.97 }),
                [0] = ("> > . ^ ^ ^ ^ ^ ^", new[] { 8.21, 8.48, 10, 6.90, 7.23, 8.48, 5.61, 5.98, 7.00 }),
                [3] = ("^ < . ^ < v ^ < <", new[] { 251.36, 246.45, 10, 246.45, 242.14, 230.64, 241.67, 237.93, 233.38 })
            };
            var arrows = new Dictionary<string, CellWorldAction>
            {
                ["^"] = CellWorldAction.Up, ["v"] = CellWorldAction.Down, ["<"] = CellWorldAction.Left, [">"] = CellWorldAction.Right
            };
            foreach (var entry in answers)
            {
                MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP3x3(entry.Key);
                Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.99).valueIteration(mdp, 1e-8);
                string[] policy = entry.Value.Item1.Split(' ');
                int k = 0;
                foreach (int y in new[] { 3, 2, 1 })
                {
                    for (int x = 1; x <= 3; x++, k++)
                    {
                        Cell<double> s = mdp.states().First(c => c.getX() == x && c.getY() == y);
                        Assert.Equal(entry.Value.Item2[k], Math.Round(U[s], 2));
                        if (policy[k] != ".")
                        {
                            AssertClose(Q(mdp, s, Greedy(mdp, s, U), U), Q(mdp, s, arrows[policy[k]], U), 1e-6);
                        }
                    }
                }
            }
        }

        // the 101x3 world: from S, Up and Down lead to the first cell of the
        // upper (+50, then -1 100 times) and of the lower row (-50, then +1),
        // whose 101 cells lead deterministically to the right up to the last one
        private static MarkovDecisionProcess<string, string> World101x3()
        {
            HashSet<string> states = new HashSet<string> { "S" };
            Dictionary<string, string> right = new Dictionary<string, string>();
            for (int i = 1; i <= 101; i++)
            {
                states.Add("U" + i);
                states.Add("D" + i);
                right["U" + i] = "U" + (i + 1);
                right["D" + i] = "D" + (i + 1);
            }
            return new MDP<string, string>(states, "S",
                s => s == "S" ? new HashSet<string> { "Up", "Down" }
                    : s == "U101" || s == "D101" ? new HashSet<string>() : new HashSet<string> { "Right" },
                (s1, s, a) =>
                {
                    string next = s == "S" ? (a == "Up" ? "U1" : "D1") : right.GetValueOrDefault(s);
                    return s1 == next ? 1.0 : 0.0;
                },
                s => s == "S" ? 0 : s == "U1" ? 50 : s == "D1" ? -50 : s[0] == 'U' ? -1 : 1);
        }

        // the utility of the first cell of a row: first, then other 100 times
        private static double Row(double first, double other, double gamma)
        {
            double u = first;
            for (int k = 1; k <= 100; k++)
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
            // as in the community answer
            AssertClose(0.98440, switchGamma, 1e-5);
            foreach (var (gamma, up) in new[] { (0.9, 36.900), (0.98, 7.348), (0.99, -12.635) })
            {
                Dictionary<string, double> U = new ValueIteration<string, string>(gamma).valueIteration(mdp, 1e-9);
                AssertClose(up, gamma * U["U1"], 1e-3);
                AssertClose(-up, gamma * U["D1"], 1e-3);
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
            // as in the community answer: the steps of exact policy iteration
            Assert.Equal("bb -10 -20 | ba -10 -12.5", ExactPolicyIteration(mdp, 1, "b", "b"));
            Assert.Equal("aa -14.68 -15.32 | bb -5.26 -10.53 | ba -5.26 -7.06", ExactPolicyIteration(mdp, 0.9, "a", "a"));
            // with gamma = 1 the evaluation of (a, a) is singular
            Assert.True(Math.Abs((1 - 0.2) * (1 - 0.2) - 0.8 * 0.8) < 1e-12);
        }

        // policy iteration on states 1 and 2 with the exact evaluation of each policy,
        // by solving the 2x2 linear system; each step as the policy and its utilities
        private static string ExactPolicyIteration(MarkovDecisionProcess<int, string> mdp, double gamma, string a1, string a2)
        {
            var pi = new Dictionary<int, string> { [1] = a1, [2] = a2 };
            var steps = new List<string>();
            while (true)
            {
                // (I - gamma T_pi) u = R on the states 1 and 2
                double m11 = 1 - gamma * mdp.transitionProbability(1, 1, pi[1]), m12 = -gamma * mdp.transitionProbability(2, 1, pi[1]);
                double m21 = -gamma * mdp.transitionProbability(1, 2, pi[2]), m22 = 1 - gamma * mdp.transitionProbability(2, 2, pi[2]);
                double det = m11 * m22 - m12 * m21;
                double u1 = (mdp.reward(1) * m22 - m12 * mdp.reward(2)) / det, u2 = (m11 * mdp.reward(2) - m21 * mdp.reward(1)) / det;
                steps.Add(pi[1] + pi[2] + " " + Math.Round(u1, 2) + " " + Math.Round(u2, 2));
                var U = new Dictionary<int, double> { [1] = u1, [2] = u2, [3] = 0 };
                var next = new Dictionary<int, string>();
                foreach (int s in new[] { 1, 2 })
                {
                    next[s] = new[] { "a", "b" }.OrderByDescending(a => Q(mdp, s, a, U)).First();
                }
                if (next[1] == pi[1] && next[2] == pi[2])
                {
                    return string.Join(" | ", steps);
                }
                pi = next;
            }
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
            // as in the community answer: the utilities of the book (gamma = 1)
            Dictionary<Cell<double>, double> book = new ValueIteration<Cell<double>, CellWorldAction>(0.999999).valueIteration(mdp, 1e-7);
            Assert.Equal("1,1=0.705 1,2=0.762 1,3=0.812 2,1=0.655 2,3=0.868 3,1=0.611 3,2=0.66 3,3=0.918 4,1=0.388",
                Cells(book.Where(e => mdp.actions(e.Key).Count > 0).ToDictionary(e => e.Key, e => e.Value), 3));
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
            Assert.Equal(new List<(int, int)> { (0, 0), (1, 1) }, NormalFormGame.pureNashEquilibria(coordination, coordination));
            // as in the community answer: in the prisoner's dilemma (rows and columns:
            // testify, refuse) testify is dominant for both players, and (testify,
            // testify) is the only Nash equilibrium
            double[][] ali = { new double[] { -5, 0 }, new double[] { -10, -1 } };
            double[][] bo = { new double[] { -5, -10 }, new double[] { 0, -1 } };
            Assert.Equal(0, NormalFormGame.dominantStrategy(ali));
            Assert.Equal(0, NormalFormGame.dominantStrategy(Transpose(bo)));
            Assert.Equal(new List<(int, int)> { (0, 0) }, NormalFormGame.pureNashEquilibria(ali, bo));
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
            // as in the community answer: 1/9 for rock, paper and scissors, 1/3 for fire and water
            var solution = NormalFormGame.solveZeroSumGame(payoff);
            double[] expected = { 1.0 / 9, 1.0 / 9, 1.0 / 9, 1.0 / 3, 1.0 / 3 };
            for (int i = 0; i < 5; i++)
            {
                AssertClose(expected[i], solution.rowStrategy[i], 1e-6);
            }
        }

        // 17-Making-Complex-Decision/ex_20
        [Fact]
        public void Ch17Ex20ThreeFingerMorra()
        {
            // the even player wins the total if it is even, and pays it if odd
            double[][] payoff = Enumerable.Range(1, 3).Select(i => Enumerable.Range(1, 3)
                .Select(j => (i + j) % 2 == 0 ? (double)(i + j) : -(double)(i + j)).ToArray()).ToArray();
            AssertOptimalStrategies(payoff, 0);
            // as in the community answer: value 0, both players play [1/4: one; 1/2: two; 1/4: three]
            Assert.Equal(new[] { 2.0, -3, 4, -3, 4, -5, 4, -5, 6 }, payoff.SelectMany(row => row));
            var solution = NormalFormGame.solveZeroSumGame(payoff);
            double[] quarterHalf = { 0.25, 0.5, 0.25 };
            for (int i = 0; i < 3; i++)
            {
                AssertClose(quarterHalf[i], solution.rowStrategy[i], 1e-9);
                AssertClose(quarterHalf[i], solution.colStrategy[i], 1e-9);
            }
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
            // as in the community answer: (3, 3) is not Pareto optimal, the outcomes better
            // for both are these (Fed, politicians)
            var better = new HashSet<(double, double)>();
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (fed[i][j] > 3 && pol[i][j] > 3)
                    {
                        better.Add((fed[i][j], pol[i][j]));
                    }
                }
            }
            Assert.True(better.SetEquals(new[] { (9.0, 4.0), (5.0, 5.0), (6.0, 6.0), (4.0, 9.0) }));
        }

        // 17-Making-Complex-Decision/ex_4
        [Fact]
        public void Ch17Ex4TheMaximumRewardOnAugmentedStates()
        {
            var R = new Dictionary<char, int> { ['a'] = 5, ['b'] = 1, ['c'] = 3 };
            Func<string, int> uMax = seq => seq.Max(s => R[s]);
            string first = "a" + new string('b', 10), second = "a" + new string('c', 10);
            Assert.Equal(5, uMax(first)); // as in the community answer: indifferent
            Assert.Equal(5, uMax(second));
            Assert.Equal(1, uMax(first.Substring(1))); // as in the community answer: tails differ
            Assert.Equal(3, uMax(second.Substring(1)));
            // on augmented states (s, max so far), additive rewards m' - m telescope to the maximum
            foreach (string seq in new[] { first, second, "bcab", "cbb" })
            {
                int m = R[seq[0]], total = R[seq[0]];
                foreach (char s in seq.Substring(1))
                {
                    int mNew = Math.Max(m, R[s]);
                    total += mNew - m;
                    m = mNew;
                }
                Assert.Equal(uMax(seq), total); // as in the community answer
            }
        }

        // 17-Making-Complex-Decision/ex_8
        [Fact]
        public void Ch17Ex8TheBellmanUpdateIsAContraction()
        {
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(World4x3(-0.04));
            const double gamma = 0.9;
            Func<Dictionary<Cell<double>, double>, Dictionary<Cell<double>, double>> bellman = U => mdp.states().ToDictionary(s => s,
                s => mdp.reward(s) + (mdp.actions(s).Count == 0 ? 0 : gamma * mdp.actions(s).Max(a => Q(mdp, s, a, U))));
            Random random = new Random(8);
            for (int trial = 0; trial < 100; trial++)
            {
                double[] f = Enumerable.Range(0, 4).Select(i => random.NextDouble() * 10 - 5).ToArray();
                double[] g = Enumerable.Range(0, 4).Select(i => random.NextDouble() * 10 - 5).ToArray();
                // part (a)
                Assert.True(Math.Abs(f.Max() - g.Max()) <= Enumerable.Range(0, 4).Max(i => Math.Abs(f[i] - g[i])) + 1e-12);
                Dictionary<Cell<double>, double> U = mdp.states().ToDictionary(s => s, s => random.NextDouble() * 6 - 3);
                Dictionary<Cell<double>, double> V = mdp.states().ToDictionary(s => s, s => random.NextDouble() * 6 - 3);
                Dictionary<Cell<double>, double> BU = bellman(U), BV = bellman(V);
                double distance = mdp.states().Max(s => Math.Abs(U[s] - V[s]));
                // as in the community answer
                Assert.True(mdp.states().Max(s => Math.Abs(BU[s] - BV[s])) <= gamma * distance + 1e-12);
            }
        }

        // 17-Making-Complex-Decision/ex_21
        [Fact]
        public void Ch17Ex21TheRepeatedPrisonersDilemma()
        {
            Func<double, double> refuse = X => -1 / (1 - X);
            Func<double, double> testify = X => -5 * X / (1 - X);
            AssertClose(-1.25, refuse(0.2), 1e-12); // as in the community answer
            AssertClose(-1.25, testify(0.2), 1e-12); // as in the community answer
            Assert.Equal((-1.053, -0.263), (Math.Round(refuse(0.05), 3), Math.Round(testify(0.05), 3))); // as in the community answer
            // the same values by summing the discounted streams of payoffs
            foreach (double X in new[] { 0.05, 0.2, 0.5 })
            {
                AssertClose(refuse(X), Enumerable.Range(0, 2000).Sum(t => Math.Pow(X, t) * -1), 1e-9);
                AssertClose(testify(X), Enumerable.Range(1, 1999).Sum(t => Math.Pow(X, t) * -5), 1e-9);
            }
            // the X at which refusing and testifying are worth the same, by bisection
            double lo = 0.01, hi = 0.9;
            for (int i = 0; i < 100; i++)
            {
                double mid = (lo + hi) / 2;
                if (refuse(mid) - testify(mid) < 0 == refuse(lo) - testify(lo) < 0)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            AssertClose(0.2, (lo + hi) / 2, 1e-9); // as in the community answer
        }

        // 17-Making-Complex-Decision/ex_25
        [Fact]
        public void Ch17Ex25ThePactOfTheTwoBroadcasters()
        {
            Func<double, double, (double, double)> expected = (p, q) =>
                (2 * p + 0.22 * (2 * q + 1 * (0.9 - q) + 1 * 0.1), 2 * (0.78 - p) + 0.22 * (2 * (0.9 - q) + 1 * q + 1 * 0.1));
            Random random = new Random(25);
            for (int trial = 0; trial < 200; trial++)
            {
                double p = random.NextDouble() * 0.78, q = random.NextDouble() * 0.9;
                var (home, visitor) = expected(p, q);
                AssertClose(2 * p + 0.22 * (1 + q), home, 1e-12); // as in the community answer
                AssertClose(1.56 - 2 * p + 0.22 * (1.9 - q), visitor, 1e-12); // as in the community answer
                AssertClose(2.198, home + visitor, 1e-12); // as in the community answer
                bool pact = 1 + q > home && 1.9 - q > visitor;
                Assert.Equal(0.039 + 0.39 * q < p && p < 0.39 + 0.39 * q, pact); // as in the community answer
            }
            Assert.Equal((0.21, 0.57), (Math.Round(0.039 + 0.39 * 0.45, 2), Math.Round(0.39 * 1.45, 2))); // as in the community answer
        }

        // 17-Making-Complex-Decision/ex_6
        [Fact]
        public void Ch17Ex6RewardFormulationsShareTheOptimalPolicy()
        {
            Random random = new Random(6);
            string[] S = { "a", "b", "c" }, A = { "x", "y" };
            double gamma = 0.9;
            for (int trial = 0; trial < 5; trial++)
            {
                // T[s][a][s1] and R3[s][a][s1] = R(s, a, s1)
                double[][][] T = new double[3][][], R3 = new double[3][][];
                for (int s = 0; s < 3; s++)
                {
                    T[s] = new double[2][];
                    R3[s] = new double[2][];
                    for (int a = 0; a < 2; a++)
                    {
                        double[] w = S.Select(x => random.NextDouble() + 0.05).ToArray();
                        T[s][a] = w.Select(x => x / w.Sum()).ToArray();
                        R3[s][a] = S.Select(x => random.NextDouble() * 2 - 1).ToArray();
                    }
                }
                double R2(int s, int a) => Enumerable.Range(0, 3).Sum(s1 => T[s][a][s1] * R3[s][a][s1]);
                string Solve(Func<int, int, double[], double> q)
                {
                    double[] V = new double[3];
                    for (int i = 0; i < 2000; i++)
                    {
                        V = Enumerable.Range(0, 3).Select(s => Math.Max(q(s, 0, V), q(s, 1, V))).ToArray();
                    }
                    return string.Join(" ", Enumerable.Range(0, 3).Select(s => S[s] + ":" + (q(s, 1, V) > q(s, 0, V) ? A[1] : A[0])));
                }
                // R(s, a, s') and R(s, a) give the same policy
                string pi3 = Solve((s, a, V) => Enumerable.Range(0, 3).Sum(s1 => T[s][a][s1] * (R3[s][a][s1] + gamma * V[s1])));
                string pi2 = Solve((s, a, V) => R2(s, a) + gamma * Enumerable.Range(0, 3).Sum(s1 => T[s][a][s1] * V[s1]));
                Assert.Equal(pi3, pi2);

                // R(s): a post-decision state s|a carries R(s, a), and every
                // step is split in two of discount sqrt(gamma)
                HashSet<string> states = new HashSet<string>(S);
                foreach (string s in S)
                {
                    foreach (string a in A)
                    {
                        states.Add(s + "|" + a);
                    }
                }
                MarkovDecisionProcess<string, string> mdp = new MDP<string, string>(states, "a",
                    s => s.Contains("|") ? new HashSet<string> { "go" } : new HashSet<string>(A),
                    (s1, s, a) =>
                    {
                        if (!s.Contains("|"))
                        {
                            return s1 == s + "|" + a ? 1.0 : 0.0;
                        }
                        int from = Array.IndexOf(S, s.Split('|')[0]), act = Array.IndexOf(A, s.Split('|')[1]);
                        int to = Array.IndexOf(S, s1);
                        return to < 0 ? 0.0 : T[from][act][to];
                    },
                    s => s.Contains("|") ? R2(Array.IndexOf(S, s.Split('|')[0]), Array.IndexOf(A, s.Split('|')[1])) : 0.0);
                Dictionary<string, double> U = new ValueIteration<string, string>(Math.Sqrt(gamma)).valueIteration(mdp, 1e-9);
                string pi1 = string.Join(" ", S.Select(s => s + ":" + Greedy(mdp, s, U)));
                Assert.Equal(pi3, pi1);
            }
        }

        // 17-Making-Complex-Decision/ex_9
        [Fact]
        public void Ch17Ex9TwoPlayerValueIterationOnTheLineGame()
        {
            for (int n = 3; n <= 6; n++)
            {
                // a state is (position of A, position of B, A to move); a
                // player moves one square left or right, jumping over the
                // other one when it is adjacent
                List<(int a, int b, bool aMoves)> states = new List<(int, int, bool)>();
                for (int a = 1; a <= n; a++)
                {
                    for (int b = 1; b <= n; b++)
                    {
                        if (a != b)
                        {
                            states.Add((a, b, true));
                            states.Add((a, b, false));
                        }
                    }
                }
                int size = n;
                List<(int a, int b, bool aMoves)> Moves((int a, int b, bool aMoves) s)
                {
                    List<(int, int, bool)> next = new List<(int, int, bool)>();
                    if (s.a == size || s.b == 1)
                    {
                        return next;
                    }
                    int me = s.aMoves ? s.a : s.b, other = s.aMoves ? s.b : s.a;
                    foreach (int d in new[] { -1, 1 })
                    {
                        int to = me + d;
                        if (to == other)
                        {
                            to += d;
                        }
                        if (to >= 1 && to <= size)
                        {
                            next.Add(s.aMoves ? (to, s.b, false) : (s.a, to, true));
                        }
                    }
                    return next;
                }
                double R((int a, int b, bool aMoves) s) => s.a == size ? 1 : s.b == 1 ? -1 : 0;
                Dictionary<(int, int, bool), double> U = states.ToDictionary(s => s, s => R(s));
                for (int it = 0; ; it++)
                {
                    Assert.True(it < 1000);
                    Dictionary<(int, int, bool), double> U1 = new Dictionary<(int, int, bool), double>();
                    foreach (var s in states)
                    {
                        List<double> next = Moves(s).Select(t => U[t]).ToList();
                        U1[s] = next.Count == 0 ? R(s) : s.aMoves ? next.Max() : next.Min();
                    }
                    double delta = states.Max(s => Math.Abs(U1[s] - U[s]));
                    U = U1;
                    if (delta == 0)
                    {
                        break;
                    }
                }
                var start = (1, n, true);
                Assert.Equal(n % 2 == 0 ? 1.0 : -1.0, U[start]);
                // the greedy move at the start keeps that value
                Assert.Equal(U[start], Moves(start).Max(t => U[t]));
                if (n == 4)
                {
                    // as in the community answer: the final U_A / U_B of the nonterminal states
                    Assert.Equal("1/-1 1/1 1/1 -1/-1 1/-1 -1/-1 1/-1", string.Join(" ",
                        new[] { (1, 4), (2, 4), (3, 4), (1, 3), (2, 3), (1, 2), (3, 2) }
                            .Select(ab => U[(ab.Item1, ab.Item2, true)] + "/" + U[(ab.Item1, ab.Item2, false)])));
                }
            }
        }

        // 17-Making-Complex-Decision/ex_15
        [Fact]
        public void Ch17Ex15BeliefUpdateWithTheWallSensor()
        {
            CellWorld<double> cw = World4x3(-0.04);
            MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp = MDP4x3(cw);
            List<Cell<double>> states = mdp.states().ToList();
            int n = states.Count;
            bool Terminal(Cell<double> s) => mdp.actions(s).Count == 0;
            int Walls(Cell<double> s) => MOVES.Count(a => cw.result(s, a).Equals(s));
            double[,] Transition(CellWorldAction a)
            {
                double[,] T = new double[n, n];
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        T[i, j] = Terminal(states[i]) ? (i == j ? 1 : 0) : mdp.transitionProbability(states[j], states[i], a);
                    }
                }
                return T;
            }
            // the percept is the number of adjacent walls, 0 to 4
            double[,] sensor = new double[n, 5];
            for (int i = 0; i < n; i++)
            {
                sensor[i, Walls(states[i])] = 1;
            }
            POMDP<Cell<double>, CellWorldAction> pomdp = new POMDP<Cell<double>, CellWorldAction>(MOVES,
                MOVES.Select(Transition).ToList(), MOVES.Select(a => sensor).ToList(),
                MOVES.Select(a => states.Select(s => s.getContent()).ToArray()).ToList(), states, 0.95);
            int left = Array.IndexOf(MOVES, CellWorldAction.Left);
            double[] b0 = states.Select(s => Terminal(s) ? 0.0 : 1.0 / 9).ToArray();
            // Bayes by hand: predict with Left, weigh by the sensor, normalize
            double[] Bayes(double[] b)
            {
                double[] w = new double[n];
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        double t = Terminal(states[i]) ? (i == j ? 1 : 0)
                            : mdp.transitionProbability(states[j], states[i], CellWorldAction.Left);
                        w[j] += t * b[i];
                    }
                }
                for (int j = 0; j < n; j++)
                {
                    w[j] = Walls(states[j]) == 1 ? w[j] : 0;
                }
                return aima.core.util.Util.normalize(w);
            }
            double[] b1 = pomdp.updateBelief(b0, left, 1);
            double[] b2 = pomdp.updateBelief(b1, left, 1);
            foreach (double[][] pair in new[] { new[] { b1, Bayes(b0) }, new[] { b2, Bayes(Bayes(b0)) } })
            {
                AssertClose(1.0, pair[0].Sum(), 1e-12);
                for (int i = 0; i < n; i++)
                {
                    AssertClose(pair[1][i], pair[0][i], 1e-12);
                    // the belief lives on the squares with one wall
                    if (Walls(states[i]) != 1)
                    {
                        Assert.Equal(0.0, pair[0][i]);
                    }
                }
            }
            // a percept that is impossible after the action
            Assert.Null(pomdp.updateBelief(b0, left, 4));

            // as in the community answer: percept 0 for one adjacent wall and 1 for two,
            // the sensor erring with probability 0.1
            double[,] noisy = new double[n, 2];
            for (int i = 0; i < n; i++)
            {
                noisy[i, 0] = Walls(states[i]) == 1 ? 0.9 : 0.1;
                noisy[i, 1] = 1 - noisy[i, 0];
            }
            POMDP<Cell<double>, CellWorldAction> answer = new POMDP<Cell<double>, CellWorldAction>(MOVES,
                MOVES.Select(Transition).ToList(), MOVES.Select(a => noisy).ToList(),
                MOVES.Select(a => states.Select(s => s.getContent()).ToArray()).ToList(), states, 0.95);
            double[,] tLeft = Transition(CellWorldAction.Left);
            double normalizer = Enumerable.Range(0, n).Sum(j => Enumerable.Range(0, n).Sum(i => b0[i] * tLeft[i, j]) * noisy[j, 0]);
            AssertClose(137.0 / 450, normalizer, 1e-12);
            // the beliefs by the cells (x, y) of the book in order
            var order = Enumerable.Range(0, n).OrderBy(i => states[i].getX()).ThenBy(i => states[i].getY()).ToList();
            double[] c1 = answer.updateBelief(b0, left, 0);
            double[] c2 = answer.updateBelief(c1, left, 0);
            double[] e1 = { 9.0 / 137, 5.0 / 137, 9.0 / 137, 5.0 / 137, 5.0 / 137, 45.0 / 137, 45.0 / 137, 9.0 / 137, 1.0 / 274, 9.0 / 274, 0 };
            double[] e2 =
            {
                9.0 / 445, 29.0 / 3115, 9.0 / 445, 37.0 / 623, 41.0 / 3115, 423.0 / 3115, 1863.0 / 3115, 243.0 / 3115, 1.0 / 12460,
                117.0 / 1780, 0
            };
            for (int k = 0; k < n; k++)
            {
                AssertClose(e1[k], c1[order[k]], 1e-12);
                AssertClose(e2[k], c2[order[k]], 1e-12);
            }
        }

        // 17-Making-Complex-Decision/ex_17
        [Fact]
        public void Ch17Ex17TwoStatePOMDPWithAnAsymmetricSensor()
        {
            double[][,] T = { new double[,] { { 0.9, 0.1 }, { 0.1, 0.9 } }, new double[,] { { 0.1, 0.9 }, { 0.9, 0.1 } } };
            double[,] E = { { 0.9, 0.1 }, { 0.5, 0.5 } };
            POMDP<string, string> pomdp = new POMDP<string, string>(new[] { "stay", "go" }, T, new[] { E, E },
                new[] { new double[] { 0, 1 }, new double[] { 0, 1 } }, new[] { "0", "1" }, 0.8);
            Dictionary<string, List<double[]>> U = new POMDPValueIteration<string, string>().pomdpValueIteration(pomdp, 0.1);
            List<double[]> alphas = U.Values.SelectMany(v => v).ToList();
            double Envelope(double x) => alphas.Max(alpha => (1 - x) * alpha[0] + x * alpha[1]);
            // the upper envelope is convex
            for (int i = 1; i < 100; i++)
            {
                Assert.True(Envelope(i / 100.0) <= (Envelope((i - 1) / 100.0) + Envelope((i + 1) / 100.0)) / 2 + 1e-9);
            }
            // and it is at least the value of always doing the same action
            for (int a = 0; a < 2; a++)
            {
                double[] alpha = { 0, 0 };
                for (int k = 0; k < 2000; k++)
                {
                    alpha = new[] { 0, 1 }.Select(s => pomdp.getReward(a)[s]
                        + pomdp.getDiscount() * (T[a][s, 0] * alpha[0] + T[a][s, 1] * alpha[1])).ToArray();
                }
                for (int i = 0; i <= 10; i++)
                {
                    double x = i / 10.0;
                    Assert.True(Envelope(x) >= (1 - x) * alpha[0] + x * alpha[1] - 0.1);
                }
            }
            Assert.Equal(POMDPValueIteration<string, string>.utility(U, new[] { 0.3, 0.7 }), Envelope(0.7), 9);

            // as in the community answer, with gamma = 0.9: U(1) - U(0) = 1, Go below b = 0.5
            // and Stay above, and the utilities approach U(0) = 6.5897, U(0.5) = 6.4826
            // within epsilon = 1
            POMDP<string, string> answer = new POMDP<string, string>(new[] { "stay", "go" }, T, new[] { E, E },
                new[] { new double[] { 0, 1 }, new double[] { 0, 1 } }, new[] { "0", "1" }, 0.9);
            Dictionary<string, List<double[]>> plans = new POMDPValueIteration<string, string>().pomdpValueIteration(answer, 1);
            var vectors = plans.SelectMany(e => e.Value.Select(alpha => (e.Key, alpha))).ToList();
            double Value(double x) => vectors.Max(v => (1 - x) * v.alpha[0] + x * v.alpha[1]);
            string BestAction(double x) => vectors.OrderByDescending(v => (1 - x) * v.alpha[0] + x * v.alpha[1]).First().Key;
            AssertClose(1, Value(1) - Value(0), 1e-6);
            for (int i = 0; i <= 100; i++)
            {
                if (i < 50)
                {
                    Assert.Equal("go", BestAction(i / 100.0));
                }
                else if (i > 50)
                {
                    Assert.Equal("stay", BestAction(i / 100.0));
                }
            }
            Assert.InRange(6.5897 - Value(0), 0, 1);
            Assert.InRange(6.4826 - Value(0.5), 0, 1);
        }
    }
}
