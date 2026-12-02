using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.cellworld;
using aima.core.environment.tictactoe;
using aima.core.learning.reinforcement;
using aima.core.learning.reinforcement.agent;
using aima.core.learning.reinforcement.example;
using Xunit;
using ActionEnum = aima.core.environment.cellworld.CellWorldAction.ActionEnum;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 21 (3rd edition), Reinforcement
     * Learning.
     *
     * @author Donato Meoli
     */
    public class Exercises21Test
    {
        // policy evaluation on the true model, gamma = 1: the Bellman update
        // U(s) = R(s) + sum_s' P(s' | s, pi(s)) U(s') repeated to convergence
        private static Dictionary<Cell<double>, double> PolicyEvaluation(CellWorldEnvironment cwe,
            Dictionary<Cell<double>, ActionEnum> policy)
        {
            CellWorld<double> cw = cwe.getCellWorld();
            Dictionary<Cell<double>, double> U = new Dictionary<Cell<double>, double>();
            foreach (Cell<double> s in cw.getCells())
            {
                U[s] = 0;
            }
            for (int k = 0; k < 1000; k++)
            {
                Dictionary<Cell<double>, double> next = new Dictionary<Cell<double>, double>();
                foreach (Cell<double> s in cw.getCells())
                {
                    double u = s.getContent();
                    if (policy.ContainsKey(s))
                    {
                        foreach (Cell<double> s1 in cw.getCells())
                        {
                            u += cwe.transitionProbability(s1, s, policy[s]) * U[s1];
                        }
                    }
                    next[s] = u;
                }
                U = next;
            }
            return U;
        }

        // 21-Reinforcement-Learning/ex_1
        [Fact]
        public void Ch21Ex1PassiveAgentsLearnThePolicyUtilities()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            Dictionary<Cell<double>, ActionEnum> policy = cwe.getPolicyOfFig17_2();
            Dictionary<Cell<double>, double> expected = PolicyEvaluation(cwe, policy);
            // the utilities of Figure 17.3
            Assert.Equal(0.705, expected[cw.getCellAt(1, 1)], 3);
            Assert.Equal(0.918, expected[cw.getCellAt(3, 3)], 3);

            PassiveADPAgent<Cell<double>, ActionEnum> adp = new PassiveADPAgent<Cell<double>, ActionEnum>(policy, 1.0, 10);
            cwe.executeTrials(adp, 2000);
            PassiveTDAgent<Cell<double>, ActionEnum> td = new PassiveTDAgent<Cell<double>, ActionEnum>(policy, 0.05, 1.0);
            cwe.executeTrials(td, 10000);
            PassiveDUEAgent<Cell<double>, ActionEnum> due = new PassiveDUEAgent<Cell<double>, ActionEnum>(policy, 1.0);
            cwe.executeTrials(due, 2000);

            // the cells on the way of the policy from (1, 1), visited in every trial
            foreach (Cell<double> s in new[] { cw.getCellAt(1, 1), cw.getCellAt(1, 2), cw.getCellAt(1, 3),
                cw.getCellAt(2, 3), cw.getCellAt(3, 3) })
            {
                Assert.InRange(adp.getUtility()[s], expected[s] - 0.05, expected[s] + 0.05);
                Assert.InRange(td.getUtility()[s], expected[s] - 0.1, expected[s] + 0.1);
                Assert.InRange(due.getUtility()[s], expected[s] - 0.05, expected[s] + 0.05);
            }
        }

        // a percept of a state and its reward
        private class StateReward<S> : PerceptStateReward<S>
        {
            private readonly S s;
            private readonly double r;

            public StateReward(S s, double r)
            {
                this.s = s;
                this.r = r;
            }

            public S state()
            {
                return s;
            }

            public double reward()
            {
                return r;
            }
        }

        // a trial of the agent from the start until it stops acting, in a
        // terminal state; returns the last state
        private static S RunTrial<S, A>(ReinforcementAgent<S, A> agent, S start, Func<S, A, S> next,
            Func<S, double> reward, int maxSteps = 100000) where A : struct
        {
            S s = start;
            A? a = agent.act(new StateReward<S>(s, reward(s)));
            for (int steps = 0; a.HasValue; steps++)
            {
                Assert.True(steps < maxSteps, "the trial does not end");
                s = next(s, a.Value);
                a = agent.act(new StateReward<S>(s, reward(s)));
            }
            return s;
        }

        // the outcomes of an action in a cell world: the intended move with
        // probability 0.8, each right-angled one with 0.1
        private static List<(double p, Cell<double> s)> Outcomes(CellWorld<double> cw, Cell<double> s, ActionEnum a)
        {
            CellWorldAction action = new CellWorldAction(a);
            return new List<(double, Cell<double>)>
            {
                (0.8, cw.result(s, action)),
                (0.1, cw.result(s, new CellWorldAction(action.getFirstRightAngledAction()))),
                (0.1, cw.result(s, new CellWorldAction(action.getSecondRightAngledAction())))
            };
        }

        private static readonly ActionEnum[] MOVES = { ActionEnum.Up, ActionEnum.Down, ActionEnum.Left, ActionEnum.Right };

        // the greedy policy of value iteration in a cell world, without
        // actions in the terminal cells, whose utility is their reward
        private static Dictionary<Cell<double>, ActionEnum> OptimalPolicy(CellWorld<double> cw,
            HashSet<Cell<double>> terminals, double gamma, out Dictionary<Cell<double>, double> U)
        {
            List<Cell<double>> cells = cw.getCells().ToList();
            U = cells.ToDictionary(c => c, c => 0.0);
            for (int k = 0; k < 500; k++)
            {
                Dictionary<Cell<double>, double> u = U;
                U = cells.ToDictionary(c => c, c => terminals.Contains(c) ? c.getContent()
                    : c.getContent() + gamma * MOVES.Max(a => Outcomes(cw, c, a).Sum(o => o.p * u[o.s])));
            }
            Dictionary<Cell<double>, double> utility = U;
            return cells.Where(c => !terminals.Contains(c)).ToDictionary(c => c,
                c => MOVES.OrderByDescending(a => Outcomes(cw, c, a).Sum(o => o.p * utility[o.s])).First());
        }

        // passive ADP with prioritized sweeping: after each percept at most
        // budget Bellman updates of the learned model, each on the state
        // whose utility is most likely to change; a state whose utility
        // changes by d gives its predecessors the priority d P(s | s0, pi(s0))
        private class PrioritizedSweepingADPAgent : ReinforcementAgent<Cell<double>, ActionEnum>
        {
            private readonly Dictionary<Cell<double>, ActionEnum> pi;
            private readonly double gamma;
            private readonly int budget;
            private readonly Dictionary<Cell<double>, double> U = new Dictionary<Cell<double>, double>();
            private readonly Dictionary<Cell<double>, double> R = new Dictionary<Cell<double>, double>();
            private readonly Dictionary<Cell<double>, Dictionary<Cell<double>, int>> outcomes =
                new Dictionary<Cell<double>, Dictionary<Cell<double>, int>>();
            private readonly Dictionary<Cell<double>, double> priority = new Dictionary<Cell<double>, double>();
            private Cell<double> s;
            public int updates;

            public PrioritizedSweepingADPAgent(Dictionary<Cell<double>, ActionEnum> pi, double gamma, int budget)
            {
                this.pi = new Dictionary<Cell<double>, ActionEnum>(pi);
                this.gamma = gamma;
                this.budget = budget;
            }

            // P(t | s, pi(s)) of the learned model
            private double P(Cell<double> t, Cell<double> origin)
            {
                if (!outcomes.TryGetValue(origin, out Dictionary<Cell<double>, int> n))
                {
                    return 0;
                }
                return (double)n.GetValueOrDefault(t) / n.Values.Sum();
            }

            public override ActionEnum? act(PerceptStateReward<Cell<double>> percept)
            {
                Cell<double> sDelta = percept.state();
                if (!U.ContainsKey(sDelta))
                {
                    U[sDelta] = percept.reward();
                    R[sDelta] = percept.reward();
                }
                if (s != null)
                {
                    if (!outcomes.TryGetValue(s, out Dictionary<Cell<double>, int> n))
                    {
                        n = new Dictionary<Cell<double>, int>();
                        outcomes[s] = n;
                    }
                    n[sDelta] = n.GetValueOrDefault(sDelta) + 1;
                    priority[s] = double.PositiveInfinity;
                }
                for (int i = 0; i < budget && priority.Count > 0; i++)
                {
                    Cell<double> k = priority.OrderByDescending(p => p.Value).First().Key;
                    priority.Remove(k);
                    double u = R[k];
                    if (outcomes.TryGetValue(k, out Dictionary<Cell<double>, int> next))
                    {
                        u += gamma * next.Keys.Sum(t => P(t, k) * U[t]);
                    }
                    double change = Math.Abs(u - U[k]);
                    U[k] = u;
                    updates++;
                    foreach (Cell<double> s0 in outcomes.Keys)
                    {
                        double weight = change * P(k, s0);
                        if (weight > 1e-6)
                        {
                            priority[s0] = Math.Max(priority.GetValueOrDefault(s0), weight);
                        }
                    }
                }
                if (pi.TryGetValue(sDelta, out ActionEnum a))
                {
                    s = sDelta;
                    return a;
                }
                s = null;
                return null;
            }

            public override Dictionary<Cell<double>, double> getUtility()
            {
                return new Dictionary<Cell<double>, double>(U);
            }

            public override void reset()
            {
                U.Clear();
                R.Clear();
                outcomes.Clear();
                priority.Clear();
                s = null;
                updates = 0;
            }
        }

        // 21-Reinforcement-Learning/ex_3
        [Fact]
        public void Ch21Ex3PrioritizedSweepingReachesTheUtilitiesOfFullADP()
        {
            // the same seed gives both agents the same trials, as the policy
            // is fixed
            CellWorldEnvironment fullEnv = CellWorldEnvironment.createForFig17_1(new Random(3));
            CellWorldEnvironment sweptEnv = CellWorldEnvironment.createForFig17_1(new Random(3));
            CellWorld<double> cw = fullEnv.getCellWorld();
            PassiveADPAgent<Cell<double>, ActionEnum> full =
                new PassiveADPAgent<Cell<double>, ActionEnum>(fullEnv.getPolicyOfFig17_2(), 1.0, 50);
            PrioritizedSweepingADPAgent swept = new PrioritizedSweepingADPAgent(sweptEnv.getPolicyOfFig17_2(), 1.0, 5);
            int trials = 200, steps = 0;
            for (int i = 0; i < trials; i++)
            {
                steps += fullEnv.executeTrial(full);
                sweptEnv.executeTrial(swept);
            }
            // at most 5 updates for each percept, against the 50 sweeps over
            // every state of full ADP
            Assert.True(swept.updates <= 5 * (steps + trials));
            foreach (Cell<double> s in new[] { cw.getCellAt(1, 1), cw.getCellAt(1, 2), cw.getCellAt(1, 3),
                cw.getCellAt(2, 3), cw.getCellAt(3, 3) })
            {
                Assert.InRange(swept.getUtility()[s], full.getUtility()[s] - 0.05, full.getUtility()[s] + 0.05);
            }
        }

        // the two-square vacuum world as an MDP: a state (location, dirt in
        // A, dirt in B) with location 0 for A and 1 for B, the actions 0 Left,
        // 1 Right, 2 Suck; the clean states are terminal with reward 1, any
        // other state costs 0.1
        private static bool VacuumTerminal((int, int, int) s)
        {
            return s.Item2 + s.Item3 == 0;
        }

        private static (int, int, int) VacuumResult((int, int, int) s, int a)
        {
            switch (a)
            {
                case 0:
                    return (0, s.Item2, s.Item3);
                case 1:
                    return (1, s.Item2, s.Item3);
                default:
                    return s.Item1 == 0 ? (0, 0, s.Item3) : (1, s.Item2, 0);
            }
        }

        private class DecayingQLearningAgent<S> : QLearningAgent<S, int>
        {
            public DecayingQLearningAgent(Func<S, IList<int>> actions, double gamma, int Ne, double Rplus)
                : base(actions, 0, gamma, Ne, Rplus)
            {
            }

            // alpha(n) = 60 / (59 + n)
            protected override double alpha(int n)
            {
                return 60.0 / (59 + n);
            }
        }

        // 21-Reinforcement-Learning/ex_6
        [Fact]
        public void Ch21Ex6QLearningCleansTheObservableVacuumWorld()
        {
            IList<int> all = new List<int> { 0, 1, 2 };
            IList<int> none = new List<int>();
            List<(int, int, int)> states = new List<(int, int, int)>();
            for (int i = 0; i < 8; i++)
            {
                states.Add((i >> 2, i >> 1 & 1, i & 1));
            }
            List<(int, int, int)> starts = states.Where(s => !VacuumTerminal(s)).ToList();
            DecayingQLearningAgent<(int, int, int)> agent =
                new DecayingQLearningAgent<(int, int, int)>(s => VacuumTerminal(s) ? none : all, 0.9, 3, 2);
            for (int i = 0; i < 400; i++)
            {
                (int, int, int) end = RunTrial(agent, starts[i % starts.Count], VacuumResult,
                    s => VacuumTerminal(s) ? 1 : -0.1);
                Assert.True(VacuumTerminal(end));
            }
            // the greedy policy of the learned Q cleans both squares in the
            // fewest steps from every start
            foreach ((int, int, int) start in starts)
            {
                (int, int, int) s = start;
                int steps = 0;
                while (!VacuumTerminal(s))
                {
                    int best = 0;
                    foreach (int a in all)
                    {
                        if (agent.getQ(s, a) > agent.getQ(s, best))
                        {
                            best = a;
                        }
                    }
                    s = VacuumResult(s, best);
                    steps++;
                    Assert.True(steps <= 3, start.ToString());
                }
                int dirty = start.Item2 + start.Item3;
                bool onDirt = start.Item1 == 0 ? start.Item2 == 1 : start.Item3 == 1;
                Assert.Equal(dirty == 2 ? 3 : onDirt ? 1 : 2, steps);
            }
        }

        // the residual sum of squares of the least-squares fit of ys on the
        // rows of features X, by the normal equations
        private static double LeastSquaresResidual(List<double[]> X, List<double> ys)
        {
            int n = X[0].Length;
            double[,] A = new double[n, n];
            double[] b = new double[n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    A[i, j] = X.Sum(r => r[i] * r[j]);
                }
                b[i] = X.Select((r, k) => r[i] * ys[k]).Sum();
            }
            for (int c = 0; c < n; c++)
            {
                int p = c;
                for (int r = c + 1; r < n; r++)
                {
                    if (Math.Abs(A[r, c]) > Math.Abs(A[p, c]))
                    {
                        p = r;
                    }
                }
                for (int k = 0; k < n; k++)
                {
                    double tmp = A[c, k];
                    A[c, k] = A[p, k];
                    A[p, k] = tmp;
                }
                double tb = b[c];
                b[c] = b[p];
                b[p] = tb;
                for (int r = 0; r < n; r++)
                {
                    if (r != c)
                    {
                        double f = A[r, c] / A[c, c];
                        for (int k = c; k < n; k++)
                        {
                            A[r, k] -= f * A[c, k];
                        }
                        b[r] -= f * b[c];
                    }
                }
            }
            double[] theta = Enumerable.Range(0, n).Select(i => b[i] / A[i, i]).ToArray();
            return X.Select((r, k) => Math.Pow(r.Select((x, i) => x * theta[i]).Sum() - ys[k], 2)).Sum();
        }

        // direct utility estimation with the linear function approximation
        // U(s) = theta . features(s): at the end of each trial theta moves
        // by Widrow-Hoff on the reward-to-go of each visited state, gamma = 1
        private class LinearDUEAgent : ReinforcementAgent<Cell<double>, ActionEnum>
        {
            private readonly Dictionary<Cell<double>, ActionEnum> pi;
            private readonly Func<Cell<double>, double[]> features;
            private readonly double alpha;
            private readonly List<Cell<double>> states = new List<Cell<double>>();
            private readonly List<double> rewards = new List<double>();
            public double[] theta;

            public LinearDUEAgent(Dictionary<Cell<double>, ActionEnum> pi, Func<Cell<double>, double[]> features,
                int n, double alpha)
            {
                this.pi = pi;
                this.features = features;
                this.alpha = alpha;
                theta = new double[n];
            }

            public double Utility(Cell<double> s)
            {
                return theta.Zip(features(s), (t, f) => t * f).Sum();
            }

            public override ActionEnum? act(PerceptStateReward<Cell<double>> percept)
            {
                states.Add(percept.state());
                rewards.Add(percept.reward());
                if (pi.TryGetValue(percept.state(), out ActionEnum action))
                {
                    return action;
                }
                for (int i = 0; i < states.Count; i++)
                {
                    double error = rewards.Skip(i).Sum() - Utility(states[i]);
                    double[] f = features(states[i]);
                    for (int j = 0; j < theta.Length; j++)
                    {
                        theta[j] += alpha * error * f[j];
                    }
                }
                states.Clear();
                rewards.Clear();
                return null;
            }

            public override Dictionary<Cell<double>, double> getUtility()
            {
                return new Dictionary<Cell<double>, double>();
            }

            public override void reset()
            {
                theta = new double[theta.Length];
            }
        }

        // the mean absolute errors of the tabular and of the linear DUE
        // estimates w.r.t. the utilities of the policy, and their mean gap,
        // over the visited nonterminal cells, after 300 trials of each agent
        // from random starts
        private static double[] DueErrors(CellWorld<double> cw, HashSet<Cell<double>> terminals,
            Dictionary<Cell<double>, ActionEnum> pi, Func<Cell<double>, double[]> features, Random random)
        {
            List<Cell<double>> starts = cw.getCells().Where(c => !terminals.Contains(c)).ToList();
            Dictionary<Cell<double>, double> truth =
                PolicyEvaluation(new CellWorldEnvironment(cw, starts[0], terminals, random), pi);
            PassiveDUEAgent<Cell<double>, ActionEnum> tabular = new PassiveDUEAgent<Cell<double>, ActionEnum>(pi, 1.0);
            LinearDUEAgent linear = new LinearDUEAgent(pi, features, 3, 0.05);
            for (int i = 0; i < 300; i++)
            {
                Cell<double> start = starts[random.Next(starts.Count)];
                new CellWorldEnvironment(cw, start, terminals, random).executeTrial(tabular);
                new CellWorldEnvironment(cw, start, terminals, random).executeTrial(linear);
            }
            Dictionary<Cell<double>, double> U = tabular.getUtility();
            List<Cell<double>> seen = U.Keys.Where(c => !terminals.Contains(c)).ToList();
            return new[]
            {
                seen.Average(c => Math.Abs(U[c] - truth[c])),
                seen.Average(c => Math.Abs(linear.Utility(c) - truth[c])),
                seen.Average(c => Math.Abs(linear.Utility(c) - U[c]))
            };
        }

        // 21-Reinforcement-Learning/ex_7
        [Fact]
        public void Ch21Ex7TabularAndLinearDirectUtilityEstimation()
        {
            Dictionary<string, double> residual = new Dictionary<string, double>();
            foreach ((string name, int gx, int gy) in new[] { ("corner", 10, 10), ("centre", 5, 5) })
            {
                CellWorld<double> cw = new CellWorld<double>(10, 10, -0.04);
                Cell<double> goal = cw.getCellAt(gx, gy);
                goal.setContent(1.0);
                HashSet<Cell<double>> terminals = new HashSet<Cell<double>> { goal };
                Dictionary<Cell<double>, ActionEnum> pi = OptimalPolicy(cw, terminals, 0.9, out _);
                PassiveDUEAgent<Cell<double>, ActionEnum> agent = new PassiveDUEAgent<Cell<double>, ActionEnum>(pi, 0.9);
                Random random = new Random(7);
                List<Cell<double>> starts = cw.getCells().Where(c => !terminals.Contains(c)).ToList();
                for (int i = 0; i < 150; i++)
                {
                    // every trial ends on the +1 square, the only terminal
                    new CellWorldEnvironment(cw, starts[random.Next(starts.Count)], terminals, random).executeTrial(agent);
                }
                Dictionary<Cell<double>, double> U = agent.getUtility();
                Assert.Equal(1.0, U[goal], 12);
                // the linear approximation U = theta0 + theta1 x + theta2 y
                // of the tabular estimates
                List<Cell<double>> seen = U.Keys.ToList();
                residual[name] = LeastSquaresResidual(seen.Select(c => new double[] { 1, c.getX(), c.getY() }).ToList(),
                    seen.Select(c => U[c]).ToList()) / seen.Count;
            }
            // the linear function fits the tabular estimates when the goal is
            // in a corner, and much worse when it is in the centre
            Assert.True(residual["corner"] < residual["centre"] / 2,
                residual["corner"] + " vs " + residual["centre"]);
            // the residuals that System.Random gives with this seed; the book fixes no outcome
            Assert.Equal(0.00688078620053221, residual["corner"], 12);
            Assert.Equal(0.04617658580894957, residual["centre"], 12);

            // as in the community answer: the mean absolute errors (tabular,
            // linear) w.r.t. the true utilities, with the features (1, x, y)
            // scaled to [0, 1]
            Random rng = new Random(7);
            Dictionary<string, double[]> errors = new Dictionary<string, double[]>();
            foreach ((string name, int gx, int gy) in new[] { ("corner", 10, 10), ("centre", 5, 5) })
            {
                CellWorld<double> cw = new CellWorld<double>(10, 10, -0.04);
                Cell<double> goal = cw.getCellAt(gx, gy);
                goal.setContent(1.0);
                HashSet<Cell<double>> terminals = new HashSet<Cell<double>> { goal };
                errors[name] = DueErrors(cw, terminals, OptimalPolicy(cw, terminals, 0.999, out _),
                    c => new[] { 1, (c.getX() - 1) / 9.0, (c.getY() - 1) / 9.0 }, rng);
            }
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(rng);
            CellWorld<double> world = cwe.getCellWorld();
            errors["4x3"] = DueErrors(world, new HashSet<Cell<double>> { world.getCellAt(4, 3), world.getCellAt(4, 2) },
                cwe.getPolicyOfFig17_2(), c => new[] { 1, (c.getX() - 1) / 3.0, (c.getY() - 1) / 2.0 }, rng);
            // U is about linear in x and y with the goal in the corner, not in
            // the middle: there the linear estimates are better than the
            // tabular ones and close to them, elsewhere worse
            Assert.True(errors["corner"][1] < errors["corner"][0]);
            Assert.True(errors["centre"][1] > errors["centre"][0]);
            Assert.True(errors["4x3"][1] > errors["4x3"][0]);
            Assert.True(errors["corner"][2] < errors["centre"][2] / 2);
            // the errors that System.Random gives with this seed; they cannot
            // equal those of aima-python, (0.044, 0.020), (0.030, 0.145) and
            // (0.076, 0.117)
            Assert.Equal(0.025843327257733157, errors["corner"][0], 12);
            Assert.Equal(0.017352727694922174, errors["corner"][1], 12);
            Assert.Equal(0.02086142206264032, errors["centre"][0], 12);
            Assert.Equal(0.16438014334210116, errors["centre"][1], 12);
            Assert.Equal(0.041057102088330986, errors["4x3"][0], 12);
            Assert.Equal(0.1251700913555492, errors["4x3"][1], 12);
        }

        // 21-Reinforcement-Learning/ex_10
        [Fact]
        public void Ch21Ex10TrueUtilitiesOfDeterministicWorldsAndTheirLinearFits()
        {
            const double r = -0.04, gamma = 0.9;
            (int, int)[] moves = { (1, 0), (0, 1), (-1, 0), (0, -1) };
            Dictionary<string, double[]> fits = new Dictionary<string, double[]>();
            foreach ((string name, int gx, int gy) in new[] { ("corner", 9, 9), ("centre", 4, 4) })
            {
                List<(int x, int y)> states = new List<(int, int)>();
                for (int x = 0; x < 10; x++)
                {
                    for (int y = 0; y < 10; y++)
                    {
                        states.Add((x, y));
                    }
                }
                // value iteration with deterministic moves, bumping into the
                // walls, and a single +1 terminal
                Dictionary<(int, int), double> U = states.ToDictionary(s => s, s => 0.0);
                for (int k = 0; k < 1000; k++)
                {
                    Dictionary<(int, int), double> u = U;
                    U = states.ToDictionary(s => s, s => s == (gx, gy) ? 1.0 : r + gamma * moves.Max(m =>
                        u[(Math.Min(9, Math.Max(0, s.x + m.Item1)), Math.Min(9, Math.Max(0, s.y + m.Item2)))]));
                }
                // the true utility: the step rewards along the shortest path,
                // then the +1
                Func<(int x, int y), int> d = s => Math.Abs(s.x - gx) + Math.Abs(s.y - gy);
                foreach ((int x, int y) s in states)
                {
                    double expected = Math.Pow(gamma, d(s));
                    for (int t = 0; t < d(s); t++)
                    {
                        expected += Math.Pow(gamma, t) * r;
                    }
                    Assert.Equal(expected, U[s], 9);
                }
                List<double> ys = states.Select(s => U[s]).ToList();
                fits[name] = new[]
                {
                    LeastSquaresResidual(states.Select(s => new double[] { 1, s.x, s.y }).ToList(), ys),
                    // the discounted distance gamma^d to the goal as a feature
                    LeastSquaresResidual(states.Select(s => new double[] { 1, s.x, s.y, Math.Pow(gamma, d(s)) }).ToList(), ys)
                };
            }
            // x and y fit the corner world better than the centre one, and the
            // distance to the goal makes the fit exact in both
            Assert.True(fits["corner"][0] < fits["centre"][0]);
            foreach (double[] fit in fits.Values)
            {
                Assert.True(fit[1] < fit[0] / 10, fit[1] + " vs " + fit[0]);
                Assert.True(fit[1] < 1e-9);
            }
        }

        // the discounted return of the softmax policy theta in the 4x3 world
        // from (1, 1), drawing its random numbers from rs (a fixed sequence
        // makes the value deterministic, as in PEGASUS); also the steps as
        // (state, action index, action probabilities) and the rewards
        private static double Rollout(CellWorld<double> cw, Dictionary<(Cell<double>, int), double> theta,
            double[] rs, List<(Cell<double> s, int k, double[] probs)> steps, List<double> rewards)
        {
            const double gamma = 0.9;
            Cell<double> s = cw.getCellAt(1, 1);
            double g = 0, discount = 1;
            int i = 0;
            for (int t = 0; t < 60; t++)
            {
                g += discount * s.getContent();
                rewards?.Add(s.getContent());
                if ((s.getX() == 4 && s.getY() == 3) || (s.getX() == 4 && s.getY() == 2))
                {
                    break;
                }
                double[] pref = Enumerable.Range(0, 4).Select(a => theta.GetValueOrDefault((s, a))).ToArray();
                double max = pref.Max();
                double[] w = pref.Select(p => Math.Exp(p - max)).ToArray();
                double z = w.Sum();
                double x = rs[i++ % rs.Length] * z;
                int k = 0;
                while (k < 3 && x >= w[k])
                {
                    x -= w[k];
                    k++;
                }
                steps?.Add((s, k, w.Select(v => v / z).ToArray()));
                double y = rs[i++ % rs.Length];
                Cell<double> next = s;
                foreach ((double p, Cell<double> s1) in Outcomes(cw, s, MOVES[k]))
                {
                    next = s1;
                    if (y < p)
                    {
                        break;
                    }
                    y -= p;
                }
                discount *= gamma;
                s = next;
            }
            return g;
        }

        // 21-Reinforcement-Learning/ex_11
        [Fact]
        public void Ch21Ex11ReinforceAndPegasusImproveOnTheUniformPolicy()
        {
            CellWorld<double> cw = CellWorldFactory.createCellWorldForFig17_1();
            List<Cell<double>> cells = cw.getCells().ToList();
            Random random = new Random(11);
            Func<double[]> draws = () => Enumerable.Range(0, 200).Select(j => random.NextDouble()).ToArray();
            List<double[]> scenarios = Enumerable.Range(0, 20).Select(j => draws()).ToList();
            Func<Dictionary<(Cell<double>, int), double>, double> value =
                theta => scenarios.Average(rs => Rollout(cw, theta, rs, null, null));
            double initial = value(new Dictionary<(Cell<double>, int), double>());

            // REINFORCE: theta += alpha G_t grad log pi(a_t | s_t), on fresh
            // episodes
            Dictionary<(Cell<double>, int), double> reinforce = new Dictionary<(Cell<double>, int), double>();
            for (int episode = 0; episode < 200; episode++)
            {
                List<(Cell<double> s, int k, double[] probs)> steps = new List<(Cell<double>, int, double[])>();
                List<double> rewards = new List<double>();
                Rollout(cw, reinforce, draws(), steps, rewards);
                for (int t = 0; t < steps.Count; t++)
                {
                    double G = 0;
                    for (int u = rewards.Count - 1; u >= t; u--)
                    {
                        G = rewards[u] + 0.9 * G;
                    }
                    for (int j = 0; j < 4; j++)
                    {
                        (Cell<double>, int) key = (steps[t].s, j);
                        reinforce[key] = reinforce.GetValueOrDefault(key)
                            + 0.1 * G * ((j == steps[t].k ? 1 : 0) - steps[t].probs[j]);
                    }
                }
            }

            // PEGASUS: hill climbing on the deterministic value of the fixed
            // scenarios
            Dictionary<(Cell<double>, int), double> pegasus = new Dictionary<(Cell<double>, int), double>();
            double best = initial;
            for (int it = 0; it < 150; it++)
            {
                (Cell<double>, int) key = (cells[random.Next(cells.Count)], random.Next(4));
                double old = pegasus.GetValueOrDefault(key);
                pegasus[key] = old + (random.NextDouble() < 0.5 ? 1 : -1);
                double v = value(pegasus);
                if (v > best)
                {
                    best = v;
                }
                else
                {
                    pegasus[key] = old;
                }
            }
            Assert.True(value(reinforce) > initial + 0.1, value(reinforce) + " vs " + initial);
            Assert.True(best > initial + 0.1, best + " vs " + initial);
            // the value of the scenarios is deterministic
            Assert.Equal(best, value(pegasus), 12);
        }

        // the outcome of a game of tic-tac-toe between two players, as the
        // utility for X
        private static double PlayTicTacToe(TicTacToeGame game, Func<TicTacToeState, aima.core.util.XYLocation> x,
            Func<TicTacToeState, aima.core.util.XYLocation> o)
        {
            TicTacToeState state = game.getInitialState();
            while (!game.isTerminal(state))
            {
                state = game.getResult(state, (state.getPlayerToMove() == TicTacToeState.X ? x : o)(state));
            }
            return game.getUtility(state, TicTacToeState.X);
        }

        // 21-Reinforcement-Learning/ex_9
        [Fact]
        public void Ch21Ex9TDSelfPlayLearnsATicTacToeEvaluation()
        {
            const int seed = 9;
            TicTacToeGame game = new TicTacToeGame();
            double[] weights = TDSelfPlay.tdSelfPlay(game, TDSelfPlay.ticTacToeFeatures, new Random(seed),
                episodes: 1500, alpha: 0.02);
            // the centre is worth having
            Assert.True(weights[2] > 0 && 0 > weights[3]);
            // a pair of the player to move wins
            Assert.True(weights[7] < 0 && 0 < weights[4]);
            Func<TicTacToeState, aima.core.util.XYLocation> learned =
                TDSelfPlay.linearEvaluationPlayer(game, weights, TDSelfPlay.ticTacToeFeatures, 2);
            Func<TicTacToeState, aima.core.util.XYLocation> untrained =
                TDSelfPlay.linearEvaluationPlayer(game, new double[weights.Length], TDSelfPlay.ticTacToeFeatures, 2);
            Random random = new Random(seed);
            Func<TicTacToeState, aima.core.util.XYLocation> randomPlayer = s =>
            {
                List<aima.core.util.XYLocation> moves = game.getActions(s);
                return moves[random.Next(moves.Count)];
            };
            // the games won, drawn and lost against the random player as X and
            // as O, out of 100 each
            Func<Func<TicTacToeState, aima.core.util.XYLocation>, int[][]> outcomes = player =>
            {
                List<double> asX = Enumerable.Range(0, 100).Select(i => PlayTicTacToe(game, player, randomPlayer)).ToList();
                List<double> asO = Enumerable.Range(0, 100).Select(i => 1 - PlayTicTacToe(game, randomPlayer, player)).ToList();
                return new[] { asX, asO }.Select(us => new[] { us.Count(u => u == TicTacToeGame.UTILITY_WIN),
                    us.Count(u => u == TicTacToeGame.UTILITY_DRAW), us.Count(u => u == TicTacToeGame.UTILITY_LOSS) }).ToArray();
            };
            int[][] learnedResults = outcomes(learned), untrainedResults = outcomes(untrained);
            (int learnedX, int learnedO) = (learnedResults[0][2], learnedResults[1][2]);
            (int untrainedX, int untrainedO) = (untrainedResults[0][2], untrainedResults[1][2]);
            Assert.Equal(0, learnedX);
            Assert.True(learnedX + learnedO < untrainedX + untrainedO);
            // the weights and the games that System.Random gives with this seed; the book fixes
            // no outcome
            double[] expected = { 0.03334435694588033, 0.09024824525589724, 0.36763698009135853, -0.09593397794290383,
                0.5514228511328255, -0.08140711383819976, 0.06720727833091683, -1.278650908229834 };
            Assert.All(expected.Zip(weights), p => Assert.Equal(p.First, p.Second, 12));
            Assert.Equal(new[] { new[] { 98, 2, 0 }, new[] { 93, 7, 0 } }, learnedResults);
            Assert.Equal(new[] { new[] { 96, 3, 1 }, new[] { 64, 17, 19 } }, untrainedResults);
        }
    }
}
