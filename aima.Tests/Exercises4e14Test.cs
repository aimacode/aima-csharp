using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.hmm.exact;
using aima.core.probability.hmm.impl;
using aima.core.probability.kalman;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;
using static aima.test.Joint;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 14 (probabilistic
     * reasoning over time).
     *
     * @author Donato Meoli
     */
    public class Exercises4e14Test
    {
        private static bool near(double x, double y, double tol = 1e-9)
        {
            return Math.Abs(x - y) <= tol;
        }

        // a CPT of a Boolean node with the given number of parents: P(true | row)
        // for each row, true first and the first parent varying slowest
        private static double[] booleanCpt(Random rng, int parents)
        {
            return Enumerable.Range(0, 1 << parents).Select(i => 0.1 + 0.8 * rng.NextDouble()).ToArray();
        }

        private static int row(params bool[] values)
        {
            return values.Aggregate(0, (index, v) => 2 * index + (v ? 0 : 1));
        }

        private static double bern(double p, bool v)
        {
            return v ? p : 1 - p;
        }

        /**
         * A DBN with Boolean variables given by name, as the DynamicBayesNet of
         * aima-python: the prior over slice 0, the transition model, whose
         * parents are of the same slice or of the previous one (X_prev), and the
         * sensor model; the unrolled networks are those of DBNUnrolling, with
         * the variable X of slice t named X_t.
         */
        private sealed class Dbn
        {
            private readonly DBNUnrolling unrolling;

            public Dbn((string, string, double[])[] prior, (string, string, double[])[] transition,
                (string, string, double[])[] sensors)
            {
                var rv0 = prior.ToDictionary(p => p.Item1, p => new RandVar(p.Item1 + "_prev", new BooleanDomain()));
                var rv1 = new Dictionary<string, RandVar>();
                foreach ((string n, _, _) in transition.Concat(sensors))
                {
                    rv1[n] = new RandVar(n, new BooleanDomain());
                }
                var nodes0 = new Dictionary<string, Node>();
                var roots0 = new List<Node>();
                foreach ((string n, string parents, double[] ptrue) in prior)
                {
                    Node[] ps = Net.names(parents).Select(p => nodes0[p]).ToArray();
                    nodes0[n] = new FullCPTNode(rv0[n], cpt(ptrue), ps);
                    if (ps.Length == 0)
                    {
                        roots0.Add(nodes0[n]);
                    }
                }
                var previous = prior.ToDictionary(p => p.Item1, p => (Node)new FullCPTNode(rv0[p.Item1], new[] { 0.5, 0.5 }));
                var roots = previous.Values.ToList();
                var current = new Dictionary<string, Node>();
                foreach ((string n, string parents, double[] ptrue) in transition.Concat(sensors))
                {
                    Node[] ps = split(parents).Select(p => p.EndsWith("_prev") ? previous[p.Substring(0, p.Length - 5)] : current[p])
                        .ToArray();
                    current[n] = new FullCPTNode(rv1[n], cpt(ptrue), ps);
                    if (ps.Length == 0)
                    {
                        roots.Add(current[n]);
                    }
                }
                var dbn = new DynamicBayesNet(new BayesNet(roots0.ToArray()),
                    prior.ToDictionary(p => (RandomVariable)rv0[p.Item1], p => (RandomVariable)rv1[p.Item1]),
                    sensors.Select(s => (RandomVariable)rv1[s.Item1]).ToList(), roots.ToArray());
                unrolling = new DBNUnrolling(dbn);
            }

            private static string[] split(string s)
            {
                return s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }

            private static double[] cpt(double[] ptrue)
            {
                return ptrue.SelectMany(p => new[] { p, 1 - p }).ToArray();
            }

            public BayesianNetwork unroll(int steps)
            {
                return unrolling.unroll(steps);
            }
        }

        private static Dictionary<string, RandomVariable> byName(BayesianNetwork net)
        {
            return net.getVariablesInTopologicalOrder().ToDictionary(v => v.getName());
        }

        private static CategoricalDistribution enumeration(BayesianNetwork net, string[] X, IDictionary<string, object> e)
        {
            Dictionary<string, RandomVariable> rvs = byName(net);
            return new EnumerationAsk().ask(X.Select(x => rvs[x]).ToArray(),
                e.Select(kv => new AssignmentProposition(rvs[kv.Key], kv.Value)).ToArray(), net);
        }

        // P(X = x | e) on the unrolled net by ENUMERATION-ASK
        private static double ask(BayesianNetwork net, string X, object x, IDictionary<string, object> e = null)
        {
            return enumeration(net, new[] { X }, e ?? new Dictionary<string, object>()).getValue(x);
        }

        private static double eliminate(BayesianNetwork net, string X, object x, IDictionary<string, object> e)
        {
            Dictionary<string, RandomVariable> rvs = byName(net);
            return new EliminationAsk().ask(new[] { rvs[X] },
                e.Select(kv => new AssignmentProposition(rvs[kv.Key], kv.Value)).ToArray(), net).getValue(x);
        }

        // the evidence {var_t: value} of the observations of the slices 1, 2, ...
        private static Dictionary<string, object> evidenceOf(IEnumerable<Dictionary<string, object>> observations)
        {
            var e = new Dictionary<string, object>();
            int t = 1;
            foreach (Dictionary<string, object> obs in observations)
            {
                foreach (var kv in obs)
                {
                    e[kv.Key + "_" + t] = kv.Value;
                }
                t++;
            }
            return e;
        }

        private static Matrix power(Matrix M, int n)
        {
            Matrix result = Matrix.identity(M.getRowDimension(), M.getColumnDimension());
            for (int i = 0; i < n; i++)
            {
                result = result.times(M);
            }
            return result;
        }

        private static readonly RandVar NOTHING = new RandVar("Nothing", new ArbitraryTokenDomain("none"));

        // a chain over the states A, B, C with no information in the evidence
        private static HMM chain(double[][] transition, double[] prior)
        {
            var sensor = new Dictionary<object, Matrix> { { "none", Matrix.identity(3, 3) } };
            return new HMM(new RandVar("State", new ArbitraryTokenDomain("A", "B", "C")), new Matrix(transition), sensor,
                HMM.columnVector(prior));
        }

        private static Matrix step(HMMForwardBackward fb, Matrix belief)
        {
            return fb.forward(belief, Matrix.identity(3, 3));
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_1
        // 4e/14/OBJT
        [Fact]
        public void Ch4e14Ex01TheDistributionOfAThreeStateChain()
        {
            double p = 0.6, q = 0.3;
            double[][] T = { new[] { p, 1 - p, 0 }, new[] { 0, q, 1 - q }, new[] { 0.0, 0, 1 } };
            var fb = new HMMForwardBackward(chain(T, new[] { 1.0, 0, 0 }));
            // the distribution at time n, by forward steps with no evidence
            Matrix belief = HMM.columnVector(new[] { 1.0, 0, 0 });
            var beliefs = new List<double[]> { belief.getRowPackedCopy() };
            for (int n = 1; n < 8; n++)
            {
                belief = step(fb, belief);
                beliefs.Add(belief.getRowPackedCopy());
            }
            Assert.All(beliefs, b => Assert.True(near(b.Sum(), 1)));
            // they are the powers of the transition matrix
            var M = new Matrix(T);
            for (int n = 0; n < beliefs.Count; n++)
            {
                double[] row0 = power(M, n).getArray()[0];
                Assert.All(Enumerable.Range(0, 3), i => Assert.True(near(row0[i], beliefs[n][i], 1e-8)));
            }
            // the first passages: make the target absorbing, and the probability of first reaching
            // it at time n is the increase of the probability of being there
            foreach (int target in new[] { 1, 2 })
            {
                double[][] absorbing = T.Select(r => (double[])r.Clone()).ToArray();
                absorbing[target] = Enumerable.Range(0, 3).Select(j => j == target ? 1.0 : 0.0).ToArray();
                if (target == 2)
                {
                    absorbing[1] = T[1];
                }
                List<double> reached = Enumerable.Range(0, 30).Select(n => power(new Matrix(absorbing), n).get(0, target)).ToList();
                List<double> first = reached.Zip(reached.Skip(1), (a, b) => b - a).ToList();
                Assert.All(first, f => Assert.True(f >= 0));
                Assert.True(near(first.Sum(), 1, 1e-6));
            }
            // the state is A only at the start, so A is left at most once and never re-entered
            for (int n = 0; n + 1 < beliefs.Count; n++)
            {
                Assert.True(beliefs[n][0] >= beliefs[n + 1][0]);
                Assert.True(beliefs[n][2] <= beliefs[n + 1][2]);
            }
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_2
        // 4e/14/STAD
        [Fact]
        public void Ch4e14Ex02TheStationaryDistribution()
        {
            double[][] T = { new[] { 0.25, 0.75, 0 }, new[] { 0.75, 0, 0.25 }, new[] { 0, 0.5, 0.5 } };
            var fb = new HMMForwardBackward(chain(T, new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 }));
            Matrix belief = HMM.columnVector(new[] { 1.0, 0, 0 });
            for (int i = 0; i < 200; i++)
            {
                belief = step(fb, belief);
            }
            double[] b = belief.getRowPackedCopy();
            // as in the authors' answer
            Assert.All(Enumerable.Range(0, 3), i => Assert.True(near(new[] { 0.4, 0.4, 0.2 }[i], b[i], 1e-8)));
            double[] next = new Matrix(new[] { b }).times(new Matrix(T)).getRowPackedCopy();
            Assert.All(Enumerable.Range(0, 3), i => Assert.True(near(next[i], b[i], 1e-8)));
        }

        private static readonly RandVar RAIN = new RandVar("Rain", new BooleanDomain());
        private static readonly RandVar UMBRELLA = new RandVar("Umbrella", new BooleanDomain());

        private static Dbn umbrella()
        {
            return new Dbn(new[] { ("R", "", new[] { 0.5 }) }, new[] { ("R", "R_prev", new[] { 0.7, 0.3 }) },
                new[] { ("U", "R", new[] { 0.9, 0.2 }) });
        }

        private static List<AssignmentProposition> observe(bool u)
        {
            return new List<AssignmentProposition> { new AssignmentProposition(UMBRELLA, u) };
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_3
        // 4e/14/LIKL
        [Fact]
        public void Ch4e14Ex03TheLikelihoodOfTheEvidence()
        {
            var sensor = new Dictionary<object, Matrix>
            {
                { true, new Matrix(new[] { new[] { 0.9, 0 }, new[] { 0, 0.2 } }) },
                { false, new Matrix(new[] { new[] { 0.1, 0 }, new[] { 0, 0.8 } }) }
            };
            var hmm = new HMM(RAIN, new Matrix(new[] { new[] { 0.7, 0.3 }, new[] { 0.3, 0.7 } }), sensor,
                HMM.columnVector(new[] { 0.5, 0.5 }));
            var fb = new HMMForwardBackward(hmm);
            Dbn dbn = umbrella();
            foreach (bool[] ev in new[] { new[] { T }, new[] { T, T }, new[] { T, F, T }, new[] { F, F, T, T } })
            {
                // the unnormalized forward message gives P(e_1:t), as enumeration on the unrolled net
                BayesianNetwork net = dbn.unroll(ev.Length);
                Dictionary<string, object> e = evidenceOf(ev.Select(u => E("U", u)));
                double likelihood = 1.0;
                for (int t = 1; t <= ev.Length; t++)
                {
                    var prefix = e.Where(kv => int.Parse(kv.Key.Split('_')[1]) < t).ToDictionary(kv => kv.Key, kv => kv.Value);
                    likelihood *= ask(net, "U_" + t, ev[t - 1], prefix);
                }
                Assert.True(near(fb.likelihood(ev.Select(observe).ToList()), likelihood));
                // and its normalization is the filtering message of forward
                Matrix message = hmm.getPrior();
                Matrix belief = hmm.getPrior();
                foreach (bool u in ev)
                {
                    message = hmm.getEvidence(observe(u)).times(hmm.getTransitionModel().transpose().times(message));
                    belief = fb.forward(belief, hmm.getEvidence(observe(u)));
                }
                double sum = message.getRowPackedCopy().Sum();
                Assert.All(Enumerable.Range(0, 2), i => Assert.True(near(message.get(i, 0) / sum, belief.get(i, 0), 1e-8)));
            }
        }

        private static readonly (bool, bool)[] PAIRS = { (T, T), (T, F), (F, T), (F, F) };
        private static readonly RandVar PAIR = new RandVar("Pair", new ArbitraryTokenDomain("TT", "TF", "FT", "FF"));
        private static readonly RandVar EVIDENCE = new RandVar("Evidence", new BooleanDomain());

        // filtering over the pairs (X, Z), each step a forward step of an HMM whose
        // transition (built from the CPTs, and given the previous evidence) and
        // sensor are the arguments
        private static Dictionary<(bool, bool), double> pairFilter(bool[] observations, double[] prior,
            Func<(bool, bool), (bool, bool), bool?, double> transition, Func<bool, (bool, bool), double> sensor,
            bool? previous = null)
        {
            Matrix belief = HMM.columnVector(prior);
            foreach (bool e in observations)
            {
                bool? before = previous;
                double[][] T = PAIRS.Select(a => PAIRS.Select(b => transition(a, b, before)).ToArray()).ToArray();
                var O = new Matrix(4, 4);
                for (int i = 0; i < 4; i++)
                {
                    O.set(i, i, sensor(e, PAIRS[i]));
                }
                var hmm = new HMM(PAIR, new Matrix(T), new Dictionary<object, Matrix> { { e, O } }, HMM.columnVector(prior));
                belief = new HMMForwardBackward(hmm).forward(belief, hmm.getEvidence(new List<AssignmentProposition>
                {
                    new AssignmentProposition(EVIDENCE, e)
                }));
                previous = e;
            }
            return Enumerable.Range(0, 4).ToDictionary(i => PAIRS[i], i => belief.get(i, 0));
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_5
        // 4e/14/ELPS
        [Fact]
        public void Ch4e14Ex05FilteringOverAPairOfVariables()
        {
            Random rng = new Random(5);
            bool[] observations = { T, F, F, T };
            // (i) X_t depends on X_t-1 and Z_t-1, Z_t on nothing, E_t on X_t and Z_t
            double[] px = booleanCpt(rng, 2), pz = booleanCpt(rng, 0), pe = booleanCpt(rng, 2);
            var first = new Dbn(new[] { ("X", "", new[] { 0.5 }), ("Z", "", pz) },
                new[] { ("X", "X_prev Z_prev", px), ("Z", "", pz) }, new[] { ("E", "X Z", pe) });
            Func<(bool, bool), (bool, bool), bool?, double> transitionI = (a, b, previous) =>
                bern(px[row(a.Item1, a.Item2)], b.Item1) * bern(pz[0], b.Item2);
            // (ii) Z_t depends on E_t-1, X_t on X_t-1 and Z_t, E_t on X_t and Z_t
            double[] qz = booleanCpt(rng, 1), qx = booleanCpt(rng, 2), qe = booleanCpt(rng, 2);
            double qz0 = 0.1 + 0.8 * rng.NextDouble();
            var second = new Dbn(new[] { ("Z", "", new[] { qz0 }), ("X", "Z", booleanCpt(rng, 1)), ("E", "X Z", qe) },
                new[] { ("Z", "E_prev", qz), ("X", "X_prev Z", qx) }, new[] { ("E", "X Z", qe) });
            Func<(bool, bool), (bool, bool), bool?, double> transitionII = (a, b, previous) =>
                bern(qz[row(previous.Value)], b.Item2) * bern(qx[row(a.Item1, b.Item2)], b.Item1);

            foreach ((Dbn dbn, var transition, double[] sensorCpt, bool? e0) in new[]
                     {
                         (first, transitionI, pe, (bool?)null), (second, transitionII, qe, (bool?)T)
                     })
            {
                int steps = observations.Length;
                BayesianNetwork net = dbn.unroll(steps);
                Dictionary<string, object> e = evidenceOf(observations.Select(v => E("E", v)));
                var given0 = new Dictionary<string, object>();
                if (e0 != null)
                {
                    e["E_0"] = e0.Value;
                    given0["E_0"] = e0.Value;
                }
                // the prior belief over the pair at slice 0, by enumeration
                BayesianNetwork slice0 = dbn.unroll(0);
                double[] prior = PAIRS.Select(ab => ask(slice0, "X_0", ab.Item1, union(given0, E("Z_0", ab.Item2)))
                    * ask(slice0, "Z_0", ab.Item2, given0)).ToArray();
                Dictionary<(bool, bool), double> belief = pairFilter(observations, prior, transition,
                    (v, b) => bern(sensorCpt[row(b.Item1, b.Item2)], v), e0);
                // the filtered beliefs over the pair agree with enumeration on the unrolled net
                foreach (var kv in belief)
                {
                    (bool a, bool b) = kv.Key;
                    double exact = ask(net, "X_" + steps, a, union(e, E("Z_" + steps, b))) * ask(net, "Z_" + steps, b, e);
                    Assert.True(near(kv.Value, exact));
                }
                Assert.True(near(belief.Values.Sum(), 1));
            }
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_6
        // 4e/14/TRFC
        [Fact]
        public void Ch4e14Ex06ForwardAndViterbiWithASensorOnTheTransition()
        {
            Random rng = new Random(6);
            double[] px = booleanCpt(rng, 1), ps = booleanCpt(rng, 2), pg = booleanCpt(rng, 1);
            var dbn = new Dbn(new[] { ("X", "", new[] { 0.5 }) }, new[] { ("X", "X_prev", px) },
                new[] { ("S", "X_prev X", ps), ("G", "X", pg) });
            Func<bool, double> PX(bool y) => x => bern(px[row(y)], x);
            var observations = new[] { E("S", T, "G", F), E("S", F, "G", F), E("S", T, "G", T) };
            Func<int, bool, bool, double> sensorS = (t, y, x) => bern(ps[row(y, x)], (bool)observations[t]["S"]);
            Func<int, bool, double> sensorG = (t, x) => bern(pg[row(x)], (bool)observations[t]["G"]);
            bool[] TF = { T, F };
            // (a) the forward update of the authors' answer, normalized, agrees with enumeration
            var belief = new Dictionary<bool, double> { { T, 0.5 }, { F, 0.5 } };
            for (int t = 1; t <= observations.Length; t++)
            {
                int i = t - 1;
                var update = TF.ToDictionary(x => x, x => TF.Sum(y => sensorS(i, y, x) * sensorG(i, x) * PX(y)(x) * belief[y]));
                belief = update.ToDictionary(kv => kv.Key, kv => kv.Value / update.Values.Sum());
                double exact = ask(dbn.unroll(t), "X_" + t, T, evidenceOf(observations.Take(t)));
                Assert.True(near(belief[T], exact));
            }
            // (b) the Viterbi update of the authors' answer gives the most likely sequence
            int steps = observations.Length;
            var m = TF.ToDictionary(x => x, x => 0.5);
            var back = new List<Dictionary<bool, bool>>();
            for (int i = 0; i < steps; i++)
            {
                var mm = m;
                Func<bool, Func<bool, double>> score = x => y => sensorS(i, y, x) * PX(y)(x) * mm[y];
                var best = TF.ToDictionary(x => x, x => score(x)(F) > score(x)(T) ? F : T);
                m = TF.ToDictionary(x => x, x => sensorS(i, best[x], x) * sensorG(i, x) * PX(best[x])(x) * mm[best[x]]);
                back.Add(best);
            }
            var path = new List<bool> { m[F] > m[T] ? F : T };
            for (int i = back.Count - 1; i >= 1; i--)
            {
                path.Insert(0, back[i][path[0]]);
            }
            // the most likely sequence X_0, ..., X_steps given the evidence, by enumeration
            BayesianNetwork net = dbn.unroll(steps);
            string[] xs = Enumerable.Range(0, steps + 1).Select(t => "X_" + t).ToArray();
            CategoricalDistribution posterior = enumeration(net, xs, evidenceOf(observations));
            List<object[]> sequences = Net.rows(xs.Select(x => Net.BOOL).ToList());
            object[] brute = sequences.OrderByDescending(s => posterior.getValue(s)).First();
            Assert.Equal(brute.Skip(1).Cast<bool>(), path);
        }

        // the net of the figure over slices 1..steps, with two policies and two states
        private static Net policyNet(int steps, Random rng, out double[] pa, out double[] ps, out double pPi, out double pS1)
        {
            pPi = 0.2 + 0.6 * rng.NextDouble();
            pS1 = 0.2 + 0.6 * rng.NextDouble();
            pa = booleanCpt(rng, 2);
            ps = booleanCpt(rng, 2);
            var specs = new List<Net.Spec> { Net.B("Pi", "", pPi), Net.B("S_1", "", pS1) };
            for (int t = 1; t <= steps; t++)
            {
                if (t > 1)
                {
                    specs.Add(Net.B("S_" + t, "S_" + (t - 1) + " A_" + (t - 1), ps));
                }
                specs.Add(Net.B("A_" + t, "Pi S_" + t, pa));
            }
            return new Net(specs);
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_12
        // 4e/14/PFDP
        [Fact]
        public void Ch4e14Ex12FilteringThePolicy()
        {
            Random rng = new Random(12);
            Net net = policyNet(5, rng, out double[] pa, out double[] ps, out double pPi, out double pS1);
            // (a) the three sets of the authors' answer make S_4 independent of S_2, S_3 alone not
            string[] actions = { "A_1", "A_2", "A_3" };
            foreach (string[] given in new[]
                     {
                         new[] { "S_3" }.Concat(actions).ToArray(), new[] { "Pi", "S_3" }, new[] { "Pi", "S_3" }.Concat(actions).ToArray()
                     })
            {
                Assert.True(net.dsep(new[] { "S_4" }, new[] { "S_2" }, given));
            }
            Assert.False(net.dsep(new[] { "S_4" }, new[] { "S_2" }, new[] { "S_3" }));

            bool[] a = { T, F, F, T, T };
            bool[] TF = { T, F };
            double[] PA = pa, PS = ps;
            // P(Pi, S_t | a_1:t) by enumeration
            Func<int, Dictionary<(bool, bool), double>> exact = t =>
            {
                var e = Enumerable.Range(1, t).ToDictionary(i => "A_" + i, i => (object)a[i - 1]);
                Func<string, int> slice = v => v.Contains('_') ? int.Parse(v.Split('_')[1]) : 0;
                var sub = new Net(net.variables.Where(v => slice(v) <= t)
                    .Select(v => Net.B(v, string.Join(" ", net.parentsOf(v)), net.cpt(v))));
                return TF.SelectMany(p => TF.Select(s => (p, s))).ToDictionary(k => k,
                    k => sub.ask("Pi", k.p, union(e, E("S_" + t, k.s))) * sub.ask("S_" + t, k.s, e));
            };
            // (b) the recursion of the authors' answer
            Dictionary<(bool, bool), double> message = exact(1);
            for (int t = 2; t <= 5; t++)
            {
                int tt = t;
                var msg = message;
                var update = msg.Keys.ToDictionary(k => k, k => TF.Sum(y =>
                    msg[(k.Item1, y)] * bern(PA[row(k.Item1, k.Item2)], a[tt - 1]) * bern(PS[row(y, a[tt - 2])], k.Item2)));
                message = update.ToDictionary(kv => kv.Key, kv => kv.Value / update.Values.Sum());
                Dictionary<(bool, bool), double> target = exact(t);
                Assert.All(message.Keys, k => Assert.True(near(message[k], target[k])));
            }
            // (c) the adapted particle filter of the authors' answer comes close to it
            Random sampler = new Random(120);
            int N = 20000;
            var particles = Enumerable.Range(0, N).Select(i => (sampler.NextDouble() < pPi, sampler.NextDouble() < pS1)).ToList();
            particles = resample(particles, particles.Select(x => bern(PA[row(x.Item1, x.Item2)], a[0])).ToList(), sampler);
            for (int t = 2; t <= 5; t++)
            {
                int tt = t;
                particles = particles.Select(x => (x.Item1, sampler.NextDouble() < PS[row(x.Item2, a[tt - 2])])).ToList();
                particles = resample(particles, particles.Select(x => bern(PA[row(x.Item1, x.Item2)], a[tt - 1])).ToList(),
                    sampler);
            }
            double estimate = particles.Count(x => x.Item1) / (double)N;
            Assert.True(Math.Abs(estimate - (message[(T, T)] + message[(T, F)])) < 0.02);
        }

        // N draws with replacement, each with probability proportional to its weight
        private static List<T> resample<T>(List<T> items, List<double> weights, Random rng)
        {
            double[] cumulative = new double[weights.Count];
            double total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                total += weights[i];
                cumulative[i] = total;
            }
            return items.Select(x =>
            {
                int i = Array.BinarySearch(cumulative, rng.NextDouble() * total);
                return items[Math.Min(i < 0 ? ~i : i, items.Count - 1)];
            }).ToList();
        }

        private static double normal(Random rng, double sd)
        {
            return sd * Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_13
        // 4e/14/BATT
        [Fact]
        public void Ch4e14Ex13AKalmanFilterForTheBattery()
        {
            // a linear-Gaussian version of the battery: the state is (Battery, 1), the battery
            // drains at the rate r, and the meter reads it with standard deviation 0.1
            double r = 0.01, drift = 0.005, noise = 0.1;
            var kf = new KalmanFilter(new Matrix(new[] { new[] { 1, -r }, new[] { 0.0, 1 } }), new Matrix(new[] { new[] { 1.0, 0 } }),
                new Matrix(new[] { new[] { drift * drift, 0 }, new[] { 0.0, 0 } }), new Matrix(new[] { new[] { noise * noise } }));
            Random rng = new Random(13);
            double level = 1.0;
            var levels = new List<double>();
            var readings = new List<double>();
            for (int i = 0; i < 60; i++)
            {
                level = Math.Max(level - r + normal(rng, drift), 0);
                levels.Add(level);
                readings.Add(level + normal(rng, noise));
            }
            List<KalmanFilter.Estimate> estimates = kf.filter(new KalmanFilter.Estimate(KalmanFilter.columnVector(0.9, 1),
                new Matrix(new[] { new[] { 0.05, 0 }, new[] { 0.0, 0 } })), readings.Select(z => new[] { z }).ToList());
            List<double> filtered = estimates.Select(x => x.getMean().get(0, 0)).ToList();
            // the filter tracks the level better than the meter alone, and its variance shrinks
            double filterError = Enumerable.Range(10, 50).Average(i => Math.Abs(filtered[i] - levels[i]));
            double meterError = Enumerable.Range(10, 50).Average(i => Math.Abs(readings[i] - levels[i]));
            Assert.True(filterError < meterError / 2);
            Assert.True(estimates[estimates.Count - 1].getCovariance().get(0, 0) < estimates[0].getCovariance().get(0, 0));
        }

        // 4e14-Probabilistic-Reasoning-over-Time/ex_16
        // 4e/14/DRGT
        [Fact]
        public void Ch4e14Ex16PredictingTheDrought()
        {
            // the CPTs read from the state diagrams: P(+d_t | d_t-1), P(+r_t | d_t, r_t-1)
            var dbn = new Dbn(new[] { ("D", "", new[] { 0.5 }), ("R", "", new[] { 0.5 }) },
                new[] { ("D", "D_prev", new[] { 0.9, 0.1 }), ("R", "D R_prev", new[] { 0.2, 0.1, 0.4, 0.2 }) },
                new (string, string, double[])[0]);
            bool[] rains = { T, F, F, T };
            int t = rains.Length;
            var e = Enumerable.Range(1, t).ToDictionary(i => "R_" + i, i => (object)rains[i - 1]);
            bool[] TF = { T, F };
            // the two prediction steps, from the filtered drought, agree with enumeration
            BayesianNetwork now = dbn.unroll(t);
            var pd = TF.ToDictionary(y => y, y => ask(now, "D_" + t, y, e));
            BayesianNetwork net = dbn.unroll(t + 1);
            var pNext = TF.ToDictionary(d => d, d => TF.Sum(y => ask(net, "D_" + (t + 1), d, E("D_" + t, y)) * pd[y]));
            Assert.True(near(pNext[T], ask(net, "D_" + (t + 1), T, e)));
            double rNext = TF.Sum(d => pNext[d] * ask(net, "R_" + (t + 1), T, E("D_" + (t + 1), d, "R_" + t, rains[t - 1])));
            Assert.True(near(rNext, ask(net, "R_" + (t + 1), T, e)));
            Assert.True(near(rNext, eliminate(net, "R_" + (t + 1), T, e)));
        }
    }
}
