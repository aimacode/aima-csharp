using System;
using System.Collections.Generic;
using aima.core.probability;
using aima.core.probability.domain;
using aima.core.probability.example;
using aima.core.probability.full;
using aima.core.probability.proposition;
using aima.core.probability.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class FullJointDistributionTest
    {
        private const double DELTA = 1e-9;

        private static readonly RandVar X = new RandVar("X", new FiniteIntegerDomain(0, 1, 2));
        private static readonly RandVar Y = new RandVar("Y", new FiniteIntegerDomain(0, 1));

        private static AssignmentProposition A(RandomVariable rv, object value)
        {
            return new AssignmentProposition(rv, value);
        }

        // The full joint distribution of Figure 12.3 (3rd edition: 13.3)
        private static FullJointDistribution Toothache()
        {
            return new FullJointDistribution(new double[] { 0.108, 0.012, 0.016, 0.064, 0.072, 0.008, 0.144, 0.576 },
                ExampleRV.TOOTHACHE_RV, ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV);
        }

        // P[0,0] = 0.25, P[0,1] = 0.5, P[1,1] = P[2,1] = 0.125
        private static FullJointDistribution XY()
        {
            return new FullJointDistribution(new double[] { 0.25, 0.5, 0, 0.125, 0, 0.125 }, X, Y);
        }

        [Fact]
        public void EnumerateJointSumsTheConsistentEntries()
        {
            FullJointDistribution P = XY();
            Assert.Equal(0.75, P.enumerateJoint(A(X, 0)), 9);
            Assert.Equal(0.75, P.enumerateJoint(A(Y, 1)), 9);
            Assert.Equal(0.5, P.getValue(0, 1), 9);

            RandVar W = new RandVar("W", new FiniteIntegerDomain(0, 1));
            RandVar X2 = new RandVar("X2", new FiniteIntegerDomain(0, 1));
            RandVar Y2 = new RandVar("Y2", new FiniteIntegerDomain(0, 1));
            RandVar Z = new RandVar("Z", new FiniteIntegerDomain(0, 1));
            double[] q = new double[16];
            q[0 * 8 + 1 * 4 + 1 * 2 + 0] = 0.12;
            q[1 * 8 + 0 * 4 + 1 * 2 + 1] = 0.4;
            q[0 * 8 + 0 * 4 + 1 * 2 + 1] = 0.5;
            q[0 * 8 + 0 * 4 + 1 * 2 + 0] = 0.05;
            q[0 * 8 + 0 * 4 + 0 * 2 + 0] = 0.675;
            q[1 * 8 + 1 * 4 + 1 * 2 + 0] = 0.3;
            FullJointDistribution Q = new FullJointDistribution(q, W, X2, Y2, Z);
            Assert.Equal(0, Q.enumerateJoint(A(X2, 0), A(Y2, 0), A(Z, 1)), 9);
            Assert.Equal(0.675, Q.enumerateJoint(A(X2, 0), A(Y2, 0), A(Z, 0)), 9);
            Assert.Equal(0.9, Q.enumerateJoint(A(X2, 0), A(Y2, 1), A(Z, 1)), 9);
            Assert.Equal(0.4, Q.enumerateJoint(A(W, 1), A(X2, 0), A(Z, 1)), 9);
            Assert.Equal(0.675, Q.enumerateJoint(A(W, 0), A(X2, 0), A(Y2, 0)), 9);
            Assert.Equal(0.3, Q.enumerateJoint(A(W, 1), A(X2, 1), A(Y2, 1)), 9);
        }

        [Fact]
        public void EnumerateJointAsk()
        {
            double[] p = XY().enumerateJointAsk(X, A(Y, 1)).getValues();
            Assert.Equal(0.667, p[0], 3);
            Assert.Equal(0.167, p[1], 3);
            Assert.Equal(0.167, p[2], 3);
        }

        [Fact]
        public void InferenceOnTheToothacheDistribution()
        {
            FullJointDistribution P = Toothache();
            // P(toothache) = 0.2 and P(cavity | toothache) = 0.6 (Section 12.3)
            Assert.Equal(0.2, P.enumerateJoint(A(ExampleRV.TOOTHACHE_RV, true)), 9);
            Assert.Equal(0.6, P.probabilityOf(new[] { A(ExampleRV.CAVITY_RV, true) },
                new[] { A(ExampleRV.TOOTHACHE_RV, true) }), 9);
            double[] cavity = P.enumerateJointAsk(ExampleRV.CAVITY_RV, A(ExampleRV.TOOTHACHE_RV, true)).getValues();
            Assert.Equal(0.6, cavity[0], 9);
            Assert.Equal(0.4, cavity[1], 9);
            // Toothache and Catch are independent given Cavity, but not
            // absolutely
            Assert.False(P.isIndependent(ExampleRV.TOOTHACHE_RV, ExampleRV.CATCH_RV));
            Assert.False(P.isIndependent(ExampleRV.TOOTHACHE_RV, ExampleRV.CAVITY_RV));
        }

        [Fact]
        public void IsIndependent()
        {
            FullJointDistribution uniform = new FullJointDistribution(new double[] { 0.25, 0.25, 0.25, 0.25 },
                ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV);
            double[] p = uniform.enumerateJointAsk(ExampleRV.CAVITY_RV, A(ExampleRV.CATCH_RV, true)).getValues();
            Assert.Equal(0.5, p[0], 9);
            Assert.Equal(0.5, p[1], 9);
            Assert.True(uniform.isIndependent(ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV));

            FullJointDistribution skewed = new FullJointDistribution(new double[] { 0.25, 0.5, 0.125, 0.125 },
                ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV);
            Assert.False(skewed.isIndependent(ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV));
        }

        [Fact]
        public void IsIndependentUpToRounding()
        {
            // Weather is independent of Cavity [Section 12.4]: each entry of
            // the joint is a product such as 0.2 * 0.6, which the conditional
            // distributions match only up to rounding
            double[] weather = { 0.6, 0.1, 0.29, 0.01 };
            double[] cavity = { 0.2, 0.8 };
            double[] joint = new double[8];
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    joint[4 * i + j] = cavity[i] * weather[j];
                }
            }
            Assert.True(new FullJointDistribution(joint, ExampleRV.CAVITY_RV, ExampleRV.WEATHER_RV)
                .isIndependent(ExampleRV.CAVITY_RV, ExampleRV.WEATHER_RV));
            joint[0] = 0.2 * 0.6 + 0.01;
            joint[1] = 0.2 * 0.1 - 0.01;
            Assert.False(new FullJointDistribution(joint, ExampleRV.CAVITY_RV, ExampleRV.WEATHER_RV)
                .isIndependent(ExampleRV.CAVITY_RV, ExampleRV.WEATHER_RV));
        }

        [Fact]
        public void EqualityOfDistributions()
        {
            Assert.Equal(Toothache(), Toothache());
            Assert.Equal(Toothache().GetHashCode(), Toothache().GetHashCode());
            Assert.NotEqual(XY(), Toothache());
        }

        [Fact]
        public void EdgeCases()
        {
            FullJointDistribution P = XY();
            // no evidence: the sum of all the entries
            Assert.Equal(1.0, P.enumerateJoint(), 9);
            // evidence of probability zero: P(X = 1 | Y = 0) is 0, not NaN
            Assert.Equal(0.0, P.enumerateJoint(A(X, 1), A(Y, 0)), 9);
            Assert.Equal(0.0, P.probabilityOf(new[] { A(X, 0) }, new[] { A(X, 1), A(Y, 0) }), 9);
            // a single variable: the query with no evidence is the table itself
            FullJointDistribution single = new FullJointDistribution(new double[] { 0.25, 0.75 }, Y);
            Assert.Equal(new[] { 0.25, 0.75 }, single.enumerateJointAsk(Y).getValues());
            Assert.True(single.isIndependent(Y));
            // a probability of one: the other value is impossible
            FullJointDistribution certain = new FullJointDistribution(new double[] { 1, 0 }, Y);
            Assert.Equal(new[] { 1.0, 0.0 }, certain.enumerateJointAsk(Y).getValues());
        }

        [Fact]
        public void EnumerateJointAskWithTheQueryVariableInTheEvidence()
        {
            // the values of X other than the observed one contradict the
            // evidence, so all the probability goes to the observed value
            FullJointDistribution P = XY();
            Assert.Equal(new[] { 0.0, 1.0, 0.0 }, P.enumerateJointAsk(X, A(X, 1)).getValues());
            Assert.Equal(new[] { 0.0, 0.0, 1.0 }, P.enumerateJointAsk(X, A(X, 2), A(Y, 1)).getValues());
            Assert.Equal(new[] { 1.0, 0.0 },
                Toothache().enumerateJointAsk(ExampleRV.CAVITY_RV, A(ExampleRV.CAVITY_RV, true),
                    A(ExampleRV.TOOTHACHE_RV, true)).getValues());
        }
    }
}
