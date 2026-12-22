using System;
using System.Collections.Generic;
using aima.core.environment.cellworld;
using aima.core.probability.example;
using aima.core.probability.mdp;
using aima.core.probability.mdp.impl;
using aima.core.probability.mdp.search;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class MarkovDecisionProcessTest
    {
        private const double DELTA_THRESHOLD = 1e-3;

        private readonly CellWorld<double> cw;
        private readonly MarkovDecisionProcess<Cell<double>, CellWorldAction> mdp;

        public MarkovDecisionProcessTest()
        {
            cw = CellWorldFactory.createCellWorldForFig17_1();
            mdp = MDPFactory.createMDPForFigure17_3(cw);
        }

        private static void AssertClose(double expected, double actual, double delta)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        [Fact]
        public void CellWorldOfFigure17_1()
        {
            Assert.Equal(11, cw.getCells().Count);
            Assert.Null(cw.getCellAt(2, 2));
            Assert.Null(cw.getCellAt(5, 1));
            // bumping into the obstacle or a wall leaves the agent in place
            Assert.Same(cw.getCellAt(2, 1), cw.result(cw.getCellAt(2, 1), CellWorldAction.Up));
            Assert.Same(cw.getCellAt(1, 1), cw.result(cw.getCellAt(1, 1), CellWorldAction.Left));
            Assert.Same(cw.getCellAt(1, 2), cw.result(cw.getCellAt(1, 1), CellWorldAction.Up));
        }

        [Fact]
        public void Actions()
        {
            // all actions can be performed in each cell except the terminal
            // states
            foreach (Cell<double> s in cw.getCells())
            {
                if (4 == s.getX() && (3 == s.getY() || 2 == s.getY()))
                {
                    Assert.Empty(mdp.actions(s));
                }
                else
                {
                    Assert.Equal(5, mdp.actions(s).Count);
                }
            }
        }

        [Fact]
        public void TransitionModel()
        {
            Cell<double> c11 = cw.getCellAt(1, 1);
            AssertClose(0.8, mdp.transitionProbability(cw.getCellAt(1, 2), c11, CellWorldAction.Up), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(1, 1), c11, CellWorldAction.Up), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(2, 1), c11, CellWorldAction.Up), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(1, 3), c11, CellWorldAction.Up), DELTA_THRESHOLD);

            AssertClose(0.9, mdp.transitionProbability(cw.getCellAt(1, 1), c11, CellWorldAction.Down), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(2, 1), c11, CellWorldAction.Down), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(3, 1), c11, CellWorldAction.Down), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(1, 2), c11, CellWorldAction.Down), DELTA_THRESHOLD);

            AssertClose(0.9, mdp.transitionProbability(cw.getCellAt(1, 1), c11, CellWorldAction.Left), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(2, 1), c11, CellWorldAction.Left), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(3, 1), c11, CellWorldAction.Left), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(1, 2), c11, CellWorldAction.Left), DELTA_THRESHOLD);

            AssertClose(0.8, mdp.transitionProbability(cw.getCellAt(2, 1), c11, CellWorldAction.Right), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(1, 1), c11, CellWorldAction.Right), DELTA_THRESHOLD);
            AssertClose(0.1, mdp.transitionProbability(cw.getCellAt(1, 2), c11, CellWorldAction.Right), DELTA_THRESHOLD);
            AssertClose(0.0, mdp.transitionProbability(cw.getCellAt(1, 3), c11, CellWorldAction.Right), DELTA_THRESHOLD);
        }

        [Fact]
        public void RewardFunction()
        {
            foreach (Cell<double> s in cw.getCells())
            {
                if (4 == s.getX() && 3 == s.getY())
                {
                    AssertClose(1.0, mdp.reward(s), DELTA_THRESHOLD);
                }
                else if (4 == s.getX() && 2 == s.getY())
                {
                    AssertClose(-1.0, mdp.reward(s), DELTA_THRESHOLD);
                }
                else
                {
                    AssertClose(-0.04, mdp.reward(s), DELTA_THRESHOLD);
                }
            }
        }

        [Fact]
        public void ValueIterationForFigure17_3()
        {
            ValueIteration<Cell<double>, CellWorldAction> vi = new ValueIteration<Cell<double>, CellWorldAction>(1.0);
            Dictionary<Cell<double>, double> U = vi.valueIteration(mdp, 0.0001);

            AssertClose(0.705, U.GetValueOrDefault(cw.getCellAt(1, 1)), DELTA_THRESHOLD);
            AssertClose(0.762, U.GetValueOrDefault(cw.getCellAt(1, 2)), DELTA_THRESHOLD);
            AssertClose(0.812, U.GetValueOrDefault(cw.getCellAt(1, 3)), DELTA_THRESHOLD);

            AssertClose(0.655, U.GetValueOrDefault(cw.getCellAt(2, 1)), DELTA_THRESHOLD);
            AssertClose(0.868, U.GetValueOrDefault(cw.getCellAt(2, 3)), DELTA_THRESHOLD);

            AssertClose(0.611, U.GetValueOrDefault(cw.getCellAt(3, 1)), DELTA_THRESHOLD);
            AssertClose(0.660, U.GetValueOrDefault(cw.getCellAt(3, 2)), DELTA_THRESHOLD);
            AssertClose(0.918, U.GetValueOrDefault(cw.getCellAt(3, 3)), DELTA_THRESHOLD);

            AssertClose(0.388, U.GetValueOrDefault(cw.getCellAt(4, 1)), DELTA_THRESHOLD);
            AssertClose(-1.0, U.GetValueOrDefault(cw.getCellAt(4, 2)), DELTA_THRESHOLD);
            AssertClose(1.0, U.GetValueOrDefault(cw.getCellAt(4, 3)), DELTA_THRESHOLD);
        }

        [Fact]
        public void ValueIterationWithADiscount()
        {
            // with gamma < 1 the error bound holds: the utilities of two
            // runs with epsilon 1e-3 and 1e-8 differ by about 1e-3 at most
            ValueIteration<Cell<double>, CellWorldAction> vi = new ValueIteration<Cell<double>, CellWorldAction>(0.9);
            Dictionary<Cell<double>, double> coarse = vi.valueIteration(mdp, 1e-3);
            Dictionary<Cell<double>, double> fine = vi.valueIteration(mdp, 1e-8);
            foreach (Cell<double> s in cw.getCells())
            {
                AssertClose(fine.GetValueOrDefault(s), coarse.GetValueOrDefault(s), 2e-3);
            }
        }

        [Fact]
        public void ValueIterationSequence()
        {
            ValueIteration<Cell<double>, CellWorldAction> vi = new ValueIteration<Cell<double>, CellWorldAction>(0.9);
            List<Dictionary<Cell<double>, double>> V = vi.valueIterationSequence(mdp, 3);
            Assert.Equal(4, V.Count);
            Assert.All(cw.getCells(), s => Assert.Equal(0.0, V[0][s]));
            // V_1 is the reward of each state, and V_2(3,3) = -0.04 + 0.9 (0.8
            // * 1 - 0.1 * 0.04 - 0.1 * 0.04)
            Assert.All(cw.getCells(), s => Assert.Equal(mdp.reward(s), V[1][s]));
            AssertClose(-0.04 + 0.9 * (0.8 - 0.008), V[2][cw.getCellAt(3, 3)], 1e-12);
            // with the default reward the sequence tends to the result of
            // valueIteration
            Dictionary<Cell<double>, double> U = vi.valueIteration(mdp, 1e-9);
            Dictionary<Cell<double>, double> V300 = vi.valueIterationSequence(mdp, 300)[300];
            Assert.All(cw.getCells(), s => AssertClose(U[s], V300[s], 1e-6));

            // [Figure 17.3] the utilities of the 4 x 3 world for gamma = 1,
            // with the rewards on the transitions: -0.04 for each step and +1
            // or -1 for the one into a terminal state
            Cell<double>[] terminals = { cw.getCellAt(4, 3), cw.getCellAt(4, 2) };
            Func<Cell<double>, CellWorldAction, Cell<double>, double> reward = (s, a, s1) =>
                mdp.reward(s) + (Array.IndexOf(terminals, s1) >= 0 ? mdp.reward(s1) : 0);
            Dictionary<Cell<double>, double> W = new ValueIteration<Cell<double>, CellWorldAction>(1.0)
                .valueIterationSequence(mdp, 200, reward)[200];
            Assert.Equal(0.0, W[cw.getCellAt(4, 3)]);
            Assert.Equal(0.0, W[cw.getCellAt(4, 2)]);
            double[,] expected =
            {
                { 1, 3, 0.812 }, { 2, 3, 0.868 }, { 3, 3, 0.918 },
                { 1, 2, 0.762 }, { 3, 2, 0.660 },
                { 1, 1, 0.705 }, { 2, 1, 0.655 }, { 3, 1, 0.611 }, { 4, 1, 0.388 }
            };
            for (int i = 0; i < expected.GetLength(0); i++)
            {
                Assert.Equal(expected[i, 2], Math.Round(W[cw.getCellAt((int)expected[i, 0], (int)expected[i, 1])], 3));
            }
        }

        [Fact]
        public void PolicyIterationForFigure17_2()
        {
            // Figure 17.2 (a), from any initial policy
            for (int seed = 0; seed < 3; seed++)
            {
                PolicyIteration<Cell<double>, CellWorldAction> pi = new PolicyIteration<Cell<double>, CellWorldAction>(
                    new ModifiedPolicyEvaluation<Cell<double>, CellWorldAction>(50, 1.0), new Random(seed));
                Policy<Cell<double>, CellWorldAction> policy = pi.policyIteration(mdp);

                Assert.Equal(CellWorldAction.Up, policy.action(cw.getCellAt(1, 1)));
                Assert.Equal(CellWorldAction.Up, policy.action(cw.getCellAt(1, 2)));
                Assert.Equal(CellWorldAction.Right, policy.action(cw.getCellAt(1, 3)));

                Assert.Equal(CellWorldAction.Left, policy.action(cw.getCellAt(2, 1)));
                Assert.Equal(CellWorldAction.Right, policy.action(cw.getCellAt(2, 3)));

                Assert.Equal(CellWorldAction.Left, policy.action(cw.getCellAt(3, 1)));
                Assert.Equal(CellWorldAction.Up, policy.action(cw.getCellAt(3, 2)));
                Assert.Equal(CellWorldAction.Right, policy.action(cw.getCellAt(3, 3)));

                Assert.Equal(CellWorldAction.Left, policy.action(cw.getCellAt(4, 1)));
                Assert.Null(policy.action(cw.getCellAt(4, 2)));
                Assert.Null(policy.action(cw.getCellAt(4, 3)));
            }
        }

        // the two-state problem of the aima-python tests: action 2 keeps the
        // state and senses it, actions 0 and 1 pay off in state 0 and state 1
        private static POMDP<string, string> TwoStatePOMDP()
        {
            return new POMDP<string, string>(
                new string[] { "0", "1", "2" },
                new double[][,]
                {
                    new double[,] { { 0.65, 0.35 }, { 0.65, 0.35 } },
                    new double[,] { { 0.65, 0.35 }, { 0.65, 0.35 } },
                    new double[,] { { 1.0, 0.0 }, { 0.0, 1.0 } }
                },
                new double[][,]
                {
                    new double[,] { { 0.5, 0.5 }, { 0.5, 0.5 } },
                    new double[,] { { 0.5, 0.5 }, { 0.5, 0.5 } },
                    new double[,] { { 0.8, 0.2 }, { 0.3, 0.7 } }
                },
                new double[][] { new double[] { 5, -10 }, new double[] { -20, 5 }, new double[] { -1, -1 } },
                new string[] { "0", "1" }, 0.95);
        }

        // the Bellman update of the utility U on the belief state b
        private static double Bellman(POMDP<string, string> pomdp, Dictionary<string, List<double[]>> U, double[] b)
        {
            int n = b.Length;
            double best = double.NegativeInfinity;
            for (int i = 0; i < pomdp.actions().Count; i++)
            {
                double[,] T = pomdp.getTransitionModel(i), E = pomdp.getSensorModel(i);
                double[] R = pomdp.getReward(i);
                double[] predicted = new double[n];
                double value = 0;
                for (int s = 0; s < n; s++)
                {
                    value += R[s] * b[s];
                    for (int s1 = 0; s1 < n; s1++)
                    {
                        predicted[s1] += T[s, s1] * b[s];
                    }
                }
                for (int o = 0; o < E.GetLength(1); o++)
                {
                    double p_o = 0;
                    double[] posterior = new double[n];
                    for (int s1 = 0; s1 < n; s1++)
                    {
                        posterior[s1] = predicted[s1] * E[s1, o];
                        p_o += posterior[s1];
                    }
                    if (p_o > 0)
                    {
                        for (int s1 = 0; s1 < n; s1++)
                        {
                            posterior[s1] /= p_o;
                        }
                        value += pomdp.getDiscount() * p_o * POMDPValueIteration<string, string>.utility(U, posterior);
                    }
                }
                best = Math.Max(best, value);
            }
            return best;
        }

        [Fact]
        public void POMDPValueIterationIsAFixedPointOfTheBellmanUpdate()
        {
            POMDP<string, string> pomdp = TwoStatePOMDP();
            double epsilon = 0.1;
            Dictionary<string, List<double[]>> U = new POMDPValueIteration<string, string>().pomdpValueIteration(pomdp, epsilon);
            foreach (KeyValuePair<string, List<double[]>> plans in U)
            {
                Assert.Contains(plans.Key, new string[] { "0", "1", "2" });
                Assert.All(plans.Value, alpha => Assert.Equal(2, alpha.Length));
            }
            foreach (double[] b in new double[][] { new double[] { 1.0, 0.0 }, new double[] { 0.5, 0.5 }, new double[] { 0.0, 1.0 },
                new double[] { 0.3, 0.7 }, new double[] { 0.77, 0.23 } })
            {
                AssertClose(Bellman(pomdp, U, b), POMDPValueIteration<string, string>.utility(U, b), epsilon);
            }
            // knowing the state is worth more than not knowing it
            double uncertain = POMDPValueIteration<string, string>.utility(U, new double[] { 0.5, 0.5 });
            Assert.True(POMDPValueIteration<string, string>.utility(U, new double[] { 1.0, 0.0 }) > uncertain);
            Assert.True(POMDPValueIteration<string, string>.utility(U, new double[] { 0.0, 1.0 }) > uncertain);
        }

        [Fact]
        public void POMDPValueIterationWithAPerfectSensor()
        {
            // the utilities of the corners of the belief simplex are those of
            // the MDP: staying in state 2 earns 1 per step, U(2) = 1 / (1 -
            // 0.9) = 10, and U(1) = 0.9 * U(2) = 9
            POMDP<string, string> pomdp = new POMDP<string, string>(
                new string[] { "stay", "switch" },
                new double[][,] { new double[,] { { 1.0, 0.0 }, { 0.0, 1.0 } }, new double[,] { { 0.0, 1.0 }, { 1.0, 0.0 } } },
                new double[][,] { new double[,] { { 1.0, 0.0 }, { 0.0, 1.0 } }, new double[,] { { 1.0, 0.0 }, { 0.0, 1.0 } } },
                new double[][] { new double[] { 0.0, 1.0 }, new double[] { 0.0, 1.0 } },
                new string[] { "1", "2" }, 0.9);
            double epsilon = 0.01;
            Dictionary<string, List<double[]>> U = new POMDPValueIteration<string, string>().pomdpValueIteration(pomdp, epsilon);
            AssertClose(10.0, POMDPValueIteration<string, string>.utility(U, new double[] { 0.0, 1.0 }), epsilon);
            AssertClose(9.0, POMDPValueIteration<string, string>.utility(U, new double[] { 1.0, 0.0 }), epsilon);
            // from the uniform belief: stay once (reward 0.5), then the state
            // is known
            AssertClose(0.5 + 0.9 * (0.5 * 10.0 + 0.5 * 9.0), POMDPValueIteration<string, string>.utility(U, new double[] { 0.5, 0.5 }), epsilon);
        }

        [Fact]
        public void POMDPValueIterationWithThreeStates()
        {
            // three states in a row, a perfect sensor, and actions that move
            // left or right; staying in the right state earns 1 per step
            double[,] left = { { 1, 0, 0 }, { 1, 0, 0 }, { 0, 1, 0 } };
            double[,] right = { { 0, 1, 0 }, { 0, 0, 1 }, { 0, 0, 1 } };
            double[,] sensor = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            double[] reward = { 0, 0, 1 };
            POMDP<string, string> pomdp = new POMDP<string, string>(new string[] { "left", "right" },
                new double[][,] { left, right }, new double[][,] { sensor, sensor }, new double[][] { reward, reward },
                new string[] { "a", "b", "c" }, 0.5);
            double epsilon = 0.001;
            Dictionary<string, List<double[]>> U = new POMDPValueIteration<string, string>(20).pomdpValueIteration(pomdp, epsilon);
            // U(c) = 1 / (1 - 0.5) = 2, U(b) = 0.5 * 2 = 1, U(a) = 0.5 * 1
            AssertClose(2.0, POMDPValueIteration<string, string>.utility(U, new double[] { 0, 0, 1 }), 0.01);
            AssertClose(1.0, POMDPValueIteration<string, string>.utility(U, new double[] { 0, 1, 0 }), 0.01);
            AssertClose(0.5, POMDPValueIteration<string, string>.utility(U, new double[] { 1, 0, 0 }), 0.01);
            Assert.Equal(231, POMDPValueIteration<string, string>.beliefGrid(3, 20).Count);
        }

        // An MDP built from its functions: from A, Go reaches the terminal state
        // B (reward 1) with probability 0.9 and stays in A otherwise, Stay stays

        [Fact]
        public void MDPOfTwoStates()
        {
            var states = new HashSet<String> { "A", "B" };
            var mdp = new MDP<String, String>(states, "A",
                s => s == "A" ? new HashSet<String> { "Go", "Stay" } : new HashSet<String>(),
                (sDelta, s, a) =>
                {
                    if (s != "A")
                    {
                        return 0.0;
                    }
                    if (a == "Go")
                    {
                        return sDelta == "B" ? 0.9 : 0.1;
                    }
                    return sDelta == "A" ? 1.0 : 0.0;
                },
                s => s == "B" ? 1.0 : 0.0);
            Assert.Same(states, mdp.states());
            Assert.Equal("A", mdp.getInitialState());
            Assert.Equal(new HashSet<String> { "Go", "Stay" }, mdp.actions("A"));
            Assert.Empty(mdp.actions("B"));
            Assert.Equal(0.9, mdp.transitionProbability("B", "A", "Go"), 9);
            Assert.Equal(0.1, mdp.transitionProbability("A", "A", "Go"), 9);
            Assert.Equal(0.0, mdp.transitionProbability("B", "A", "Stay"), 9);
            Assert.Equal(1.0, mdp.reward("B"), 9);
            // U(B) = 1 and U(A) = 0.9 (0.9 U(B) + 0.1 U(A)), so U(A) = 0.81 / 0.91
            Dictionary<String, double> U = new ValueIteration<String, String>(0.9).valueIteration(mdp, 1e-6);
            AssertClose(1.0, U["B"], 1e-4);
            AssertClose(0.81 / 0.91, U["A"], 1e-4);
        }

        [Fact]
        public void EdgeCases()
        {
            // the discount must be in (0, 1]
            Assert.Throws<ArgumentException>(() => new ValueIteration<String, String>(0));
            Assert.Throws<ArgumentException>(() => new ValueIteration<String, String>(1.1));
            Assert.Throws<ArgumentException>(() => new ModifiedPolicyEvaluation<String, String>(10, 0));

            // a single terminal state: its utility is its reward, and the
            // policy has no action for it
            var terminal = new MDP<String, String>(new HashSet<String> { "T" }, "T", s => new HashSet<String>(),
                (sDelta, s, a) => 0.0, s => 2.5);
            AssertClose(2.5, new ValueIteration<String, String>(0.9).valueIteration(terminal, 1e-6)["T"], 1e-9);
            Policy<String, String> policy = new PolicyIteration<String, String>(
                new ModifiedPolicyEvaluation<String, String>(10, 0.9), new Random(1)).policyIteration(terminal);
            Assert.Null(policy.action("T"));

            // a single state that loops forever: U = R / (1 - gamma)
            var loop = new MDP<String, String>(new HashSet<String> { "S" }, "S", s => new HashSet<String> { "Stay" },
                (sDelta, s, a) => 1.0, s => 1.0);
            AssertClose(2.0, new ValueIteration<String, String>(0.5).valueIteration(loop, 1e-9)["S"], 1e-6);
            // zero evaluation steps leave the utilities as they are
            var U = new Dictionary<String, double> { ["S"] = 7.0 };
            Assert.Equal(7.0, new ModifiedPolicyEvaluation<String, String>(0, 0.5).evaluate(
                new Dictionary<String, String> { ["S"] = "Stay" }, U, loop)["S"]);
            // and policy iteration from a given policy that is already optimal
            Assert.Equal("Stay", new PolicyIteration<String, String>(new ModifiedPolicyEvaluation<String, String>(20, 0.5))
                .policyIteration(loop, new Dictionary<String, String> { ["S"] = "Stay" }).action("S"));
        }

        // the MDP of two states of MDPOfTwoStates, with the reward of B given
        private static MDP<String, String> twoStates(double rewardOfB)
        {
            return new MDP<String, String>(new HashSet<String> { "A", "B" }, "A",
                s => s == "A" ? new HashSet<String> { "Go", "Stay" } : new HashSet<String>(),
                (sDelta, s, a) =>
                {
                    if (s != "A")
                    {
                        return 0.0;
                    }
                    if (a == "Go")
                    {
                        return sDelta == "B" ? 0.9 : 0.1;
                    }
                    return sDelta == "A" ? 1.0 : 0.0;
                },
                s => s == "B" ? rewardOfB : 0.0);
        }

        [Fact]
        public void ValueIterationWithoutRewards()
        {
            // no reward anywhere: every utility is 0
            Dictionary<String, double> U = new ValueIteration<String, String>(0.9).valueIteration(twoStates(0.0), 1e-6);
            Assert.Equal(0.0, U["A"]);
            Assert.Equal(0.0, U["B"]);
            CellWorld<double> flat = new CellWorld<double>(4, 3, 0.0);
            flat.removeCell(2, 2);
            var flatMdp = MDPFactory.createMDPForFigure17_3(flat);
            Dictionary<Cell<double>, double> cells = new ValueIteration<Cell<double>, CellWorldAction>(1.0).valueIteration(flatMdp, 1e-6);
            Assert.All(cells.Values, u => Assert.Equal(0.0, u));
        }

        [Fact]
        public void TheCellWorldWithoutAStepCost()
        {
            // R(s) = 0 off the terminal states: the utilities are discounted
            // chances of reaching +1, between -1 and 1, and higher near it
            CellWorld<double> world = new CellWorld<double>(4, 3, 0.0);
            world.removeCell(2, 2);
            world.getCellAt(4, 3).setContent(1.0);
            world.getCellAt(4, 2).setContent(-1.0);
            var free = MDPFactory.createMDPForFigure17_3(world);
            Assert.Equal(0.0, free.reward(world.getCellAt(1, 1)));
            Dictionary<Cell<double>, double> U = new ValueIteration<Cell<double>, CellWorldAction>(0.9).valueIteration(free, 1e-6);
            Assert.Equal(1.0, U[world.getCellAt(4, 3)], 9);
            Assert.Equal(-1.0, U[world.getCellAt(4, 2)], 9);
            Assert.True(U[world.getCellAt(3, 3)] > U[world.getCellAt(1, 1)]);
            Assert.True(U[world.getCellAt(1, 1)] > 0);
            Assert.All(U.Values, u => Assert.InRange(u, -1.0, 1.0));
        }

        [Fact]
        public void PolicyIterationKeepsThePolicyOnTies()
        {
            // two actions that both stay in S are worth the same: a policy is
            // changed only for a strictly better action, so it is kept
            var loop = new MDP<String, String>(new HashSet<String> { "S" }, "S", s => new HashSet<String> { "Stay", "Wait" },
                (sDelta, s, a) => 1.0, s => 1.0);
            var pi = new PolicyIteration<String, String>(new ModifiedPolicyEvaluation<String, String>(20, 0.5));
            Assert.Equal("Wait", pi.policyIteration(loop, new Dictionary<String, String> { ["S"] = "Wait" }).action("S"));
            Assert.Equal("Stay", pi.policyIteration(loop, new Dictionary<String, String> { ["S"] = "Stay" }).action("S"));
        }

        [Fact]
        public void PolicyEvaluationOfATerminalStateAndOfAnEmptyPolicy()
        {
            MDP<String, String> mdp = twoStates(1.0);
            var U0 = new Dictionary<String, double> { ["A"] = 0.0, ["B"] = 0.0 };
            // the terminal B has no action in the policy: U(B) = R(B)
            Dictionary<String, double> U = new ModifiedPolicyEvaluation<String, String>(1, 0.9).evaluate(
                new Dictionary<String, String> { ["A"] = "Go" }, U0, mdp);
            Assert.Equal(1.0, U["B"], 9);
            Assert.Equal(0.0, U["A"], 9);
            // with an empty policy no state looks ahead: U = R
            U = new ModifiedPolicyEvaluation<String, String>(5, 0.9).evaluate(new Dictionary<String, String>(), U0, mdp);
            Assert.Equal(0.0, U["A"], 9);
            Assert.Equal(1.0, U["B"], 9);
        }

        [Fact]
        public void POMDPValueIterationOfASingleStateAndAction()
        {
            // the plan of always taking the only action is worth R / (1 - gamma)
            var pomdp = new POMDP<string, string>(new string[] { "only" },
                new double[][,] { new double[,] { { 1.0 } } }, new double[][,] { new double[,] { { 1.0 } } },
                new double[][] { new double[] { 3.0 } }, new string[] { "s" }, 0.5);
            Dictionary<string, List<double[]>> U = new POMDPValueIteration<string, string>().pomdpValueIteration(pomdp, 1e-6);
            Assert.Equal(new[] { "only" }, U.Keys);
            Assert.InRange(POMDPValueIteration<string, string>.utility(U, new double[] { 1.0 }), 6.0 - 1e-5, 6.0 + 1e-5);
        }
    }
}
