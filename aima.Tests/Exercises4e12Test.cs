using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.domain;
using aima.core.probability.full;
using aima.core.probability.util;
using Xunit;
using static aima.test.Joint;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 12 (quantifying
     * uncertainty).
     *
     * @author Donato Meoli
     */
    public class Exercises4e12Test
    {
        private static readonly Dictionary<string, object> NONE = new Dictionary<string, object>();

        private static string key(IDictionary<string, object> e, IEnumerable<string> names)
        {
            return string.Join(",", names.Select(n => e[n]));
        }

        // a joint over Boolean variables, the normalized product of a random
        // positive factor for each scope (one scope with all the variables,
        // i.e., a generic joint, by default)
        private static FullJointDistribution randomJoint(string[] variables, Random rng, string[][] scopes = null)
        {
            scopes = scopes ?? new[] { variables };
            var factors = scopes.Select(s => events(s).ToDictionary(e => key(e, s), e => 0.1 + 0.9 * rng.NextDouble()))
                .ToList();
            Func<Dictionary<string, object>, double> product = e =>
                Enumerable.Range(0, scopes.Length).Aggregate(1.0, (p, i) => p * factors[i][key(e, scopes[i])]);
            double total = events(variables).Sum(product);
            return of(variables, e => product(e) / total);
        }

        // the joint of a network with the given (variable, parents) and random CPTs
        private static FullJointDistribution randomNetJoint((string, string)[] spec, Random rng)
        {
            return new Net(spec.Select(s => Net.B(s.Item1, s.Item2,
                Enumerable.Range(0, 1 << Net.names(s.Item2).Length).Select(i => 0.1 + 0.8 * rng.NextDouble())
                    .ToArray()))).joint();
        }

        private static Func<Dictionary<string, object>, double> p(FullJointDistribution P, string names)
        {
            return e => prob(P, on(e, Net.names(names)));
        }

        private static Func<Dictionary<string, object>, double> c(FullJointDistribution P, string names, string given)
        {
            return e => cond(P, on(e, Net.names(names)), on(e, Net.names(given)));
        }

        private static Func<Dictionary<string, object>, double> times(params Func<Dictionary<string, object>, double>[] fs)
        {
            return e => fs.Aggregate(1.0, (x, f) => x * f(e));
        }

        // 4e12-Quantifying-Uncertainty/ex_4
        // 4e/12/UXYI
        [Fact]
        public void Ch4e12Ex04CompletingATableOfIndependentVariables()
        {
            var found = new List<FullJointDistribution>();
            for (int k = 0; k < 21; k++)
            {
                double a = k / 100.0;
                double b = 0.2 - a; // the table sums to 1
                var P = new FullJointDistribution(new[] { 0.6, 0.2, a, b },
                    new RandVar("X", new BooleanDomain()), new RandVar("Y", new BooleanDomain()));
                if (P.isIndependent(rvOf(P, "X"), rvOf(P, "Y")))
                {
                    found.Add(P);
                }
            }
            Assert.Single(found);
            FullJointDistribution Q = found[0];
            Assert.True(close(1, prob(Q, NONE)));
            Assert.True(close(Q.enumerateJointAsk(rvOf(Q, "X"), props(Q, E("Y", T))).getValue(true),
                Q.enumerateJointAsk(rvOf(Q, "X")).getValue(true)));
        }

        // 4e12-Quantifying-Uncertainty/ex_5
        // 4e/12/UXYS
        [Fact]
        public void Ch4e12Ex05CompletingAThreeByThreeTable()
        {
            var given = new Dictionary<(int, int), double>
            {
                { (1, 1), 1.0 / 4 }, { (1, 2), 1.0 / 16 }, { (2, 1), 1.0 / 6 }, { (2, 2), 1.0 / 24 }
            };
            double x3 = 1.0 / 6;
            double ratio = given[(1, 1)] / given[(2, 1)]; // P(X=1) / P(X=2)
            double x2 = (1 - x3) / (ratio + 1);
            var PX = new Dictionary<int, double> { { 1, ratio * x2 }, { 2, x2 }, { 3, x3 } };
            var PY = new Dictionary<int, double> { { 1, given[(1, 1)] / PX[1] }, { 2, given[(1, 2)] / PX[1] } };
            PY[3] = 1 - PY[1] - PY[2];
            // as in the authors' answer
            Assert.True(new[] { 1.0 / 2, 1.0 / 3, 1.0 / 6 }.Zip(PX.Values, (x, y) => close(x, y)).All(b => b));
            Assert.True(new[] { 1.0 / 2, 1.0 / 8, 3.0 / 8 }.Zip(PY.Values, (x, y) => close(x, y)).All(b => b));
            int[] values = { 1, 2, 3 };
            var P = new FullJointDistribution((from x in values from y in values select PX[x] * PY[y]).ToArray(),
                new RandVar("X", new ArbitraryTokenDomain(1, 2, 3)), new RandVar("Y", new ArbitraryTokenDomain(1, 2, 3)));
            Assert.All(given, kv => Assert.True(close(kv.Value, P.getValue(kv.Key.Item1, kv.Key.Item2))));
            Assert.True(P.isIndependent(rvOf(P, "X"), rvOf(P, "Y")));
            double[] rest = { P.getValue(1, 3), P.getValue(2, 3), P.getValue(3, 1), P.getValue(3, 2), P.getValue(3, 3) };
            Assert.True(new[] { 3.0 / 16, 1.0 / 8, 1.0 / 12, 1.0 / 48, 1.0 / 16 }.Zip(rest, (x, y) => close(x, y)).All(b => b));
        }

        // whether B and C, with the four cells given, are independent with
        // positive probabilities
        private static bool independentSlice(double[] cells)
        {
            var S = new FullJointDistribution(cells, new RandVar("B", new BooleanDomain()),
                new RandVar("C", new BooleanDomain()));
            return cells.All(x => x > 0) && S.isIndependent(rvOf(S, "B"), rvOf(S, "C"));
        }

        // 4e12-Quantifying-Uncertainty/ex_6
        // 4e/12/UAIB
        [Fact]
        public void Ch4e12Ex06CompletingTablesWithIndependences()
        {
            // the values 0 and 1 of the question are false and true
            List<double> grid = Enumerable.Range(0, 101).Select(k => k / 100.0).ToList();
            // (a) A and B independent, the table summing to 1
            var found = new List<FullJointDistribution>();
            foreach (double x in grid)
            {
                double y = 0.6 - x;
                // the rows A = 1, then A = 0, B = 1 first
                var P = new FullJointDistribution(new[] { y, x, 0.3, 0.1 }, new RandVar("A", new BooleanDomain()),
                    new RandVar("B", new BooleanDomain()));
                if (y >= -1e-12 && P.isIndependent(rvOf(P, "A"), rvOf(P, "B")))
                {
                    found.Add(P);
                }
            }
            Assert.Single(found);
            Assert.True(close(1, prob(found[0], NONE)));
            // (b) B and C independent given A, the table summing to 1: x fixes the slice A = 0,
            // and then y (with z = what is left) the slice A = 1
            var known = new Dictionary<(bool, bool, bool), double>
            {
                { (F, F, F), 0.01 }, { (F, F, T), 0.02 }, { (F, T, F), 0.03 }, { (T, F, F), 0.01 }, { (T, F, T), 0.1 }
            };
            // the cells of a slice in the order (B, C) = TT, TF, FT, FF
            List<double> xs = grid.Where(x => independentSlice(new[] { x, known[(F, T, F)], known[(F, F, T)], known[(F, F, F)] }))
                .ToList();
            Assert.Single(xs);
            double left = 1 - known.Values.Sum() - xs[0];
            List<double> ys = grid.Where(y => independentSlice(new[] { left - y, y, known[(T, F, T)], known[(T, F, F)] }))
                .ToList();
            Assert.Single(ys);
            var cells = new Dictionary<(bool, bool, bool), double>(known)
            {
                [(F, T, T)] = xs[0], [(T, T, F)] = ys[0], [(T, T, T)] = left - ys[0]
            };
            FullJointDistribution Q = of(new[] { "A", "B", "C" }, e => cells[((bool)e["A"], (bool)e["B"], (bool)e["C"])]);
            Assert.True(close(1, prob(Q, NONE)));
            Assert.True(independent(Q, "B", "C", "A"));
        }

        // 4e12-Quantifying-Uncertainty/ex_7
        // 4e/12/UTAB
        [Fact]
        public void Ch4e12Ex07TheChainRuleOnAChain()
        {
            var chain = new Net(Net.B("A", "", 0.8), Net.B("B", "A", 0.9, 0.6), Net.B("C", "B", 0.8, 0.8),
                Net.B("D", "C", 0.25, 0.5));
            FullJointDistribution P = chain.joint();
            // (a), (b) the chain rule and the sum over A, by enumeration, match the joint
            Assert.True(close(prob(P, E("A", T, "B", F)), chain.ask("A", T) * chain.ask("B", F, E("A", T))));
            Assert.True(close(prob(P, E("B", T)), chain.ask("B", T)));
            // (d) with the independences of the chain, the joint is the product of the CPTs
            var world = E("A", T, "B", F, "C", T, "D", T);
            Assert.True(close(prob(P, world), chain.variables.Aggregate(1.0, (x, v) => x * chain.p(v, world[v], world))));
            foreach (var e in new[] { NONE, E("D", T), E("A", T, "D", F) })
            {
                Assert.All(Net.BOOL, v => Assert.True(close(chain.ask("C", v, e), chain.eliminate("C", v, e))));
            }
        }

        // 4e12-Quantifying-Uncertainty/ex_8
        // 4e/12/UTFA
        [Fact]
        public void Ch4e12Ex08TrueAndFalseIdentities()
        {
            Random rng = new Random(8);
            FullJointDistribution P = randomJoint(new[] { "A", "B", "C" }, rng);
            var ABC = p(P, "ABC");
            var identities = new Dictionary<string, (Func<Dictionary<string, object>, double>,
                Func<Dictionary<string, object>, double>)>
            {
                { "i", (p(P, "AB"), times(p(P, "A"), p(P, "B"))) },
                { "ii", (c(P, "A", "B"), times(p(P, "A"), p(P, "B"))) },
                { "iii", (p(P, "AB"), e => p(P, "A")(e) * p(P, "B")(e) - c(P, "A", "B")(e)) },
                { "iv", (ABC, times(c(P, "A", "BC"), c(P, "B", "C"), p(P, "C"))) },
                { "v", (ABC, times(c(P, "C", "AB"), p(P, "A"), p(P, "B"))) },
                { "vi", (ABC, times(c(P, "A", "B"), c(P, "B", "C"), p(P, "C"))) },
                { "vii", (ABC, times(c(P, "A", "BC"), c(P, "B", "AC"), c(P, "C", "AB"))) },
                { "viii", (ABC, times(c(P, "CB", "A"), p(P, "A"))) },
                { "ix", (ABC, times(c(P, "C", "AB"), p(P, "AB"))) },
                {
                    "x", (p(P, "AB"), e => Net.BOOL.Sum(v => cond(P, E("A", e["A"]), E("B", e["B"], "C", v))
                        * cond(P, E("B", e["B"]), E("C", v)) * prob(P, E("C", v))))
                }
            };
            // as in the authors' answer
            Assert.Equal(new[] { "iv", "ix", "viii", "x" },
                identities.Where(kv => holds(P, kv.Value.Item1, kv.Value.Item2)).Select(kv => kv.Key)
                    .OrderBy(k => k, StringComparer.Ordinal));
            // (vii): the product is P(A,B,C)^3 / (P(A,B) P(A,C) P(B,C)); the authors' answer
            // writes 3 P(A,B,C) in the numerator
            Assert.True(holds(P, identities["vii"].Item2,
                e => Math.Pow(ABC(e), 3) / (p(P, "AB")(e) * p(P, "AC")(e) * p(P, "BC")(e))));
            // (xi) true, as in the authors' answer; (xii) and (xiii) are true as well (the authors'
            // answer says false): Y independent of (X, Z), or all three independent, gives
            // X independent of Y given Z
            string[] XYZ = { "X", "Y", "Z" };
            foreach (string[][] scopes in new[]
                     {
                         new[] { new[] { "X", "Z" }, new[] { "Y", "Z" } }, new[] { new[] { "X", "Z" }, new[] { "Y" } },
                         new[] { new[] { "X" }, new[] { "Y" }, new[] { "Z" } }
                     })
            {
                Assert.True(independent(randomJoint(XYZ, rng, scopes), "X", "Y", "Z"));
            }
            Assert.False(independent(randomJoint(XYZ, rng), "X", "Y", "Z"));
        }

        // 4e12-Quantifying-Uncertainty/ex_9
        // 4e/12/UABC
        [Fact]
        public void Ch4e12Ex09IndependenceAssumptions()
        {
            Random rng = new Random(9);
            string[] ABC = { "A", "B", "C" };
            // the distributions of (a), (b) and (e) built from factors satisfy their assumptions,
            // which isIndependent recognizes, and a generic joint does not
            FullJointDistribution a = randomJoint(ABC, rng, new[] { new[] { "A" }, new[] { "B", "C" } });
            Assert.True(independent(a, "A", "B", "C"));
            FullJointDistribution ac = of(new[] { "A", "C" }, e => prob(a, e));
            Assert.True(ac.isIndependent(rvOf(ac, "A"), rvOf(ac, "C")));
            FullJointDistribution b = randomJoint(ABC, rng, new[] { new[] { "A", "C" }, new[] { "B", "C" } });
            Assert.True(independent(b, "A", "B", "C"));
            FullJointDistribution generic = randomJoint(ABC, rng);
            Assert.False(independent(generic, "A", "B", "C"));
            Assert.False(independent(generic, "A", "B", ""));
            // every conditional distribution of the generic joint sums to 1 over its own variable
            foreach (var given in events(new[] { "B", "C" }))
            {
                Assert.True(close(1, Net.BOOL.Sum(v => cond(generic, E("A", v), given))));
            }
        }

        // 4e12-Quantifying-Uncertainty/ex_10
        // 4e/12/UEQV
        [Fact]
        public void Ch4e12Ex10EquivalentExpressions()
        {
            Random rng = new Random(10);
            FullJointDistribution P = randomJoint(new[] { "A", "B", "C" }, rng);
            // (b) P(B | A, C) from P(A), P(B | A), P(C | A, B), as in the authors' answer
            Func<Dictionary<string, object>, double> b = e =>
            {
                Func<object, double> term = v => prob(P, E("A", e["A"])) * cond(P, E("B", v), E("A", e["A"]))
                    * cond(P, E("C", e["C"]), E("A", e["A"], "B", v));
                return term(e["B"]) / Net.BOOL.Sum(term);
            };
            Assert.True(holds(P, e => cond(P, E("B", e["B"]), E("A", e["A"], "C", e["C"])), b));
            // (c) with A and B independent, P(C) = sum_a P(a | B) P(C | a), as in the authors' answer
            FullJointDistribution Q = randomNetJoint(new[] { ("A", ""), ("B", ""), ("C", "A B") }, rng);
            Assert.True(holds(Q, e => prob(Q, E("C", e["C"])),
                e => Net.BOOL.Sum(v => cond(Q, E("A", v), E("B", e["B"])) * cond(Q, E("C", e["C"]), E("A", v)))));
        }

        // 4e12-Quantifying-Uncertainty/ex_11
        // 4e/12/USRV
        [Fact]
        public void Ch4e12Ex11IndependencesOfAChainAndACollider()
        {
            Random rng = new Random(11);
            string[] ABC = { "A", "B", "C" };
            // distributions with the independences of a chain, a fork and a collider: isIndependent
            // tells which of them hold, and none holds on a generic joint
            FullJointDistribution chain = randomJoint(ABC, rng, new[] { new[] { "A", "B" }, new[] { "B", "C" } });
            FullJointDistribution collider = randomNetJoint(new[] { ("A", ""), ("C", ""), ("B", "A C") }, rng);
            FullJointDistribution generic = randomJoint(ABC, rng);
            Assert.True(independent(chain, "A", "C", "B"));
            Assert.False(independent(chain, "A", "C", ""));
            Assert.True(independent(collider, "A", "C", ""));
            Assert.False(independent(collider, "A", "C", "B"));
            Assert.False(independent(generic, "A", "C", "B"));
            Assert.False(independent(generic, "A", "C", ""));
        }

        // 4e12-Quantifying-Uncertainty/ex_12
        // 4e/12/USPT
        [Fact]
        public void Ch4e12Ex12SumsOfProducts()
        {
            Random rng = new Random(12);
            FullJointDistribution P = randomJoint(new[] { "A", "B", "C", "D" }, rng);
            // (i) P(b | D), (ii) P(A), (iii) P(A | D), as in the authors' answer
            Assert.True(holds(P, e => Net.BOOL.Sum(a => cond(P, E("A", a), E("D", e["D"]))
                    * cond(P, E("B", e["B"]), E("A", a, "D", e["D"]))),
                e => cond(P, E("B", e["B"]), E("D", e["D"]))));
            Assert.True(holds(P, e => events(new[] { "B", "C", "D" }).Sum(x => prob(P, E("A", e["A"]))
                    * cond(P, E("B", x["B"]), E("A", e["A"])) * cond(P, E("C", x["C"]), E("A", e["A"], "B", x["B"]))
                    * cond(P, E("D", x["D"]), E("A", e["A"], "B", x["B"], "C", x["C"]))),
                e => prob(P, E("A", e["A"]))));
            Func<Dictionary<string, object>, double> ratio = e =>
            {
                Func<object, double> num = a => Net.BOOL.Sum(b => cond(P, E("A", a), E("B", b, "D", e["D"]))
                    * cond(P, E("B", b), E("D", e["D"])) * prob(P, E("D", e["D"])));
                return num(e["A"]) / Net.BOOL.Sum(num);
            };
            Assert.True(holds(P, ratio, e => cond(P, E("A", e["A"]), E("D", e["D"]))));
        }

        // 4e12-Quantifying-Uncertainty/ex_13
        // 4e/12/UFPM
        [Fact]
        public void Ch4e12Ex13BayesRuleOnTwoNodeNetworks()
        {
            // (a) Friendly -> Night
            var net = new Net(Net.B("Friendly", "", 0.75), Net.B("Night", "Friendly", 1 - 0.9, 1.0));
            double posterior = net.ask("Friendly", T, E("Night", T));
            Assert.True(close(posterior, net.eliminate("Friendly", T, E("Night", T))));
            Assert.True(close(1, posterior + net.ask("Friendly", F, E("Night", T))));
            // (b) Attic -> Fuzzy: the P(fuzzy | basement) that gives P(fuzzy) = 0.8, by search
            var found = new List<Net>();
            for (int k = 0; k < 101; k++)
            {
                var attic = new Net(Net.B("Attic", "", 0.5), Net.B("Fuzzy", "Attic", 1.0, k / 100.0));
                if (close(0.8, attic.ask("Fuzzy", T)))
                {
                    found.Add(attic);
                }
            }
            Assert.Single(found);
            Assert.True(close(1, found[0].ask("Fuzzy", T, E("Attic", T))));
        }

        // 4e12-Quantifying-Uncertainty/ex_14
        // 4e/12/UBRV2
        [Fact]
        public void Ch4e12Ex14AConditionalFromAMarginal()
        {
            double x = (3.0 / 4 - 1 * (1.0 / 2)) / (1.0 / 2);
            Assert.Equal(0.5, x); // as in the authors' answer
            var net = new Net(Net.B("A", "", 0.5), Net.B("B", "A", 1.0, x));
            Assert.True(close(0.75, net.ask("B", T)));
        }

        // 4e12-Quantifying-Uncertainty/ex_15
        // 4e/12/UHHT
        [Fact]
        public void Ch4e12Ex15WhichCoinWasFlipped()
        {
            var heads = new Dictionary<int, double> { { 1, 0.5 }, { 2, 0.25 }, { 3, 0.75 } };
            object[] coins = { 1, 2, 3 };
            var specs = new List<Net.Spec> { Net.D("Coin", "", coins, row => new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 }) };
            foreach (int i in new[] { 1, 2, 3 })
            {
                specs.Add(Net.D("Flip" + i, "Coin", new object[] { "H", "T" },
                    row => new[] { heads[(int)row[0]], 1 - heads[(int)row[0]] }));
            }
            var net = new Net(specs);
            var evidence = E("Flip1", "H", "Flip2", "H", "Flip3", "T");
            Assert.True(close(9.0 / 20, net.ask("Coin", 3, evidence))); // as in the authors' answer
            Assert.True(close(9.0 / 20, net.eliminate("Coin", 3, evidence)));
        }

        private static Net fishing()
        {
            return new Net(Net.B("F", "", 0.1), Net.B("W", "F", 0.2, 0.5),
                Net.D("C", "F", new object[] { "none", "some", "lots" },
                    row => (bool)row[0] ? new[] { 0.3, 0.4, 0.3 } : new[] { 0.7, 0.2, 0.1 }),
                Net.B("R", "F", 0.1, 0.4));
        }

        // 4e12-Quantifying-Uncertainty/ex_17
        // 4e/12/FISH
        [Fact]
        public void Ch4e12Ex17AGoodDayForFishing()
        {
            Net net = fishing();
            Func<bool, string, bool, double> goodDay = (r, c, w) => net.ask("F", T, E("R", r, "C", c, "W", w));
            // (i) and (ii) as in the authors' answer, which rounds them to .005 and .4
            Assert.Equal(0.0047, goodDay(T, "none", T), 4);
            Assert.Equal(0.4444, goodDay(F, "lots", F), 4);
            // (iii) the authors' answer gives .04, taking P(R = true | F = false) = .9 for .4
            Assert.Equal(0.0816, goodDay(T, "some", F), 4);
            // (b) P(R) and P(R | C, W) as sums over F, as in the authors' answer
            var pf = new Dictionary<bool, double> { { T, 0.1 }, { F, 0.9 } };
            var pr = new Dictionary<bool, double> { { T, 0.1 }, { F, 0.4 } };
            Assert.True(close(net.ask("R", T), pf.Keys.Sum(f => pr[f] * pf[f])));
            var pc = new Dictionary<bool, double> { { T, 0.4 }, { F, 0.2 } };
            var pw = new Dictionary<bool, double> { { T, 0.8 }, { F, 0.5 } }; // P(W = false | F)
            Assert.True(close(net.ask("R", T, E("C", "some", "W", F)),
                pf.Keys.Sum(f => pf[f] * pr[f] * pc[f] * pw[f]) / pf.Keys.Sum(f => pf[f] * pc[f] * pw[f])));
        }
    }
}
