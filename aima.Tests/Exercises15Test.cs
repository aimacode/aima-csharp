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
            // as in the community answer: the filtered values, the fixed point and the forecasts
            CategoricalDistribution g = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
            var filtered = new List<double>();
            for (int t = 1; t <= 3; t++)
            {
                g = hmm.forward(g, Umbrella(true));
                filtered.Add(Math.Round(g.getValues()[0], 3));
            }
            Assert.Equal(new List<double> { 0.818, 0.883, 0.895 }, filtered);
            Assert.Equal(0.8967, Math.Round(fixedPoint, 4));
            AssertClose((-0.05 + Math.Sqrt(0.3049)) / 0.56, fixedPoint);
            double[] two = hmm.forward(hmm.forward(new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV),
                Umbrella(true)), Umbrella(true)).getValues();
            Assert.Equal(0.8834, Math.Round(two[0], 4));
            double rain = two[0];
            var forecast = new List<double>();
            for (int k = 1; k <= 20; k++)
            {
                rain = 0.7 * rain + 0.3 * (1 - rain);
                forecast.Add(rain);
                AssertClose(0.5 + 0.38336 * Math.Pow(0.4, k), rain, 1e-5);
            }
            Assert.Equal(new[] { 0.6533, 0.5613, 0.5245, 0.5098, 0.5039, 0.5016, 0.5006, 0.5003 },
                forecast.Take(8).Select(v => Math.Round(v, 4)));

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

            // the chain of the community answer: from S to A (0.4), staying there, or to B
            // (0.6), which then splits evenly between C and D; the sensor tells nothing
            RandVar Y = new RandVar("Y", new ArbitraryTokenDomain("S", "A", "B", "C", "D"));
            Matrix chain = new Matrix(new double[][]
            {
                new double[] { 0, 0.4, 0.6, 0, 0 }, new double[] { 0, 1, 0, 0, 0 }, new double[] { 0, 0, 0, 0.5, 0.5 },
                new double[] { 0, 0, 0, 1, 0 }, new double[] { 0, 0, 0, 0, 1 }
            });
            HMM answer = new HMM(Y, chain, new Dictionary<object, Matrix> { ["o"] = Matrix.identity(5, 5) },
                HMM.columnVector(new double[] { 1, 0, 0, 0, 0 }));
            List<CategoricalDistribution> answerSmoothed = new HMMForwardBackward(answer).forwardBackward(ev,
                new ProbabilityTable(new double[] { 1, 0, 0, 0, 0 }, Y));
            // as in the community answer
            Assert.Equal(new[] { 0, 0.4, 0.6, 0, 0 }, answerSmoothed[0].getValues().Select(v => Math.Round(v, 9)));
            Assert.Equal(new[] { 0, 0.4, 0, 0.3, 0.3 }, answerSmoothed[1].getValues().Select(v => Math.Round(v, 9)));
            // the most likely states, B then A, make an impossible sequence, while the
            // most likely sequence is A, A
            Assert.Equal(new[] { 2, 1 }, answerSmoothed.Select(d => Array.IndexOf(d.getValues(), d.getValues().Max())));
            Assert.Equal(0.0, chain.get(2, 1));
            Assert.Equal(new List<object> { "A", "A" }, new Viterbi(answer).mostLikelySequence(ev, out double[] _));
            AssertClose(0.4, chain.get(0, 1) * chain.get(1, 1));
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
            // as in the community answer: L(u1) = 0.55, L(u1, u2) = 0.3515
            var likelihoods = new List<double>();
            Matrix m = model.getPrior();
            for (int k = 0; k < 2; k++)
            {
                m = model.getEvidence(Umbrella(true)).times(model.getTransitionModel().transpose()).times(m);
                likelihoods.Add(m.getRowPackedCopy().Sum());
            }
            AssertClose(0.55, likelihoods[0], 1e-12);
            AssertClose(0.3515, likelihoods[1], 1e-12);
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
            // as in the community answer: sigma_t^2 from sigma_0^2 = 1 at t = 1, 2, 3, 5,
            // 10, and the limit
            var table = new (double, double, double[])[]
            {
                (1, 1, new[] { 0.667, 0.625, 0.619, 0.618, 0.618, 0.618 }), (4, 1, new[] { 0.833, 0.829, 0.828, 0.828, 0.828, 0.828 }),
                (1, 4, new[] { 1.333, 1.474, 1.528, 1.557, 1.562, 1.562 }), (0.01, 1, new[] { 0.502, 0.339, 0.259, 0.181, 0.120, 0.095 }),
                (1, 0.01, new[] { 0.00995, 0.00990, 0.00990, 0.00990, 0.00990, 0.00990 })
            };
            foreach (var (sx, sz, row) in table)
            {
                KalmanFilter kf = new KalmanFilter(new Matrix(new[] { new[] { 1.0 } }), new Matrix(new[] { new[] { 1.0 } }),
                    new Matrix(new[] { new[] { sx } }), new Matrix(new[] { new[] { sz } }));
                List<KalmanFilter.Estimate> estimates = kf.filter(new KalmanFilter.Estimate(KalmanFilter.columnVector(0),
                    new Matrix(new[] { new[] { 1.0 } })), Enumerable.Range(0, 10).Select(i => new[] { 0.0 }).ToList());
                double fixedPoint = (-sx + Math.Sqrt(sx * sx + 4 * sx * sz)) / 2;
                int digits = sz < 0.1 ? 5 : 3;
                Assert.Equal(row, new[] { 0, 1, 2, 4, 9 }.Select(t => estimates[t].getCovariance().get(0, 0)).Concat(new[] { fixedPoint })
                    .Select(v => Math.Round(v, digits)));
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

        private static HMM SleepHMM(double esGivenNotEs = 0.3)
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
            Matrix T = new Matrix(new double[][] { new[] { 0.8, 0.2 }, new[] { esGivenNotEs, 1 - esGivenNotEs } });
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
            // as in the community answer: symbols (red, class) = TT, TF, FT, FF
            SleepMatrices(SleepHMM(), new[] { 0.8, 0.2, 0.3, 0.7 });
        }

        private static void SleepMatrices(HMM hmm, double[] transition)
        {
            Assert.Equal(transition, hmm.getTransitionModel().getRowPackedCopy().Select(v => Math.Round(v, 9)));
            double[][] sensor = { new[] { 0.02, 0.18, 0.08, 0.72 }, new[] { 0.21, 0.49, 0.09, 0.21 } };
            string[] symbols = { Symbol(true, true), Symbol(true, false), Symbol(false, true), Symbol(false, false) };
            for (int s = 0; s < 2; s++)
            {
                for (int k = 0; k < 4; k++)
                {
                    AssertClose(sensor[s][k], hmm.getSensorModel()[symbols[k]].get(s, s));
                }
            }
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_16
        [Fact]
        public void Ch15Ex16SleepDBNAndHMMAgree()
        {
            SleepDBNAndHMMAgree();
            // as in the community answer, with P(es_t | ~es_t-1) = 0.2
            SleepMatrices(SleepHMM(0.2), new[] { 0.8, 0.2, 0.2, 0.8 });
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
            // as in the community answer
            Assert.Equal(new[] { 0.8643, 0.5010, 0.1045 }, filtered.Select(v => Math.Round(v, 4)));
            Assert.Equal(new[] { 0.7277, 0.2757, 0.1045 }, smoothed.Select(v => Math.Round(v, 4)));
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
            // as in the community answer: the filtered values from P(es_0) = 0.7, and the
            // fixed point
            var values = new List<double>();
            List<List<AssignmentProposition>> every = new List<List<AssignmentProposition>>();
            for (int t = 1; t <= 4; t++)
            {
                every.Add(Observe(true, true));
                values.Add(Math.Round(unrolling.filter(every, ES_t, new EliminationAsk()).getValues()[0], 4));
            }
            Assert.Equal(new List<double> { 0.1503, 0.0541, 0.0442, 0.0433 }, values);
            Assert.Equal(0.0432, Math.Round(fixedPoint, 4));
            AssertClose((0.143 - Math.Sqrt(0.018169)) / 0.19, fixedPoint);
        }

        private static HMM TwoStateHMM(double[][] transition, double sensorTrue0, double sensorTrue1, double[] prior)
        {
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>
            {
                [true] = new Matrix(new double[][] { new[] { sensorTrue0, 0.0 }, new[] { 0.0, sensorTrue1 } }),
                [false] = new Matrix(new double[][] { new[] { 1 - sensorTrue0, 0.0 }, new[] { 0.0, 1 - sensorTrue1 } })
            };
            return new HMM(ExampleRV.RAIN_t_RV, new Matrix(transition), sensor, HMM.columnVector(prior));
        }

        // the space-efficient smoother: the forward message at the start of
        // the segment and the backward message at its end, the segment split
        // in halves recursively; maxDepth records the depth of the recursion
        private static void DivideSmooth(HMMForwardBackward fb, List<Matrix> O, int lo, int hi, Matrix f, Matrix b,
            double[][] smoothed, int depth, ref int maxDepth)
        {
            maxDepth = Math.Max(maxDepth, depth);
            if (hi - lo == 1)
            {
                smoothed[lo] = Util.normalize(fb.forward(f, O[lo]).arrayTimes(b).getRowPackedCopy());
                return;
            }
            int mid = (lo + hi) / 2;
            Matrix fm = f;
            for (int k = lo; k < mid; k++)
            {
                fm = fb.forward(fm, O[k]);
            }
            Matrix bm = b;
            for (int k = hi - 1; k >= mid; k--)
            {
                bm = fb.backward(bm, O[k]);
            }
            DivideSmooth(fb, O, lo, mid, f, bm, smoothed, depth + 1, ref maxDepth);
            DivideSmooth(fb, O, mid, hi, fm, b, smoothed, depth + 1, ref maxDepth);
        }

        // P(X_k | e_1:t) for every k by summing over all the state sequences
        private static double[][] BruteSmoothing(HMM hmm, List<Matrix> O)
        {
            int t = O.Count, n = hmm.getPrior().getRowDimension();
            double[][] sums = new double[t][];
            for (int k = 0; k < t; k++)
            {
                sums[k] = new double[n];
            }
            int[] xs = new int[t];
            void Rec(int k, double p)
            {
                if (k == t)
                {
                    for (int i = 0; i < t; i++)
                    {
                        sums[i][xs[i]] += p;
                    }
                    return;
                }
                for (int x = 0; x < n; x++)
                {
                    double step = 0;
                    if (k == 0)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            step += hmm.getPrior().get(i, 0) * hmm.getTransitionModel().get(i, x);
                        }
                    }
                    else
                    {
                        step = hmm.getTransitionModel().get(xs[k - 1], x);
                    }
                    xs[k] = x;
                    Rec(k + 1, p * step * O[k].get(x, x));
                }
            }
            Rec(0, 1);
            return sums.Select(s => Util.normalize(s)).ToArray();
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_3
        [Fact]
        public void Ch15Ex3DivideAndConquerSmoother()
        {
            Random random = new Random(15);
            HMM[] models =
            {
                (HMM)HMMExampleFactory.getUmbrellaWorldModel(),
                TwoStateHMM(new double[][] { new[] { 0.9, 0.1 }, new[] { 0.4, 0.6 } }, 0.75, 0.3, new[] { 0.3, 0.7 })
            };
            foreach (HMM hmm in models)
            {
                HMMForwardBackward fb = new HMMForwardBackward(hmm);
                for (int trial = 0; trial < 5; trial++)
                {
                    int t = 2 + 3 * trial;
                    List<List<AssignmentProposition>> ev = new List<List<AssignmentProposition>>();
                    for (int k = 0; k < t; k++)
                    {
                        ev.Add(Umbrella(random.NextDouble() < 0.5));
                    }
                    List<Matrix> O = ev.Select(e => hmm.getEvidence(e)).ToList();
                    double[][] smoothed = new double[t][];
                    int maxDepth = 0;
                    DivideSmooth(fb, O, 0, t, hmm.getPrior(), hmm.createUnitMessage(), smoothed, 0, ref maxDepth);
                    // the recursion keeps O(log t) messages
                    Assert.True(maxDepth <= (int)Math.Ceiling(Math.Log(t, 2)));
                    List<CategoricalDistribution> sv = fb.forwardBackward(ev, hmm.convert(hmm.getPrior()));
                    double[][] brute = BruteSmoothing(hmm, O);
                    for (int k = 0; k < t; k++)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            AssertClose(sv[k].getValues()[i], smoothed[k][i], 1e-12);
                            AssertClose(brute[k][i], smoothed[k][i], 1e-12);
                        }
                    }
                }
            }
        }

        private static readonly string[] MAZE = { "#######", "#.....#", "#.#.#.#", "#.....#", "#######" };

        private static readonly int[][] MOVES = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };

        // the robot of the maze: it moves to a random free neighbour, and its
        // four wall sensors are each wrong with probability epsilon; the
        // percept is the number of the 4-bit reading
        private static HMM MazeHMM(double epsilon, out List<int[]> cells, out int[] trueSymbol)
        {
            cells = new List<int[]>();
            for (int r = 0; r < MAZE.Length; r++)
            {
                for (int c = 0; c < MAZE[r].Length; c++)
                {
                    if (MAZE[r][c] == '.')
                    {
                        cells.Add(new[] { r, c });
                    }
                }
            }
            int n = cells.Count;
            List<int[]> free = cells;
            int IndexOf(int r, int c) => free.FindIndex(x => x[0] == r && x[1] == c);
            double[][] T = new double[n][];
            trueSymbol = new int[n];
            for (int i = 0; i < n; i++)
            {
                T[i] = new double[n];
                int r = cells[i][0], c = cells[i][1];
                List<int> neighbours = MOVES.Where(d => MAZE[r + d[0]][c + d[1]] == '.')
                    .Select(d => IndexOf(r + d[0], c + d[1])).ToList();
                foreach (int j in neighbours)
                {
                    T[i][j] = 1.0 / neighbours.Count;
                }
                for (int d = 0; d < 4; d++)
                {
                    if (MAZE[r + MOVES[d][0]][c + MOVES[d][1]] == '#')
                    {
                        trueSymbol[i] |= 1 << d;
                    }
                }
            }
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>();
            for (int symbol = 0; symbol < 16; symbol++)
            {
                double[][] O = new double[n][];
                for (int i = 0; i < n; i++)
                {
                    O[i] = new double[n];
                    int wrong = 0;
                    for (int d = 0; d < 4; d++)
                    {
                        if (((symbol >> d) & 1) != ((trueSymbol[i] >> d) & 1))
                        {
                            wrong++;
                        }
                    }
                    O[i][i] = Math.Pow(epsilon, wrong) * Math.Pow(1 - epsilon, 4 - wrong);
                }
                sensor[symbol] = new Matrix(O);
            }
            RandVar location = new RandVar("Location", new FiniteIntegerDomain(Enumerable.Range(0, n).ToArray()));
            return new HMM(location, new Matrix(T), sensor, HMM.columnVector(Enumerable.Repeat(1.0 / n, n).ToArray()));
        }

        private static double[] Filter(HMM hmm, IEnumerable<int> observations)
        {
            HMMForwardBackward fb = new HMMForwardBackward(hmm);
            Matrix f = hmm.getPrior();
            foreach (int o in observations)
            {
                f = fb.forward(f, hmm.getSensorModel()[o]);
            }
            return f.getRowPackedCopy();
        }

        private static int ArgMax(double[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] > values[best])
                {
                    best = i;
                }
            }
            return best;
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_6
        [Fact]
        public void Ch15Ex6MazeLocalization()
        {
            HMM exactModel = MazeHMM(0.0, out List<int[]> cells, out int[] trueSymbol);
            int Cell(int r, int c) => cells.FindIndex(x => x[0] == r && x[1] == c);
            int[] path = { Cell(1, 1), Cell(1, 2), Cell(1, 3), Cell(2, 3) };
            int[] observations = path.Select(i => trueSymbol[i]).ToArray();
            double[] exact = Filter(exactModel, observations);
            // perfect sensing singles out one location, the true one
            Assert.Equal(1, exact.Count(p => p > 0));
            Assert.Equal(path[path.Length - 1], ArgMax(exact));
            foreach (double epsilon in new[] { 0.01, 0.001 })
            {
                double[] noisy = Filter(MazeHMM(epsilon, out _, out _), observations);
                Assert.Equal(ArgMax(exact), ArgMax(noisy));
            }
            // as in the community answer: P((2, 3) | e) for epsilon = 0.2, 0.1, 0.01, 0.001
            double[] expected = { 0.7207, 0.8569, 0.9851, 0.9985 };
            double[] epsilons = { 0.2, 0.1, 0.01, 0.001 };
            for (int k = 0; k < 4; k++)
            {
                AssertClose(expected[k], Filter(MazeHMM(epsilons[k], out _, out _), observations)[Cell(2, 3)], 1e-4);
            }
        }

        private static readonly int[][] HEADINGS = { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { -1, 0 } };

        // the mean distance between the true cell and the most likely cell of
        // the filtered belief, against always guessing the cell (2, 2), on a
        // seeded run of the n x m grid robot that keeps its heading with
        // probability keep (otherwise, or at a wall, it picks one at random);
        // the sensor reports the true cell w.p. 0.1, each of the 8 around it
        // w.p. 0.05, each of the 16 around those w.p. 0.025, else nothing
        private static double[] Track(int n, int m, double keep, int steps, int seed)
        {
            List<int[]> states = new List<int[]>();
            for (int x = 0; x < n; x++)
            {
                for (int y = 0; y < m; y++)
                {
                    for (int h = 0; h < 4; h++)
                    {
                        states.Add(new[] { x, y, h });
                    }
                }
            }
            int S = states.Count, cells = n * m;
            int Index(int x, int y, int h) => (x * m + y) * 4 + h;
            double[][] T = new double[S][];
            double[][] B = new double[S][];
            for (int i = 0; i < S; i++)
            {
                int x = states[i][0], y = states[i][1], h = states[i][2];
                bool Inside(int d) => 0 <= x + HEADINGS[d][0] && x + HEADINGS[d][0] < n && 0 <= y + HEADINGS[d][1] && y + HEADINGS[d][1] < m;
                List<int> options = Enumerable.Range(0, 4).Where(Inside).ToList();
                T[i] = new double[S];
                foreach (int d in options)
                {
                    double w = Inside(h) ? (1 - keep) / options.Count + (d == h ? keep : 0) : 1.0 / options.Count;
                    T[i][Index(x + HEADINGS[d][0], y + HEADINGS[d][1], d)] += w;
                }
                B[i] = new double[cells + 1];
                for (int k = 0; k < cells; k++)
                {
                    int ring = Math.Max(Math.Abs(k / m - x), Math.Abs(k % m - y));
                    B[i][k] = ring == 0 ? 0.1 : ring == 1 ? 0.05 : ring == 2 ? 0.025 : 0;
                }
                B[i][cells] = 1 - B[i].Take(cells).Sum();
            }
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>();
            for (int o = 0; o <= cells; o++)
            {
                double[][] O = new double[S][];
                for (int i = 0; i < S; i++)
                {
                    O[i] = new double[S];
                    O[i][i] = B[i][o];
                }
                sensor[o] = new Matrix(O);
            }
            RandVar state = new RandVar("State", new FiniteIntegerDomain(Enumerable.Range(0, S).ToArray()));
            HMM hmm = new HMM(state, new Matrix(T), sensor, HMM.columnVector(Enumerable.Repeat(1.0 / S, S).ToArray()));
            HMMForwardBackward fb = new HMMForwardBackward(hmm);

            Random random = new Random(seed);
            int Draw(double[] p)
            {
                double u = random.NextDouble(), cumulative = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    cumulative += p[i];
                    if (u < cumulative)
                    {
                        return i;
                    }
                }
                return p.Length - 1;
            }
            int current = random.Next(S);
            Matrix f = hmm.getPrior();
            double error = 0, guess = 0;
            int counted = 0;
            for (int t = 0; t < steps; t++)
            {
                current = Draw(T[current]);
                f = fb.forward(f, sensor[Draw(B[current])]);
                double[] belief = f.getRowPackedCopy();
                double[] location = new double[cells];
                for (int i = 0; i < S; i++)
                {
                    location[i / 4] += belief[i];
                }
                int best = ArgMax(location);
                int tx = states[current][0], ty = states[current][1];
                if (t >= 5)
                {
                    error += Math.Abs(best / m - tx) + Math.Abs(best % m - ty);
                    guess += Math.Abs(2 - tx) + Math.Abs(2 - ty);
                    counted++;
                }
            }
            return new[] { error / counted, guess / counted };
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_10
        [Fact]
        public void Ch15Ex10GridRobotTracking()
        {
            double[] errors = Track(6, 6, 0.8, 200, 10);
            Assert.True(errors[0] <= 2.5, "mean error " + errors[0]);
            Assert.True(errors[0] < errors[1]);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_11
        [Fact]
        public void Ch15Ex11GridRobotTrackingWithLessMomentum()
        {
            double[] errors = Track(6, 6, 0.7, 200, 11);
            Assert.True(errors[0] <= 2.5, "mean error " + errors[0]);
            Assert.True(errors[0] < errors[1]);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_20
        [Fact]
        public void Ch15Ex20EliminationOrdersOnTheUmbrellaDBN()
        {
            List<int[]> sizes = new List<int[]>();
            foreach (int t in new[] { 3, 4, 5, 6 })
            {
                DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
                BayesianNetwork bn = unrolling.unroll(t);
                AssignmentProposition[] e = Enumerable.Range(1, t)
                    .Select(i => Is(unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, i), true)).ToArray();
                List<RandomVariable> order = Enumerable.Range(0, t).Select(i => unrolling.variableAt(ExampleRV.RAIN_t_RV, i)).ToList();
                RandomVariable query = unrolling.variableAt(ExampleRV.RAIN_t_RV, t);
                double pf = Eliminate(bn, query, e, order, out int largestForward);
                order.Reverse();
                double pb = Eliminate(bn, query, e, order, out int largestBackward);
                AssertClose(pf, pb, 1e-12);
                AssertClose(new EliminationAsk().ask(new[] { query }, e, bn).getValues()[0], pf, 1e-12);
                sizes.Add(new[] { largestForward, largestBackward });
            }
            // the largest factor does not grow with the number of slices, in
            // either order
            Assert.All(sizes, s =>
            {
                Assert.Equal(sizes[0][0], s[0]);
                Assert.Equal(sizes[0][1], s[1]);
                Assert.True(s[0] <= 3 && s[1] <= 3);
            });
            // as in the community answer: P(r3 | u1, u2, u3) = 0.8945, factors of at most 2 variables
            DBNUnrolling three = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            BayesianNetwork net = three.unroll(3);
            AssignmentProposition[] u = Enumerable.Range(1, 3).Select(i => Is(three.variableAt(ExampleRV.UMBRELLA_t_RV, i), true)).ToArray();
            double r3 = Eliminate(net, three.variableAt(ExampleRV.RAIN_t_RV, 3), u,
                Enumerable.Range(0, 3).Select(i => three.variableAt(ExampleRV.RAIN_t_RV, i)).ToList(), out int largest);
            AssertClose(0.8945, r3, 1e-4);
            Assert.Equal(2, largest);
        }

        // variable elimination in the given order: P(query = true | e), and
        // the number of variables of the largest factor made
        private static double Eliminate(BayesianNetwork bn, RandomVariable query, AssignmentProposition[] e,
            List<RandomVariable> order, out int largest)
        {
            List<Factor> factors = new List<Factor>();
            foreach (RandomVariable v in bn.getVariablesInTopologicalOrder())
            {
                ConditionalProbabilityTable cpt = ((FiniteNode)bn.getNode(v)).getCPT();
                factors.Add(cpt.getFactorFor(e.Where(ap => cpt.contains(ap.getTermVariable())).ToArray()));
            }
            largest = factors.Max(f => f.getArgumentVariables().Count);
            foreach (RandomVariable v in order)
            {
                List<Factor> with = factors.Where(f => f.contains(v)).ToList();
                factors = factors.Where(f => !f.contains(v)).ToList();
                Factor product = with[0];
                for (int i = 1; i < with.Count; i++)
                {
                    product = product.pointwiseProduct(with[i]);
                }
                largest = Math.Max(largest, product.getArgumentVariables().Count);
                factors.Add(product.sumOut(v));
            }
            Factor result = new ProbabilityTable(new double[] { 1.0 });
            foreach (Factor f in factors)
            {
                result = result.pointwiseProduct(f);
            }
            double[] values = result.pointwiseProductPOS(new ProbabilityTable(new double[] { 1.0 }), query).getValues();
            return values[0] / values.Sum();
        }
            // a maze for exercises 7-9, of the kind of Figure 15.7
        private static readonly string[] ROOM =
        {
            "##################",
            "#....#.....##....#",
            "#.##...#.#....#..#",
            "#..#.#...#.##...##",
            "#....#.#......#..#",
            "##################"
        };

        private static readonly RandVar WALLS = new RandVar("Walls",
            new FiniteIntegerDomain(Enumerable.Range(0, 16).ToArray()));

        // the cell of a state of the maze HMMs, with or without a heading or
        // the index of a mixture component
        private static (int, int) Location(object state)
        {
            if (state is ValueTuple<int, object> component)
            {
                return Location(component.Item2);
            }
            return MazeRobotHMM.cellOf(state);
        }

        private static int Distance(object a, object b)
        {
            (int, int) x = Location(a), y = Location(b);
            return Math.Abs(x.Item1 - y.Item1) + Math.Abs(x.Item2 - y.Item2);
        }

        // the mean Manhattan distance between the cells of two state sequences
        private static double PathError(List<object> path, List<object> truth)
        {
            return path.Zip(truth, (a, b) => (double)Distance(a, b)).Average();
        }

        private static List<object> MostLikelyPath(HMM hmm, List<object> evidence)
        {
            List<List<AssignmentProposition>> ev = evidence
                .Select(e => new List<AssignmentProposition> { Is(WALLS, e) }).ToList();
            return new Viterbi(hmm).mostLikelySequence(ev, out _);
        }

        // the filtered distribution after each piece of evidence
        private static List<double[]> Filtered(HMM hmm, Matrix prior, List<object> evidence)
        {
            HMMForwardBackward fb = new HMMForwardBackward(hmm);
            List<double[]> result = new List<double[]>();
            Matrix f = prior;
            foreach (object e in evidence)
            {
                f = fb.forward(f, hmm.getSensorModel()[e]);
                result.Add(f.getRowPackedCopy());
            }
            return result;
        }

        // the mean error of the most likely cell of the filtered distribution
        private static double LocalisationError(HMM hmm, List<object> truth, List<object> evidence)
        {
            List<double[]> filtered = Filtered(hmm, hmm.getPrior(), evidence);
            return Enumerable.Range(0, truth.Count)
                .Average(t => Distance(hmm.getStates()[ArgMax(filtered[t])], truth[t]));
        }

        // the mean localisation error of the fixed HMM (uniform prior, random
        // walk) minus that of the true model, for a robot that starts in the
        // northwest quadrant and moves southeast with the given bias
        private static double ExcessLocalisationError(double bias, int seeds, double epsilon = 0.2, int steps = 30)
        {
            HMM fixedModel = MazeRobotHMM.create(ROOM, epsilon);
            HMM robot = MazeRobotHMM.create(ROOM, epsilon, MazeRobotHMM.Policy.Southeast, bias);
            double[] northwest = robot.getStates()
                .Select(s => Location(s).Item1 <= 2 && Location(s).Item2 <= 8 ? 1.0 : 0.0).ToArray();
            HMM trueModel = new HMM(robot.getStateVariable(), robot.getTransitionModel(), robot.getSensorModel(),
                HMM.columnVector(northwest.Select(p => p / northwest.Sum()).ToArray()));
            double excess = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                robot.sample(steps, new Random(seed), northwest, out List<object> truth, out List<object> evidence);
                excess += LocalisationError(fixedModel, truth, evidence) - LocalisationError(trueModel, truth, evidence);
            }
            return excess / seeds;
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_7
        [Fact]
        public void Ch15Ex7BiasedRobotIsLocalisedWorseByTheRandomWalkModel()
        {
            Assert.True(ExcessLocalisationError(0.9, 150) > ExcessLocalisationError(0.0, 150));
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_8
        [Fact]
        public void Ch15Ex8HeadingInTheStateHelpsTrackTheBumpRobot()
        {
            HMM bump = MazeRobotHMM.create(ROOM, 0.2, MazeRobotHMM.Policy.Bump);
            HMM randomWalk = MazeRobotHMM.create(ROOM, 0.2);
            double withHeading = 0, without = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                bump.sample(30, new Random(seed), null, out List<object> truth, out List<object> evidence);
                withHeading += PathError(MostLikelyPath(bump, evidence), truth);
                without += PathError(MostLikelyPath(randomWalk, evidence), truth);
            }
            Assert.True(withHeading < 0.5 * without);
        }

        // 15-Probabilistic-Reasoning-Over-Time/ex_9
        [Fact]
        public void Ch15Ex9ObserverIdentifiesThePolicyOfTheRobot()
        {
            List<HMM> policies = new List<HMM>
            {
                MazeRobotHMM.create(ROOM, 0.2), MazeRobotHMM.create(ROOM, 0.2, MazeRobotHMM.Policy.Southeast, 0.9),
                MazeRobotHMM.create(ROOM, 0.2, MazeRobotHMM.Policy.Bump)
            };
            HMM observer = HMM.mixture(policies);
            List<double> known = new List<double>(), guessed = new List<double>();
            for (int k = 0; k < policies.Count; k++)
            {
                int identified = 0;
                for (int seed = 0; seed < 20; seed++)
                {
                    policies[k].sample(40, new Random(seed), null, out List<object> truth, out List<object> evidence);
                    // the filtered distribution of the mixture, summed over each policy, is its posterior
                    double[] f = Filtered(observer, observer.getPrior(), evidence).Last();
                    double[] posterior = new double[policies.Count];
                    for (int i = 0; i < f.Length; i++)
                    {
                        posterior[((ValueTuple<int, object>)observer.getStates()[i]).Item1] += f[i];
                    }
                    int best = ArgMax(posterior);
                    if (best == k)
                    {
                        identified++;
                    }
                    known.Add(PathError(MostLikelyPath(policies[k], evidence), truth));
                    guessed.Add(PathError(MostLikelyPath(policies[best], evidence), truth));
                }
                Assert.True(identified >= 16, "policy " + k + " identified " + identified + " times in 20");
            }
            // tracking with the policy the observer picks costs little more than knowing it
            Assert.True(guessed.Average() <= known.Average() + 0.5);
        }
    }
}
