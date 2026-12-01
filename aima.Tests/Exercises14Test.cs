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
        private static void ThreeCoins(double[] heads)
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
        }

        // 14-Probabilistic-Reasoning/ex_1
        [Fact]
        public void Ch14Ex1ThreeBiasedCoins()
        {
            ThreeCoins(new[] { 0.2, 0.6, 0.8 });
        }

        // 14-Probabilistic-Reasoning/ex_2
        [Fact]
        public void Ch14Ex2ThreeBiasedCoins()
        {
            ThreeCoins(new[] { 0.3, 0.6, 0.75 });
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
        }

        // 14-Probabilistic-Reasoning/ex_17
        [Fact]
        public void Ch14Ex17PoliticsNetwork()
        {
            // nobody is jailed without being found guilty
            AssertClose(0.0, JointEntry(true, true, true, false, true));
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

        // 14-Probabilistic-Reasoning/ex_18
        [Fact]
        public void Ch14Ex18EliminationAgreesWithEnumeration()
        {
            BayesianNetwork bn = BayesNetExampleFactory.constructBurglaryAlarmNetwork();
            AssignmentProposition[] e = { Is(ExampleRV.JOHN_CALLS_RV, true), Is(ExampleRV.MARY_CALLS_RV, true) };
            double[] elimination = Ask(new EliminationAsk(), bn, ExampleRV.BURGLARY_RV, e);
            AssertClose(Ask(new EnumerationAsk(), bn, ExampleRV.BURGLARY_RV, e), elimination);
            AssertClose(0.284, elimination[0], 0.001);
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
        }
    }
}
