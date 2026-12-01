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
        }

        // 13-Quantifying-Uncertainity/ex_18
        [Fact]
        public void Ch13Ex18RareDisease()
        {
            RandVar disease = new RandVar("Disease", new BooleanDomain());
            double p = PosteriorOfCause(disease, 1.0 / 10000, 0.99, 0.01);
            AssertClose(Bayes(1.0 / 10000, 0.99, 0.01), p, 1e-12);
            Assert.True(p < 0.01);
        }

        // 13-Quantifying-Uncertainity/ex_19
        [Fact]
        public void Ch13Ex19RarerDisease()
        {
            RandVar disease = new RandVar("Disease", new BooleanDomain());
            double p = PosteriorOfCause(disease, 1.0 / 100000, 0.99, 0.01);
            AssertClose(Bayes(1.0 / 100000, 0.99, 0.01), p, 1e-12);
            Assert.True(p < PosteriorOfCause(disease, 1.0 / 10000, 0.99, 0.01));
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
        }

        // 13-Quantifying-Uncertainity/ex_26
        [Fact]
        public void Ch13Ex26BlueTaxi()
        {
            RandVar blue = new RandVar("Blue", new BooleanDomain());
            AssertClose(Bayes(0.1, 0.75, 0.25), PosteriorOfCause(blue, 0.1, 0.75, 0.25));
            Assert.True(PosteriorOfCause(blue, 0.1, 0.75, 0.25) < 0.5);
            AssertClose(0.75, PosteriorOfCause(blue, 0.5, 0.75, 0.25));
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
