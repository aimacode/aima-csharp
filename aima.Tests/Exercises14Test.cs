using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.example;
using aima.core.probability.proposition;
using aima.core.probability.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 14 (Probabilistic Reasoning).
     *
     * @author Donato Meoli
     */
    public class Exercises14Test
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

        private static void AssertClose(double[] expected, double[] actual, double delta = EPS)
        {
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                AssertClose(expected[i], actual[i], delta);
            }
        }

        private static double[] Ask(BayesInference inference, BayesianNetwork bn, RandomVariable X, params AssignmentProposition[] e)
        {
            return inference.ask(new RandomVariable[] { X }, e, bn).getValues();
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

        // three coins with the given probabilities of heads, one drawn at
        // random and flipped three times, observed heads, heads, tails
        private static double[] ThreeCoins(double[] heads)
        {
            RandVar coin = new RandVar("Coin", new ArbitraryTokenDomain("a", "b", "c"));
            FullCPTNode coinNode = new FullCPTNode(coin, new double[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 });
            RandVar[] flips = new RandVar[3];
            for (int i = 0; i < 3; i++)
            {
                flips[i] = new RandVar("X" + (i + 1), new BooleanDomain());
                new FullCPTNode(flips[i], new double[] { heads[0], 1 - heads[0], heads[1], 1 - heads[1], heads[2], 1 - heads[2] }, coinNode);
            }
            BayesianNetwork bn = new BayesNet(coinNode);
            AssignmentProposition[] e = { Is(flips[0], true), Is(flips[1], true), Is(flips[2], false) };
            double[] enumeration = Ask(new EnumerationAsk(), bn, coin, e);
            double[] elimination = Ask(new EliminationAsk(), bn, coin, e);
            AssertClose(enumeration, elimination);
            double[] likelihood = heads.Select(h => h * h * (1 - h)).ToArray();
            AssertClose(aima.core.util.Util.normalize(likelihood), enumeration);
            Assert.Equal(ArgMax(likelihood), ArgMax(enumeration));
            return enumeration;
        }

        // 14-Probabilistic-Reasoning/ex_1
        [Fact]
        public void Ch14Ex1ThreeBiasedCoins()
        {
            double[] posterior = ThreeCoins(new[] { 0.2, 0.6, 0.8 });
            // as in the community answer
            Assert.Equal(new[] { 0.105, 0.474, 0.421 }, posterior.Select(p => Math.Round(p, 3)));
        }

        // 14-Probabilistic-Reasoning/ex_2
        [Fact]
        public void Ch14Ex2ThreeBiasedCoins()
        {
            double[] posterior = ThreeCoins(new[] { 0.3, 0.6, 0.75 });
            // as in the community answer
            Assert.Equal(new[] { 0.181, 0.414, 0.405 }, posterior.Select(p => Math.Round(p, 3)));
        }

        // 14-Probabilistic-Reasoning/ex_9
        [Fact]
        public void Ch14Ex9TheCarNetworkAndANoisyAndStarts()
        {
            RandVar icy = new RandVar("IcyWeather", new BooleanDomain()), gas = new RandVar("Gas", new BooleanDomain());
            RandVar battery = new RandVar("Battery", new BooleanDomain()), starter = new RandVar("StarterMotor", new BooleanDomain());
            RandVar radio = new RandVar("Radio", new BooleanDomain()), ignition = new RandVar("Ignition", new BooleanDomain());
            RandVar starts = new RandVar("Starts", new BooleanDomain()), moves = new RandVar("Moves", new BooleanDomain());
            FullCPTNode icyNode = new FullCPTNode(icy, Row(0.05));
            FullCPTNode gasNode = new FullCPTNode(gas, Row(0.95));
            FullCPTNode batteryNode = new FullCPTNode(battery, Row(0.80, 0.95), icyNode);
            FullCPTNode starterNode = new FullCPTNode(starter, Row(0.90, 0.98), icyNode);
            new FullCPTNode(radio, Row(0.95, 0), batteryNode);
            FullCPTNode ignitionNode = new FullCPTNode(ignition, Row(0.97, 0), batteryNode);
            // rows (Ignition, Gas, StarterMotor): the car starts only with ignition and gas
            FullCPTNode startsNode = new FullCPTNode(starts, Row(0.99, 0.10, 0, 0, 0, 0, 0, 0), ignitionNode, gasNode, starterNode);
            new FullCPTNode(moves, Row(0.90, 0), startsNode);
            BayesianNetwork bn = new BayesNet(icyNode, gasNode);
            IList<RandomVariable> variables = bn.getVariablesInTopologicalOrder();
            Assert.Equal(8, variables.Count); // as in the community answer
            Assert.Equal(255, (1 << variables.Count) - 1); // as in the community answer
            Assert.Equal(20, variables.Sum(v => 1 << bn.getNode(v).getParents().Count)); // as in the community answer
            // Starts is a noisy-AND with r = 0.99, q_Ignition = q_Gas = 0 and
            // q_StarterMotor = 0.1 / 0.99
            double r = 0.99;
            double[] q = { 0, 0, 0.1 / 0.99 };
            foreach (bool i in new[] { true, false })
            {
                foreach (bool g in new[] { true, false })
                {
                    foreach (bool s in new[] { true, false })
                    {
                        bool[] values = { i, g, s };
                        double noisyAnd = r * Enumerable.Range(0, 3).Where(k => !values[k]).Aggregate(1.0, (acc, k) => acc * q[k]);
                        AssertClose(noisyAnd, startsNode.getCPD().getValue(i, g, s, true), 1e-12);
                    }
                }
            }
        }

        // 14-Probabilistic-Reasoning/ex_3
        [Fact]
        public void Ch14Ex3ParametersAreConditionalProbabilities()
        {
            Random random = new Random(14);
            RandVar X = new RandVar("X", new BooleanDomain());
            RandVar Y = new RandVar("Y", new BooleanDomain());
            RandVar Z = new RandVar("Z", new BooleanDomain());
            for (int trial = 0; trial < 10; trial++)
            {
                double px = random.NextDouble(), py1 = random.NextDouble(), py0 = random.NextDouble();
                double pz1 = random.NextDouble(), pz0 = random.NextDouble();
                FullCPTNode x = new FullCPTNode(X, new double[] { px, 1 - px });
                FullCPTNode y = new FullCPTNode(Y, new double[] { py1, 1 - py1, py0, 1 - py0 }, x);
                FullCPTNode z = new FullCPTNode(Z, new double[] { pz1, 1 - pz1, pz0, 1 - pz0 }, y);
                BayesianNetwork bn = new BayesNet(x);
                AssertClose(new[] { pz1, 1 - pz1 }, Ask(new EnumerationAsk(), bn, Z, Is(Y, true)));
                AssertClose(new[] { pz0, 1 - pz0 }, Ask(new EnumerationAsk(), bn, Z, Is(Y, false)));
                AssertClose(z.getCPD().getValue(true, true), Ask(new EnumerationAsk(), bn, Z, Is(Y, true))[0]);
            }
        }

        // 14-Probabilistic-Reasoning/ex_5
        [Fact]
        public void Ch14Ex5BurglaryAndEarthquake()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            BayesInference inference = new EnumerationAsk();
            double[] prior = Ask(inference, bn, ExampleRV.BURGLARY_RV);
            AssertClose(prior, Ask(inference, bn, ExampleRV.BURGLARY_RV, Is(ExampleRV.EARTHQUAKE_RV, true)));
            AssertClose(prior, Ask(inference, bn, ExampleRV.BURGLARY_RV, Is(ExampleRV.EARTHQUAKE_RV, false)));
            double givenAlarm = Ask(inference, bn, ExampleRV.BURGLARY_RV, Is(ExampleRV.ALARM_RV, true))[0];
            double givenAlarmAndEarthquake = Ask(inference, bn, ExampleRV.BURGLARY_RV,
                Is(ExampleRV.ALARM_RV, true), Is(ExampleRV.EARTHQUAKE_RV, true))[0];
            Assert.True(givenAlarm - givenAlarmAndEarthquake > 0.1);
            // as in the community answer
            double quake = Ask(inference, bn, ExampleRV.EARTHQUAKE_RV, Is(ExampleRV.ALARM_RV, true))[0];
            Assert.Equal((0.3736, 0.2310, 0.0033), (Math.Round(givenAlarm, 4), Math.Round(quake, 4), Math.Round(givenAlarmAndEarthquake, 4)));
            double both = inference.ask(new RandomVariable[] { ExampleRV.BURGLARY_RV, ExampleRV.EARTHQUAKE_RV },
                new[] { Is(ExampleRV.ALARM_RV, true) }, bn).getValues()[0];
            Assert.Equal(0.00076, Math.Round(both, 5));
        }

        // 14-Probabilistic-Reasoning/ex_6
        [Fact]
        public void Ch14Ex6MarkovBlanketScreensOff()
        {
            // A -> Y -> C <- B, C -> D, A -> E: MB(Y) = {A, B, C}
            RandVar a = new RandVar("A", new BooleanDomain()), b = new RandVar("B", new BooleanDomain());
            RandVar y = new RandVar("Y", new BooleanDomain()), c = new RandVar("C", new BooleanDomain());
            RandVar d = new RandVar("D", new BooleanDomain()), e = new RandVar("E", new BooleanDomain());
            FullCPTNode na = new FullCPTNode(a, new double[] { 0.3, 0.7 });
            FullCPTNode nb = new FullCPTNode(b, new double[] { 0.6, 0.4 });
            FullCPTNode ny = new FullCPTNode(y, new double[] { 0.8, 0.2, 0.1, 0.9 }, na);
            FullCPTNode nc = new FullCPTNode(c, new double[] { 0.9, 0.1, 0.5, 0.5, 0.4, 0.6, 0.2, 0.8 }, ny, nb);
            new FullCPTNode(d, new double[] { 0.7, 0.3, 0.25, 0.75 }, nc);
            new FullCPTNode(e, new double[] { 0.35, 0.65, 0.55, 0.45 }, na);
            BayesianNetwork bn = new BayesNet(na, nb);
            Assert.Equal(3, bn.getNode(y).getMarkovBlanket().Count);
            foreach (bool va in new[] { true, false })
            {
                foreach (bool vb in new[] { true, false })
                {
                    foreach (bool vc in new[] { true, false })
                    {
                        AssignmentProposition[] mb = { Is(a, va), Is(b, vb), Is(c, vc) };
                        foreach (RandVar other in new[] { d, e })
                        {
                            double[] without = Ask(new EnumerationAsk(), bn, other, mb);
                            foreach (bool vy in new[] { true, false })
                            {
                                AssertClose(without, Ask(new EnumerationAsk(), bn, other, mb.Append(Is(y, vy)).ToArray()));
                            }
                        }
                    }
                }
            }
        }

        // 14-Probabilistic-Reasoning/ex_7
        [Fact]
        public void Ch14Ex7InheritedHandedness()
        {
            RandVar father = new RandVar("GFather", new ArbitraryTokenDomain("l", "r"));
            RandVar mother = new RandVar("GMother", new ArbitraryTokenDomain("l", "r"));
            RandVar child = new RandVar("GChild", new ArbitraryTokenDomain("l", "r"));
            RandVar hand = new RandVar("HChild", new ArbitraryTokenDomain("l", "r"));
            double m = 0.05, s = 0.9;
            foreach (double q in new[] { 0.1, 0.3, 0.5, 0.8 })
            {
                FullCPTNode f = new FullCPTNode(father, new double[] { q, 1 - q });
                FullCPTNode mo = new FullCPTNode(mother, new double[] { q, 1 - q });
                // the gene comes from either parent with probability 1/2 and
                // mutates with probability m
                FullCPTNode g = new FullCPTNode(child, new double[] { 1 - m, m, 0.5, 0.5, 0.5, 0.5, m, 1 - m }, f, mo);
                new FullCPTNode(hand, new double[] { s, 1 - s, 1 - s, s }, g);
                BayesianNetwork bn = new BayesNet(f, mo);
                double pl = Ask(new EnumerationAsk(), bn, child)[0];
                AssertClose(q * q * (1 - m) + q * (1 - q) + (1 - q) * (1 - q) * m, pl);
                AssertClose(q * (1 - m) + (1 - q) * m, pl);
                // as in the community answer
                var rounded = new Dictionary<double, double> { [0.1] = 0.14, [0.5] = 0.5, [0.8] = 0.77 };
                if (rounded.ContainsKey(q))
                {
                    Assert.Equal(rounded[q], Math.Round(pl, 2));
                }
                if (q == 0.5)
                {
                    // the equilibrium is the fixed point of q -> P(G_child = l)
                    AssertClose(q, pl);
                }
                else
                {
                    Assert.True(Math.Abs(q - pl) > 1e-3);
                }
            }
        }

        // 14-Probabilistic-Reasoning/ex_10
        [Fact]
        public void Ch14Ex10NoisyOrAsDeterministicNetwork()
        {
            string[] names = { "Cold", "Flu", "Malaria" };
            double[] prior = { 0.2, 0.1, 0.05 };
            double[] inhibition = { 0.6, 0.2, 0.1 };
            RandVar fever = new RandVar("Fever", new BooleanDomain());

            // the noisy-OR network: P(~fever | causes) is the product of the
            // inhibitions of the causes that are true
            RandVar[] causes = names.Select(n => new RandVar(n, new BooleanDomain())).ToArray();
            FullCPTNode[] roots = new FullCPTNode[3];
            for (int i = 0; i < 3; i++)
            {
                roots[i] = new FullCPTNode(causes[i], new double[] { prior[i], 1 - prior[i] });
            }
            double[] cpt = new double[16];
            for (int k = 0; k < 8; k++)
            {
                double notFever = 1;
                for (int i = 0; i < 3; i++)
                {
                    if (((k >> (2 - i)) & 1) == 0)
                    {
                        notFever *= inhibition[i];
                    }
                }
                cpt[2 * k] = 1 - notFever;
                cpt[2 * k + 1] = notFever;
            }
            new FullCPTNode(fever, cpt, roots);
            BayesianNetwork noisy = new BayesNet(roots);

            // the deterministic network: Inhibit_i are roots, Cause_i' =
            // Cause_i and not Inhibit_i, Fever = OR of the Cause_i'
            List<FullCPTNode> detRoots = new List<FullCPTNode>();
            FullCPTNode[] effective = new FullCPTNode[3];
            for (int i = 0; i < 3; i++)
            {
                FullCPTNode cause = new FullCPTNode(causes[i], new double[] { prior[i], 1 - prior[i] });
                FullCPTNode inhibit = new FullCPTNode(new RandVar("Inhibit" + names[i], new BooleanDomain()),
                    new double[] { inhibition[i], 1 - inhibition[i] });
                // rows (cause, inhibit): (t, t), (t, f), (f, t), (f, f)
                effective[i] = new FullCPTNode(new RandVar("Effective" + names[i], new BooleanDomain()),
                    new double[] { 0, 1, 1, 0, 0, 1, 0, 1 }, cause, inhibit);
                detRoots.Add(cause);
                detRoots.Add(inhibit);
            }
            double[] orCpt = new double[16];
            for (int k = 0; k < 8; k++)
            {
                bool any = k != 7;
                orCpt[2 * k] = any ? 1 : 0;
                orCpt[2 * k + 1] = any ? 0 : 1;
            }
            new FullCPTNode(fever, orCpt, effective);
            BayesianNetwork deterministic = new BayesNet(detRoots.ToArray());

            // every query of a cause given Fever and the values of the other
            // causes
            foreach (bool f in new[] { true, false })
            {
                for (int q = 0; q < 3; q++)
                {
                    for (int mask = 0; mask < 9; mask++)
                    {
                        List<AssignmentProposition> e = new List<AssignmentProposition> { Is(fever, f) };
                        int[] others = Enumerable.Range(0, 3).Where(i => i != q).ToArray();
                        int code = mask;
                        foreach (int o in others)
                        {
                            int v = code % 3;
                            code /= 3;
                            if (v < 2)
                            {
                                e.Add(Is(causes[o], v == 0));
                            }
                        }
                        AssertClose(Ask(new EnumerationAsk(), noisy, causes[q], e.ToArray()),
                            Ask(new EnumerationAsk(), deterministic, causes[q], e.ToArray()));
                    }
                }
            }
            AssertClose(Ask(new EnumerationAsk(), noisy, fever), Ask(new EnumerationAsk(), deterministic, fever));
            // as in the community answer: inhibitor roots I_C and deterministic E_C = C & ~I_C
            AssertClose(0.88, Ask(new EnumerationAsk(), deterministic, fever,
                Is(causes[0], true), Is(causes[1], true), Is(causes[2], false))[0]);
        }

        // 14-Probabilistic-Reasoning/ex_13
        [Fact]
        public void Ch14Ex13NuclearAlarm()
        {
            RandVar T = new RandVar("T", new ArbitraryTokenDomain("high", "normal"));
            RandVar FG = new RandVar("FG", new BooleanDomain());
            RandVar G = new RandVar("G", new ArbitraryTokenDomain("high", "normal"));
            RandVar FA = new RandVar("FA", new BooleanDomain());
            RandVar A = new RandVar("A", new BooleanDomain());
            double pHigh = 0.1, x = 0.95, y = 0.4, faultHigh = 0.3, faultNormal = 0.05;
            FullCPTNode t = new FullCPTNode(T, new double[] { pHigh, 1 - pHigh });
            // the gauge fails more often when the core is too hot
            FullCPTNode fg = new FullCPTNode(FG, new double[] { faultHigh, 1 - faultHigh, faultNormal, 1 - faultNormal }, t);
            // rows (T, FG): correct with probability y when faulty, x when not
            FullCPTNode g = new FullCPTNode(G, new double[] { y, 1 - y, x, 1 - x, 1 - y, y, 1 - x, x }, t, fg);
            FullCPTNode fa = new FullCPTNode(FA, new double[] { 0.02, 0.98 });
            // rows (G, FA): a faulty alarm never sounds
            new FullCPTNode(A, new double[] { 0, 1, 1, 0, 0, 1, 0, 1 }, g, fa);
            BayesianNetwork bn = new BayesNet(t, fa);
            AssignmentProposition[] e = { Is(A, true), Is(FA, false), Is(FG, false) };
            double[] enumeration = Ask(new EnumerationAsk(), bn, T, e);
            AssertClose(enumeration, Ask(new EliminationAsk(), bn, T, e));
            double high = pHigh * (1 - faultHigh) * x, normal = (1 - pHigh) * (1 - faultNormal) * (1 - x);
            AssertClose(high / (high + normal), enumeration[0]);
            // as in the community answer: y does not appear in the posterior
            FullCPTNode t2 = new FullCPTNode(T, new double[] { pHigh, 1 - pHigh });
            FullCPTNode fg2 = new FullCPTNode(FG, new double[] { faultHigh, 1 - faultHigh, faultNormal, 1 - faultNormal }, t2);
            FullCPTNode g2 = new FullCPTNode(G, new double[] { 0.9, 0.1, x, 1 - x, 0.1, 0.9, 1 - x, x }, t2, fg2);
            FullCPTNode fa2 = new FullCPTNode(FA, new double[] { 0.02, 0.98 });
            new FullCPTNode(A, new double[] { 0, 1, 1, 0, 0, 1, 0, 1 }, g2, fa2);
            AssertClose(high / (high + normal), Ask(new EnumerationAsk(), new BayesNet(t2, fa2), T, e)[0]);
        }

        // the telescope network (ii) with N in {1, 2, 3} and M in {0..4}: a
        // telescope out of focus sees no star, one in focus errs by one star
        // in each direction with probability e
        private static readonly RandVar N = new RandVar("N", new FiniteIntegerDomain(1, 2, 3));
        private static readonly RandVar M1 = new RandVar("M1", new FiniteIntegerDomain(0, 1, 2, 3, 4));
        private static readonly RandVar M2 = new RandVar("M2", new FiniteIntegerDomain(0, 1, 2, 3, 4));

        private static double[] MeasurementCPT(double e)
        {
            double[] cpt = new double[3 * 2 * 5];
            for (int n = 1; n <= 3; n++)
            {
                for (int focus = 0; focus < 2; focus++)
                {
                    for (int m = 0; m <= 4; m++)
                    {
                        double p;
                        if (focus == 0)
                        {
                            // F = true, out of focus
                            p = m == 0 ? 1 : 0;
                        }
                        else
                        {
                            p = m == n ? 1 - 2 * e : Math.Abs(m - n) == 1 ? e : 0;
                        }
                        cpt[((n - 1) * 2 + focus) * 5 + m] = p;
                    }
                }
            }
            return cpt;
        }

        private static BayesianNetwork Telescopes(double e, double f, out FullCPTNode m1)
        {
            FullCPTNode n = new FullCPTNode(N, new double[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 });
            FullCPTNode f1 = new FullCPTNode(new RandVar("F1", new BooleanDomain()), new double[] { f, 1 - f });
            FullCPTNode f2 = new FullCPTNode(new RandVar("F2", new BooleanDomain()), new double[] { f, 1 - f });
            m1 = new FullCPTNode(M1, MeasurementCPT(e), n, f1);
            new FullCPTNode(M2, MeasurementCPT(e), n, f2);
            return new BayesNet(n, f1, f2);
        }

        // 14-Probabilistic-Reasoning/ex_14
        [Fact]
        public void Ch14Ex14TelescopeCPT()
        {
            double e = 0.05, f = 0.01;
            BayesianNetwork bn = Telescopes(e, f, out FullCPTNode m1);
            foreach (int n in new[] { 1, 2, 3 })
            {
                foreach (bool focus in new[] { true, false })
                {
                    AssertClose(1.0, m1.getCPT().getConditioningCase(n, focus).getValues().Sum());
                }
            }
            // M1 = 1 and M2 = 3 are both possible only with two stars
            double[] p = Ask(new EnumerationAsk(), bn, N, Is(M1, 1), Is(M2, 3));
            AssertClose(new[] { 0.0, 1.0, 0.0 }, p);
            // as in the community answer: the table of P(M1 | N), with an error of e/2 in
            // each direction (the e of the library) and e = 0.1, f = 0.05
            double ea = 0.1, fa = 0.05;
            BayesianNetwork answer = Telescopes(ea / 2, fa, out FullCPTNode answerM1);
            double[][] table =
            {
                new[] { fa + ea / 2 * (1 - fa), (1 - ea) * (1 - fa), ea / 2 * (1 - fa), 0, 0 },
                new[] { fa, ea / 2 * (1 - fa), (1 - ea) * (1 - fa), ea / 2 * (1 - fa), 0 },
                new[] { fa, 0, ea / 2 * (1 - fa), (1 - ea) * (1 - fa), ea / 2 * (1 - fa) }
            };
            for (int n = 1; n <= 3; n++)
            {
                AssertClose(table[n - 1], Ask(new EnumerationAsk(), answer, M1, Is(N, n)), 1e-12);
            }
            // as in the community answer: the numbers of stars compatible with M1 = 1 and M2 = 3
            Func<int, int, bool> possible = (n, m) => Math.Abs(m - n) <= 1 || (n <= 3 ? m == 0 : m <= n - 3);
            Assert.Equal(new[] { 2, 4, 6, 7, 8, 9, 10 }, Enumerable.Range(0, 11).Where(n => possible(n, 1) && possible(n, 3)));
        }

        // 14-Probabilistic-Reasoning/ex_15
        [Fact]
        public void Ch14Ex15TelescopePosterior()
        {
            double e = 0.05, f = 0.01;
            BayesianNetwork bn = Telescopes(e, f, out FullCPTNode m1);
            AssignmentProposition[] obs = { Is(M1, 2), Is(M2, 2) };
            double[] enumeration = Ask(new EnumerationAsk(), bn, N, obs);
            AssertClose(enumeration, Ask(new EliminationAsk(), bn, N, obs));
            double[] expected = new double[3];
            for (int n = 1; n <= 3; n++)
            {
                double q = (1 - f) * (n == 2 ? 1 - 2 * e : e);
                expected[n - 1] = q * q;
            }
            AssertClose(aima.core.util.Util.normalize(expected), enumeration);
            // as in the community answer: <(e/2)^2, (1 - e)^2, (e/2)^2> normalized, with e = 0.1
            // (an error of e/2 in each direction, the e = 0.05 of the library)
            AssertClose(0.81 / (0.81 + 2 * 0.0025), enumeration[1]);
            Assert.Equal(new[] { 0.0031, 0.9939, 0.0031 }, enumeration.Select(v => Math.Round(v, 4)));
        }

        private static readonly RandVar PB = new RandVar("BrokeElectionLaw", new BooleanDomain());
        private static readonly RandVar PI = new RandVar("Indicted", new BooleanDomain());
        private static readonly RandVar PM = new RandVar("PoliticallyMotivatedProsecutor", new BooleanDomain());
        private static readonly RandVar PG = new RandVar("FoundGuilty", new BooleanDomain());
        private static readonly RandVar PJ = new RandVar("Jailed", new BooleanDomain());

        private static double[] Row(params double[] pTrue)
        {
            return pTrue.SelectMany(p => new[] { p, 1 - p }).ToArray();
        }

        // the network of the politics figure
        private static BayesianNetwork Politics(out Dictionary<RandomVariable, FullCPTNode> nodes)
        {
            FullCPTNode b = new FullCPTNode(PB, Row(0.9));
            FullCPTNode m = new FullCPTNode(PM, Row(0.1));
            FullCPTNode i = new FullCPTNode(PI, Row(0.9, 0.5, 0.5, 0.1), b, m);
            FullCPTNode g = new FullCPTNode(PG, Row(0.9, 0.8, 0.0, 0.0, 0.2, 0.1, 0.0, 0.0), b, i, m);
            FullCPTNode j = new FullCPTNode(PJ, Row(0.9, 0.0), g);
            nodes = new Dictionary<RandomVariable, FullCPTNode> { [PB] = b, [PM] = m, [PI] = i, [PG] = g, [PJ] = j };
            return new BayesNet(b, m);
        }

        // P(b, i, m, g, j) by the chain rule over the posteriors of the
        // network, against the product of the CPT entries
        private static double JointEntry(bool vb, bool vi, bool vm, bool vg, bool vj)
        {
            BayesianNetwork bn = Politics(out Dictionary<RandomVariable, FullCPTNode> n);
            RandomVariable[] order = { PB, PI, PM, PG, PJ };
            bool[] values = { vb, vi, vm, vg, vj };
            double chain = 1;
            List<AssignmentProposition> e = new List<AssignmentProposition>();
            for (int k = 0; k < order.Length; k++)
            {
                double[] p = Ask(new EnumerationAsk(), bn, order[k], e.ToArray());
                chain *= values[k] ? p[0] : p[1];
                e.Add(Is(order[k], values[k]));
                if (chain == 0)
                {
                    break;
                }
            }
            double product = n[PB].getCPD().getValue(vb) * n[PM].getCPD().getValue(vm)
                * n[PI].getCPD().getValue(vb, vm, vi) * n[PG].getCPD().getValue(vb, vi, vm, vg)
                * n[PJ].getCPD().getValue(vg, vj);
            AssertClose(product, chain);

            // P(J | b, i, m) = sum_g P(g | b, i, m) P(J | g)
            AssignmentProposition[] bim = { Is(PB, true), Is(PI, true), Is(PM, true) };
            double[] enumeration = Ask(new EnumerationAsk(), bn, PJ, bim);
            AssertClose(enumeration, Ask(new EliminationAsk(), bn, PJ, bim));
            AssertClose(0.9 * 0.9 + 0.1 * 0.0, enumeration[0]);
            return chain;
        }

        // 14-Probabilistic-Reasoning/ex_16
        [Fact]
        public void Ch14Ex16PoliticsNetwork()
        {
            AssertClose(0.9 * 0.9 * 0.5 * 0.8 * 0.9, JointEntry(true, true, false, true, true));
            // as in the community answer
            AssertClose(0.2916, JointEntry(true, true, false, true, true));
            BayesianNetwork bn = Politics(out Dictionary<RandomVariable, FullCPTNode> nodes);
            AssertClose(0.81, Ask(new EnumerationAsk(), bn, PJ, Is(PB, true), Is(PI, true), Is(PM, true))[0]);
            // (a)(ii) holds, (a)(i) does not, and G is independent of B and M given not I
            foreach (var (g, i) in new[] { (true, true), (false, true), (false, false) })
            {
                AssertClose(Ask(new EnumerationAsk(), bn, PJ, Is(PG, g))[0], Ask(new EnumerationAsk(), bn, PJ, Is(PG, g), Is(PI, i))[0]);
            }
            double pI = Ask(new EnumerationAsk(), bn, PI)[0];
            double bim = new EnumerationAsk().ask(new RandomVariable[] { PB, PI, PM }, new AssignmentProposition[0], bn).getValues()[0];
            Assert.True(Math.Abs(bim - 0.9 * pI * 0.1) > 1e-6);
            foreach (bool b in new[] { true, false })
            {
                foreach (bool m in new[] { true, false })
                {
                    AssertClose(0.0, Ask(new EnumerationAsk(), bn, PG, Is(PB, b), Is(PI, false), Is(PM, m))[0]);
                }
            }
        }

        // 14-Probabilistic-Reasoning/ex_17
        [Fact]
        public void Ch14Ex17PoliticsNetwork()
        {
            // nobody is jailed without being found guilty
            AssertClose(0.0, JointEntry(true, true, true, false, true));
            // as in the community answer: 0 and 0.81, and G independent of B and M given ~I
            BayesianNetwork bn = Politics(out Dictionary<RandomVariable, FullCPTNode> nodes);
            AssertClose(0.81, Ask(new EnumerationAsk(), bn, PJ, Is(PB, true), Is(PI, true), Is(PM, true))[0]);
            foreach (bool b in new[] { true, false })
            {
                foreach (bool m in new[] { true, false })
                {
                    AssertClose(0.0, Ask(new EnumerationAsk(), bn, PG, Is(PB, b), Is(PI, false), Is(PM, m))[0]);
                }
            }
        }

        // a chain X1 -> ... -> Xn of Boolean variables
        private static BayesianNetwork Chain(int n, out RandVar first, out RandVar last)
        {
            first = new RandVar("X1", new BooleanDomain());
            FullCPTNode root = new FullCPTNode(first, new double[] { 0.4, 0.6 });
            FullCPTNode previous = root;
            last = first;
            for (int i = 2; i <= n; i++)
            {
                last = new RandVar("X" + i, new BooleanDomain());
                previous = new FullCPTNode(last, new double[] { 0.7, 0.3, 0.2, 0.8 }, previous);
            }
            return new BayesNet(root);
        }

        // a network that counts the entries of the CPTs the inference reads: one for
        // each value looked up, and one for each entry of a factor made from a CPT,
        // as aima-python counts the calls of node.p
        private class CountingNetwork : BayesianNetwork
        {
            private readonly BayesianNetwork inner;
            public int reads;

            public CountingNetwork(BayesianNetwork inner)
            {
                this.inner = inner;
            }

            public IList<RandomVariable> getVariablesInTopologicalOrder()
            {
                return inner.getVariablesInTopologicalOrder();
            }

            public Node getNode(RandomVariable rv)
            {
                return new CountingNode(this, (FiniteNode)inner.getNode(rv));
            }

            private class CountingNode : FiniteNode
            {
                private readonly CountingNetwork network;
                private readonly FiniteNode inner;

                public CountingNode(CountingNetwork network, FiniteNode inner)
                {
                    this.network = network;
                    this.inner = inner;
                }

                public RandomVariable getRandomVariable() => inner.getRandomVariable();
                public bool isRoot() => inner.isRoot();
                public IList<Node> getParents() => inner.getParents();
                public IList<Node> getChildren() => inner.getChildren();
                public IList<Node> getMarkovBlanket() => inner.getMarkovBlanket();
                public ConditionalProbabilityDistribution getCPD() => getCPT();
                public ConditionalProbabilityTable getCPT() => new CountingCPT(network, inner.getCPT());
            }

            private class CountingCPT : ConditionalProbabilityTable
            {
                private readonly CountingNetwork network;
                private readonly ConditionalProbabilityTable inner;

                public CountingCPT(CountingNetwork network, ConditionalProbabilityTable inner)
                {
                    this.network = network;
                    this.inner = inner;
                }

                public RandomVariable getOn() => inner.getOn();
                public IList<RandomVariable> getParents() => inner.getParents();
                public IList<RandomVariable> getFor() => inner.getFor();
                public bool contains(RandomVariable rv) => inner.contains(rv);

                public double getValue(params object[] eventValues)
                {
                    network.reads++;
                    return inner.getValue(eventValues);
                }

                public double getValue(params AssignmentProposition[] eventValues)
                {
                    network.reads++;
                    return inner.getValue(eventValues);
                }

                public CategoricalDistribution getConditioningCase(params object[] parentValues) => inner.getConditioningCase(parentValues);
                public CategoricalDistribution getConditioningCase(params AssignmentProposition[] parentValues) => inner.getConditioningCase(parentValues);
                public object getSample(double probabilityChoice, params object[] parentValues) => inner.getSample(probabilityChoice, parentValues);
                public object getSample(double probabilityChoice, params AssignmentProposition[] parentValues) =>
                    inner.getSample(probabilityChoice, parentValues);

                public Factor getFactorFor(params AssignmentProposition[] evidence)
                {
                    Factor factor = inner.getFactorFor(evidence);
                    network.reads += factor.getValues().Length;
                    return factor;
                }
            }
        }

        private static int Reads(BayesInference inference, BayesianNetwork bn, RandomVariable X, params AssignmentProposition[] e)
        {
            CountingNetwork counting = new CountingNetwork(bn);
            inference.ask(new[] { X }, e, counting);
            return counting.reads;
        }

        // 14-Probabilistic-Reasoning/ex_18
        [Fact]
        public void Ch14Ex18EliminationAgreesWithEnumeration()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            AssignmentProposition[] e = { Is(ExampleRV.JOHN_CALLS_RV, true), Is(ExampleRV.MARY_CALLS_RV, true) };
            double[] elimination = Ask(new EliminationAsk(), bn, ExampleRV.BURGLARY_RV, e);
            AssertClose(Ask(new EnumerationAsk(), bn, ExampleRV.BURGLARY_RV, e), elimination);
            AssertClose(0.284, elimination[0], 0.001);
            Assert.Equal(0.284, Math.Round(elimination[0], 3)); // as in the community answer
            // on chains, P(X1 | Xn = true) computed by hand with the
            // backward messages
            for (int n = 2; n <= 12; n++)
            {
                BayesianNetwork chain = Chain(n, out RandVar first, out RandVar last);
                double[] enumeration = Ask(new EnumerationAsk(), chain, first, Is(last, true));
                AssertClose(enumeration, Ask(new EliminationAsk(), chain, first, Is(last, true)));
                // b(x) = P(Xn = true | Xi = x), from i = n - 1 back to 1
                double bTrue = 0.7, bFalse = 0.2;
                for (int i = n - 2; i >= 1; i--)
                {
                    double t = 0.7 * bTrue + 0.3 * bFalse, f = 0.2 * bTrue + 0.8 * bFalse;
                    bTrue = t;
                    bFalse = f;
                }
                AssertClose(aima.core.util.Util.normalize(new[] { 0.4 * bTrue, 0.6 * bFalse }), enumeration);
            }
            // as in the community answer: the entries of the CPTs read for P(B | j, m), and
            // on the chains of 4 to 9 variables 3 2^(n-1) - 2 by enumeration and 4n - 4 by
            // elimination
            Assert.Equal((30, 16), (Reads(new EnumerationAsk(), bn, ExampleRV.BURGLARY_RV, e),
                Reads(new EliminationAsk(), bn, ExampleRV.BURGLARY_RV, e)));
            var enumerations = new List<int>();
            var eliminations = new List<int>();
            for (int n = 4; n <= 9; n++)
            {
                BayesianNetwork chain = Chain(n, out RandVar first, out RandVar last);
                enumerations.Add(Reads(new EnumerationAsk(), chain, first, Is(last, true)));
                eliminations.Add(Reads(new EliminationAsk(), chain, first, Is(last, true)));
                Assert.Equal(3 * (1 << (n - 1)) - 2, enumerations[enumerations.Count - 1]);
                Assert.Equal(4 * n - 4, eliminations[eliminations.Count - 1]);
            }
            Assert.Equal(new List<int> { 22, 46, 94, 190, 382, 766 }, enumerations);
        }

        // 14-Probabilistic-Reasoning/ex_21
        [Fact]
        public void Ch14Ex21GibbsTransitionMatrix()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructCloudySprinklerRainWetGrassNetwork();
            // the states of the chain are the values of (Cloudy, Rain), with
            // Sprinkler and WetGrass true; Gibbs resamples one of the two
            // variables, chosen at random, from its Markov blanket
            double[,] Q = new double[4, 4];
            for (int y = 0; y < 4; y++)
            {
                bool cloudy = (y & 2) == 0, rain = (y & 1) == 0;
                Dictionary<RandomVariable, object> evnt = new Dictionary<RandomVariable, object>
                {
                    [ExampleRV.CLOUDY_RV] = cloudy,
                    [ExampleRV.SPRINKLER_RV] = true,
                    [ExampleRV.RAIN_RV] = rain,
                    [ExampleRV.WET_GRASS_RV] = true
                };
                double[] pc = ProbUtil.mbDistribution(bn.getNode(ExampleRV.CLOUDY_RV), evnt);
                double[] pr = ProbUtil.mbDistribution(bn.getNode(ExampleRV.RAIN_RV), evnt);
                for (int v = 0; v < 2; v++)
                {
                    Q[y, (v << 1) | (y & 1)] += 0.5 * pc[v];
                    Q[y, (y & 2) | v] += 0.5 * pr[v];
                }
            }
            for (int y = 0; y < 4; y++)
            {
                AssertClose(1.0, Q[y, 0] + Q[y, 1] + Q[y, 2] + Q[y, 3]);
            }
            // the stationary distribution, by iterating pi Q
            double[] pi = { 0.25, 0.25, 0.25, 0.25 };
            for (int k = 0; k < 2000; k++)
            {
                double[] next = new double[4];
                for (int y = 0; y < 4; y++)
                {
                    for (int z = 0; z < 4; z++)
                    {
                        next[z] += pi[y] * Q[y, z];
                    }
                }
                pi = next;
            }
            double[] exact = Ask(new EnumerationAsk(), bn, ExampleRV.RAIN_RV,
                Is(ExampleRV.SPRINKLER_RV, true), Is(ExampleRV.WET_GRASS_RV, true));
            AssertClose(exact[0], pi[0] + pi[2], 1e-9);
            double[] cloudyPosterior = Ask(new EnumerationAsk(), bn, ExampleRV.CLOUDY_RV,
                Is(ExampleRV.SPRINKLER_RV, true), Is(ExampleRV.WET_GRASS_RV, true));
            AssertClose(cloudyPosterior[0], pi[0] + pi[1], 1e-9);
            // as in the community answer, the states (Cloudy, Rain) from both true to both false
            double[,] answer =
            {
                { 0.6296, 0.0926, 0.2778, 0 }, { 0.4074, 0.1164, 0, 0.4762 },
                { 0.2222, 0, 0.3856, 0.3922 }, { 0, 0.0238, 0.1078, 0.8683 }
            };
            for (int y = 0; y < 4; y++)
            {
                for (int z = 0; z < 4; z++)
                {
                    AssertClose(answer[y, z], Q[y, z], 1e-4);
                }
            }
            AssertClose(new[] { 0.1424, 0.0324, 0.1780, 0.6472 }, pi, 1e-4);
            Assert.Equal(0.3204, Math.Round(pi[0] + pi[2], 4));
        }

        // the values of a CPT over Boolean parents and a Boolean child, as
        // FullCPTNode takes them: the parent rows with the first parent most
        // significant and true first, each row P(true), P(false)
        private static double[] BooleanCPT(int parents, Func<bool[], double> pTrue)
        {
            List<double> values = new List<double>();
            for (int m = 0; m < 1 << parents; m++)
            {
                bool[] row = new bool[parents];
                for (int i = 0; i < parents; i++)
                {
                    row[i] = ((m >> (parents - 1 - i)) & 1) == 0;
                }
                double p = pTrue(row);
                values.Add(p);
                values.Add(1 - p);
            }
            return values.ToArray();
        }

        // the probability of a complete assignment: the product of the CPT
        // entries
        private static double Joint(BayesianNetwork bn, Dictionary<RandomVariable, object> world)
        {
            double p = 1;
            foreach (RandomVariable v in bn.getVariablesInTopologicalOrder())
            {
                ConditionalProbabilityDistribution cpd = bn.getNode(v).getCPD();
                p *= cpd.getValue(cpd.getFor().Select(u => new AssignmentProposition(u, world[u])).ToArray());
            }
            return p;
        }

        private static int Parameters(BayesianNetwork bn)
        {
            return bn.getVariablesInTopologicalOrder().Sum(v => ((FiniteNode)bn.getNode(v)).getCPT().getFactorFor().getValues().Length);
        }

        // 14-Probabilistic-Reasoning/ex_4
        [Fact]
        public void Ch14Ex4ArcReversalKeepsTheJoint()
        {
            Random random = new Random(4);
            RandVar U = new RandVar("U", new BooleanDomain()), V = new RandVar("V", new BooleanDomain());
            RandVar W = new RandVar("W", new BooleanDomain()), X = new RandVar("X", new BooleanDomain());
            RandVar Y = new RandVar("Y", new BooleanDomain());
            for (int trial = 0; trial < 5; trial++)
            {
                double r() => 0.05 + 0.9 * random.NextDouble();
                double pu = r(), pv = r(), pw = r();
                // U -> X, V -> X, V -> Y, W -> Y, X -> Y
                double[] pX = BooleanCPT(2, row => r());
                double[] pY = BooleanCPT(3, row => r());
                double px(bool x, bool u, bool v)
                {
                    double t = pX[((u ? 0 : 1) * 2 + (v ? 0 : 1)) * 2];
                    return x ? t : 1 - t;
                }
                double py(bool y, bool x, bool v, bool w)
                {
                    double t = pY[((x ? 0 : 1) * 4 + (v ? 0 : 1) * 2 + (w ? 0 : 1)) * 2];
                    return y ? t : 1 - t;
                }
                FullCPTNode u0 = new FullCPTNode(U, new[] { pu, 1 - pu });
                FullCPTNode v0 = new FullCPTNode(V, new[] { pv, 1 - pv });
                FullCPTNode w0 = new FullCPTNode(W, new[] { pw, 1 - pw });
                FullCPTNode x0 = new FullCPTNode(X, pX, u0, v0);
                new FullCPTNode(Y, pY, x0, v0, w0);
                BayesianNetwork net = new BayesNet(u0, v0, w0);

                // the arc X -> Y reversed: Y gets the parents of X, and X those
                // of Y, with P(Y | U, V, W) = sum_x P(Y | x, V, W) P(x | U, V)
                // and P(X | U, V, W, Y) by Bayes' rule
                double pyuvw(bool y, bool u, bool v, bool w) => py(y, true, v, w) * px(true, u, v) + py(y, false, v, w) * px(false, u, v);
                FullCPTNode u1 = new FullCPTNode(U, new[] { pu, 1 - pu });
                FullCPTNode v1 = new FullCPTNode(V, new[] { pv, 1 - pv });
                FullCPTNode w1 = new FullCPTNode(W, new[] { pw, 1 - pw });
                FullCPTNode y1 = new FullCPTNode(Y, BooleanCPT(3, row => pyuvw(true, row[0], row[1], row[2])), u1, v1, w1);
                new FullCPTNode(X, BooleanCPT(4, row => py(row[3], true, row[1], row[2]) * px(true, row[0], row[1])
                    / pyuvw(row[3], row[0], row[1], row[2])), u1, v1, w1, y1);
                BayesianNetwork reversed = new BayesNet(u1, v1, w1);

                for (int m = 0; m < 32; m++)
                {
                    Dictionary<RandomVariable, object> world = new Dictionary<RandomVariable, object>
                    {
                        [U] = (m & 1) == 0, [V] = (m & 2) == 0, [W] = (m & 4) == 0, [X] = (m & 8) == 0, [Y] = (m & 16) == 0
                    };
                    AssertClose(Joint(net, world), Joint(reversed, world), 1e-12);
                }
                Assert.True(Parameters(reversed) >= Parameters(net));
                // as in the community answer, 15 and 27 rows, each holding P(true) and P(false)
                Assert.Equal((2 * 15, 2 * 27), (Parameters(net), Parameters(reversed)));
            }
        }

        // 14-Probabilistic-Reasoning/ex_11
        [Fact]
        public void Ch14Ex11LinearGaussianNetworkCovariance()
        {
            double mu1 = 1, s1 = 2, a = 0.5, b = -1, s2 = 1;
            var root = new aima.core.probability.bayes.hybrid.LinearGaussianDistribution(s1, mu1, new Dictionary<string, double>());
            var child = new aima.core.probability.bayes.hybrid.LinearGaussianDistribution(s2, b,
                new Dictionary<string, double> { { "X1", a } });
            // p(x1) p(x2 | x1) is the bivariate normal density with the
            // covariance matrix of the exercise
            double c11 = s1 * s1, c12 = a * s1 * s1, c22 = a * a * s1 * s1 + s2 * s2;
            Assert.Equal((4.0, 2.0, 2.0), (c11, c12, c22)); // as in the community answer
            double det = c11 * c22 - c12 * c12;
            foreach (double[] x in new[] { new[] { 0.7, 0.1 }, new[] { -1.0, 2.0 }, new[] { 3.0, -0.5 }, new[] { 1.0, -0.5 } })
            {
                double d1 = x[0] - mu1, d2 = x[1] - (a * mu1 + b);
                double q = (c22 * d1 * d1 - 2 * c12 * d1 * d2 + c11 * d2 * d2) / det;
                double bivariate = Math.Exp(-q / 2) / (2 * Math.PI * Math.Sqrt(det));
                double product = root.p(x[0], new Dictionary<string, double>())
                    * child.p(x[1], new Dictionary<string, double> { { "X1", x[0] } });
                AssertClose(bivariate, product, 1e-12);
            }
            // and the samples of the network have that covariance
            Random random = new Random(11);
            double Normal(double mean, double sd) =>
                mean + sd * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
            int n = 40000;
            double[] xs = new double[n], ys = new double[n];
            for (int i = 0; i < n; i++)
            {
                xs[i] = Normal(mu1, s1);
                ys[i] = Normal(a * xs[i] + b, s2);
            }
            double Cov(double[] u, double[] v)
            {
                double mu = u.Average(), mv = v.Average();
                return Enumerable.Range(0, u.Length).Sum(i => (u[i] - mu) * (v[i] - mv)) / (u.Length - 1);
            }
            AssertClose(c11, Cov(xs, xs), 0.15);
            AssertClose(c12, Cov(xs, ys), 0.1);
            AssertClose(c22, Cov(ys, ys), 0.1);
        }

        // 14-Probabilistic-Reasoning/ex_19
        [Fact]
        public void Ch14Ex19ThreeSatAsABayesianNetwork()
        {
            string[][][] instances =
            {
                new[] { new[] { "A", "B", "~C" }, new[] { "~A", "C", "D" }, new[] { "B", "~D", "C" } },
                new[] { new[] { "A", "A", "A" }, new[] { "~A", "~A", "~A" }, new[] { "B", "C", "D" } },
                new[] { new[] { "A", "B", "C" }, new[] { "~A", "~B", "C" }, new[] { "A", "~B", "~C" }, new[] { "~A", "B", "~C" } },
                // as in the community answer: 12 models of 16 over X0..X3, so 6 of 8 over X1..X3
                new[] { new[] { "X1", "X2", "~X3" }, new[] { "~X1", "X2", "X3" } }
            };
            foreach (string[][] clauses in instances)
            {
                List<string> symbols = clauses.SelectMany(c => c).Select(l => l.TrimStart('~')).Distinct()
                    .OrderBy(s => s, StringComparer.Ordinal).ToList();
                Dictionary<string, FullCPTNode> nodes = symbols.ToDictionary(s => s,
                    s => new FullCPTNode(new RandVar(s, new BooleanDomain()), new[] { 0.5, 0.5 }));
                List<FullCPTNode> clauseNodes = new List<FullCPTNode>();
                for (int j = 0; j < clauses.Length; j++)
                {
                    string[] clause = clauses[j];
                    List<string> vars = clause.Select(l => l.TrimStart('~')).Distinct().ToList();
                    // C_j is true exactly when a literal of the clause is
                    double[] cpt = BooleanCPT(vars.Count, row => clause.Any(l =>
                        row[vars.IndexOf(l.TrimStart('~'))] == !l.StartsWith("~")) ? 1 : 0);
                    clauseNodes.Add(new FullCPTNode(new RandVar("C" + j, new BooleanDomain()), cpt,
                        vars.Select(v => (Node)nodes[v]).ToArray()));
                }
                RandVar S = new RandVar("S", new BooleanDomain());
                new FullCPTNode(S, BooleanCPT(clauses.Length, row => row.All(x => x) ? 1 : 0), clauseNodes.ToArray());
                BayesianNetwork bn = new BayesNet(symbols.Select(s => (Node)nodes[s]).ToArray());
                double pS = Ask(new EnumerationAsk(), bn, S)[0];

                int models = 0;
                for (int m = 0; m < 1 << symbols.Count; m++)
                {
                    bool Value(string s) => ((m >> symbols.IndexOf(s)) & 1) == 1;
                    if (clauses.All(c => c.Any(l => Value(l.TrimStart('~')) == !l.StartsWith("~"))))
                    {
                        models++;
                    }
                }
                AssertClose(models, pS * (1 << symbols.Count), 1e-9);
                string sentence = string.Join(" & ", clauses.Select(c => "(" + string.Join(" | ", c) + ")"));
                bool satisfiable = new aima.core.logic.propositional.inference.DPLL().isSatisfiable(
                    new aima.core.logic.propositional.parsing.PLParser().parse(sentence));
                Assert.Equal(pS > 0, satisfiable);
                if (symbols[0] == "X1")
                {
                    AssertClose(12.0 / 16, pS);
                }
            }
        }

        // the table of Vose's alias method: the probability of keeping each value, and
        // its alias
        private static (double[], int[]) AliasTable(double[] p)
        {
            int k = p.Length;
            double[] prob = new double[k], scaled = p.Select(x => x * k).ToArray();
            int[] alias = new int[k];
            Stack<int> small = new Stack<int>(), large = new Stack<int>();
            for (int i = 0; i < k; i++)
            {
                (scaled[i] < 1 ? small : large).Push(i);
            }
            while (small.Count > 0 && large.Count > 0)
            {
                int s = small.Pop(), l = large.Pop();
                prob[s] = scaled[s];
                alias[s] = l;
                scaled[l] -= 1 - scaled[s];
                (scaled[l] < 1 ? small : large).Push(l);
            }
            foreach (int i in small.Concat(large))
            {
                prob[i] = 1;
                alias[i] = i;
            }
            return (prob, alias);
        }

        // 14-Probabilistic-Reasoning/ex_20
        [Fact]
        public void Ch14Ex20CumulativeAndAliasSamplers()
        {
            double[] p = { 0.1, 0.25, 0.05, 0.4, 0.2 };
            int k = p.Length, N = 40000;
            Random random = new Random(20);
            // by binary search on the cumulative distribution, O(log k) per
            // sample
            double[] cdf = new double[k];
            for (int i = 0; i < k; i++)
            {
                cdf[i] = (i > 0 ? cdf[i - 1] : 0) + p[i];
            }
            int SampleCdf()
            {
                double u = random.NextDouble();
                int lo = 0, hi = k - 1;
                while (lo < hi)
                {
                    int mid = (lo + hi) / 2;
                    if (cdf[mid] > u)
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid + 1;
                    }
                }
                return lo;
            }
            // Vose's alias method, O(1) per sample
            var (prob, alias) = AliasTable(p);
            int SampleAlias()
            {
                int i = random.Next(k);
                return random.NextDouble() < prob[i] ? i : alias[i];
            }
            // the alias table gives each value its probability exactly
            for (int j = 0; j < k; j++)
            {
                double mass = prob[j] / k;
                for (int i = 0; i < k; i++)
                {
                    if (alias[i] == j && prob[i] < 1)
                    {
                        mass += (1 - prob[i]) / k;
                    }
                }
                AssertClose(p[j], mass, 1e-12);
            }
            foreach (Func<int> sample in new Func<int>[] { SampleCdf, SampleAlias })
            {
                int[] counts = new int[k];
                for (int n = 0; n < N; n++)
                {
                    counts[sample()]++;
                }
                for (int i = 0; i < k; i++)
                {
                    AssertClose(p[i], (double)counts[i] / N, 0.015);
                }
            }
            // as in the community answer
            var (answerProb, answerAlias) = AliasTable(new[] { 0.1, 0.4, 0.2, 0.3 });
            AssertClose(new[] { 0.4, 1.0, 0.8, 0.4 }, answerProb, 1e-12);
            Assert.Equal(new[] { 3, 1, 3, 1 }, answerAlias);
        }

        // 14-Probabilistic-Reasoning/ex_24
        [Fact]
        public void Ch14Ex24ThirdMatchGivenTheOtherTwo()
        {
            double[] match = new double[4 * 4 * 3];
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    int d = x - y;
                    double pw = 0.3 + 0.1 * d, pl = 0.3 - 0.1 * d;
                    int at = (x * 4 + y) * 3;
                    match[at] = pw;
                    match[at + 1] = 1 - pw - pl;
                    match[at + 2] = pl;
                }
            }
            double[] prior = { 0.25, 0.25, 0.25, 0.25 };
            FullCPTNode A = new FullCPTNode(new RandVar("A", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            FullCPTNode B = new FullCPTNode(new RandVar("B", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            FullCPTNode C = new FullCPTNode(new RandVar("C", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            RandVar AB = new RandVar("AB", new ArbitraryTokenDomain("win", "draw", "loss"));
            RandVar AC = new RandVar("AC", new ArbitraryTokenDomain("win", "draw", "loss"));
            RandVar BC = new RandVar("BC", new ArbitraryTokenDomain("win", "draw", "loss"));
            new FullCPTNode(AB, match, A, B);
            new FullCPTNode(AC, match, A, C);
            new FullCPTNode(BC, match, B, C);
            BayesianNetwork bn = new BayesNet(A, B, C);
            AssignmentProposition[] e = { Is(AB, "win"), Is(AC, "draw") };
            double[] exact = Ask(new EnumerationAsk(), bn, BC, e);
            AssertClose(1.0, exact.Sum());
            AssertClose(exact, Ask(new EliminationAsk(), bn, BC, e));
            // by enumeration over the qualities
            double[] expected = new double[3];
            for (int a = 0; a < 4; a++)
            {
                for (int b = 0; b < 4; b++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        double w = match[(a * 4 + b) * 3] * match[(a * 4 + c) * 3 + 1];
                        for (int o = 0; o < 3; o++)
                        {
                            expected[o] += w * match[(b * 4 + c) * 3 + o];
                        }
                    }
                }
            }
            AssertClose(aima.core.util.Util.normalize(expected), exact);
            // B is more likely to lose against C than to win
            Assert.True(exact[2] > exact[0]);
            double[] gibbs = new aima.core.probability.bayes.approx.GibbsAsk(
                new aima.core.util.CSharpRandomizer(new Random(24))).ask(new RandomVariable[] { BC }, e, bn, 20000).getValues();
            AssertClose(exact, gibbs, 0.03);
            // as in the community answer: its table of P(win | d), with P(loss | d) = P(win | -d)
            var win = new Dictionary<int, double> { [-3] = 0.05, [-2] = 0.1, [-1] = 0.2, [0] = 0.35, [1] = 0.5, [2] = 0.7, [3] = 0.85 };
            double[] table = new double[4 * 4 * 3];
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    int at = (x * 4 + y) * 3;
                    table[at] = win[x - y];
                    table[at + 1] = 1 - win[x - y] - win[y - x];
                    table[at + 2] = win[y - x];
                }
            }
            FullCPTNode A2 = new FullCPTNode(new RandVar("A", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            FullCPTNode B2 = new FullCPTNode(new RandVar("B", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            FullCPTNode C2 = new FullCPTNode(new RandVar("C", new FiniteIntegerDomain(0, 1, 2, 3)), prior);
            new FullCPTNode(AB, table, A2, B2);
            new FullCPTNode(AC, table, A2, C2);
            new FullCPTNode(BC, table, B2, C2);
            BayesianNetwork answer = new BayesNet(A2, B2, C2);
            Assert.Equal(new[] { 0.290, 0.251, 0.460 }, Ask(new EnumerationAsk(), answer, BC, e).Select(v => Math.Round(v, 3)));
            Assert.Equal(new[] { 1.94, 1.02, 1.61 }, new[] { A2, B2, C2 }.Select(node =>
                Math.Round(Ask(new EnumerationAsk(), answer, node.getRandomVariable(), e).Select((pq, quality) => quality * pq).Sum(), 2)));
        }
    }
}
