using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using static aima.test.Joint;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 16 (making simple
     * decisions).
     *
     * @author Donato Meoli
     */
    public class Exercises4e16Test
    {
        private static bool near(double x, double y, double tol = 1e-9)
        {
            return Math.Abs(x - y) <= tol;
        }

        private static double vpi(NetDecisionNetwork decnet, Net net, string name, Dictionary<string, object> evidence = null)
        {
            return decnet.getVPI(net.rv(name), net.props(evidence ?? new Dictionary<string, object>()).ToList());
        }

        // 4e16-Making-Simple-Decisions/ex_5
        // 4e/16/188-VALE
        [Fact]
        public void Ch4e16Ex05TheValueOfSmellingTheCookie()
        {
            var payoff = new Dictionary<(bool, bool), double> { { (T, T), -100 }, { (T, F), 10 }, { (F, T), 0 }, { (F, F), 0 } };
            var net = new Net(Net.B("R", "", 0.1), Net.B("S", "R", 0.7, 0.2), NetDecisionNetwork.decision("Eat", T, F));
            var cookie = new NetDecisionNetwork(net, "Eat", new[] { "R" }, (a, s) => payoff[((bool)a, (bool)s("R"))]);
            var none = new List<aima.core.probability.proposition.AssignmentProposition>();
            bool[] TF = { T, F };
            // (a), (b) the expectimax tree: the chance nodes average the leaves with P(R)
            foreach (bool a in TF)
            {
                Assert.True(near(cookie.getExpectedUtility(a, none), TF.Sum(r => net.ask("R", r) * payoff[(a, r)])));
            }
            Assert.Equal(TF.Max(a => cookie.getExpectedUtility(a, none)), cookie.getMaximumExpectedUtility(none));
            // (c)-(e) the posterior by Bayes' rule, and the VPI from the MEU after each reading
            foreach (bool s in TF)
            {
                double p = net.ask("R", T, E("S", s));
                Assert.True(near(p, net.p("S", s, E("R", T)) * 0.1 / TF.Sum(r => net.p("S", s, E("R", r)) * (r ? 0.1 : 0.9))));
            }
            double value = TF.Sum(s => net.ask("S", s) * cookie.getMaximumExpectedUtility(net.props(E("S", s)).ToList()))
                - cookie.getMaximumExpectedUtility(none);
            Assert.True(near(vpi(cookie, net, "S"), value) && value >= 0);
            // observing R itself is worth at least as much as smelling
            Assert.True(vpi(cookie, net, "R") >= vpi(cookie, net, "S"));
        }

        // the expected cost of digging the sites in order until the treasure is found
        private static double expectedCost(IEnumerable<int> order, double[] p, double[] c)
        {
            double total = 0, left = 1;
            foreach (int j in order)
            {
                total += left * c[j];
                left -= p[j];
            }
            return total;
        }

        private static IEnumerable<List<int>> permutations(List<int> items)
        {
            if (items.Count == 0)
            {
                yield return new List<int>();
                yield break;
            }
            foreach (int x in items)
            {
                foreach (List<int> rest in permutations(items.Where(y => y != x).ToList()))
                {
                    rest.Insert(0, x);
                    yield return rest;
                }
            }
        }

        // 4e16-Making-Simple-Decisions/ex_6
        // 4e/16/HUNT
        [Fact]
        public void Ch4e16Ex06TheTreasureHunt()
        {
            Random rng = new Random(6);
            for (int trial = 0; trial < 30; trial++)
            {
                int n = 5;
                double[] weights = Enumerable.Range(0, n).Select(i => rng.NextDouble()).ToArray();
                double[] p = weights.Select(w => w / weights.Sum()).ToArray();
                double[] c = Enumerable.Range(0, n).Select(i => 1 + 9 * rng.NextDouble()).ToArray();
                double best = permutations(Enumerable.Range(0, n).ToList()).Min(order => expectedCost(order, p, c));
                // the order of the treasure-hunt algorithm, by P(E_j) / C(E_j), is optimal
                IEnumerable<int> ratio = Enumerable.Range(0, n).OrderBy(j => -p[j] / c[j]);
                Assert.True(near(expectedCost(ratio, p, c), best));
            }
        }

        // 4e16-Making-Simple-Decisions/ex_7
        // 4e/16/188-DSEP
        [Fact]
        public void Ch4e16Ex07DSeparationAndTheValueOfInformation()
        {
            Random rng = new Random(7);
            Func<int, double[]> cpt = k => Enumerable.Range(0, 1 << k).Select(i => 0.1 + 0.8 * rng.NextDouble()).ToArray();
            var specs = new List<Net.Spec>
            {
                Net.B("A", "", cpt(0)), Net.B("B", "A", cpt(1)), Net.B("C", "A", cpt(1)), Net.B("D", "", cpt(0)),
                Net.B("E", "A D", cpt(2)), NetDecisionNetwork.decision("Act", T, F)
            };
            var table = Net.rows(new[] { Net.BOOL, Net.BOOL, Net.BOOL }).ToDictionary(r => ((bool)r[0], (bool)r[1], (bool)r[2]),
                r => -10 + 20 * rng.NextDouble());
            var net = new Net(specs);
            var decnet = new NetDecisionNetwork(net, "Act", new[] { "B", "C" },
                (a, s) => table[((bool)a, (bool)s("B"), (bool)s("C"))]);
            string[] parents = { "B", "C" };
            // the nodes d-separated from the parents of U have VPI 0
            foreach ((string X, Dictionary<string, object> given) in new[]
                     {
                         ("D", new Dictionary<string, object>()), ("E", E("A", T)), ("A", E("B", T, "C", F))
                     })
            {
                Assert.True(net.dsep(new[] { X }, parents.Where(p => !given.ContainsKey(p)), given.Keys));
                Assert.True(near(vpi(decnet, net, X, given), 0));
            }
            // (b) with a constant utility every VPI is 0
            var flat = new NetDecisionNetwork(net, "Act", new[] { "B", "C" }, (a, s) => 0);
            Assert.All(Net.names("ABCDE"), X => Assert.True(near(vpi(flat, net, X), 0)));
        }

        // by enumeration over the door of the car (my first choice is door 0, and
        // Monty opens k goat doors among the others, uniformly), the expected
        // utilities of keeping and of switching to a uniformly chosen closed door,
        // with car 1000 and goat 10
        private static (double, double) monty(int n, int k)
        {
            double keep = 0, switching = 0;
            for (int car = 0; car < n; car++)
            {
                List<int> goats = Enumerable.Range(1, n - 1).Where(d => d != car).ToList();
                List<List<int>> opened = combinations(goats, k).ToList();
                foreach (List<int> doors in opened)
                {
                    double weight = 1.0 / n / opened.Count;
                    List<int> closed = Enumerable.Range(1, n - 1).Where(d => !doors.Contains(d)).ToList();
                    keep += weight * (car == 0 ? 1000 : 10);
                    switching += weight * closed.Sum(d => (d == car ? 1000.0 : 10.0) / closed.Count);
                }
            }
            return (keep, switching);
        }

        private static IEnumerable<List<int>> combinations(List<int> items, int k, int start = 0)
        {
            if (k == 0)
            {
                yield return new List<int>();
                yield break;
            }
            for (int i = start; i <= items.Count - k; i++)
            {
                foreach (List<int> rest in combinations(items, k - 1, i + 1))
                {
                    rest.Insert(0, items[i]);
                    yield return rest;
                }
            }
        }

        // the expected utility of opening d more doors and keeping the best one seen
        private static double secondDoors(int n, int d)
        {
            return Enumerable.Range(0, n).Sum(car => (car <= d ? 1000.0 : 10.0) / n);
        }

        // 4e16-Making-Simple-Decisions/ex_9
        // 4e/16/188-MONT
        [Fact]
        public void Ch4e16Ex09TheMontyHallOffer()
        {
            int n = 6, k = 2;
            double noOffer = Enumerable.Range(0, n).Sum(car => (car == 0 ? 1000.0 : 10.0) / n);
            (double keep, double switching) = monty(n, k);
            // (b) keeping is worth what it was worth without the offer, and switching more
            Assert.True(near(keep, noOffer) && switching > keep);
            // (c) the value of the information is that of the best action after it
            Assert.True(Math.Max(keep, switching) - noOffer > 0);
            // (d), (e) each door opened adds the same value, so its total grows linearly in d
            List<double> gains = Enumerable.Range(1, n - 1).Select(d => secondDoors(n, d) - secondDoors(n, d - 1)).ToList();
            Assert.All(gains, g => Assert.True(near(g, gains[0])));
            // and the largest d worth its price d^3 is the one where the cube passes the value
            int worth = Enumerable.Range(0, n).Where(d => d * gains[0] >= Math.Pow(d, 3)).Max();
            Assert.All(Enumerable.Range(worth + 1, n - worth - 1), d => Assert.True(d * gains[0] < Math.Pow(d, 3)));
            Assert.True(near(gains[0], secondDoors(n, 1) - noOffer));
        }
    }
}
