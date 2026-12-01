using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.example;
using aima.core.probability.hmm.exact;
using aima.core.probability.kalman;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class TemporalModelsTest
    {
        private static List<List<AssignmentProposition>> Umbrellas(params bool[] values)
        {
            return values.Select(v => new List<AssignmentProposition>
            {
                new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, v)
            }).ToList();
        }

        private static Matrix M(params double[][] rows)
        {
            return new Matrix(rows);
        }

        [Fact]
        public void ViterbiOnTheUmbrellaWorld()
        {
            Viterbi viterbi = new Viterbi(HMMExampleFactory.getUmbrellaWorldModel());

            List<object> path = viterbi.mostLikelySequence(Umbrellas(true, true, false, true, true), out double[] p);
            Assert.Equal(new List<object> { true, true, false, true, true }, path);
            double[] expected = { 0.8182, 0.5155, 0.1237, 0.0334, 0.0210 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], p[i], 4);
            }

            path = viterbi.mostLikelySequence(Umbrellas(true, false, true, false, true), out p);
            Assert.Equal(new List<object> { true, false, false, false, true }, path);
            expected = new double[] { 0.8182, 0.1964, 0.0275, 0.0154, 0.0042 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], p[i], 4);
            }
        }

        [Fact]
        public void KalmanFilterOnARandomWalk()
        {
            // x_t+1 = x_t + noise, z_t = x_t + noise, with prior N(0, 1),
            // transition variance 2 and sensor variance 1: after z = 2.5 the
            // posterior is N(3 * 2.5 / 4, 3 * 1 / 4)
            KalmanFilter kf = new KalmanFilter(M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 2.0 }), M(new[] { 1.0 }));
            List<KalmanFilter.Estimate> estimates = kf.filter(
                new KalmanFilter.Estimate(KalmanFilter.columnVector(0), M(new[] { 1.0 })),
                new List<double[]> { new[] { 2.5 } });
            Assert.Single(estimates);
            Assert.Equal(1.875, estimates[0].getMean().get(0, 0), 9);
            Assert.Equal(0.75, estimates[0].getCovariance().get(0, 0), 9);
        }

        [Fact]
        public void KalmanFilterInfersTheVelocity()
        {
            // the state is [position, velocity] and only the position is
            // observed, steadily increasing
            KalmanFilter kf = new KalmanFilter(M(new[] { 1.0, 1.0 }, new[] { 0.0, 1.0 }), M(new[] { 1.0, 0.0 }),
                M(new[] { 0.01, 0.0 }, new[] { 0.0, 0.01 }), M(new[] { 1.0 }));
            List<KalmanFilter.Estimate> estimates = kf.filter(
                new KalmanFilter.Estimate(KalmanFilter.columnVector(0, 0), Matrix.identity(2, 2)),
                new List<double[]> { new[] { 1.0 }, new[] { 2.0 }, new[] { 3.0 }, new[] { 4.0 }, new[] { 5.0 } });
            Assert.Equal(5, estimates.Count);
            KalmanFilter.Estimate last = estimates[4];
            Assert.True(last.getMean().get(1, 0) > 0);
            Assert.Equal(2, last.getCovariance().getRowDimension());
            Assert.Equal(2, last.getCovariance().getColumnDimension());
        }

        [Fact]
        public void KalmanFilterSteadyState()
        {
            // with unit variances the filtered variance converges to the fixed
            // point of s = (s + 1) / (s + 2), i.e. (sqrt(5) - 1) / 2
            KalmanFilter kf = new KalmanFilter(M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 1.0 }));
            List<double[]> zeros = Enumerable.Range(0, 60).Select(i => new[] { 0.0 }).ToList();
            List<KalmanFilter.Estimate> estimates = kf.filter(
                new KalmanFilter.Estimate(KalmanFilter.columnVector(0), M(new[] { 1.0 })), zeros);
            Assert.Equal((Math.Sqrt(5) - 1) / 2, estimates[59].getCovariance().get(0, 0), 6);
        }

        [Fact]
        public void UnrolledUmbrellaNetwork()
        {
            DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            BayesianNetwork net = unrolling.unroll(2);
            Assert.Equal(new List<string> { "Rain_t_0", "Rain_t_1", "Rain_t_2", "Umbrella_t_1", "Umbrella_t_2" },
                net.getVariablesInTopologicalOrder().Select(v => v.getName()).OrderBy(n => n, StringComparer.Ordinal).ToList());
            Assert.Equal("Umbrella_t_2", unrolling.variableAt(ExampleRV.UMBRELLA_t_RV, 2).getName());
        }

        [Fact]
        public void FilteringByUnrollingAgreesWithTheForwardAlgorithm()
        {
            DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            foreach (BayesInference inference in new BayesInference[] { new EliminationAsk(), new EnumerationAsk() })
            {
                Assert.Equal(0.8182, unrolling.filter(Umbrellas(true), ExampleRV.RAIN_t_RV, inference).getValues()[0], 4);
                Assert.Equal(0.8834, unrolling.filter(Umbrellas(true, true), ExampleRV.RAIN_t_RV, inference).getValues()[0], 4);

                bool[] sequence = { true, true, false, true, true };
                HMMForwardBackward hmm = new HMMForwardBackward(HMMExampleFactory.getUmbrellaWorldModel());
                CategoricalDistribution f = new ProbabilityTable(new double[] { 0.5, 0.5 }, ExampleRV.RAIN_t_RV);
                foreach (List<AssignmentProposition> e in Umbrellas(sequence))
                {
                    f = hmm.forward(f, e);
                }
                double belief = unrolling.filter(Umbrellas(sequence), ExampleRV.RAIN_t_RV, inference).getValues()[0];
                Assert.Equal(f.getValues()[0], belief, 9);
                Assert.Equal(0.8673, belief, 4);
            }
        }

        [Fact]
        public void EdgeCases()
        {
            // Viterbi on no observations returns the empty path
            List<object> path = new Viterbi(HMMExampleFactory.getUmbrellaWorldModel()).mostLikelySequence(Umbrellas(), out double[] p);
            Assert.Empty(path);
            Assert.Empty(p);
            // and on a single observation the most likely state of day 1
            path = new Viterbi(HMMExampleFactory.getUmbrellaWorldModel()).mostLikelySequence(Umbrellas(false), out p);
            Assert.Equal(new List<object> { false }, path);
            // the Kalman filter on no observations returns no estimate
            KalmanFilter kf = new KalmanFilter(M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 1.0 }));
            Assert.Empty(kf.filter(new KalmanFilter.Estimate(KalmanFilter.columnVector(0), M(new[] { 1.0 })), new List<double[]>()));
            // with no sensor noise the estimate is the observation
            kf = new KalmanFilter(M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 1.0 }), M(new[] { 0.0 }));
            KalmanFilter.Estimate exact = kf.filter(new KalmanFilter.Estimate(KalmanFilter.columnVector(0), M(new[] { 1.0 })),
                new List<double[]> { new[] { 4.0 } })[0];
            Assert.Equal(4.0, exact.getMean().get(0, 0), 9);
            Assert.Equal(0.0, exact.getCovariance().get(0, 0), 9);
            // unrolling for zero steps leaves the prior slice alone, and
            // filtering with no evidence is the prior
            DBNUnrolling unrolling = new DBNUnrolling(DynamicBayesNetExampleFactory.getUmbrellaWorldNetwork());
            BayesianNetwork net = unrolling.unroll(0);
            Assert.Equal(new List<string> { "Rain_t_0" }, net.getVariablesInTopologicalOrder().Select(v => v.getName()).ToList());
            Assert.Equal(0.5, unrolling.filter(Umbrellas(), ExampleRV.RAIN_t_RV, new EnumerationAsk()).getValues()[0], 9);
            Assert.Throws<ArgumentException>(() => unrolling.variableAt(ExampleRV.RAIN_t_RV, 1));
        }

        [Fact]
        public void ViterbiBreaksTiesInFavourOfTheFirstState()
        {
            // a sensor that tells nothing and a fair transition: every path
            // is as likely as any other, and the first state is kept
            Matrix half = M(new[] { 0.5, 0.0 }, new[] { 0.0, 0.5 });
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix> { [true] = half, [false] = half };
            var hmm = new aima.core.probability.hmm.impl.HMM(ExampleRV.RAIN_t_RV, M(new[] { 0.5, 0.5 }, new[] { 0.5, 0.5 }),
                sensor, aima.core.probability.hmm.impl.HMM.columnVector(new double[] { 0.5, 0.5 }));
            List<object> path = new Viterbi(hmm).mostLikelySequence(Umbrellas(true, false, true), out double[] p);
            Assert.Equal(new List<object> { true, true, true }, path);
            Assert.Equal(new[] { 0.5, 0.125, 0.03125 }, p);
        }
    }
}
