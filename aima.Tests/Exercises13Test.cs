using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.wumpusworld;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.example;
using aima.core.probability.full;
using aima.core.probability.proposition;
using aima.core.probability.util;
using Xunit;
using LF = aima.core.learning.framework;
using NaiveBayesLearner = aima.core.learning.learners.NaiveBayesLearner;
using PLKnowledgeBase = aima.core.logic.propositional.kb.KnowledgeBase;
using PLParser = aima.core.logic.propositional.parsing.PLParser;
using PLTTEntails = aima.core.logic.propositional.inference.TTEntails;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 13 (Quantifying Uncertainty).
     *
     * @author Donato Meoli
     */
    public class Exercises13Test
    {
        private const double EPS = 1e-9;

        private static readonly RandVar A = new RandVar("A", new BooleanDomain());
        private static readonly RandVar B = new RandVar("B", new BooleanDomain());
        private static readonly RandVar C = new RandVar("C", new BooleanDomain());

        private static AssignmentProposition Is(RandomVariable rv, object value)
        {
            return new AssignmentProposition(rv, value);
        }

        private static void AssertClose(double expected, double actual, double delta = EPS)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        // a joint over A, B, C from its value on each world (true first)
        private static FullJointDistribution Joint(Func<bool, bool, bool, double> p)
        {
            double[] values = new double[8];
            for (int i = 0; i < 8; i++)
            {
                values[i] = p(((i >> 2) & 1) == 0, ((i >> 1) & 1) == 0, (i & 1) == 0);
            }
            return new FullJointDistribution(values, A, B, C);
        }

        private static double P(FullJointDistribution d, AssignmentProposition[] query, params AssignmentProposition[] evidence)
        {
            return evidence.Length == 0 ? d.enumerateJoint(query) : d.probabilityOf(query, evidence);
        }

        // 13-Quantifying-Uncertainity/ex_3
        [Fact]
        public void Ch13Ex3ConditionalIndependenceStatements()
        {
            // (1) is true: on random joints in which A and B are exchangeable
            // given C, P(a | b, c) = P(b | a, c) and P(a | c) = P(b | c)
            Random random = new Random(3);
            for (int trial = 0; trial < 20; trial++)
            {
                double[] w = Enumerable.Range(0, 6).Select(i => random.NextDouble() + 0.01).ToArray();
                double total = w[0] + 2 * w[1] + w[2] + w[3] + 2 * w[4] + w[5];
                FullJointDistribution d = Joint((a, b, c) =>
                {
                    int k = c ? 0 : 3;
                    return (a && b ? w[k] : a || b ? w[k + 1] : w[k + 2]) / total;
                });
                AssertClose(P(d, new[] { Is(A, true) }, Is(B, true), Is(C, true)),
                    P(d, new[] { Is(B, true) }, Is(A, true), Is(C, true)));
                AssertClose(P(d, new[] { Is(A, true) }, Is(C, true)), P(d, new[] { Is(B, true) }, Is(C, true)));
            }

            // (2) is false: A independent of B and C, which are correlated
            FullJointDistribution d2 = Joint((a, b, c) => (a ? 0.4 : 0.6) * (b == c ? 0.4 : 0.1));
            foreach (bool b in new[] { true, false })
            {
                foreach (bool c in new[] { true, false })
                {
                    AssertClose(P(d2, new[] { Is(A, true) }), P(d2, new[] { Is(A, true) }, Is(B, b), Is(C, c)));
                }
            }
            Assert.True(Math.Abs(P(d2, new[] { Is(B, true) }, Is(C, true)) - P(d2, new[] { Is(B, true) })) > 0.1);

            // (3) is false: A and B are fair independent coins and C = A xor B
            FullJointDistribution d3 = Joint((a, b, c) => c == (a ^ b) ? 0.25 : 0.0);
            AssertClose(P(d3, new[] { Is(A, true) }), P(d3, new[] { Is(A, true) }, Is(B, true)));
            AssertClose(0.0, P(d3, new[] { Is(A, true) }, Is(B, true), Is(C, true)));
            AssertClose(0.5, P(d3, new[] { Is(A, true) }, Is(C, true)));

            // as in the community answer, (1) fails without exchangeability: a and b
            // mutually exclusive, P(a) = 0.3, P(b) = 0.5, c always true
            FullJointDistribution d1 = Joint((a, b, c) => !c ? 0.0 : a && b ? 0.0 : a ? 0.3 : b ? 0.5 : 0.2);
            AssertClose(0.0, P(d1, new[] { Is(A, true) }, Is(B, true), Is(C, true)));
            AssertClose(0.0, P(d1, new[] { Is(B, true) }, Is(A, true), Is(C, true)));
            AssertClose(0.3, P(d1, new[] { Is(A, true) }, Is(C, true)));
            AssertClose(0.5, P(d1, new[] { Is(B, true) }, Is(C, true)));
            // as in the community answer, (2) with A independent of (B, C) and B = C
            FullJointDistribution equal = Joint((a, b, c) => b == c ? 0.25 : 0.0);
            AssertClose(0.5, P(equal, new[] { Is(A, true) }, Is(B, true), Is(C, true)));
            AssertClose(1.0, P(equal, new[] { Is(B, true) }, Is(C, true)));
            AssertClose(0.5, P(equal, new[] { Is(B, true) }));
            // as in the community answer, (3) with A = B xor C and B, C independent
            FullJointDistribution xor = Joint((a, b, c) => a == (b != c) ? 0.25 : 0.0);
            AssertClose(0.5, P(xor, new[] { Is(A, true) }, Is(B, true)));
            AssertClose(0.5, P(xor, new[] { Is(A, true) }, Is(C, true)));
            AssertClose(0.0, P(xor, new[] { Is(A, true) }, Is(B, true), Is(C, true)));
        }

        // The joint of Figure 13.3 over Toothache, Cavity and Catch
        private static readonly double[] DENTIST = { 0.108, 0.012, 0.016, 0.064, 0.072, 0.008, 0.144, 0.576 };

        private static FullJointDistribution Dentist()
        {
            return new FullJointDistribution(DENTIST, ExampleRV.TOOTHACHE_RV, ExampleRV.CAVITY_RV, ExampleRV.CATCH_RV);
        }

        // the sum of the entries of the table of Figure 13.3 satisfying the
        // condition, with t, cav, c the values of the three variables
        private static double Sum(Func<bool, bool, bool, bool> condition)
        {
            double sum = 0;
            for (int i = 0; i < 8; i++)
            {
                if (condition(((i >> 2) & 1) == 0, ((i >> 1) & 1) == 0, (i & 1) == 0))
                {
                    sum += DENTIST[i];
                }
            }
            return sum;
        }

        // P(Cavity | toothache or catch): P(cavity, t or c) is P(cavity)
        // minus P(cavity, not t, not c)
        private static double[] CavityGivenToothacheOrCatch(FullJointDistribution d)
        {
            double[] p = new double[2];
            bool[] values = { true, false };
            for (int i = 0; i < 2; i++)
            {
                p[i] = d.enumerateJoint(Is(ExampleRV.CAVITY_RV, values[i]))
                    - d.enumerateJoint(Is(ExampleRV.CAVITY_RV, values[i]), Is(ExampleRV.TOOTHACHE_RV, false), Is(ExampleRV.CATCH_RV, false));
            }
            return aima.core.util.Util.normalize(p);
        }

        // 13-Quantifying-Uncertainity/ex_8
        [Fact]
        public void Ch13Ex8DentistQueries()
        {
            FullJointDistribution d = Dentist();
            AssertClose(Sum((t, cav, c) => t), d.enumerateJoint(Is(ExampleRV.TOOTHACHE_RV, true)));
            double[] cavity = d.enumerateJointAsk(ExampleRV.CAVITY_RV).getValues();
            AssertClose(Sum((t, cav, c) => cav), cavity[0]);
            AssertClose(Sum((t, cav, c) => !cav), cavity[1]);
            double[] toothache = d.enumerateJointAsk(ExampleRV.TOOTHACHE_RV, Is(ExampleRV.CAVITY_RV, true)).getValues();
            AssertClose(Sum((t, cav, c) => t && cav) / Sum((t, cav, c) => cav), toothache[0]);
            AssertClose(Sum((t, cav, c) => !t && cav) / Sum((t, cav, c) => cav), toothache[1]);
            double yes = Sum((t, cav, c) => cav && (t || c)), no = Sum((t, cav, c) => !cav && (t || c));
            double[] disjunctive = CavityGivenToothacheOrCatch(d);
            AssertClose(yes / (yes + no), disjunctive[0]);
            AssertClose(no / (yes + no), disjunctive[1]);
            // as in the community answer
            AssertClose(0.2, d.enumerateJoint(Is(ExampleRV.TOOTHACHE_RV, true)));
            AssertClose(0.2, cavity[0]);
            AssertClose(0.6, toothache[0]);
            AssertClose(0.192, yes);
            AssertClose(0.224, no);
        }

        // 13-Quantifying-Uncertainity/ex_9
        [Fact]
        public void Ch13Ex9DentistQueries()
        {
            FullJointDistribution d = Dentist();
            AssertClose(Sum((t, cav, c) => t), d.enumerateJoint(Is(ExampleRV.TOOTHACHE_RV, true)));
            double[] katch = d.enumerateJointAsk(ExampleRV.CATCH_RV).getValues();
            AssertClose(Sum((t, cav, c) => c), katch[0]);
            AssertClose(Sum((t, cav, c) => !c), katch[1]);
            double[] cavity = d.enumerateJointAsk(ExampleRV.CAVITY_RV, Is(ExampleRV.CATCH_RV, true)).getValues();
            AssertClose(Sum((t, cav, c) => cav && c) / Sum((t, cav, c) => c), cavity[0]);
            AssertClose(Sum((t, cav, c) => !cav && c) / Sum((t, cav, c) => c), cavity[1]);
            double yes = Sum((t, cav, c) => cav && (t || c)), no = Sum((t, cav, c) => !cav && (t || c));
            AssertClose(yes / (yes + no), CavityGivenToothacheOrCatch(d)[0]);
            // as in the community answer
            AssertClose(0.34, katch[0]);
            AssertClose(0.2, d.enumerateJoint(Is(ExampleRV.TOOTHACHE_RV, true)));
            Assert.Equal(0.5294, Math.Round(cavity[0], 4));
        }

        // a network Cause -> Effect of two Boolean variables
        private static BayesianNetwork CauseEffect(RandVar cause, double prior, RandVar effect, double pTrue, double pFalse)
        {
            FullCPTNode c = new FullCPTNode(cause, new double[] { prior, 1 - prior });
            new FullCPTNode(effect, new double[] { pTrue, 1 - pTrue, pFalse, 1 - pFalse }, c);
            return new BayesNet(c);
        }

        private static double Bayes(double prior, double pTrue, double pFalse)
        {
            return prior * pTrue / (prior * pTrue + (1 - prior) * pFalse);
        }

        private static double PosteriorOfCause(RandVar cause, double prior, double pTrue, double pFalse)
        {
            RandVar effect = new RandVar("Positive", new BooleanDomain());
            BayesianNetwork bn = CauseEffect(cause, prior, effect, pTrue, pFalse);
            return new EnumerationAsk().ask(new RandomVariable[] { cause }, new[] { Is(effect, true) }, bn).getValues()[0];
        }

        // 13-Quantifying-Uncertainity/ex_16
        [Fact]
        public void Ch13Ex16WhichTestIsMoreIndicative()
        {
            RandVar virus = new RandVar("Virus", new BooleanDomain());
            double a = PosteriorOfCause(virus, 0.01, 0.95, 0.10);
            double b = PosteriorOfCause(virus, 0.01, 0.90, 0.05);
            AssertClose(Bayes(0.01, 0.95, 0.10), a);
            AssertClose(Bayes(0.01, 0.90, 0.05), b);
            Assert.True(b > a);
            Assert.Equal((0.0876, 0.1538), (Math.Round(a, 4), Math.Round(b, 4))); // as in the community answer
        }

        // 13-Quantifying-Uncertainity/ex_18
        [Fact]
        public void Ch13Ex18RareDisease()
        {
            RandVar disease = new RandVar("Disease", new BooleanDomain());
            double p = PosteriorOfCause(disease, 1.0 / 10000, 0.99, 0.01);
            AssertClose(Bayes(1.0 / 10000, 0.99, 0.01), p, 1e-12);
            Assert.True(p < 0.01);
            Assert.Equal(0.0098, Math.Round(p, 4)); // as in the community answer
        }

        // 13-Quantifying-Uncertainity/ex_19
        [Fact]
        public void Ch13Ex19RarerDisease()
        {
            RandVar disease = new RandVar("Disease", new BooleanDomain());
            double p = PosteriorOfCause(disease, 1.0 / 100000, 0.99, 0.01);
            AssertClose(Bayes(1.0 / 100000, 0.99, 0.01), p, 1e-12);
            Assert.True(p < PosteriorOfCause(disease, 1.0 / 10000, 0.99, 0.01));
            Assert.Equal(0.00099, Math.Round(p, 5)); // as in the community answer
        }

        // 13-Quantifying-Uncertainity/ex_22
        [Fact]
        public void Ch13Ex22FakeCoin()
        {
            RandVar fake = new RandVar("Fake", new BooleanDomain());
            for (int n = 2; n <= 5; n++)
            {
                for (int k = 1; k <= 4; k++)
                {
                    FullCPTNode fakeNode = new FullCPTNode(fake, new double[] { 1.0 / n, 1 - 1.0 / n });
                    List<AssignmentProposition> heads = new List<AssignmentProposition>();
                    for (int i = 1; i <= k; i++)
                    {
                        RandVar flip = new RandVar("Heads" + i, new BooleanDomain());
                        new FullCPTNode(flip, new double[] { 1.0, 0.0, 0.5, 0.5 }, fakeNode);
                        heads.Add(Is(flip, true));
                    }
                    BayesianNetwork bn = new BayesNet(fakeNode);
                    double p = new EnumerationAsk().ask(new RandomVariable[] { fake }, heads.ToArray(), bn).getValues()[0];
                    double expected = (1.0 / n) / (1.0 / n + (n - 1.0) / n * Math.Pow(0.5, k));
                    AssertClose(expected, p);
                }
            }
            // as in the community answer: 2^k / (2^k + n - 1), and the procedure errs when
            // a normal coin shows k heads
            foreach (int n in new[] { 2, 5, 10 })
            {
                foreach (int k in new[] { 1, 3, 6 })
                {
                    FullCPTNode fakeNode = new FullCPTNode(fake, new double[] { 1.0 / n, 1 - 1.0 / n });
                    var heads = new List<AssignmentProposition>();
                    for (int i = 1; i <= k; i++)
                    {
                        RandVar flip = new RandVar("Heads" + i, new BooleanDomain());
                        new FullCPTNode(flip, new double[] { 1.0, 0.0, 0.5, 0.5 }, fakeNode);
                        heads.Add(Is(flip, true));
                    }
                    double p = new EnumerationAsk().ask(new RandomVariable[] { fake }, heads.ToArray(), new BayesNet(fakeNode))
                        .getValues()[0];
                    AssertClose(Math.Pow(2, k) / (Math.Pow(2, k) + n - 1), p);
                    if (n == 10 && k == 6)
                    {
                        Assert.Equal(0.014, Math.Round((n - 1.0) / n * Math.Pow(0.5, k), 3));
                    }
                }
            }
            AssertClose(2.0 / 11, 2.0 / (2 + 10 - 1));
        }

        // 13-Quantifying-Uncertainity/ex_23
        [Fact]
        public void Ch13Ex23MeningitisNormalization()
        {
            RandVar meningitis = new RandVar("Meningitis", new BooleanDomain());
            double pm = 1.0 / 50000, sGivenM = 0.7, sGivenNotM = 0.01;
            double m = sGivenM * pm, notM = sGivenNotM * (1 - pm);
            ProbabilityTable table = new ProbabilityTable(new double[] { m, notM }, meningitis);
            double[] normalized = table.normalize().getValues();
            AssertClose(1.0, normalized[0] + normalized[1]);
            AssertClose(m / notM, normalized[0] / normalized[1], 1e-9 * m / notM);
            // as in the community answer
            AssertClose(0.000014, m, 1e-15);
            AssertClose(0.0099998, notM, 1e-15);
            Assert.Equal(0.0014, Math.Round(normalized[0], 4));
        }

        // 13-Quantifying-Uncertainity/ex_26
        [Fact]
        public void Ch13Ex26BlueTaxi()
        {
            RandVar blue = new RandVar("Blue", new BooleanDomain());
            AssertClose(Bayes(0.1, 0.75, 0.25), PosteriorOfCause(blue, 0.1, 0.75, 0.25));
            Assert.True(PosteriorOfCause(blue, 0.1, 0.75, 0.25) < 0.5);
            AssertClose(0.75, PosteriorOfCause(blue, 0.5, 0.75, 0.25));
            AssertClose(0.25, Bayes(0.1, 0.75, 0.25)); // as in the community answer
        }

        // 13-Quantifying-Uncertainity/ex_27
        [Fact]
        public void Ch13Ex27NaiveBayesWithPartialEvidence()
        {
            RandVar cause = new RandVar("Cause", new ArbitraryTokenDomain("x", "y", "z"));
            double[] prior = { 0.5, 0.3, 0.2 };
            double[][] pEffect =
            {
                new[] { 0.9, 0.2, 0.4 },
                new[] { 0.1, 0.6, 0.5 },
                new[] { 0.3, 0.3, 0.8 }
            };
            FullCPTNode causeNode = new FullCPTNode(cause, prior);
            RandVar[] effects = new RandVar[3];
            for (int j = 0; j < 3; j++)
            {
                effects[j] = new RandVar("Effect" + j, new BooleanDomain());
                double[] cpt = new double[6];
                for (int i = 0; i < 3; i++)
                {
                    cpt[2 * i] = pEffect[i][j];
                    cpt[2 * i + 1] = 1 - pEffect[i][j];
                }
                new FullCPTNode(effects[j], cpt, causeNode);
            }
            BayesianNetwork bn = new BayesNet(causeNode);
            // evidence on Effect0 and Effect2 only
            double[] expected = new double[3];
            for (int i = 0; i < 3; i++)
            {
                expected[i] = prior[i] * pEffect[i][0] * (1 - pEffect[i][2]);
            }
            expected = aima.core.util.Util.normalize(expected);
            double[] actual = new EnumerationAsk().ask(new RandomVariable[] { cause },
                new[] { Is(effects[0], true), Is(effects[2], false) }, bn).getValues();
            for (int i = 0; i < 3; i++)
            {
                AssertClose(expected[i], actual[i]);
            }
            // the network of the community answer: a Boolean cause of prior 0.3 and three
            // effects, of which E1 is observed true and E3 false
            RandVar answerCause = new RandVar("AnswerCause", new BooleanDomain());
            FullCPTNode answerNode = new FullCPTNode(answerCause, new[] { 0.3, 0.7 });
            double[][] likelihood = { new[] { 0.8, 0.3 }, new[] { 0.4, 0.9 }, new[] { 0.6, 0.5 } };
            RandVar[] e = new RandVar[3];
            for (int j = 0; j < 3; j++)
            {
                e[j] = new RandVar("E" + (j + 1), new BooleanDomain());
                new FullCPTNode(e[j], new[] { likelihood[j][0], 1 - likelihood[j][0], likelihood[j][1], 1 - likelihood[j][1] }, answerNode);
            }
            double unnormalisedTrue = 0.3 * likelihood[0][0] * (1 - likelihood[2][0]);
            double unnormalisedFalse = 0.7 * likelihood[0][1] * (1 - likelihood[2][1]);
            double posterior = new EnumerationAsk().ask(new RandomVariable[] { answerCause },
                new[] { Is(e[0], true), Is(e[2], false) }, new BayesNet(answerNode)).getValues()[0];
            AssertClose(unnormalisedTrue / (unnormalisedTrue + unnormalisedFalse), posterior);
            // as in the community answer
            AssertClose(0.096, unnormalisedTrue);
            AssertClose(0.105, unnormalisedFalse);
            Assert.Equal(0.478, Math.Round(posterior, 3));
        }

        private static readonly RandVar P13 = new RandVar("P13", new BooleanDomain());
        private static readonly RandVar P22 = new RandVar("P22", new BooleanDomain());
        private static readonly RandVar P31 = new RandVar("P31", new BooleanDomain());
        private static readonly RandVar B12 = new RandVar("B12", new BooleanDomain());
        private static readonly RandVar B21 = new RandVar("B21", new BooleanDomain());

        // the joint over the frontier pits and the breezes in [1,2] and
        // [2,1], with [1,1], [1,2] and [2,1] known to be pit-free, given the
        // probability of each pit configuration of the frontier
        private static FullJointDistribution Frontier(Func<bool, bool, bool, double> prior)
        {
            double[] values = new double[32];
            for (int i = 0; i < 32; i++)
            {
                bool p13 = ((i >> 4) & 1) == 0, p22 = ((i >> 3) & 1) == 0, p31 = ((i >> 2) & 1) == 0;
                bool b12 = ((i >> 1) & 1) == 0, b21 = (i & 1) == 0;
                if (b12 == (p13 || p22) && b21 == (p22 || p31))
                {
                    values[i] = prior(p13, p22, p31);
                }
            }
            return new FullJointDistribution(values, P13, P22, P31, B12, B21);
        }

        // P(pit in the square | b12, b21) summed over the consistent models
        private static double PitGivenBreezes(Func<bool, bool, bool, double> prior, int square)
        {
            double yes = 0, total = 0;
            foreach (bool p13 in new[] { true, false })
            {
                foreach (bool p22 in new[] { true, false })
                {
                    foreach (bool p31 in new[] { true, false })
                    {
                        if ((p13 || p22) && (p22 || p31))
                        {
                            double w = prior(p13, p22, p31);
                            total += w;
                            if (square == 13 ? p13 : p22)
                            {
                                yes += w;
                            }
                        }
                    }
                }
            }
            return yes / total;
        }

        private static double[] FrontierPosteriors(Func<bool, bool, bool, double> prior)
        {
            FullJointDistribution d = Frontier(prior);
            AssignmentProposition[] breezes = { Is(B12, true), Is(B21, true) };
            return new[]
            {
                d.enumerateJointAsk(P13, breezes).getValues()[0],
                d.enumerateJointAsk(P22, breezes).getValues()[0]
            };
        }

        private static Func<bool, bool, bool, double> Independent(double p)
        {
            return (a, b, c) => (a ? p : 1 - p) * (b ? p : 1 - p) * (c ? p : 1 - p);
        }

        private static long Choose(int n, int k)
        {
            if (k < 0 || k > n)
            {
                return 0;
            }
            long r = 1;
            for (int i = 1; i <= k; i++)
            {
                r = r * (n - k + i) / i;
            }
            return r;
        }

        // 13-Quantifying-Uncertainity/ex_29
        [Fact]
        public void Ch13Ex29ExactNumberOfPits()
        {
            // 3 pits among the 13 squares other than [1,1], [1,2], [2,1]: a
            // configuration of the frontier with k pits leaves 3 - k pits for
            // the other 10 squares
            Func<bool, bool, bool, double> exact = (a, b, c) =>
                (double)Choose(10, 3 - ((a ? 1 : 0) + (b ? 1 : 0) + (c ? 1 : 0))) / Choose(13, 3);
            double[] p = FrontierPosteriors(exact);
            AssertClose(PitGivenBreezes(exact, 13), p[0]);
            AssertClose(PitGivenBreezes(exact, 22), p[1]);
            Assert.True(p[1] > p[0]);
            double[] independent = FrontierPosteriors(Independent(0.2));
            Assert.True(Math.Abs(p[0] - independent[0]) > 1e-3);
            Assert.True(Math.Abs(p[1] - independent[1]) > 1e-3);
            // and the pits are no longer independent
            FullJointDistribution d = Frontier(exact);
            Assert.False(d.isIndependent(P13, P31));
            // as in the community answer: 21/76 and 66/76, and 13/455 for two given squares
            // among the 15 other than [1,1]
            AssertClose(21.0 / 76, p[0]);
            AssertClose(66.0 / 76, p[1]);
            Assert.Equal(455L, Choose(15, 3));
            AssertClose(13.0 / 455, (double)Choose(13, 1) / Choose(15, 3));
            AssertClose(0.2, (double)Choose(14, 2) / Choose(15, 3));
        }

        // 13-Quantifying-Uncertainity/ex_30
        [Fact]
        public void Ch13Ex30PitProbabilityOnePercent()
        {
            double[] p = FrontierPosteriors(Independent(0.01));
            AssertClose(PitGivenBreezes(Independent(0.01), 13), p[0]);
            AssertClose(PitGivenBreezes(Independent(0.01), 22), p[1]);
            // [2,2] is almost surely the pit, [1,3] almost surely safe
            Assert.True(p[1] > 0.98);
            Assert.True(p[0] < 0.02);
            Assert.Equal((0.0197, 0.9902), (Math.Round(p[0], 4), Math.Round(p[1], 4))); // as in the community answer
            // with prior 0.2, the values of the chapter: 0.31 and 0.86
            double[] book = FrontierPosteriors(Independent(0.2));
            AssertClose(0.31, book[0], 0.005);
            AssertClose(0.86, book[1], 0.005);
        }

        // 13-Quantifying-Uncertainity/ex_28
        [Fact]
        public void Ch13Ex28NaiveBayesTextCategorization()
        {
            // a toy bag-of-words corpus over the words ball, goal, team, vote,
            // law, party, the last attribute being the category
            string[] words = { "ball", "goal", "team", "vote", "law", "party" };
            LF.DataSetSpecification spec = new LF.DataSetSpecification();
            foreach (string w in words)
            {
                spec.defineStringAttribute(w, new[] { "0", "1" });
            }
            spec.defineStringAttribute("category", new[] { "sport", "politics" });
            LF.DataSet ds = new LF.DataSet(spec);
            foreach (string row in new[]
            {
                "1,1,0,0,0,0,sport", "1,0,1,0,0,0,sport", "0,1,1,0,0,1,sport", "1,1,1,0,0,0,sport",
                "0,0,0,1,1,0,politics", "0,0,0,1,0,1,politics", "1,0,0,0,1,1,politics", "0,0,0,1,1,1,politics"
            })
            {
                ds.add(LF.DataSetFactory.exampleFromString(row, spec, ","));
            }
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(ds);
            string[][] documents =
            {
                // "ball goal", as in the community answer
                new[] { "1,1,0,0,0,0", "sport" }, new[] { "0,0,1,0,0,0", "sport" },
                new[] { "0,0,0,1,1,0", "politics" }, new[] { "0,0,0,0,0,1", "politics" }
            };
            foreach (string[] d in documents)
            {
                // the category of the example is not used by the prediction
                LF.Example e = LF.DataSetFactory.exampleFromString(d[0] + ",sport", spec, ",");
                Assert.Equal(d[1], nb.predict(e));
                // the class probability is the prior times the word likelihoods,
                // from the counts with add-one smoothing
                foreach (string c in new[] { "sport", "politics" })
                {
                    List<LF.Example> inClass = ds.examples.Where(x => x.targetValue() == c).ToList();
                    double expected = (inClass.Count + 1.0) / (ds.size() + 2);
                    foreach (string w in words)
                    {
                        int count = inClass.Count(x => x.getAttributeValueAsString(w) == e.getAttributeValueAsString(w));
                        expected *= (count + 1.0) / (inClass.Count + 2);
                    }
                    Assert.Equal(expected, nb.classProbability(c, e), 12);
                }
            }
        }
            private static List<Room> Neighbours(Room square)
        {
            int x = square.getX(), y = square.getY();
            return new[] { new Room(x - 1, y), new Room(x + 1, y), new Room(x, y - 1), new Room(x, y + 1) }
                .Where(r => r.getX() >= 1 && r.getX() <= 4 && r.getY() >= 1 && r.getY() <= 4).ToList();
        }

        // P(pit or wumpus) of each candidate square, from the full joint
        // distribution of the pits of the frontier (Section 13.6) and by
        // counting the wumpus squares that agree with the stenches
        private static Dictionary<Room, double> DangerByEnumeration(
            IDictionary<Room, (bool breeze, bool stench)> observations, List<Room> candidates)
        {
            List<Room> frontier = observations.Keys.SelectMany(s => Neighbours(s)).Where(n => !observations.ContainsKey(n))
                .Distinct().ToList();
            double[] pitMass = new double[frontier.Count];
            double total = 0;
            for (int mask = 0; mask < 1 << frontier.Count; mask++)
            {
                HashSet<Room> holes = new HashSet<Room>(frontier.Where((s, i) => (mask >> i & 1) == 1));
                if (!observations.All(o => o.Value.breeze == Neighbours(o.Key).Any(holes.Contains)))
                {
                    continue;
                }
                double p = frontier.Aggregate(1.0, (w, s) => w * (holes.Contains(s) ? 0.2 : 0.8));
                total += p;
                for (int i = 0; i < frontier.Count; i++)
                {
                    if (holes.Contains(frontier[i]))
                    {
                        pitMass[i] += p;
                    }
                }
            }
            List<Room> wumpus = new List<Room>();
            for (int x = 1; x <= 4; x++)
            {
                for (int y = 1; y <= 4; y++)
                {
                    Room w = new Room(x, y);
                    if (!w.Equals(new Room(1, 1)) && !observations.ContainsKey(w) &&
                        observations.All(o => o.Value.stench == Neighbours(o.Key).Contains(w)))
                    {
                        wumpus.Add(w);
                    }
                }
            }
            Dictionary<Room, double> result = new Dictionary<Room, double>();
            foreach (Room square in candidates)
            {
                int i = frontier.IndexOf(square);
                double pPit = i >= 0 ? pitMass[i] / total : 0.2;
                result[square] = 1 - (1 - pPit) * (1 - (wumpus.Contains(square) ? 1.0 / wumpus.Count : 0.0));
            }
            return result;
        }

        // a random 4x4 cave: a pit in each square but [1,1] with probability
        // 0.2, the wumpus and the gold anywhere but [1,1]
        private static WumpusCave RandomCave(Random random)
        {
            WumpusCave cave = new WumpusCave(4, 4);
            List<Room> others = new List<Room>();
            for (int x = 1; x <= 4; x++)
            {
                for (int y = 1; y <= 4; y++)
                {
                    if (x != 1 || y != 1)
                    {
                        others.Add(new Room(x, y));
                    }
                }
            }
            foreach (Room r in others)
            {
                cave.setPit(r, random.NextDouble() < 0.2);
            }
            cave.setWumpus(others[random.Next(others.Count)]);
            cave.setGold(others[random.Next(others.Count)]);
            return cave;
        }

        // the payoffs to Agent 1, who believes P(a) = 0.4, P(b) = 0.3 and P(a or b) = pOr,
        // when Agent 2 bets on a, on b and on not (a or b) at the odds Agent 1
        // considers fair (Figure 13.2), on the worlds (a, b) TT, TF, FT, FF
        private static double[] deFinettiPayoffs(double pOr, double stake = 10)
        {
            var payoffs = new List<double>();
            foreach (bool a in new[] { true, false })
            {
                foreach (bool b in new[] { true, false })
                {
                    double total = 0;
                    foreach (var (holds, p) in new[] { (a, 0.4), (b, 0.3) })
                    {
                        total += holds ? -stake * (1 - p) : stake * p;
                    }
                    total += a || b ? stake * (1 - pOr) : -stake * pOr;
                    payoffs.Add(Math.Round(total, 9));
                }
            }
            return payoffs.ToArray();
        }

        // 13-Quantifying-Uncertainity/ex_4
        [Fact]
        public void Ch13Ex4DeFinettiBetsOnTwoPropositions()
        {
            // as in the community answer: P(a & b) = 0.2, the two tables of payoffs, and
            // zero expectation
            AssertClose(0.2, 0.4 + 0.3 - 0.5);
            Assert.Equal(new double[] { -8, 2, 2, 2 }, deFinettiPayoffs(0.5));
            Assert.Equal(new double[] { -10, 0, 0, 0 }, deFinettiPayoffs(0.7));
            foreach (var (pOr, joint) in new[] { (0.5, new[] { 0.2, 0.2, 0.1, 0.5 }), (0.7, new[] { 0.0, 0.4, 0.3, 0.3 }) })
            {
                FullJointDistribution d = new FullJointDistribution(joint, A, B);
                AssertClose(0.4, d.enumerateJoint(Is(A, true)));
                AssertClose(0.3, d.enumerateJoint(Is(B, true)));
                AssertClose(pOr, 1 - d.getValue(false, false));
                double[] payoffs = deFinettiPayoffs(pOr);
                AssertClose(0, Enumerable.Range(0, 4).Sum(i => joint[i] * payoffs[i]));
            }
        }

        // 13-Quantifying-Uncertainity/ex_5
        [Fact]
        public void Ch13Ex5AtomicEventsAreExclusiveAndExhaustive()
        {
            // as in the community answer: atomic events exclude each other, cover
            // everything, and their disjunction over the models of a proposition is
            // equivalent to it
            Func<string, bool> valid = s => new PLTTEntails().isEntailed(new PLKnowledgeBase(), new PLParser().parse(s));
            Func<string, string, bool> entails = (kb, query) =>
            {
                PLKnowledgeBase k = new PLKnowledgeBase();
                k.tell(kb);
                return new PLTTEntails().isEntailed(k, new PLParser().parse(query));
            };
            List<string> atoms = Enumerable.Range(0, 8).Select(i => "(" + string.Join(" & ", Enumerable.Range(1, 3)
                .Select(j => (((i >> (3 - j)) & 1) == 0 ? "" : "~") + "X" + j)) + ")").ToList();
            for (int i = 0; i < 8; i++)
            {
                for (int j = i + 1; j < 8; j++)
                {
                    Assert.True(entails(atoms[i] + " & " + atoms[j], "A & ~A"));
                }
            }
            Assert.True(valid(string.Join(" | ", atoms)));
            foreach (string phi in new[] { "X1 => (X2 | ~X3)", "(X1 <=> X2) & X3", "X1 | X2 | X3" })
            {
                string dnf = string.Join(" | ", atoms.Where(a => entails(a, phi)));
                Assert.True(valid("(" + dnf + ") <=> (" + phi + ")"));
            }
        }

        // 13-Quantifying-Uncertainity/ex_7
        [Fact]
        public void Ch13Ex7PokerHands()
        {
            // as in the community answer: hands, royal flushes and fours of a kind
            long hands = Choose(52, 5);
            Assert.Equal(2598960L, hands);
            Assert.Equal(649740L, hands / 4);
            Assert.Equal(0L, hands % 4);
            int fours = 0;
            for (int rank = 0; rank < 13; rank++)
            {
                for (int kicker = 0; kicker < 52; kicker++)
                {
                    fours += kicker / 4 != rank ? 1 : 0;
                }
            }
            Assert.Equal(624, fours);
            Assert.Equal(4165L, hands / fours);
            Assert.Equal(0L, hands % fours);
        }

        private static double pWin(int a, int b)
        {
            return a == 0 ? 1 : b == 0 ? 0 : (pWin(a - 1, b) + pWin(a, b - 1)) / 2;
        }

        // 13-Quantifying-Uncertainity/ex_10
        [Fact]
        public void Ch13Ex10TheProblemOfPoints()
        {
            // as in the community answer: E, needing 3 points against 5, wins with
            // probability 99/128 (dyadic, so exact in a double)
            Assert.Equal(99.0 / 128, pWin(3, 5));
            for (int a = 1; a <= 6; a++)
            {
                for (int b = 1; b <= 6; b++)
                {
                    int n = a + b - 1;
                    double sum = 0;
                    for (int k = a; k <= n; k++)
                    {
                        sum += Choose(n, k);
                    }
                    Assert.Equal(sum / Math.Pow(2, n), pWin(a, b));
                }
            }
        }

        // the payouts of the slot machine of exercises 13.11 and 13.12 on the 64 equally
        // likely outcomes of its three reels
        private static List<int> slotPayouts(int bar, int bell)
        {
            string[] symbols = { "BAR", "BELL", "LEMON", "CHERRY" };
            var payouts = new List<int>();
            foreach (string r0 in symbols)
            {
                foreach (string r1 in symbols)
                {
                    foreach (string r2 in symbols)
                    {
                        if (r0 == r1 && r1 == r2)
                        {
                            payouts.Add(r0 == "BAR" ? bar : r0 == "BELL" ? bell : r0 == "LEMON" ? 5 : 3);
                        }
                        else if (r0 == "CHERRY" && r1 == "CHERRY")
                        {
                            payouts.Add(2);
                        }
                        else
                        {
                            payouts.Add(r0 == "CHERRY" ? 1 : 0);
                        }
                    }
                }
            }
            return payouts;
        }

        // 13-Quantifying-Uncertainity/ex_11
        [Fact]
        public void Ch13Ex11PaybackOfTheSlotMachine()
        {
            List<int> payouts = slotPayouts(20, 15);
            Assert.Equal(64, payouts.Count);
            Assert.Equal(61, payouts.Sum()); // payback 61/64, as in the community answer
            Assert.Equal(19, payouts.Count(w => w > 0)); // 19/64, as in the community answer
            Assert.Equal(7, payouts.Count(w => w > 1)); // 7/64, as in the community answer
            // Wald's identity: the coins decrease by at most 1 per play, so the player
            // goes broke exactly at 0, after 10 / (1 - 61/64) = 640/3 plays on average,
            // as in the community answer
            Assert.Equal((640, 3), (10 * 64, 64 - payouts.Sum()));
        }

        // 13-Quantifying-Uncertainity/ex_12
        [Fact]
        public void Ch13Ex12PlaysOfTheSlotMachineUntilBroke()
        {
            // as in the community answer: payback 63/64, a payout with probability 19/64
            // (7/64 a net gain), mean 512 plays (Wald) and median 15 plays from 8 coins
            List<int> payouts = slotPayouts(21, 16);
            Assert.Equal(63, payouts.Sum());
            Assert.Equal(19, payouts.Count(w => w > 0));
            Assert.Equal(7, payouts.Count(w => w > 1));
            Assert.Equal(512, 8 * 64 / (64 - payouts.Sum()));
            var coins = new Dictionary<int, double> { [8] = 1.0 };
            double broke = 0;
            int t = 0;
            while (broke < 0.5)
            {
                t++;
                var next = new Dictionary<int, double>();
                foreach (var entry in coins)
                {
                    foreach (int w in payouts)
                    {
                        int c = entry.Key - 1 + w;
                        if (c == 0)
                        {
                            broke += entry.Value / 64;
                        }
                        else
                        {
                            next[c] = (next.TryGetValue(c, out double q) ? q : 0) + entry.Value / 64;
                        }
                    }
                }
                coins = next;
            }
            Assert.Equal(15, t);
            AssertClose(0.514, broke, 5e-4);
        }

        // the probability that a word of n bits plus a parity bit, each flipped with
        // probability eps, has at most one error
        private static double parityCorrect(double eps, int n)
        {
            return Math.Pow(1 - eps, n + 1) + (n + 1) * eps * Math.Pow(1 - eps, n);
        }

        // 13-Quantifying-Uncertainity/ex_13
        [Fact]
        public void Ch13Ex13LongestWordWithOneParityBit()
        {
            int n = 1;
            while (parityCorrect(0.001, n + 1) >= 1 - 0.01)
            {
                n++;
            }
            Assert.Equal(147, n); // as in the community answer
            Assert.Equal(0.990125, Math.Round(parityCorrect(0.001, 147), 6)); // as in the community answer
            Assert.Equal(0.989998, Math.Round(parityCorrect(0.001, 148), 6)); // as in the community answer
        }

        // 13-Quantifying-Uncertainity/ex_14
        [Fact]
        public void Ch13Ex14LongestWordWithTwiceTheErrorRate()
        {
            // as in the community answer: with eps = 0.002 and delta = 0.01 the largest n is 73
            int n = 0;
            while (parityCorrect(0.002, n + 1) >= 1 - 0.01)
            {
                n++;
            }
            Assert.Equal(73, n);
            AssertClose(0.99018, parityCorrect(0.002, 73), 1e-5);
            AssertClose(0.98992, parityCorrect(0.002, 74), 1e-5);
        }

        // 13-Quantifying-Uncertainity/ex_17
        [Fact]
        public void Ch13Ex17TossesOfACoinOfUnknownBias()
        {
            // as in the community answer: with x equal to 0.9 or 0.1, P(H2) = 0.5 but
            // P(H2 | H1) = 0.82
            RandVar bias = new RandVar("Bias", new BooleanDomain());
            RandVar h1 = new RandVar("H1", new BooleanDomain());
            RandVar h2 = new RandVar("H2", new BooleanDomain());
            FullCPTNode biasNode = new FullCPTNode(bias, new[] { 0.5, 0.5 });
            new FullCPTNode(h1, new[] { 0.9, 0.1, 0.1, 0.9 }, biasNode);
            new FullCPTNode(h2, new[] { 0.9, 0.1, 0.1, 0.9 }, biasNode);
            BayesianNetwork bn = new BayesNet(biasNode);
            Func<AssignmentProposition[], double> h2Given = e =>
                new EnumerationAsk().ask(new RandomVariable[] { h2 }, e, bn).getValues()[0];
            AssertClose(0.5, h2Given(new AssignmentProposition[0]));
            AssertClose(0.82, h2Given(new[] { Is(h1, true) }));
            AssertClose(0.9, h2Given(new[] { Is(h1, true), Is(bias, true) }));
            AssertClose(0.1, h2Given(new[] { Is(h1, true), Is(bias, false) }));
        }

        // 13-Quantifying-Uncertainity/ex_25
        [Fact]
        public void Ch13Ex25ConditionalIndependenceFromTheEntriesOfTheJoint()
        {
            // as in the community answer: X and Y are independent given Z iff ag = ce and
            // bh = df, the entries a, ..., h on the worlds (x, y, z) from all true to all false
            Func<double[], bool> condIndep = entries =>
            {
                FullJointDistribution d = Joint((x, y, z) => entries[(x ? 0 : 4) + (y ? 0 : 2) + (z ? 0 : 1)]);
                return new[] { true, false }.All(y => new[] { true, false }.All(z =>
                    Math.Abs(P(d, new[] { Is(A, true) }, Is(B, y), Is(C, z)) - P(d, new[] { Is(A, true) }, Is(C, z))) < 1e-9));
            };
            Random random = new Random(25);
            for (int trial = 0; trial < 50; trial++)
            {
                double pz = random.NextDouble();
                double[] px = { random.NextDouble(), random.NextDouble() }, py = { random.NextDouble(), random.NextDouble() };
                double[] ent = new double[8];
                for (int w = 0; w < 8; w++)
                {
                    bool x = w < 4, y = (w & 2) == 0, z = (w & 1) == 0;
                    int i = z ? 0 : 1;
                    ent[w] = (z ? pz : 1 - pz) * (x ? px[i] : 1 - px[i]) * (y ? py[i] : 1 - py[i]);
                }
                Assert.True(condIndep(ent));
                AssertClose(ent[0] * ent[6], ent[2] * ent[4], 1e-12);
                AssertClose(ent[1] * ent[7], ent[3] * ent[5], 1e-12);
                double[] noisy = ent.Select(v => v + random.NextDouble()).ToArray();
                double total = noisy.Sum();
                noisy = noisy.Select(v => v / total).ToArray();
                bool both = Math.Abs(noisy[0] * noisy[6] - noisy[2] * noisy[4]) < 1e-9
                    && Math.Abs(noisy[1] * noisy[7] - noisy[3] * noisy[5]) < 1e-9;
                Assert.Equal(both, condIndep(noisy));
            }
        }

        // 13-Quantifying-Uncertainity/ex_31
        [Fact]
        public void Ch13Ex31ProbabilisticWumpusAgentTakesTheLeastRisk()
        {
            int risks = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                WumpusEnvironment env = new WumpusEnvironment(RandomCave(new Random(seed)));
                ProbabilisticWumpusAgent agent = new ProbabilisticWumpusAgent(4);
                env.addAgent(agent);
                for (int t = 0; t < 200 && !env.isDone(); t++)
                {
                    int taken = agent.getRisks().Count;
                    env.step();
                    if (agent.getRisks().Count > taken)
                    {
                        // no unvisited square was provably safe
                        risks++;
                        (Room target, List<Room> candidates) = agent.getRisks()[agent.getRisks().Count - 1];
                        Assert.DoesNotContain(agent.squares(), s => !agent.getVisited().Contains(s) && agent.isSafe(s));
                        Dictionary<Room, double> danger = DangerByEnumeration(agent.getObservations(), candidates);
                        Assert.Equal(danger.Values.Min(), danger[target], 9);
                    }
                }
            }
            Assert.True(risks > 10, risks + " risks");
        }
    }
}
