using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.approx;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.example;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class BayesInferenceTest
    {
        private const double EXACT = ProbUtil.DEFAULT_ROUNDING_THRESHOLD;

        private static void AssertClose(double expected, double actual, double delta)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        private static void AssertClose(double[] expected, double[] actual, double delta)
        {
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                AssertClose(expected[i], actual[i], delta);
            }
        }

        private static AssignmentProposition[] Evidence(params object[] varsAndValues)
        {
            AssignmentProposition[] e = new AssignmentProposition[varsAndValues.Length / 2];
            for (int i = 0; i < e.Length; i++)
            {
                e[i] = new AssignmentProposition((RandomVariable)varsAndValues[2 * i], varsAndValues[2 * i + 1]);
            }
            return e;
        }

        private static void InferenceOnToothacheCavityCatchNetwork(BayesInference bayesInference)
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructToothacheCavityCatchNetwork();
            RandomVariable[] cavity = new RandomVariable[] { ExampleRV.CAVITY_RV };

            CategoricalDistribution d = bayesInference.ask(cavity, Evidence(), bn);
            AssertClose(new double[] { 0.2, 0.8 }, d.getValues(), EXACT);

            // P(Cavity | toothache) = <0.6, 0.4>
            d = bayesInference.ask(cavity, Evidence(ExampleRV.TOOTHACHE_RV, true), bn);
            AssertClose(new double[] { 0.6, 0.4 }, d.getValues(), EXACT);

            // P(Cavity | toothache, catch) = <0.871, 0.129>
            d = bayesInference.ask(cavity, Evidence(ExampleRV.TOOTHACHE_RV, true, ExampleRV.CATCH_RV, true), bn);
            AssertClose(new double[] { 0.8709677419354839, 0.12903225806451615 }, d.getValues(), EXACT);
        }

        private static void InferenceOnBurglaryAlarmNetwork(BayesInference bayesInference)
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();

            // P(Alarm | ~b, ~e, j, m)
            CategoricalDistribution d = bayesInference.ask(new RandomVariable[] { ExampleRV.ALARM_RV },
                Evidence(ExampleRV.BURGLARY_RV, false, ExampleRV.EARTHQUAKE_RV, false,
                    ExampleRV.JOHN_CALLS_RV, true, ExampleRV.MARY_CALLS_RV, true), bn);
            AssertClose(new double[] { 0.5577689243027888, 0.44223107569721115 }, d.getValues(), EXACT);

            // P(Burglary | JohnCalls = true, MaryCalls = true) = <0.284, 0.716>
            d = bayesInference.ask(new RandomVariable[] { ExampleRV.BURGLARY_RV },
                Evidence(ExampleRV.JOHN_CALLS_RV, true, ExampleRV.MARY_CALLS_RV, true), bn);
            AssertClose(new double[] { 0.2841718353643929, 0.7158281646356071 }, d.getValues(), EXACT);

            // P(JohnCalls | Burglary = true)
            d = bayesInference.ask(new RandomVariable[] { ExampleRV.JOHN_CALLS_RV },
                Evidence(ExampleRV.BURGLARY_RV, true), bn);
            AssertClose(new double[] { 0.8490169999999999, 0.15098299999999998 }, d.getValues(), EXACT);
        }

        [Fact]
        public void EnumerationAskOnToothacheCavityCatchNetwork()
        {
            InferenceOnToothacheCavityCatchNetwork(new EnumerationAsk());
        }

        [Fact]
        public void EnumerationAskOnBurglaryAlarmNetwork()
        {
            InferenceOnBurglaryAlarmNetwork(new EnumerationAsk());
        }

        [Fact]
        public void EliminationAskOnToothacheCavityCatchNetwork()
        {
            InferenceOnToothacheCavityCatchNetwork(new EliminationAsk());
        }

        [Fact]
        public void EliminationAskOnBurglaryAlarmNetwork()
        {
            InferenceOnBurglaryAlarmNetwork(new EliminationAsk());
        }

        [Fact]
        public void QueryVariablesThatAreAlsoEvidence()
        {
            // a query variable with a value in e has probability 1 for that
            // value; MAKE-FACTOR removes evidence variables from the factors,
            // which made the last product of ELIMINATION-ASK miss it
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            foreach (BayesInference inference in new BayesInference[] { new EliminationAsk(), new EnumerationAsk() })
            {
                CategoricalDistribution d = inference.ask(new RandomVariable[] { ExampleRV.BURGLARY_RV },
                    Evidence(ExampleRV.BURGLARY_RV, true, ExampleRV.JOHN_CALLS_RV, true), bn);
                AssertClose(new double[] { 1.0, 0.0 }, d.getValues(), EXACT);

                // P(Alarm, Burglary | a, j, m) = P(Burglary | a) for Alarm = true, 0 otherwise
                double[] pb = inference.ask(new RandomVariable[] { ExampleRV.BURGLARY_RV }, Evidence(ExampleRV.ALARM_RV, true), bn).getValues();
                d = inference.ask(new RandomVariable[] { ExampleRV.ALARM_RV, ExampleRV.BURGLARY_RV },
                    Evidence(ExampleRV.ALARM_RV, true, ExampleRV.JOHN_CALLS_RV, true, ExampleRV.MARY_CALLS_RV, true), bn);
                AssertClose(new double[] { pb[0], pb[1], 0.0, 0.0 }, d.getValues(), EXACT);
            }
        }

        [Fact]
        public void EnumerationAndEliminationAgreeOnAJointQuery()
        {
            // P(JohnCalls, MaryCalls | burglary), with the variables in the
            // order of the query
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            RandomVariable[] X = new RandomVariable[] { ExampleRV.MARY_CALLS_RV, ExampleRV.JOHN_CALLS_RV };
            AssignmentProposition[] e = Evidence(ExampleRV.BURGLARY_RV, true);
            CategoricalDistribution enumeration = new EnumerationAsk().ask(X, e, bn);
            CategoricalDistribution elimination = new EliminationAsk().ask(X, e, bn);
            Assert.True(enumeration.getFor().SequenceEqual(X));
            Assert.True(elimination.getFor().SequenceEqual(X));
            AssertClose(enumeration.getValues(), elimination.getValues(), EXACT);
            AssertClose(1.0, elimination.getSum(), EXACT);
            // P(m, j | b) = sum_a P(a | b) P(j | a) P(m | a), with
            // P(a | b) = 0.002 * 0.95 + 0.998 * 0.94
            double pa = 0.002 * 0.95 + 0.998 * 0.94;
            AssertClose(pa * 0.9 * 0.7 + (1 - pa) * 0.05 * 0.01,
                elimination.getValue(new AssignmentProposition(ExampleRV.JOHN_CALLS_RV, true),
                    new AssignmentProposition(ExampleRV.MARY_CALLS_RV, true)), EXACT);
        }

        private static void AssertTrace(List<(RandomVariable var, ISet<RandomVariable> scope)> trace,
            params (RandomVariable var, RandomVariable[] scope)[] expected)
        {
            Assert.Equal(expected.Length, trace.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i].var, trace[i].var);
                Assert.True(trace[i].scope.SetEquals(expected[i].scope));
            }
        }

        [Fact]
        public void EliminationAskWithAnOrderAndATrace()
        {
            // [Section 13.3.2] the default order sums out Alarm, which makes
            // f(B, E), and then Earthquake, which makes f(B)
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            RandomVariable[] X = { ExampleRV.BURGLARY_RV };
            AssignmentProposition[] e = Evidence(ExampleRV.JOHN_CALLS_RV, true, ExampleRV.MARY_CALLS_RV, true);
            var trace = new List<(RandomVariable var, ISet<RandomVariable> scope)>();
            CategoricalDistribution d = new EliminationAsk().eliminationAsk(X, e, bn, null, trace);
            AssertClose(new double[] { 0.2841718353643929, 0.7158281646356071 }, d.getValues(), EXACT);
            AssertTrace(trace, (ExampleRV.ALARM_RV, new RandomVariable[] { ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV }),
                (ExampleRV.EARTHQUAKE_RV, new RandomVariable[] { ExampleRV.BURGLARY_RV }));
            // summing out Earthquake first makes f(A, B) instead, with the
            // same answer
            trace.Clear();
            d = new EliminationAsk().eliminationAsk(X, e, bn,
                new RandomVariable[] { ExampleRV.EARTHQUAKE_RV, ExampleRV.ALARM_RV }, trace);
            AssertClose(new double[] { 0.2841718353643929, 0.7158281646356071 }, d.getValues(), EXACT);
            AssertTrace(trace, (ExampleRV.EARTHQUAKE_RV, new RandomVariable[] { ExampleRV.ALARM_RV, ExampleRV.BURGLARY_RV }),
                (ExampleRV.ALARM_RV, new RandomVariable[] { ExampleRV.BURGLARY_RV }));
            // with no evidence the calls are hidden too: summed out first they
            // leave factors of Alarm alone, and every order gives the prior
            RandomVariable[] hidden = { ExampleRV.EARTHQUAKE_RV, ExampleRV.ALARM_RV, ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV };
            foreach (IEnumerable<RandomVariable> permutation in Permutations(hidden))
            {
                List<RandomVariable> order = permutation.ToList();
                trace.Clear();
                d = new EliminationAsk().eliminationAsk(X, Evidence(), bn, order, trace);
                AssertClose(0.001, d.getValues()[0], EXACT);
                Assert.Equal(order, trace.Select(t => t.var).ToList());
            }
            trace.Clear();
            new EliminationAsk().eliminationAsk(X, Evidence(), bn, new RandomVariable[]
            {
                ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV, ExampleRV.ALARM_RV, ExampleRV.EARTHQUAKE_RV
            }, trace);
            AssertTrace(trace, (ExampleRV.JOHN_CALLS_RV, new RandomVariable[] { ExampleRV.ALARM_RV }),
                (ExampleRV.MARY_CALLS_RV, new RandomVariable[] { ExampleRV.ALARM_RV }),
                (ExampleRV.ALARM_RV, new RandomVariable[] { ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV }),
                (ExampleRV.EARTHQUAKE_RV, new RandomVariable[] { ExampleRV.BURGLARY_RV }));
            Assert.Throws<ArgumentException>(() => new EliminationAsk().eliminationAsk(X,
                Evidence(ExampleRV.JOHN_CALLS_RV, true), bn, new RandomVariable[] { ExampleRV.ALARM_RV }, null));
        }

        private static IEnumerable<IEnumerable<T>> Permutations<T>(IList<T> items)
        {
            if (items.Count == 0)
            {
                yield return Enumerable.Empty<T>();
                yield break;
            }
            for (int i = 0; i < items.Count; i++)
            {
                T first = items[i];
                List<T> rest = items.Where((_, k) => k != i).ToList();
                foreach (IEnumerable<T> tail in Permutations(rest))
                {
                    yield return new[] { first }.Concat(tail);
                }
            }
        }

        [Fact]
        public void EliminationAskWithANonBooleanVariable()
        {
            RandVar weather = new RandVar("Weather", new ArbitraryTokenDomain("sunny", "rain", "cloudy", "snow"));
            RandVar umbrella = new RandVar("Umbrella", new BooleanDomain());
            FullCPTNode weatherNode = new FullCPTNode(weather, new double[] { 0.6, 0.1, 0.29, 0.01 });
            new FullCPTNode(umbrella, new double[] { 0.1, 0.9, 0.8, 0.2, 0.3, 0.7, 0.5, 0.5 }, weatherNode);
            BayesianNetwork bn = new BayesNet(weatherNode);
            AssignmentProposition[] e = Evidence(umbrella, true);
            CategoricalDistribution d = new EliminationAsk().ask(new RandomVariable[] { weather }, e, bn);
            double[] unnormalized = { 0.6 * 0.1, 0.1 * 0.8, 0.29 * 0.3, 0.01 * 0.5 };
            AssertClose(Util.normalize(unnormalized), d.getValues(), EXACT);
            AssertClose(d.getValues(), new EnumerationAsk().ask(new RandomVariable[] { weather }, e, bn).getValues(), EXACT);
            AssertClose(d.getValues()[2], d.getValue("cloudy"), EXACT);
        }

        [Fact]
        public void PriorSampleWithAMockRandomizer()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            PriorSample ps = new PriorSample(new MockRandomizer(new double[] { 0.5, 0.5, 0.5, 0.5 }));
            Dictionary<RandomVariable, object> evnt = ps.priorSample(bn);
            Assert.Equal(4, evnt.Count);
            Assert.Equal(true, evnt.GetValueOrDefault(ExampleRV.CLOUDY_RV));
            Assert.Equal(false, evnt.GetValueOrDefault(ExampleRV.SPRINKLER_RV));
            Assert.Equal(true, evnt.GetValueOrDefault(ExampleRV.RAIN_RV));
            Assert.Equal(true, evnt.GetValueOrDefault(ExampleRV.WET_GRASS_RV));
        }

        [Fact]
        public void PriorSampleFrequenciesMatchTheJointDistribution()
        {
            // P(c, ~s, r, w) = 0.5 * 0.9 * 0.8 * 0.9 = 0.324
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            PriorSample ps = new PriorSample(new CSharpRandomizer(new Random(13)));
            int n = 20000, hits = 0;
            for (int i = 0; i < n; i++)
            {
                Dictionary<RandomVariable, object> x = ps.priorSample(bn);
                if ((bool)x.GetValueOrDefault(ExampleRV.CLOUDY_RV) && !(bool)x.GetValueOrDefault(ExampleRV.SPRINKLER_RV) && (bool)x.GetValueOrDefault(ExampleRV.RAIN_RV) && (bool)x.GetValueOrDefault(ExampleRV.WET_GRASS_RV))
                {
                    hits++;
                }
            }
            AssertClose(0.324, (double)hits / n, 0.015);
        }

        [Fact]
        public void RejectionSamplingWithAMockRandomizer()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            RejectionSampling rs = new RejectionSampling(new PriorSample(new MockRandomizer(new double[] { 0.1 })));
            double[] estimate = rs.rejectionSampling(new RandomVariable[] { ExampleRV.RAIN_RV },
                Evidence(ExampleRV.SPRINKLER_RV, true), bn, 100).getValues();
            AssertClose(new double[] { 1.0, 0.0 }, estimate, EXACT);
        }

        [Fact]
        public void RejectionSamplingAsInTheBook()
        {
            // 4 variables and 100 samples: of the 100, 73 have Sprinkler =
            // false and are rejected, while 27 have Sprinkler = true; of the
            // 27, 8 have Rain = true and 19 have Rain = false.
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            double[] ma = new double[400];
            for (int i = 0; i < ma.Length; i += 4)
            {
                ma[i] = 0.5; // Cloudy=true
                if (i < 73 * 4)
                {
                    ma[i + 1] = 0.2; // Sprinkler=false
                    ma[i + 2] = 0.5; // Rain=true
                }
                else
                {
                    ma[i + 1] = 0.09; // Sprinkler=true
                    ma[i + 2] = i < (73 + 8) * 4 ? 0.5 : 0.9; // Rain=true or false
                }
                ma[i + 3] = 0.1; // WetGrass=true
            }
            RejectionSampling rs = new RejectionSampling(new PriorSample(new MockRandomizer(ma)));
            double[] estimate = rs.rejectionSampling(new RandomVariable[] { ExampleRV.RAIN_RV },
                Evidence(ExampleRV.SPRINKLER_RV, true), bn, 100).getValues();
            AssertClose(new double[] { 8.0 / 27.0, 19.0 / 27.0 }, estimate, EXACT);
        }

        [Fact]
        public void RejectionSamplingKeepsTheEventsConsistentWithTheEvidence()
        {
            var x = new Dictionary<RandomVariable, object>
            {
                { ExampleRV.CLOUDY_RV, true }, { ExampleRV.SPRINKLER_RV, false }, { ExampleRV.RAIN_RV, true }
            };
            Assert.True(RejectionSampling.isConsistent(x, new AssignmentProposition[0]));
            Assert.True(RejectionSampling.isConsistent(x, Evidence(ExampleRV.SPRINKLER_RV, false)));
            Assert.False(RejectionSampling.isConsistent(x, Evidence(ExampleRV.SPRINKLER_RV, true)));
            Assert.False(RejectionSampling.isConsistent(x, new[]
            {
                new AssignmentProposition(ExampleRV.CLOUDY_RV, true), new AssignmentProposition(ExampleRV.RAIN_RV, false)
            }));
        }

        [Fact]
        public void RejectionSamplingConvergesToTheExactPosterior()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            RandomVariable[] X = new RandomVariable[] { ExampleRV.RAIN_RV };
            AssignmentProposition[] e = Evidence(ExampleRV.SPRINKLER_RV, true);
            double[] exact = new EnumerationAsk().ask(X, e, bn).getValues();
            AssertClose(new double[] { 0.3, 0.7 }, exact, EXACT);
            RejectionSampling rs = new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(1))));
            AssertClose(exact, rs.ask(X, e, bn, 20000).getValues(), 0.03);
        }

        [Fact]
        public void LikelihoodWeightingWithAMockRandomizer()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            LikelihoodWeighting lw = new LikelihoodWeighting(new MockRandomizer(new double[] { 0.5, 0.5, 0.5, 0.5 }));
            double[] estimate = lw.likelihoodWeighting(new RandomVariable[] { ExampleRV.RAIN_RV },
                Evidence(ExampleRV.SPRINKLER_RV, true), bn, 1000).getValues();
            AssertClose(new double[] { 1.0, 0.0 }, estimate, EXACT);
        }

        [Fact]
        public void WeightedSampleAsInTheBook()
        {
            // P(Rain | Cloudy = true, WetGrass = true): Sprinkler = false is
            // sampled from <0.1, 0.9> and Rain = true from <0.8, 0.2>, so the
            // event [true, false, true, true] has weight 0.5 * 0.9 = 0.45
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            AssignmentProposition[] e = Evidence(ExampleRV.CLOUDY_RV, true, ExampleRV.WET_GRASS_RV, true);
            LikelihoodWeighting lw = new LikelihoodWeighting(new MockRandomizer(new double[] { 0.5, 0.5 }));
            Pair<Dictionary<RandomVariable, object>, double> x_w = lw.weightedSample(bn, e);
            Assert.Equal(false, x_w.getFirst().GetValueOrDefault(ExampleRV.SPRINKLER_RV));
            Assert.Equal(true, x_w.getFirst().GetValueOrDefault(ExampleRV.RAIN_RV));
            AssertClose(0.45, x_w.getSecond(), EXACT);

            lw = new LikelihoodWeighting(new MockRandomizer(new double[] { 0.5, 0.5 }));
            double[] estimate = lw.likelihoodWeighting(new RandomVariable[] { ExampleRV.RAIN_RV }, e, bn, 1).getValues();
            AssertClose(new double[] { 1.0, 0.0 }, estimate, EXACT);
        }

        [Fact]
        public void LikelihoodWeightingConvergesToTheExactPosterior()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            RandomVariable[] X = new RandomVariable[] { ExampleRV.RAIN_RV };
            AssignmentProposition[] e = Evidence(ExampleRV.CLOUDY_RV, true, ExampleRV.WET_GRASS_RV, true);
            double[] exact = new EliminationAsk().ask(X, e, bn).getValues();
            LikelihoodWeighting lw = new LikelihoodWeighting(new CSharpRandomizer(new Random(2)));
            AssertClose(exact, lw.ask(X, e, bn, 20000).getValues(), 0.03);
        }

        [Fact]
        public void GibbsAskWithAMockRandomizer()
        {
            // the mock randomizer always favours one kind of sample
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            MockRandomizer r = new MockRandomizer(new double[] { 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.6, 0.5, 0.5, 0.6, 0.5, 0.5 });
            double[] estimate = new GibbsAsk(r).gibbsAsk(new RandomVariable[] { ExampleRV.RAIN_RV },
                Evidence(ExampleRV.SPRINKLER_RV, true), bn, 1000).getValues();
            AssertClose(new double[] { 0, 1 }, estimate, 0.1);
        }

        [Fact]
        public void GibbsAskConvergesToTheExactPosterior()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            RandomVariable[] X = new RandomVariable[] { ExampleRV.RAIN_RV };
            AssignmentProposition[] e = Evidence(ExampleRV.SPRINKLER_RV, true);
            double[] estimate = new GibbsAsk(new CSharpRandomizer(new Random(3))).ask(X, e, bn, 10000).getValues();
            AssertClose(new double[] { 0.3, 0.7 }, estimate, 0.05);

            bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            X = new RandomVariable[] { ExampleRV.ALARM_RV };
            e = Evidence(ExampleRV.JOHN_CALLS_RV, true, ExampleRV.MARY_CALLS_RV, true);
            double[] exact = new EnumerationAsk().ask(X, e, bn).getValues();
            estimate = new GibbsAsk(new CSharpRandomizer(new Random(4))).ask(X, e, bn, 20000).getValues();
            AssertClose(exact, estimate, 0.05);
        }

        [Fact]
        public void SamplingAlgorithmsAgreeOnAParentChildNetwork()
        {
            // P(Parent = true | Child = true) = 0.7 * 0.8 / (0.7 * 0.8 + 0.3 * 0.2) = 0.903
            RandomVariable rvParent = new RandVar("Parent", new BooleanDomain());
            RandomVariable rvChild = new RandVar("Child", new BooleanDomain());
            FullCPTNode nodeParent = new FullCPTNode(rvParent, new double[] { 0.7, 0.3 });
            new FullCPTNode(rvChild, new double[] { 0.8, 0.2, 0.2, 0.8 }, nodeParent);
            BayesNet net = new BayesNet(nodeParent);
            RandomVariable[] rvX = new RandomVariable[] { rvParent };
            AssignmentProposition[] propE = Evidence(rvChild, true);
            double exact = 0.7 * 0.8 / (0.7 * 0.8 + 0.3 * 0.2);

            BayesSampleInference[] samplers =
            {
                new LikelihoodWeighting(new CSharpRandomizer(new Random(5))),
                new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(6)))),
                new GibbsAsk(new CSharpRandomizer(new Random(7)))
            };
            foreach (BayesSampleInference sampler in samplers)
            {
                AssertClose(exact, sampler.ask(rvX, propE, net, 5000).getValue(true), 0.03);
            }
        }

        // Parent with P(true) = p and Child equal to Parent
        private static BayesNet CopyNetwork(double p, out RandomVariable parent, out RandomVariable child)
        {
            parent = new RandVar("Parent", new BooleanDomain());
            child = new RandVar("Child", new BooleanDomain());
            FullCPTNode nodeParent = new FullCPTNode(parent, new double[] { p, 1 - p });
            new FullCPTNode(child, new double[] { 1, 0, 0, 1 }, nodeParent);
            return new BayesNet(nodeParent);
        }

        [Fact]
        public void ASingleVariableNetworkGivesItsPrior()
        {
            RandomVariable rain = new RandVar("Rain", new BooleanDomain());
            BayesNet bn = new BayesNet(new FullCPTNode(rain, new double[] { 0.3, 0.7 }));
            RandomVariable[] X = { rain };
            foreach (BayesInference exact in new BayesInference[] { new EnumerationAsk(), new EliminationAsk() })
            {
                AssertClose(new double[] { 0.3, 0.7 }, exact.ask(X, Evidence(), bn).getValues(), EXACT);
                // the query variable observed
                AssertClose(new double[] { 0.0, 1.0 }, exact.ask(X, Evidence(rain, false), bn).getValues(), EXACT);
            }
            AssertClose(new double[] { 0.3, 0.7 },
                new LikelihoodWeighting(new CSharpRandomizer(new Random(8))).ask(X, Evidence(), bn, 20000).getValues(), 0.02);
        }

        [Fact]
        public void ProbabilitiesZeroAndOne()
        {
            // a certain parent: every algorithm, sampling included, is exact
            BayesNet bn = CopyNetwork(1.0, out RandomVariable parent, out RandomVariable child);
            RandomVariable[] X = { child };
            foreach (BayesInference exact in new BayesInference[] { new EnumerationAsk(), new EliminationAsk() })
            {
                AssertClose(new double[] { 1.0, 0.0 }, exact.ask(X, Evidence(), bn).getValues(), EXACT);
            }
            BayesSampleInference[] samplers =
            {
                new LikelihoodWeighting(new CSharpRandomizer(new Random(9))),
                new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(10)))),
                new GibbsAsk(new CSharpRandomizer(new Random(11)))
            };
            foreach (BayesSampleInference sampler in samplers)
            {
                AssertClose(new double[] { 1.0, 0.0 }, sampler.ask(X, Evidence(), bn, 100).getValues(), EXACT);
                AssertClose(new double[] { 1.0, 0.0 },
                    sampler.ask(new RandomVariable[] { parent }, Evidence(child, true), bn, 100).getValues(), EXACT);
            }
            Dictionary<RandomVariable, object> x = new PriorSample(new CSharpRandomizer(new Random(12))).priorSample(bn);
            Assert.Equal(true, x[parent]);
            Assert.Equal(true, x[child]);
        }

        [Fact]
        public void EvidenceOfProbabilityZero()
        {
            // the child never differs from the parent: the evidence has
            // probability zero and every estimate is all zeros, not NaN
            RandomVariable parent = new RandVar("Parent", new BooleanDomain());
            RandomVariable child = new RandVar("Child", new BooleanDomain());
            RandomVariable other = new RandVar("Other", new BooleanDomain());
            FullCPTNode nodeParent = new FullCPTNode(parent, new double[] { 0.5, 0.5 });
            new FullCPTNode(child, new double[] { 1, 0, 0, 1 }, nodeParent);
            FullCPTNode nodeOther = new FullCPTNode(other, new double[] { 0.4, 0.6 });
            BayesNet bn = new BayesNet(nodeParent, nodeOther);
            RandomVariable[] X = { other };
            AssignmentProposition[] impossible = Evidence(parent, true, child, false);
            foreach (BayesInference exact in new BayesInference[] { new EnumerationAsk(), new EliminationAsk() })
            {
                Assert.Equal(new double[] { 0.0, 0.0 }, exact.ask(X, impossible, bn).getValues());
            }
            Assert.Equal(new double[] { 0.0, 0.0 },
                new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(13)))).ask(X, impossible, bn, 200).getValues());
            Assert.Equal(new double[] { 0.0, 0.0 },
                new LikelihoodWeighting(new CSharpRandomizer(new Random(14))).ask(X, impossible, bn, 200).getValues());
        }

        [Fact]
        public void SamplingASingleVariableNetwork()
        {
            // PRIOR-SAMPLE draws from the prior, and with no other variable
            // REJECTION-SAMPLING and GIBBS-ASK estimate the prior too
            RandomVariable rain = new RandVar("Rain", new BooleanDomain());
            BayesNet bn = new BayesNet(new FullCPTNode(rain, new double[] { 0.3, 0.7 }));
            PriorSample ps = new PriorSample(new CSharpRandomizer(new Random(21)));
            int rainy = 0;
            for (int i = 0; i < 20000; i++)
            {
                Dictionary<RandomVariable, object> x = ps.priorSample(bn);
                Assert.Single(x);
                rainy += true.Equals(x[rain]) ? 1 : 0;
            }
            AssertClose(0.3, rainy / 20000.0, 0.02);
            RandomVariable[] X = { rain };
            AssertClose(new double[] { 0.3, 0.7 },
                new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(22)))).ask(X, Evidence(), bn, 20000).getValues(), 0.02);
            AssertClose(new double[] { 0.3, 0.7 },
                new GibbsAsk(new CSharpRandomizer(new Random(23))).ask(X, Evidence(), bn, 20000).getValues(), 0.02);
        }

        [Fact]
        public void SamplingWithTheQueryVariableInTheEvidence()
        {
            // every sample agrees with the evidence, so all of them have the
            // observed value of the query variable: a point mass
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            RandomVariable[] X = { ExampleRV.RAIN_RV };
            BayesSampleInference[] samplers =
            {
                new RejectionSampling(new PriorSample(new CSharpRandomizer(new Random(24)))),
                new LikelihoodWeighting(new CSharpRandomizer(new Random(25))),
                new GibbsAsk(new CSharpRandomizer(new Random(26)))
            };
            foreach (BayesSampleInference sampler in samplers)
            {
                AssertClose(new double[] { 1.0, 0.0 },
                    sampler.ask(X, Evidence(ExampleRV.RAIN_RV, true, ExampleRV.SPRINKLER_RV, true), bn, 2000).getValues(), EXACT);
                AssertClose(new double[] { 0.0, 1.0 },
                    sampler.ask(X, Evidence(ExampleRV.RAIN_RV, false), bn, 2000).getValues(), EXACT);
            }
        }

        private static ISet<RandomVariable> Blanket(BayesianNetwork bn, RandomVariable X)
        {
            return new HashSet<RandomVariable>(bn.getNode(X).getMarkovBlanket().Select(n => n.getRandomVariable()));
        }

        [Fact]
        public void MarkovBlanket()
        {
            // [Figure 13.2] the alarm screens the burglary from the calls
            BayesianNetwork burglary = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            Assert.True(Blanket(burglary, ExampleRV.ALARM_RV).SetEquals(new RandomVariable[]
            {
                ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV, ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV
            }));
            Assert.True(Blanket(burglary, ExampleRV.BURGLARY_RV).SetEquals(new RandomVariable[]
            {
                ExampleRV.EARTHQUAKE_RV, ExampleRV.ALARM_RV
            }));
            Assert.True(Blanket(burglary, ExampleRV.JOHN_CALLS_RV).SetEquals(new RandomVariable[] { ExampleRV.ALARM_RV }));
            // [Figure 13.15a] Rain is in the blanket of Sprinkler as the other
            // parent of WetGrass
            BayesianNetwork sprinkler = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            Assert.True(Blanket(sprinkler, ExampleRV.SPRINKLER_RV).SetEquals(new RandomVariable[]
            {
                ExampleRV.CLOUDY_RV, ExampleRV.RAIN_RV, ExampleRV.WET_GRASS_RV
            }));
        }

        [Fact]
        public void DSeparationOnTheBurglaryAndSprinklerNetworks()
        {
            // [Figure 13.2] the causes of the alarm are independent until it,
            // or a call it makes, is observed
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            Assert.True(DSeparation.isDSeparated(bn, ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV));
            Assert.False(DSeparation.isDSeparated(bn, ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV, ExampleRV.ALARM_RV));
            Assert.False(DSeparation.isDSeparated(bn, ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV, ExampleRV.MARY_CALLS_RV));
            Assert.False(DSeparation.isDSeparated(bn, ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV));
            Assert.True(DSeparation.isDSeparated(bn, ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV, ExampleRV.ALARM_RV));
            Assert.True(DSeparation.isDSeparated(bn, new[] { ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV },
                new[] { ExampleRV.JOHN_CALLS_RV, ExampleRV.MARY_CALLS_RV }, new[] { ExampleRV.ALARM_RV }));
            // [Figure 13.15a] Sprinkler and Rain have the common cause Cloudy
            // and the common effect WetGrass
            bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            Assert.False(DSeparation.isDSeparated(bn, ExampleRV.SPRINKLER_RV, ExampleRV.RAIN_RV));
            Assert.True(DSeparation.isDSeparated(bn, ExampleRV.SPRINKLER_RV, ExampleRV.RAIN_RV, ExampleRV.CLOUDY_RV));
            Assert.False(DSeparation.isDSeparated(bn, ExampleRV.SPRINKLER_RV, ExampleRV.RAIN_RV,
                ExampleRV.CLOUDY_RV, ExampleRV.WET_GRASS_RV));
            Assert.True(DSeparation.isDSeparated(bn, ExampleRV.CLOUDY_RV, ExampleRV.WET_GRASS_RV,
                ExampleRV.SPRINKLER_RV, ExampleRV.RAIN_RV));
        }

        [Fact]
        public void DSeparationImpliesIndependence()
        {
            // whenever X and Y are d-separated by Z, P(X | y, z) = P(X | z)
            // for all the values of positive probability
            foreach (BayesianNetwork bn in new[] { BayesNetExampleFactory.constructBurglaryAlarmNetwork(),
                BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork() })
            {
                IList<RandomVariable> vars = bn.getVariablesInTopologicalOrder();
                for (int i = 0; i < vars.Count; i++)
                {
                    for (int j = i + 1; j < vars.Count; j++)
                    {
                        RandomVariable X = vars[i], Y = vars[j];
                        List<RandomVariable> others = vars.Where(v => !v.Equals(X) && !v.Equals(Y)).ToList();
                        for (int mask = 0; mask < 1 << others.Count; mask++)
                        {
                            RandomVariable[] Z = others.Where((v, k) => (mask & (1 << k)) != 0).ToArray();
                            if (!DSeparation.isDSeparated(bn, X, Y, Z))
                            {
                                continue;
                            }
                            for (int values = 0; values < 1 << (Z.Length + 1); values++)
                            {
                                AssignmentProposition[] z = Z.Select((v, k) =>
                                    new AssignmentProposition(v, (values & (1 << k)) != 0)).ToArray();
                                AssignmentProposition[] yz = z.Append(
                                    new AssignmentProposition(Y, (values & (1 << Z.Length)) != 0)).ToArray();
                                CategoricalDistribution givenYZ = new EnumerationAsk().ask(new[] { X }, yz, bn);
                                if (givenYZ.getSum() == 0)
                                {
                                    // impossible evidence, e.g., wet grass with no
                                    // sprinkler and no rain
                                    continue;
                                }
                                CategoricalDistribution givenZ = new EnumerationAsk().ask(new[] { X }, z, bn);
                                AssertClose(givenZ.getValues(), givenYZ.getValues(), EXACT);
                            }
                        }
                    }
                }
            }
        }
    }
}
