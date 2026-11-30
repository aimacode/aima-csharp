using System;
using System.Collections.Generic;
using aima.core.probability;
using aima.core.probability.bayes.approx;
using aima.core.probability.example;
using aima.core.probability.hmm.exact;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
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
    }
}
