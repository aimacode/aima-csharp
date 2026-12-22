using System;
using System.Collections.Generic;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.domain;
using aima.core.probability.bayes.approx;
using aima.core.probability.bayes.impl;
using aima.core.probability.example;
using aima.core.probability.hmm.exact;
using aima.core.probability.hmm.impl;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class TemporalInferenceTest
    {
        private const double DELTA_THRESHOLD = 1e-3;

        private static void AssertClose(double[] expected, double[] actual, double delta)
        {
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.InRange(actual[i], expected[i] - delta, expected[i] + delta);
            }
        }

        private static List<AssignmentProposition> Umbrella(bool value)
        {
            return new List<AssignmentProposition> { new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, value) };
        }

        [Fact]
        public void ForwardStepOnTheUmbrellaWorld()
        {
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            // Day 0, no observations, only the prior beliefs P(R_0) = <0.5, 0.5>
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            // Day 1, the umbrella appears: <0.818, 0.182>
            CategoricalDistribution f1 = uw.forward(prior, Umbrella(true));
            AssertClose(new double[] { 0.818, 0.182 }, f1.getValues(), DELTA_THRESHOLD);
            // Day 2, the umbrella appears again: <0.883, 0.117>
            CategoricalDistribution f2 = uw.forward(f1, Umbrella(true));
            AssertClose(new double[] { 0.883, 0.117 }, f2.getValues(), DELTA_THRESHOLD);
        }

        [Fact]
        public void BackwardStepOnTheUmbrellaWorld()
        {
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution b_kp2t = new ProbabilityTable(new double[] { 1.0, 1.0 }, ExampleRV.RAIN_t_RV);
            CategoricalDistribution b1 = uw.backward(b_kp2t, Umbrella(true));
            AssertClose(new double[] { 0.69, 0.41 }, b1.getValues(), DELTA_THRESHOLD);
        }

        [Fact]
        public void LikelihoodOnTheUmbrellaWorld()
        {
            // [Figure 14.2] the umbrella world, with the prior <0.5, 0.5> of Rain_0
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            Assert.Equal(1.0, uw.likelihood(new List<List<AssignmentProposition>>()), 12);
            Assert.Equal(0.55, uw.likelihood(new List<List<AssignmentProposition>> { Umbrella(true) }), 12);
            // the unnormalized message after day 1 is <0.45, 0.1>, its
            // prediction <0.345, 0.205>, and the umbrella of day 2 weights it
            // to <0.3105, 0.041>
            Assert.Equal(0.3515, uw.likelihood(new List<List<AssignmentProposition>> { Umbrella(true), Umbrella(true) }), 12);
            // the likelihoods of all the evidence sequences of a given length
            // sum to 1, and each is the sum over the hidden sequences of the
            // joint probability
            for (int t = 1; t <= 4; t++)
            {
                double total = 0;
                for (int mask = 0; mask < 1 << t; mask++)
                {
                    List<List<AssignmentProposition>> ev = new List<List<AssignmentProposition>>();
                    for (int i = 0; i < t; i++)
                    {
                        ev.Add(Umbrella((mask & (1 << i)) != 0));
                    }
                    total += uw.likelihood(ev);
                }
                Assert.Equal(1.0, total, 12);
            }
            double[,] transition = { { 0.7, 0.3 }, { 0.3, 0.7 } };
            double[] sensorTrue = { 0.9, 0.2 };
            bool[] umbrellas = { true, true, false, true };
            double joint = 0;
            for (int x = 0; x < 1 << (umbrellas.Length + 1); x++)
            {
                double p = 0.5;
                for (int i = 0; i < umbrellas.Length; i++)
                {
                    int from = (x >> i) & 1, to = (x >> (i + 1)) & 1;
                    p *= transition[from, to] * (umbrellas[i] ? sensorTrue[to] : 1 - sensorTrue[to]);
                }
                joint += p;
            }
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>>();
            foreach (bool u in umbrellas)
            {
                evidence.Add(Umbrella(u));
            }
            Assert.Equal(joint, uw.likelihood(evidence), 12);
        }

        [Fact]
        public void ForwardBackwardOnTheUmbrellaWorld()
        {
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>> { Umbrella(true) };

            List<CategoricalDistribution> smoothed = uw.forwardBackward(evidence, prior);
            Assert.Single(smoothed);
            AssertClose(new double[] { 0.818, 0.182 }, smoothed[0].getValues(), DELTA_THRESHOLD);

            evidence.Add(Umbrella(true));
            smoothed = uw.forwardBackward(evidence, prior);
            Assert.Equal(2, smoothed.Count);
            AssertClose(new double[] { 0.883, 0.117 }, smoothed[0].getValues(), DELTA_THRESHOLD);
            AssertClose(new double[] { 0.883, 0.117 }, smoothed[1].getValues(), DELTA_THRESHOLD);

            evidence.Add(Umbrella(false));
            smoothed = uw.forwardBackward(evidence, prior);
            Assert.Equal(3, smoothed.Count);
            AssertClose(new double[] { 0.861, 0.138 }, smoothed[0].getValues(), DELTA_THRESHOLD);
            AssertClose(new double[] { 0.799, 0.201 }, smoothed[1].getValues(), DELTA_THRESHOLD);
            AssertClose(new double[] { 0.190, 0.810 }, smoothed[2].getValues(), DELTA_THRESHOLD);
        }

        [Fact]
        public void FixedLagSmoothingWithLag1OnTheUmbrellaWorld()
        {
            FixedLagSmoothing uw = new FixedLagSmoothing(HMMExampleFactory.getUmbrellaWorldModel(), 1);
            Assert.Null(uw.fixedLagSmoothing(Umbrella(true)));
            // Day 1 smoothed with 2 days of evidence
            CategoricalDistribution smoothed = uw.fixedLagSmoothing(Umbrella(true));
            Assert.NotNull(smoothed);
            AssertClose(new double[] { 0.883, 0.117 }, smoothed.getValues(), DELTA_THRESHOLD);
            // Day 2 smoothed with 3 days of evidence
            smoothed = uw.fixedLagSmoothing(Umbrella(false));
            Assert.NotNull(smoothed);
            AssertClose(new double[] { 0.799, 0.201 }, smoothed.getValues(), DELTA_THRESHOLD);
        }

        [Fact]
        public void FixedLagSmoothingWithLag2OnTheUmbrellaWorld()
        {
            FixedLagSmoothing uw = new FixedLagSmoothing(HMMExampleFactory.getUmbrellaWorldModel(), 2);
            Assert.Null(uw.fixedLagSmoothing(Umbrella(true)));
            Assert.Null(uw.fixedLagSmoothing(Umbrella(true)));
            CategoricalDistribution smoothed = uw.fixedLagSmoothing(Umbrella(false));
            Assert.NotNull(smoothed);
            AssertClose(new double[] { 0.861, 0.138 }, smoothed.getValues(), DELTA_THRESHOLD);
        }

        [Fact]
        public void FixedLagSmoothingAgreesWithForwardBackwardOnALongSequence()
        {
            // the estimate of day t - d given days 1..t is the smoothed
            // estimate of forward-backward on the first t days
            bool[] umbrella = { true, false, true, true, false, false, true, false };
            int d = 2;
            HMMForwardBackward fb = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            FixedLagSmoothing fls = new FixedLagSmoothing(HMMExampleFactory.getUmbrellaWorldModel(), d);
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>>();
            for (int t = 1; t <= umbrella.Length; t++)
            {
                evidence.Add(Umbrella(umbrella[t - 1]));
                CategoricalDistribution smoothed = fls.fixedLagSmoothing(Umbrella(umbrella[t - 1]));
                if (t <= d)
                {
                    Assert.Null(smoothed);
                }
                else
                {
                    double[] expected = fb.forwardBackward(evidence, prior)[t - d - 1].getValues();
                    AssertClose(expected, smoothed.getValues(), 1e-9);
                }
            }
        }

        [Fact]
        public void ParticleFilteringWithAMockRandomizer()
        {
            // the example of Figure 14.18 of the 4th edition (15.18 of the 3rd)
            MockRandomizer mr = new MockRandomizer(new double[]
            {
                // Prior Sample:
                // 8 with Rain_t-1=true from prior distribution
                0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5,
                // 2 with Rain_t-1=false from prior distribution
                0.6, 0.6,
                // (a) Propagate 6 samples Rain_t=true
                0.7, 0.7, 0.7, 0.7, 0.7, 0.7,
                // 4 samples Rain_t=false
                0.71, 0.71, 0.31, 0.31,
                // (b) Weight should be for first 6 samples:
                // Rain_t-1=true, Rain_t=true, Umbrella_t=false = 0.1
                // Next 2 samples:
                // Rain_t-1=true, Rain_t=false, Umbrella_t=false= 0.8
                // Final 2 samples:
                // Rain_t-1=false, Rain_t=false, Umbrella_t=false = 0.8
                // gives W[] = [0.1, 0.1, 0.1, 0.1, 0.1, 0.1, 0.8, 0.8, 0.8, 0.8]
                // normalized = [0.026, ...., 0.211, ....] is approx. 0.156 = true
                // the remainder is false
                // (c) Resample 2 Rain_t=true, 8 Rain_t=false
                0.15, 0.15, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2,
                //
                // Next Sample:
                // (a) Propagate 1 samples Rain_t=true
                0.7,
                // 9 samples Rain_t=false
                0.71, 0.31, 0.31, 0.31, 0.31, 0.31, 0.31, 0.31, 0.31,
                // (c) resample 1 Rain_t=true, 9 Rain_t=false
                0.0001, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2
            });
            int N = 10;
            ParticleFiltering pf = new ParticleFiltering(N, DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork(), mr);
            AssignmentProposition[] e = new AssignmentProposition[] { new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, false) };

            AssignmentProposition[][] S = pf.particleFiltering(e);
            Assert.Equal(N, S.Length);
            for (int i = 0; i < N; i++)
            {
                Assert.Single(S[i]);
                Assert.Equal(ExampleRV.RAIN_t_RV, S[i][0].getTermVariable());
                Assert.Equal(i < 2, S[i][0].getValue());
            }

            // the next step, which with these numbers gives 1 Rain_t=true
            S = pf.particleFiltering(e);
            Assert.Equal(N, S.Length);
            for (int i = 0; i < N; i++)
            {
                Assert.Single(S[i]);
                Assert.Equal(ExampleRV.RAIN_t_RV, S[i][0].getTermVariable());
                Assert.Equal(i < 1, S[i][0].getValue());
            }
        }

        [Fact]
        public void ParticleFilteringConvergesToTheFilteredDistribution()
        {
            // with many particles, the fraction of samples with Rain_t = true
            // approaches P(R_t | u_1:t) computed by FORWARD
            int N = 10000;
            ParticleFiltering pf = new ParticleFiltering(N, DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork(),
                new CSharpRandomizer(new Random(11)));
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution f = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            foreach (bool u in new bool[] { true, true, false })
            {
                AssignmentProposition[][] S = pf.particleFiltering(new AssignmentProposition[] { new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, u) });
                f = uw.forward(f, Umbrella(u));
                int rain = 0;
                foreach (AssignmentProposition[] sample in S)
                {
                    if ((bool)sample[0].getValue())
                    {
                        rain++;
                    }
                }
                Assert.InRange((double)rain / N, f.getValues()[0] - 0.03, f.getValues()[0] + 0.03);
            }
        }

        // The hidden Markov model of the umbrella world (section 14.3)

        [Fact]
        public void HMMOfTheUmbrellaWorld()
        {
            HMM umbrella = (HMM)HMMExampleFactory.getUmbrellaWorldModel();
            Assert.Same(ExampleRV.RAIN_t_RV, umbrella.getStateVariable());
            Matrix T = umbrella.getTransitionModel();
            Assert.Equal(0.7, T.get(0, 0), 9);
            Assert.Equal(0.3, T.get(0, 1), 9);
            Assert.Equal(new[] { 0.5, 0.5 }, umbrella.getPrior().getRowPackedCopy());
            // the diagonal sensor matrix O_t of the umbrella appearing
            Matrix O = umbrella.getEvidence(Umbrella(true));
            Assert.Equal(new[] { 0.9, 0.0, 0.0, 0.2 }, O.getRowPackedCopy());
            Assert.Equal(new[] { 0.1, 0.0, 0.0, 0.8 }, umbrella.getEvidence(Umbrella(false)).getRowPackedCopy());
            // the forward message of day 1 in matrix form, f = alpha O T^T f_0
            Matrix f1 = umbrella.normalize(O.times(T.transpose()).times(umbrella.getPrior()));
            AssertClose(new double[] { 0.818, 0.182 }, f1.getRowPackedCopy(), DELTA_THRESHOLD);
            AssertClose(new double[] { 0.818, 0.182 }, umbrella.convert(f1).getValues(), DELTA_THRESHOLD);
            Assert.Equal(new[] { 1.0, 1.0 }, umbrella.createUnitMessage().getRowPackedCopy());
            // the matrices must fit the state variable
            Assert.Throws<ArgumentException>(() => new HMM(ExampleRV.RAIN_t_RV,
                new Matrix(new[] { new[] { 1.0 } }), umbrella.getSensorModel(), umbrella.getPrior()));
            Assert.Throws<ArgumentException>(() => umbrella.getEvidence(new List<AssignmentProposition>()));
        }

        // The dynamic Bayesian network of the umbrella world (section 14.5)

        [Fact]
        public void DynamicBayesNetOfTheUmbrellaWorld()
        {
            DynamicBayesNet dbn = (DynamicBayesNet)DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork();
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_tm1_RV }, dbn.getX_0());
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_t_RV }, dbn.getX_1());
            Assert.Equal(new List<RandomVariable> { ExampleRV.UMBRELLA_t_RV }, dbn.getE_1());
            Assert.Same(ExampleRV.RAIN_t_RV, dbn.getX_0_to_X_1()[ExampleRV.RAIN_tm1_RV]);
            Assert.Same(ExampleRV.RAIN_tm1_RV, dbn.getX_1_to_X_0()[ExampleRV.RAIN_t_RV]);
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_t_RV }, dbn.getX_1_VariablesInTopologicalOrder());
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_tm1_RV, ExampleRV.RAIN_t_RV, ExampleRV.UMBRELLA_t_RV },
                dbn.getVariablesInTopologicalOrder());
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_tm1_RV },
                dbn.getPriorNetwork().getVariablesInTopologicalOrder());
            // the transition model P(R_t | R_t-1) and the sensor model P(U_t | R_t)
            Assert.Equal(0.7, dbn.getNode(ExampleRV.RAIN_t_RV).getCPD().getValue(true, true), 9);
            Assert.Equal(0.3, dbn.getNode(ExampleRV.RAIN_t_RV).getCPD().getValue(false, true), 9);
            Assert.Equal(0.2, dbn.getNode(ExampleRV.UMBRELLA_t_RV).getCPD().getValue(false, true), 9);

            // the nodes must be those of X_0, X_1 and E_1
            FiniteNode rain_tm1 = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            FiniteNode rain_t = new FullCPTNode(ExampleRV.RAIN_t_RV, new double[] { 0.7, 0.3, 0.3, 0.7 }, rain_tm1);
            new FullCPTNode(ExampleRV.UMBRELLA_t_RV, new double[] { 0.9, 0.1, 0.2, 0.8 }, rain_t);
            var X_0_to_X_1 = new Dictionary<RandomVariable, RandomVariable> { [ExampleRV.RAIN_tm1_RV] = ExampleRV.RAIN_t_RV };
            Assert.Throws<ArgumentException>(() => new DynamicBayesNet(
                new BayesNet(new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 })),
                X_0_to_X_1, new List<RandomVariable>(), rain_tm1));
        }

        [Fact]
        public void ForwardBackwardWithoutEvidence()
        {
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            Assert.Empty(uw.forwardBackward(new List<List<AssignmentProposition>>(), prior));
        }

        [Fact]
        public void FixedLagSmoothingWithLag0IsFiltering()
        {
            FixedLagSmoothing fls = new FixedLagSmoothing(HMMExampleFactory.getUmbrellaWorldModel(), 0);
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution f = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            foreach (bool u in new[] { true, true, false, true })
            {
                f = uw.forward(f, Umbrella(u));
                CategoricalDistribution smoothed = fls.fixedLagSmoothing(Umbrella(u));
                Assert.NotNull(smoothed);
                AssertClose(f.getValues(), smoothed.getValues(), 1e-9);
            }
        }

        [Fact]
        public void ParticleFilteringWithASingleParticle()
        {
            ParticleFiltering pf = new ParticleFiltering(1, DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork(),
                new CSharpRandomizer(new Random(12)));
            AssignmentProposition[][] S = pf.particleFiltering(new AssignmentProposition[] { new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, true) });
            Assert.Single(S);
            Assert.Single(S[0]);
            Assert.Equal(ExampleRV.RAIN_t_RV, S[0][0].getTermVariable());
        }

        [Fact]
        public void NormalizingAProbabilityTable()
        {
            // all zeros are left as they are, a table that sums to one too,
            // and a single entry becomes 1
            ProbabilityTable zeros = new ProbabilityTable(new double[] { 0.0, 0.0 }, ExampleRV.RAIN_t_RV);
            Assert.Equal(new[] { 0.0, 0.0 }, zeros.normalize().getValues());
            ProbabilityTable one = new ProbabilityTable(new double[] { 0.25, 0.75 }, ExampleRV.RAIN_t_RV);
            Assert.Equal(new[] { 0.25, 0.75 }, one.normalize().getValues());
            ProbabilityTable certain = new ProbabilityTable(new double[] { 0.0, 3.0 }, ExampleRV.RAIN_t_RV);
            Assert.Equal(new[] { 0.0, 1.0 }, certain.normalize().getValues());
        }
            [Fact]
        public void HMMSampleAndMixture()
        {
            RandVar AB = new RandVar("AB", new ArbitraryTokenDomain("A", "B"));
            Dictionary<object, Matrix> xy = new Dictionary<object, Matrix>
            {
                ["x"] = new Matrix(new[] { new[] { 1.0, 0.0 }, new[] { 0.0, 0.0 } }),
                ["y"] = new Matrix(new[] { new[] { 0.0, 0.0 }, new[] { 0.0, 1.0 } })
            };
            HMM hmm = new HMM(AB, new Matrix(new[] { new[] { 0.0, 1.0 }, new[] { 1.0, 0.0 } }), xy,
                HMM.columnVector(new[] { 1.0, 0.0 }));
            hmm.sample(4, new Random(0), null, out List<object> states, out List<object> evidence);
            Assert.Equal(new List<object> { "B", "A", "B", "A" }, states);
            Assert.Equal(new List<object> { "y", "x", "y", "x" }, evidence);
            // zero steps
            hmm.sample(0, new Random(0), null, out states, out evidence);
            Assert.Empty(states);
            Assert.Empty(evidence);
            RandVar C = new RandVar("C", new ArbitraryTokenDomain("C"));
            HMM other = new HMM(C, new Matrix(new[] { new[] { 1.0 } }),
                new Dictionary<object, Matrix> { ["z"] = new Matrix(new[] { new[] { 1.0 } }) },
                HMM.columnVector(new[] { 1.0 }));
            HMM mix = HMM.mixture(new List<HMM> { hmm, other }, new[] { 0.25, 0.75 });
            Assert.Equal(new List<object> { (0, (object)"A"), (0, (object)"B"), (1, (object)"C") },
                new List<object>(mix.getStates()));
            Assert.Equal(new[] { 0.25, 0.0, 0.75 }, mix.getPrior().getRowPackedCopy());
            double[][] T = { new[] { 0.0, 1.0, 0.0 }, new[] { 1.0, 0.0, 0.0 }, new[] { 0.0, 0.0, 1.0 } };
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    Assert.Equal(T[i][j], mix.getTransitionModel().get(i, j));
                    // a symbol of one model has likelihood 0 in the states of the other
                    Assert.Equal(i == j && i == 2 ? 1.0 : 0.0, mix.getSensorModel()["z"].get(i, j));
                }
            }
            // the filtered mass of each block is the posterior of its model
            Matrix f = new HMMForwardBackward(mix).forward(mix.getPrior(), mix.getSensorModel()["y"]);
            Assert.Equal(1.0, f.get(1, 0), 12);
        }

        [Fact]
        public void MazeRobotHMMModels()
        {
            string[] maze = { "#####", "#...#", "#.#.#", "#####" };
            HMM walk = MazeRobotHMM.create(maze, 0.1);
            Assert.Equal(new List<object> { (1, 1), (1, 2), (1, 3), (2, 1), (2, 3) }, new List<object>(walk.getStates()));
            Matrix T = walk.getTransitionModel();
            for (int i = 0; i < 5; i++)
            {
                double row = 0, likelihoods = 0;
                for (int j = 0; j < 5; j++)
                {
                    row += T.get(i, j);
                }
                foreach (Matrix O in walk.getSensorModel().Values)
                {
                    likelihoods += O.get(i, i);
                }
                Assert.Equal(1.0, row, 12);
                Assert.Equal(1.0, likelihoods, 12);
            }
            // (1, 2) has two free neighbours
            Assert.Equal(0.5, T.get(1, 0), 12);
            // (2, 1) has walls south, west and east (bits 1, 2, 3): that reading is right on all four bits
            Assert.Equal(14, MazeRobotHMM.walls(maze, (2, 1)));
            Assert.Equal(Math.Pow(0.9, 4), walk.getSensorModel()[14].get(3, 3), 12);
            HMM southeast = MazeRobotHMM.create(maze, 0.1, MazeRobotHMM.Policy.Southeast, 1.0);
            Assert.Equal(1.0, southeast.getTransitionModel().get(0, 1) + southeast.getTransitionModel().get(0, 3), 12);
            // only east is south or east of (1, 2)
            Assert.Equal(1.0, southeast.getTransitionModel().get(1, 2), 12);
            HMM bump = MazeRobotHMM.create(maze, 0.1, MazeRobotHMM.Policy.Bump);
            IList<object> states = bump.getStates();
            Assert.Equal(20, states.Count);
            Assert.Equal(1.0, bump.getTransitionModel().get(states.IndexOf(((1, 2), 'E')), states.IndexOf(((1, 3), 'E'))));
            // blocked going east in (1, 3): west or south at random
            Assert.Equal(0.5, bump.getTransitionModel().get(states.IndexOf(((1, 3), 'E')), states.IndexOf(((2, 3), 'S'))), 12);
            // an isolated cell keeps the robot where it is
            HMM alone = MazeRobotHMM.create(new[] { "###", "#.#", "###" }, 0.1);
            Assert.Equal(1.0, alone.getTransitionModel().get(0, 0));
        }

        [Fact]
        public void ForwardBackwardOnASingleObservationIsFiltering()
        {
            // with t = 1 the backward message is the unit vector
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            foreach (bool u in new[] { true, false })
            {
                List<CategoricalDistribution> smoothed = uw.forwardBackward(
                    new List<List<AssignmentProposition>> { Umbrella(u) }, prior);
                Assert.Single(smoothed);
                AssertClose(uw.forward(prior, Umbrella(u)).getValues(), smoothed[0].getValues(), 1e-12);
            }
        }

        [Fact]
        public void ForwardBackwardFromACertainPrior()
        {
            // P(R_0) = <1, 0>: P(R_1) = <0.7, 0.3>, and the umbrella gives
            // alpha <0.9 * 0.7, 0.2 * 0.3> = <0.63, 0.06> / 0.69
            HMMForwardBackward uw = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution prior = new ProbabilityTable(new double[] { 1.0, 0.0 }, ExampleRV.RAIN_t_RV);
            List<CategoricalDistribution> smoothed = uw.forwardBackward(
                new List<List<AssignmentProposition>> { Umbrella(true) }, prior);
            AssertClose(new double[] { 0.63 / 0.69, 0.06 / 0.69 }, smoothed[0].getValues(), 1e-12);
        }

        [Fact]
        public void ParticleFilteringWithASensorThatNeverErrs()
        {
            // the umbrella appears if and only if it rains: the particles
            // without rain get weight 0 and are never resampled
            FiniteNode prior = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            FiniteNode rain_tm1 = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            FiniteNode rain_t = new FullCPTNode(ExampleRV.RAIN_t_RV, new double[] { 0.7, 0.3, 0.3, 0.7 }, rain_tm1);
            new FullCPTNode(ExampleRV.UMBRELLA_t_RV, new double[] { 1.0, 0.0, 0.0, 1.0 }, rain_t);
            DynamicBayesNet dbn = new DynamicBayesNet(new BayesNet(prior),
                new Dictionary<RandomVariable, RandomVariable> { [ExampleRV.RAIN_tm1_RV] = ExampleRV.RAIN_t_RV },
                new List<RandomVariable> { ExampleRV.UMBRELLA_t_RV }, rain_tm1);
            ParticleFiltering pf = new ParticleFiltering(50, dbn, new CSharpRandomizer(new Random(13)));
            foreach (bool u in new[] { true, false, true })
            {
                AssignmentProposition[][] S = pf.particleFiltering(new AssignmentProposition[]
                {
                    new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, u)
                });
                Assert.Equal(50, S.Length);
                Assert.All(S, sample => Assert.Equal(u, sample[0].getValue()));
            }
        }

        [Fact]
        public void DistributionsOfASingleValueAndOfNoVariable()
        {
            // a variable with a single value is certain
            RandomVariable only = new RandVar("Only", new ArbitraryTokenDomain("only"));
            Assert.Equal(new[] { 1.0 }, new ProbabilityTable(new double[] { 0.3 }, only).normalize().getValues());
            // a table over no variable holds a single number
            ProbabilityTable constant = new ProbabilityTable(new double[] { 0.4 });
            Assert.Equal(1, constant.size());
            Assert.Equal(new[] { 1.0 }, constant.normalize().getValues());
            // and a table needs a value for each assignment
            Assert.Throws<ArgumentException>(() => new ProbabilityTable(new double[0], ExampleRV.RAIN_t_RV));
        }

        [Fact]
        public void DynamicBayesNetOfASingleStateVariableWithoutEvidence()
        {
            FiniteNode prior = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            FiniteNode rain_tm1 = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            new FullCPTNode(ExampleRV.RAIN_t_RV, new double[] { 0.7, 0.3, 0.3, 0.7 }, rain_tm1);
            DynamicBayesNet dbn = new DynamicBayesNet(new BayesNet(prior),
                new Dictionary<RandomVariable, RandomVariable> { [ExampleRV.RAIN_tm1_RV] = ExampleRV.RAIN_t_RV },
                new List<RandomVariable>(), rain_tm1);
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_tm1_RV }, dbn.getX_0());
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_t_RV }, dbn.getX_1());
            Assert.Empty(dbn.getE_1());
            Assert.Equal(new List<RandomVariable> { ExampleRV.RAIN_tm1_RV, ExampleRV.RAIN_t_RV },
                dbn.getVariablesInTopologicalOrder());
        }
    }
}
