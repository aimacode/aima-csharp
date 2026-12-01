using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.example;
using aima.core.probability.hmm.exact;
using aima.core.probability.hmm.impl;
using aima.core.probability.kalman;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 15 (Probabilistic Reasoning over
     * Time).
     *
     * @author Donato Meoli
     */
    public class Exercises15Test
    {
        private const double EPS = 1e-9;

        private static AssignmentProposition Is(RandomVariable rv, object value)
        {
            return new AssignmentProposition(rv, value);
        }

        private static void AssertClose(double expected, double actual, double delta = EPS)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        private static List<AssignmentProposition> Umbrella(bool value)
        {
            return new List<AssignmentProposition> { Is(ExampleRV.UMBRELLA_t_RV, value) };
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_2
        [Fact]
        public void Ch15Ex2UmbrellaFixedPoints()
        {
            // filtering with the umbrella every day: the fixed point of
            // p = 0.9 r / (0.9 r + 0.2 (1 - r)), r = 0.7 p + 0.3 (1 - p),
            // i.e. 0.28 p^2 + 0.05 p - 0.27 = 0
            double fixedPoint = (-0.05 + Math.Sqrt(0.05 * 0.05 + 4 * 0.28 * 0.27)) / (2 * 0.28);
            HMMForwardBackward hmm = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
            CategoricalDistribution f = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            double previous = 0.5;
            for (int t = 1; t <= 40; t++)
            {
                f = hmm.forward(f, Umbrella(true));
                double p = f.getValues()[0];
                Assert.True(p > previous || Math.Abs(p - previous) < 1e-12);
                Assert.True(p <= fixedPoint + 1e-12);
                previous = p;
            }
            AssertClose(fixedPoint, previous, 1e-9);

            // prediction from u1, u2 converges to 0.5
            DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            double distance = 1;
            for (int k = 1; k <= 20; k++)
            {
                BayesianNetwork net = unrolling.unroll(2 + k);
                AssignmentProposition[] e =
                {
                    Is(unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, 1), true),
                    Is(unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, 2), true)
                };
                double p = new EliminationAsk().ask(new RandomVariable[] { unrolling.variableAt(ExampleRV.RAIN_t_RV, 2 + k) }, e, net).getValues()[0];
                Assert.True(Math.Abs(p - 0.5) < distance);
                distance = Math.Abs(p - 0.5);
            }
            Assert.True(distance < 1e-6);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_4
        [Fact]
        public void Ch15Ex4MostLikelyStatesAreNotTheMostLikelySequence()
        {
            // states A, B, C: A stays A, B goes to B or C, C stays C, and the
            // only observation carries no information
            RandVar X = new RandVar("X", new ArbitraryTokenDomain("A", "B", "C"));
            Matrix T = new Matrix(new double[][]
            {
                new double[] { 1.0, 0.0, 0.0 },
                new double[] { 0.0, 0.5, 0.5 },
                new double[] { 0.0, 0.0, 1.0 }
            });
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix> { ["o"] = Matrix.identity(3, 3) };
            HMM model = new HMM(X, T, sensor, HMM.columnVector(new double[] { 0.4, 0.6, 0.0 }));
            RandVar O = new RandVar("O", new ArbitraryTokenDomain("o"));
            List<List<AssignmentProposition>> ev = new List<List<AssignmentProposition>>
            {
                new List<AssignmentProposition> { Is(O, "o") },
                new List<AssignmentProposition> { Is(O, "o") }
            };
            List<CategoricalDistribution> smoothed = new HMMForwardBackward(model).forwardBackward(ev,
                new ProbabilityTable(new double[] { 0.4, 0.6, 0.0 }, X));
            int[] argmax = smoothed.Select(d => Array.IndexOf(d.getValues(), d.getValues().Max())).ToArray();
            // the sequence of the most likely states, (A, C), is impossible
            Assert.Equal(new[] { 0, 2 }, argmax);
            Assert.Equal(0.0, T.get(argmax[0], argmax[1]));

            List<object> path = new Viterbi(model).mostLikelySequence(ev, out double[] p);
            int i0 = new[] { "A", "B", "C" }.ToList().IndexOf((string)path[0]);
            int i1 = new[] { "A", "B", "C" }.ToList().IndexOf((string)path[1]);
            double[] x1 = T.transpose().times(model.getPrior()).getRowPackedCopy();
            Assert.True(x1[i0] * T.get(i0, i1) > 0);
            Assert.Equal(new List<object> { "A", "A" }, path);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_5
        [Fact]
        public void Ch15Ex5LikelihoodFromTheUnnormalizedForwardMessage()
        {
            HMM model = (HMM)HMMExampleFactory.getUmbrellaWorldModel();
            bool[] umbrellas = { true, true, false, true };
            // l_1:t+1 = O_t+1 T^T l_1:t, P(e_1:t) = sum of l_1:t
            Matrix l = model.getPrior();
            foreach (bool u in umbrellas)
            {
                l = model.getEvidence(Umbrella(u)).times(model.getTransitionModel().transpose()).times(l);
            }
            double likelihood = l.getRowPackedCopy().Sum();

            // P(e_1:t) as the product of P(e_k | e_1:k-1) on the unrolled
            // network
            DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            double product = 1;
            for (int k = 1; k <= umbrellas.Length; k++)
            {
                BayesianNetwork net = unrolling.unroll(k);
                List<AssignmentProposition> e = new List<AssignmentProposition>();
                for (int j = 1; j < k; j++)
                {
                    e.Add(Is(unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, j), umbrellas[j - 1]));
                }
                double[] pk = new EnumerationAsk().ask(new RandomVariable[] { unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, k) },
                    e.ToArray(), net).getValues();
                product *= umbrellas[k - 1] ? pk[0] : pk[1];
            }
            AssertClose(product, likelihood, 1e-12);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_14
        [Fact]
        public void Ch15Ex14KalmanVarianceFixedPoint()
        {
            foreach (double[] noise in new[] { new[] { 1.0, 1.0 }, new[] { 2.0, 0.5 }, new[] { 0.1, 3.0 }, new[] { 5.0, 5.0 } })
            {
                double sx = noise[0], sz = noise[1];
                KalmanFilter kf = new KalmanFilter(new Matrix(new[] { new[] { 1.0 } }), new Matrix(new[] { new[] { 1.0 } }),
                    new Matrix(new[] { new[] { sx } }), new Matrix(new[] { new[] { sz } }));
                List<double[]> observations = Enumerable.Range(0, 200).Select(i => new[] { (double)(i % 3) }).ToList();
                List<KalmanFilter.Estimate> estimates = kf.filter(
                    new KalmanFilter.Estimate(KalmanFilter.columnVector(0), new Matrix(new[] { new[] { 1.0 } })), observations);
                // s = (s + sx) sz / (s + sx + sz), i.e. s^2 + sx s - sx sz = 0
                double fixedPoint = (-sx + Math.Sqrt(sx * sx + 4 * sx * sz)) / 2;
                Assert.True(fixedPoint > 0);
                AssertClose(fixedPoint, estimates[199].getCovariance().get(0, 0), 1e-9);
            }
        }

        private static readonly RandVar ES_tm1 = new RandVar("EnoughSleep_t-1", new BooleanDomain());
        private static readonly RandVar ES_t = new RandVar("EnoughSleep_t", new BooleanDomain());
        private static readonly RandVar RED_EYES = new RandVar("RedEyes_t", new BooleanDomain());
        private static readonly RandVar SLEEPS = new RandVar("SleepInClass_t", new BooleanDomain());

        // the DBN of the sleep exercise (15-Probabilistic-Reasoning-Over-Time/ex_15)
        private static DynamicBayesianNetwork SleepNetwork()
        {
            BayesNet prior = new BayesNet(new FullCPTNode(ES_tm1, new double[] { 0.7, 0.3 }));
            FiniteNode tm1 = new FullCPTNode(ES_tm1, new double[] { 0.7, 0.3 });
            FiniteNode t = new FullCPTNode(ES_t, new double[] { 0.8, 0.2, 0.3, 0.7 }, tm1);
            new FullCPTNode(RED_EYES, new double[] { 0.2, 0.8, 0.7, 0.3 }, t);
            new FullCPTNode(SLEEPS, new double[] { 0.1, 0.9, 0.3, 0.7 }, t);
            return new DynamicBayesNet(prior, new Dictionary<RandomVariable, RandomVariable> { [ES_tm1] = ES_t },
                new List<RandomVariable> { RED_EYES, SLEEPS }, tm1);
        }

        private static List<AssignmentProposition> Observe(bool redEyes, bool sleeps)
        {
            return new List<AssignmentProposition> { Is(RED_EYES, redEyes), Is(SLEEPS, sleeps) };
        }

        // the single observation of the HMM version, with four values
        private static readonly RandVar OBS = new RandVar("Observation", new ArbitraryTokenDomain("re_sc", "re_nsc", "nre_sc", "nre_nsc"));

        private static HMM SleepHMM()
        {
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>();
            foreach (bool r in new[] { true, false })
            {
                foreach (bool s in new[] { true, false })
                {
                    double pTrue = (r ? 0.2 : 0.8) * (s ? 0.1 : 0.9);
                    double pFalse = (r ? 0.7 : 0.3) * (s ? 0.3 : 0.7);
                    sensor[Symbol(r, s)] = new Matrix(new double[][] { new[] { pTrue, 0.0 }, new[] { 0.0, pFalse } });
                }
            }
            Matrix T = new Matrix(new double[][] { new[] { 0.8, 0.2 }, new[] { 0.3, 0.7 } });
            return new HMM(ES_t, T, sensor, HMM.columnVector(new double[] { 0.7, 0.3 }));
        }

        private static string Symbol(bool redEyes, bool sleeps)
        {
            return (redEyes ? "re" : "nre") + "_" + (sleeps ? "sc" : "nsc");
        }

        private static readonly bool[][] EVIDENCE = { new[] { false, false }, new[] { true, false }, new[] { true, true } };

        // 15-Probabilistic-Reasoning-Over-Time/ex_15
        [Fact]
        public void Ch15Ex15SleepDBNAndHMMAgree()
        {
            SleepDBNAndHMMAgree();
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_16
        [Fact]
        public void Ch15Ex16SleepDBNAndHMMAgree()
        {
            SleepDBNAndHMMAgree();
        }

        private static void SleepDBNAndHMMAgree()
        {
            DBNUnrolling unrolling = new DBNUnrolling(SleepNetwork());
            HMMForwardBackward hmm = new HMMForwardBackward(SleepHMM());
            CategoricalDistribution f = new ProbabilityTable(new double[] { 0.7, 0.3 }, ES_t);
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>>();
            foreach (bool[] e in EVIDENCE)
            {
                evidence.Add(Observe(e[0], e[1]));
                f = hmm.forward(f, new List<AssignmentProposition> { Is(OBS, Symbol(e[0], e[1])) });
                AssertClose(f.getValues()[0], unrolling.filter(evidence, ES_t, new EliminationAsk()).getValues()[0]);
            }
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_17
        [Fact]
        public void Ch15Ex17SleepFilteringAndSmoothing()
        {
            DBNUnrolling unrolling = new DBNUnrolling(SleepNetwork());
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>>();
            double[] filtered = new double[3];
            for (int t = 1; t <= 3; t++)
            {
                evidence.Add(Observe(EVIDENCE[t - 1][0], EVIDENCE[t - 1][1]));
                filtered[t - 1] = unrolling.filter(evidence, ES_t, new EnumerationAsk()).getValues()[0];
                AssertClose(filtered[t - 1], unrolling.filter(evidence, ES_t, new EliminationAsk()).getValues()[0]);
            }
            // smoothing by querying the earlier slices of the network
            // unrolled for three steps
            BayesianNetwork net = unrolling.unroll(3);
            List<AssignmentProposition> all = new List<AssignmentProposition>();
            for (int t = 1; t <= 3; t++)
            {
                all.Add(Is(unrolling.variableAt(RED_EYES, t), EVIDENCE[t - 1][0]));
                all.Add(Is(unrolling.variableAt(SLEEPS, t), EVIDENCE[t - 1][1]));
            }
            double[] smoothed = new double[3];
            for (int t = 1; t <= 3; t++)
            {
                RandomVariable[] X = { unrolling.variableAt(ES_t, t) };
                smoothed[t - 1] = new EnumerationAsk().ask(X, all.ToArray(), net).getValues()[0];
                AssertClose(smoothed[t - 1], new EliminationAsk().ask(X, all.ToArray(), net).getValues()[0]);
            }
            AssertClose(filtered[2], smoothed[2]);
            // and smoothing agrees with forward-backward on the HMM version
            List<List<AssignmentProposition>> symbols = EVIDENCE
                .Select(e => new List<AssignmentProposition> { Is(OBS, Symbol(e[0], e[1])) }).ToList();
            List<CategoricalDistribution> fb = new HMMForwardBackward(SleepHMM()).forwardBackward(symbols,
                new ProbabilityTable(new double[] { 0.7, 0.3 }, ES_t));
            for (int t = 0; t < 3; t++)
            {
                AssertClose(fb[t].getValues()[0], smoothed[t]);
            }
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_18
        [Fact]
        public void Ch15Ex18SleepFilteringConverges()
        {
            // the one-step filtering map with red eyes and sleeping in class
            Func<double, double> step = p =>
            {
                double predicted = 0.8 * p + 0.3 * (1 - p);
                double yes = predicted * 0.2 * 0.1, no = (1 - predicted) * 0.7 * 0.3;
                return yes / (yes + no);
            };
            double fixedPoint = 0.7;
            for (int i = 0; i < 1000; i++)
            {
                fixedPoint = step(fixedPoint);
            }
            AssertClose(fixedPoint, step(fixedPoint), 1e-15);

            DBNUnrolling unrolling = new DBNUnrolling(SleepNetwork());
            List<List<AssignmentProposition>> evidence = new List<List<AssignmentProposition>>();
            double previousDistance = double.PositiveInfinity;
            for (int t = 1; t <= 12; t++)
            {
                evidence.Add(Observe(true, true));
                double p = unrolling.filter(evidence, ES_t, new EliminationAsk()).getValues()[0];
                double distance = Math.Abs(p - fixedPoint);
                Assert.True(distance <= previousDistance + 1e-15);
                previousDistance = distance;
            }
            Assert.True(previousDistance < 1e-6);
            Assert.True(fixedPoint > 0);
        }
    }
}
