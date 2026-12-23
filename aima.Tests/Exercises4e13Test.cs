using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent.impl;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using aima.core.probability;
using aima.core.probability.bayes.approx;
using aima.core.probability.domain;
using aima.core.probability.full;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.uninformed;
using aima.core.util;
using Xunit;
using static aima.test.Joint;
using AAction = aima.core.agent.Action;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 13 (probabilistic
     * reasoning).
     *
     * @author Donato Meoli
     */
    public class Exercises4e13Test
    {
        private static readonly Dictionary<string, object> NONE = new Dictionary<string, object>();

        private static Net dag(string edges, string nodes = "", Random rng = null, IDictionary<string, double[]> cpts = null)
        {
            return Net.dag(edges, nodes, rng, cpts);
        }

        private static string[] split(string s)
        {
            return s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        private static IEnumerable<List<T>> combinations<T>(IList<T> items, int k, int start = 0)
        {
            if (k == 0)
            {
                yield return new List<T>();
                yield break;
            }
            for (int i = start; i <= items.Count - k; i++)
            {
                foreach (List<T> rest in combinations(items, k - 1, i + 1))
                {
                    rest.Insert(0, items[i]);
                    yield return rest;
                }
            }
        }

        private static IEnumerable<List<T>> subsets<T>(IList<T> items)
        {
            return Enumerable.Range(0, items.Count + 1).SelectMany(k => combinations(items, k));
        }

        private static IEnumerable<List<T>> permutations<T>(IList<T> items)
        {
            if (items.Count == 0)
            {
                yield return new List<T>();
                yield break;
            }
            for (int i = 0; i < items.Count; i++)
            {
                List<T> rest = items.Where((x, j) => j != i).ToList();
                foreach (List<T> p in permutations(rest))
                {
                    p.Insert(0, items[i]);
                    yield return p;
                }
            }
        }

        // every (X, Y, Z) with X before Y in variables and Z a subset of the
        // others, each Z extended with the variables of given
        private static List<(string, string, List<string>)> statements(IList<string> variables, IList<string> given)
        {
            var result = new List<(string, string, List<string>)>();
            foreach (List<string> pair in combinations(variables, 2))
            {
                List<string> rest = variables.Where(v => v != pair[0] && v != pair[1]).ToList();
                foreach (List<string> Z in subsets(rest))
                {
                    result.Add((pair[0], pair[1], Z.Concat(given).ToList()));
                }
            }
            return result;
        }

        // the (X, Y, Z) over variables (all of bn's by default) that bn's structure
        // asserts by d-separation; the variables of given are added to every Z
        private static HashSet<string> independences(Net bn, IList<string> variables = null, IList<string> given = null)
        {
            given = given ?? new string[0];
            List<string> sorted = (variables ?? bn.variables).OrderBy(v => v, StringComparer.Ordinal).ToList();
            return new HashSet<string>(statements(sorted, given)
                .Where(s => bn.dsep(new[] { s.Item1 }, new[] { s.Item2 }, s.Item3))
                .Select(s => s.Item1 + "|" + s.Item2 + "|" + string.Join(",", s.Item3.Take(s.Item3.Count - given.Count))));
        }

        // whether G can represent every distribution of H: G asserts no
        // independence that H does not
        private static bool canRepresent(Net G, Net H, IList<string> variables = null, IList<string> given = null)
        {
            return independences(G, variables).IsSubsetOf(independences(H, variables, given));
        }

        // whether P factorizes as the product of its conditionals P(X | parents in G)
        private static bool fits(Net G, FullJointDistribution P)
        {
            foreach (var e in events(P.getVariables().Select(v => v.getName())))
            {
                double q = G.variables.Aggregate(1.0, (x, X) =>
                    x * prob(P, on(e, G.parentsOf(X).Append(X))) / prob(P, on(e, G.parentsOf(X))));
                if (!close(at(P, e), q))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool independent(FullJointDistribution P, string X, string Y, IEnumerable<string> Z)
        {
            return Joint.independent(P, X, Y, Z);
        }

        private static readonly Dictionary<int, string> DAGS = new Dictionary<int, string>
        {
            { 1, "" }, { 2, "A->C" }, { 3, "B->A B->C" }, { 4, "A->B A->C B->C" }, { 5, "A->B B->C" }, { 6, "A->B C->B" }
        };

        // 4e13-Probabilistic-Reasoning/ex_2
        // 4e/13/DAGS
        [Fact]
        public void Ch4e13Ex02WhichNetworksCanRepresentADistribution()
        {
            Random rng = new Random(2);
            foreach (string given in new[] { "C->B C->A B->A", "A->B B->C" })
            {
                Net H = dag(given, "", rng);
                FullJointDistribution P = H.joint();
                // d-separation and fitting the CPTs of the graph to a generic P agree
                Assert.Equal(DAGS.Where(g => canRepresent(dag(g.Value, "A B C"), H)).Select(g => g.Key),
                    DAGS.Where(g => fits(dag(g.Value, "A B C"), P)).Select(g => g.Key));
            }
        }

        private static string withoutEdge(Net G, (string, string) edge)
        {
            return string.Join(" ", G.edges().Where(e => e != edge).Select(e => e.Item1 + "->" + e.Item2));
        }

        // whether G satisfies ok and loses it when any one of its edges is removed
        private static bool minimal(Net G, Func<Net, bool> ok)
        {
            if (!ok(G))
            {
                return false;
            }
            return G.edges().All(edge => !ok(dag(withoutEdge(G, edge), string.Join(" ", G.variables))));
        }

        // 4e13-Probabilistic-Reasoning/ex_3
        // 4e/13/ABDE
        [Fact]
        public void Ch4e13Ex03MinimalNetworksOfMarginalsAndConditionals()
        {
            Random rng = new Random(3);
            Net N = dag("A->C B->C C->D C->E", "", rng);
            FullJointDistribution P = N.joint();
            // (a) P(A, B, D, E), (b) given A = a, (c) given D = d, E = e: the nets of the authors'
            // answer represent it and no edge can be removed
            string[] ABDE = { "A", "B", "D", "E" };
            Net marginal = dag("A->D A->E B->D B->E D->E");
            Assert.True(minimal(marginal, G => canRepresent(G, N, ABDE)));
            FullJointDistribution Q = of(ABDE, e => prob(P, e));
            Assert.True(fits(marginal, Q));
            Net givenA = dag("B->C C->D C->E");
            Assert.True(minimal(givenA, G => canRepresent(G, N, new[] { "B", "C", "D", "E" }, new[] { "A" })));
            Net givenDE = dag("A->B A->C B->C");
            Assert.True(minimal(givenDE, G => canRepresent(G, N, new[] { "A", "B", "C" }, new[] { "D", "E" })));
        }

        private static readonly (string, (string, string, string)[])[] RMVE =
        {
            ("A->D B->D B->F C->F D->E E->F", new[] { ("A", "B", "F"), ("A", "F", "D"), ("B", "C", "") }),
            ("A->B A->D B->C B->D B->E C->E C->F D->E E->F", new[] { ("A", "D", "B"), ("A", "F", "C"), ("C", "D", "B") })
        };

        private static string nodesOf(string edges)
        {
            return string.Join(" ", split(edges).SelectMany(e => e.Split("->")).Distinct());
        }

        private static string without(string edges, ICollection<string> cut)
        {
            return string.Join(" ", split(edges).Where(e => !cut.Contains(e)));
        }

        // the smallest sets of edges whose removal makes every relation (X, Y, Z) hold
        private static List<List<string>> removals(string edges, (string, string, string)[] relations)
        {
            string nodes = nodesOf(edges);
            for (int k = 0; k <= split(edges).Length; k++)
            {
                List<List<string>> found = combinations(split(edges), k)
                    .Where(cut => relations.All(r => dag(without(edges, cut), nodes).dsep(r.Item1, r.Item2, r.Item3)))
                    .ToList();
                if (found.Count > 0)
                {
                    return found;
                }
            }
            return null;
        }

        // 4e13-Probabilistic-Reasoning/ex_4
        // 4e/13/RMVE
        [Fact]
        public void Ch4e13Ex04RemovingEdgesToMakeIndependences()
        {
            Random rng = new Random(4);
            foreach ((string edges, (string, string, string)[] relations) in RMVE)
            {
                string nodes = nodesOf(edges);
                foreach (List<string> cut in removals(edges, relations))
                {
                    FullJointDistribution P = dag(without(edges, cut), nodes, rng).joint();
                    // the relations hold in the numbers too
                    Assert.All(relations, r => Assert.True(independent(P, r.Item1, r.Item2, Net.names(r.Item3))));
                    // and no smaller cut would do
                    foreach (string c in cut)
                    {
                        Net smaller = dag(without(edges, cut.Where(x => x != c).ToList()), nodes);
                        Assert.False(relations.All(r => smaller.dsep(r.Item1, r.Item2, r.Item3)));
                    }
                }
            }
        }

        private static string reverse(string edges)
        {
            return string.Join(" ", split(edges).Select(e => e.Split("->")).Select(e => e[1] + "->" + e[0]));
        }

        private static bool acyclic(string edges)
        {
            List<string[]> pairs = split(edges).Select(e => e.Split("->")).ToList();
            HashSet<string> nodes = new HashSet<string>(pairs.SelectMany(p => p));
            HashSet<string> done = new HashSet<string>();
            while (done.Count < nodes.Count)
            {
                List<string> ready = nodes.Where(v => !done.Contains(v) && pairs.Where(p => p[1] == v).All(p => done.Contains(p[0])))
                    .ToList();
                if (ready.Count == 0)
                {
                    return false;
                }
                done.UnionWith(ready);
            }
            return true;
        }

        // the fewest arrows to add to the reversed net so that it can represent
        // every distribution of the original one
        private static int fewestArrows(string original, string nodes)
        {
            HashSet<string> target = independences(dag(original, nodes));
            string reversed = reverse(original);
            List<string> candidates = permutations(split(nodes)).Select(p => p[0] + "->" + p[1]).Distinct()
                .Where(c =>
                {
                    string[] ab = c.Split("->");
                    return !split(reversed).Contains(c) && !split(reversed).Contains(ab[1] + "->" + ab[0]);
                }).ToList();
            for (int k = 0; k <= candidates.Count; k++)
            {
                foreach (List<string> extra in combinations(candidates, k))
                {
                    string edges = string.Join(" ", new[] { reversed }.Concat(extra));
                    if (acyclic(edges) && independences(dag(edges, nodes)).IsSubsetOf(target))
                    {
                        return k;
                    }
                }
            }
            return -1;
        }

        // 4e13-Probabilistic-Reasoning/ex_5
        // 4e/13/REVB
        [Fact]
        public void Ch4e13Ex05ReversingTheArrows()
        {
            var pairs = new[]
            {
                ("A->B", "A B C", "B->A"), ("A->B C->B", "A B C", "B->A B->C A->C"),
                ("D->A B->D B->E B->C", "A B C D E", "A->D D->B E->B C->B D->C D->E E->C")
            };
            foreach ((string original, string nodes, string answer) in pairs)
            {
                Net G0 = dag(original, nodes);
                // the nets of the authors' answer can represent the original, with the fewest arrows
                Assert.True(canRepresent(dag(answer, nodes), G0));
                Assert.Equal(split(answer).Length - split(original).Length, fewestArrows(original, nodes));
            }
        }

        // every DAG over nodes, as a string of edges, fewest edges first
        private static List<string> allDags(string nodes)
        {
            List<List<string>> pairs = combinations(split(nodes), 2).ToList();
            var found = new List<string>();
            int n = pairs.Count;
            int total = (int)Math.Pow(3, n);
            for (int code = 0; code < total; code++)
            {
                var edges = new List<string>();
                int rest = code;
                // the digits of the code, the first pair the most significant: none, a->b, b->a
                int[] digits = new int[n];
                for (int i = n - 1; i >= 0; i--)
                {
                    digits[i] = rest % 3;
                    rest /= 3;
                }
                for (int i = 0; i < n; i++)
                {
                    if (digits[i] == 1)
                    {
                        edges.Add(pairs[i][0] + "->" + pairs[i][1]);
                    }
                    else if (digits[i] == 2)
                    {
                        edges.Add(pairs[i][1] + "->" + pairs[i][0]);
                    }
                }
                string s = string.Join(" ", edges);
                if (acyclic(s))
                {
                    found.Add(s);
                }
            }
            return found.OrderBy(e => split(e).Length).ToList();
        }

        private static bool satisfies(Net G, (string, string, string)[] holds, (string, string, string)[] fails)
        {
            return holds.All(r => G.dsep(r.Item1, r.Item2, r.Item3)) && !fails.Any(r => G.dsep(r.Item1, r.Item2, r.Item3));
        }

        private static void assertNumbers(FullJointDistribution P, (string, string, string)[] holds,
            (string, string, string)[] fails)
        {
            Assert.All(holds, r => Assert.True(independent(P, r.Item1, r.Item2, Net.names(r.Item3))));
            Assert.All(fails, r => Assert.False(independent(P, r.Item1, r.Item2, Net.names(r.Item3))));
        }

        // 4e13-Probabilistic-Reasoning/ex_6
        // 4e/13/MINB
        [Fact]
        public void Ch4e13Ex06NetworksWithTheFewestArrows()
        {
            Random rng = new Random(6);
            var parts = new[]
            {
                ("A B C", new[] { ("A", "B", "") }, new[] { ("A", "B", "C") }),
                ("A B C D", new[] { ("A", "D", "C"), ("A", "B", ""), ("B", "C", "") }, new[] { ("A", "B", "D") }),
                ("A B C D", new[] { ("A", "B", ""), ("C", "D", "AB") }, new[] { ("C", "D", "A"), ("C", "D", "B") })
            };
            foreach ((string nodes, var holds, var fails) in parts)
            {
                List<string> good = allDags(nodes).Where(e => satisfies(dag(e, nodes), holds, fails)).ToList();
                List<string> fewest = good.Where(e => split(e).Length == split(good.First()).Length).ToList();
                // each structure with the fewest arrows meets the constraints in the numbers too
                foreach (string edges in fewest)
                {
                    assertNumbers(dag(edges, nodes, rng).joint(), holds, fails);
                }
            }
        }

        // P(cls | e) under the naive Bayes model with the class prior and the
        // P(feature | cls) of P, the features in flat given the same conditional
        // for both classes
        private static double naiveBayesPosterior(FullJointDistribution P, string cls, string features,
            Dictionary<string, object> e, string flat = "")
        {
            var scores = new Dictionary<bool, double>();
            foreach (bool c in new[] { T, F })
            {
                double score = prob(P, E(cls, c));
                foreach (string f in Net.names(features))
                {
                    score *= flat.Contains(f) ? 0.5 : prob(P, E(f, e[f], cls, c)) / prob(P, E(cls, c));
                }
                scores[c] = score;
            }
            return scores[T] / scores.Values.Sum();
        }

        private static List<Dictionary<string, object>> WCR = events(new[] { "W", "C", "R" });

        // 4e13-Probabilistic-Reasoning/ex_7
        // 4e/13/BFSH
        [Fact]
        public void Ch4e13Ex07NaiveBayesForTheFishingDay()
        {
            Random rng = new Random(7);
            Net first = dag("F->W F->C W->R", "", rng);
            Net second = dag("F->A F->B A->W B->R B->C", "", rng);
            // (a) the naive Bayes assumption fails, but P(F | W, C, R) = P(F | W, C), so naive Bayes
            // with a flat P(R | F) gives the true posterior, as in the authors' answer
            Assert.False(first.dsep("W", "R", "F"));
            Assert.True(first.dsep("F", "R", "WC"));
            FullJointDistribution P = first.joint();
            foreach (var e in WCR)
            {
                Assert.True(close(first.ask("F", T, e), naiveBayesPosterior(P, "F", "WCR", e, "R")));
            }
            // (b) R and C are dependent given F, and naive Bayes cannot represent the posterior
            Assert.False(second.dsep("R", "C", "F"));
            FullJointDistribution PQ = second.joint();
            FullJointDistribution Q = of(new[] { "F", "W", "C", "R" }, e => prob(PQ, e));
            Assert.Contains(WCR.SelectMany(e => new[] { "", "W", "C", "R" }.Select(flat =>
                close(second.ask("F", T, e), naiveBayesPosterior(Q, "F", "WCR", e, flat)))), x => !x);
        }

        // 4e13-Probabilistic-Reasoning/ex_8
        // 4e/13/MRBL
        [Fact]
        public void Ch4e13Ex08TheMarkovBlanketScreensAVariable()
        {
            Random rng = new Random(8);
            string edges = "A->B A->Y Y->C B->C Y->D E->D D->F C->G";
            Net net = dag(edges, "", rng);
            List<string> blanket = net.blanket("Y");
            List<string> others = net.variables.Where(v => !blanket.Contains(v) && v != "Y").ToList();
            // without Y, its children's CPTs (now given fewer parents) reset at random
            Net reduced = dag(string.Join(" ", split(edges).Where(e => !e.Contains("Y"))), "Y", rng,
                net.variables.Where(v => v != "Y" && !net.parentsOf(v).Contains("Y")).ToDictionary(v => v, net.cpt));
            foreach (var mb in events(blanket))
            {
                foreach (string X in others)
                {
                    Assert.True(close(net.ask(X, T, mb), reduced.ask(X, T, mb)));
                }
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_10
        // 4e/13/BNCI
        [Fact]
        public void Ch4e13Ex10ConditionalIndependencesOfANetwork()
        {
            Net net = dag("A->B A->C B->D B->F C->D D->E", "", new Random(10));
            FullJointDistribution P = net.joint();
            foreach ((string X, string Y, string Z) in new[] { ("A", "E", ""), ("B", "C", "A"), ("F", "C", "A"), ("B", "C", "AE") })
            {
                // d-separation and the numbers of a generic net agree
                Assert.Equal(net.dsep(X, Y, Z), independent(P, X, Y, Net.names(Z)));
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_11
        // 4e/13/CIBN
        [Fact]
        public void Ch4e13Ex11GuaranteedIndependences()
        {
            Net net = dag("A->B A->C B->D C->D C->F D->F D->E E->G F->H", "", new Random(11));
            var queries = new[]
            {
                ("B", "C", ""), ("B", "C", "G"), ("B", "C", "H"), ("A", "D", "G"), ("A", "D", "H"), ("B", "C", "AF"),
                ("F", "B", "DA"), ("F", "B", "DC")
            };
            // only (viii) is guaranteed, the rest undetermined, as in the authors' answer
            Assert.Equal(new[] { F, F, F, F, F, F, F, T }, queries.Select(q => net.dsep(q.Item1, q.Item2, q.Item3)));
        }

        // 4e13-Probabilistic-Reasoning/ex_12
        // 4e/13/TFBN
        [Fact]
        public void Ch4e13Ex12DSeparationAgreesWithVariableElimination()
        {
            Net net = dag("A->D A->E B->D B->E B->F C->E C->F D->G D->H E->G E->H E->K F->H F->K", "", new Random(12));
            var queries = new[]
            {
                ("A", "C", ""), ("A", "C", "E"), ("A", "C", "G"), ("A", "K", ""), ("A", "G", "DEF"), ("A", "B", "DEF"),
                ("A", "C", "DFK"), ("A", "G", "D")
            };
            foreach ((string X, string Y, string Z) in queries)
            {
                // d-separation agrees with variable elimination on a generic net
                List<bool> same = events(Net.names(Z)).Select(e =>
                    close(net.eliminate(X, T, union(e, E(Y, T))), net.eliminate(X, T, union(e, E(Y, F))))).ToList();
                if (net.dsep(X, Y, Z))
                {
                    Assert.All(same, Assert.True);
                }
                else
                {
                    Assert.Contains(false, same);
                }
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_13
        // 4e/13/BNNT
        [Fact]
        public void Ch4e13Ex13FactorizationsOfAChain()
        {
            FullJointDistribution P = dag("X->Y Y->Z", "", new Random(13)).joint();
            Func<string, string, Func<Dictionary<string, object>, double>> c = (ev, given) =>
                e => prob(P, on(e, Net.names(ev + given))) / prob(P, on(e, Net.names(given)));
            Func<Func<Dictionary<string, object>, double>[], Func<Dictionary<string, object>, double>> product =
                fs => e => fs.Aggregate(1.0, (x, f) => x * f(e));
            var factorizations = new[]
            {
                product(new[] { c("X", ""), c("Y", "X"), c("Z", "XY") }),
                product(new[] { c("X", ""), c("Y", "X"), c("Z", "Y") }),
                product(new[] { c("X", ""), c("Y", "Z"), c("Z", "X") }),
                product(new[] { c("Z", ""), c("Y", "Z"), c("X", "YZ") }),
                product(new[] { c("Z", ""), c("Y", "Z"), c("X", "Y") })
            };
            // (i), (ii), (iv), (v) true and (iii) false, as in the authors' answer
            Assert.Equal(new[] { T, T, F, T, T },
                factorizations.Select(f => events(new[] { "X", "Y", "Z" }).All(e => close(f(e), at(P, e)))));
        }

        // 4e13-Probabilistic-Reasoning/ex_14
        // 4e/13/PRRV
        [Fact]
        public void Ch4e13Ex14ANetworkFromTheConditionalsOfAJoint()
        {
            Random rng = new Random(14);
            FullJointDistribution P = dag("A->B A->C B->C", "", rng).joint();

            // Q is the net B <- A -> C with the conditionals of P, and it gives them back
            Func<FullJointDistribution, string, bool, double> givenA = (J, X, a) => prob(J, E("A", a, X, T)) / prob(J, E("A", a));
            Func<FullJointDistribution, Net> makeQ = J => new Net(Net.B("A", "", prob(J, E("A", T))),
                Net.B("B", "A", givenA(J, "B", T), givenA(J, "B", F)), Net.B("C", "A", givenA(J, "C", T), givenA(J, "C", F)));
            Net Q = makeQ(P);
            foreach (bool a in new[] { T, F })
            {
                Assert.True(close(Q.ask("B", T, E("A", a)), givenA(P, "B", a)));
                Assert.True(close(Q.ask("C", T, E("A", a)), givenA(P, "C", a)));
            }
            Assert.True(independent(Q.joint(), "B", "C", new[] { "A" }));
            // when B and C are independent given A in P as well, Q is P
            FullJointDistribution P2 = dag("A->B A->C", "", rng).joint();
            FullJointDistribution Q2 = makeQ(P2).joint();
            Assert.All(events(new[] { "A", "B", "C" }), e => Assert.True(close(at(Q2, e), at(P2, e))));
        }

        private static readonly Dictionary<int, string> CDBV = new Dictionary<int, string>
        {
            { 1, "X->Y Y->Z" }, { 2, "X->Z W->Y" }, { 3, "X->Y W->Y Z->Y" }, { 4, "Y->X W->X Z->W" }, { 5, "X->Y Z->W" },
            { 6, "X->Y W->Z" }
        };

        // 4e13-Probabilistic-Reasoning/ex_15
        // 4e/13/CDBV
        [Fact]
        public void Ch4e13Ex15NetworksConsistentWithTheTables()
        {
            // a joint consistent with the tables (1 is True): P(W) = .6 whatever X, and P(W | Z)
            // fixes P(Z = 0) = 2/3
            var net = new Net(Net.B("X", "", 0.25), Net.B("Y", "X", 0.9, 0.7), Net.B("Z", "", 1.0 / 3),
                Net.B("W", "Z", 0.2, 0.8));
            foreach (bool x in new[] { T, F })
            {
                Assert.True(close(0.6, net.ask("W", T, E("X", x))));
            }
            foreach ((bool z, double w) in new[] { (F, 0.8), (T, 0.2) })
            {
                Assert.True(close(w, net.ask("W", T, E("Z", z))));
            }
            FullJointDistribution P = net.joint();
            // W is independent of X, and the dependences X-Y and W-Z are what a net must keep
            Assert.True(independent(P, "W", "X", new string[0]));
            Assert.False(independent(P, "X", "Y", new string[0]));
            Assert.False(independent(P, "W", "Z", new string[0]));
            Func<Net, bool> ok = G => !G.dsep("X", "Y") && !G.dsep("W", "Z");
            // 4, 5, 6 can represent it, and 5, 6 are minimal, as in the authors' answer
            Assert.Equal(new[] { 4, 5, 6 }, CDBV.Where(g => ok(dag(g.Value, "W X Y Z"))).Select(g => g.Key));
            Assert.Equal(new[] { 5, 6 }, CDBV.Where(g => minimal(dag(g.Value, "W X Y Z"), ok)).Select(g => g.Key));
        }

        // 4e13-Probabilistic-Reasoning/ex_16
        // 4e/13/ABCE
        [Fact]
        public void Ch4e13Ex16LabelingTheNodes()
        {
            // the figure: centre -> top right, centre -> bottom left, top right -> top left,
            // top right -> D, D -> bottom left, bottom left -> top left
            Random rng = new Random(16);
            var assertions = new[] { ("A", "B", "DE"), ("E", "D", "B"), ("E", "C", "AB"), ("C", "D", "AB") };
            var labelings = new List<string>();
            foreach (List<string> l in permutations(new[] { "A", "B", "C", "E" }))
            {
                string centre = l[0], tr = l[1], tl = l[2], bl = l[3];
                string edges = string.Join(" ", new[] { (centre, tr), (centre, bl), (tr, tl), (tr, "D"), ("D", bl), (bl, tl) }
                    .Select(e => e.Item1 + "->" + e.Item2));
                if (assertions.All(r => dag(edges).dsep(r.Item1, r.Item2, r.Item3)))
                {
                    labelings.Add(edges);
                }
            }
            Assert.NotEmpty(labelings);
            foreach (string edges in labelings)
            {
                assertNumbers(dag(edges, "", rng).joint(), assertions, new (string, string, string)[0]);
            }
        }

        // an action of a search problem: the state it leads to
        private class Go : DynamicAction
        {
            public readonly object to;

            public Go(object to) : base("go")
            {
                this.to = to;
            }
        }

        private class Actions : ActionsFunction
        {
            private readonly Func<object, IEnumerable<object>> f;

            public Actions(Func<object, IEnumerable<object>> f)
            {
                this.f = f;
            }

            public HashSet<AAction> actions(object s)
            {
                return new HashSet<AAction>(f(s).Select(t => (AAction)new Go(t)));
            }
        }

        private class Result : ResultFunction
        {
            public object result(object s, AAction a)
            {
                return ((Go)a).to;
            }
        }

        private class Goal : GoalTest
        {
            private readonly Func<object, bool> f;

            public Goal(Func<object, bool> f)
            {
                this.f = f;
            }

            public bool isGoalState(object state)
            {
                return f(state);
            }
        }

        private class Cost : StepCostFunction
        {
            private readonly Func<object, object, double> f;

            public Cost(Func<object, object, double> f)
            {
                this.f = f;
            }

            public double c(object s, AAction a, object sDelta)
            {
                return f(s, sDelta);
            }
        }

        // the search problem of the authors' answer: a state is a node and the
        // direction, up (entered from a child) or down (entered from a parent),
        // of an active trail from X; the goal is any state at Y
        private static Problem dSeparationProblem(Net bn, string X, string Y, ICollection<string> Z)
        {
            Dictionary<string, string[]> parents = bn.variables.ToDictionary(v => v, bn.parentsOf);
            Dictionary<string, List<string>> children = bn.variables.ToDictionary(v => v,
                v => bn.variables.Where(w => parents[w].Contains(v)).ToList());
            var ancestors = new HashSet<string>();
            var frontier = new Stack<string>(Z);
            while (frontier.Count > 0)
            {
                string v = frontier.Pop();
                if (ancestors.Add(v))
                {
                    foreach (string p in parents[v])
                    {
                        frontier.Push(p);
                    }
                }
            }
            Func<object, IEnumerable<object>> actions = state =>
            {
                (string v, bool up) = ((string, bool))state;
                var moves = new List<object>();
                if (!Z.Contains(v))
                {
                    if (up)
                    {
                        moves.AddRange(parents[v].Select(p => (object)(p, true)));
                    }
                    moves.AddRange(children[v].Select(c => (object)(c, false)));
                }
                else if (!up)
                {
                    moves.AddRange(parents[v].Select(p => (object)(p, true)));
                }
                if (!up && !Z.Contains(v) && ancestors.Contains(v))
                {
                    moves.AddRange(parents[v].Select(p => (object)(p, true)));
                }
                return moves;
            };
            return new Problem((X, true), new Actions(actions), new Result(),
                new Goal(s => ((string, bool))s is var (v, _) && v == Y && !Z.Contains(v)));
        }

        // 4e13-Probabilistic-Reasoning/ex_17
        // 4e/13/DSEP
        [Fact]
        public void Ch4e13Ex17DSeparationAsASearchProblem()
        {
            Net net = dag("A->B B->C B->D C->E C->F D->F D->G");
            // (a) as in the authors' answer
            Assert.Equal(new[] { "A", "D", "G" }, Net.names("ACDFG").Where(v => net.dsep("E", v, "B")));
            Assert.Equal(new[] { "A" }, Net.names("ACDE").Where(v => net.dsep("G", v, "BF")));
            // (b) the search problem finds Y exactly when X and Y are not d-separated
            foreach ((string X, string Y) in net.variables.SelectMany(X => net.variables.Where(Y => Y != X).Select(Y => (X, Y))))
            {
                List<string> rest = net.variables.Where(v => v != X && v != Y).ToList();
                foreach (List<string> Z in Enumerable.Range(0, 3).SelectMany(k => combinations(rest, k)))
                {
                    List<AAction> found = new UniformCostSearch().search(dSeparationProblem(net, X, Y, Z));
                    Assert.Equal(found.Count == 0, net.dsep(new[] { X }, new[] { Y }, Z));
                }
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_18
        // 4e/13/MUMP
        [Fact]
        public void Ch4e13Ex18TheMumpsNetwork()
        {
            // the CPTs of the figure: P(+i) = .8, P(+r) = .4, P(+m | I, R)
            var net = new Net(Net.B("I", "", 0.8), Net.B("R", "", 0.4), Net.B("M", "I R", 0.0, 0.0, 0.7, 0.2));
            FullJointDistribution P = net.joint();
            // (a) the rows given in the question, and the completed table sums to 1
            var given = new[] { ((F, T, T), 0.056), ((F, T, F), 0.024), ((F, F, T), 0.024), ((F, F, F), 0.096) };
            foreach (((bool i, bool r, bool m), double p) in given)
            {
                Assert.True(close(p, at(P, E("I", i, "R", r, "M", m))));
            }
            Assert.True(close(1, prob(P, NONE)));
            // (b), (c) enumeration agrees with the sums over the table and with elimination
            Assert.True(close(net.ask("M", T), prob(P, E("M", T))));
            Assert.True(close(net.ask("R", T, E("M", T)), prob(P, E("R", T, "M", T)) / prob(P, E("M", T))));
            Assert.True(close(net.ask("R", T, E("M", T)), net.eliminate("R", T, E("M", T))));
            // (d) on the net of the second figure, d-separation agrees with a generic net
            Net big = dag("V->I V->R F->R I->M R->M", "", new Random(18));
            FullJointDistribution Q = big.joint();
            foreach ((string X, string Y, string Z) in new[]
                     {
                         ("V", "M", "IR"), ("V", "M", "R"), ("M", "F", "R"), ("V", "F", ""), ("V", "F", "M"), ("V", "F", "I")
                     })
            {
                Assert.Equal(big.dsep(X, Y, Z), independent(Q, X, Y, Net.names(Z)));
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_19
        // 4e/13/NINE
        [Fact]
        public void Ch4e13Ex19TheNineNodeGrid()
        {
            var edges = new List<string>();
            foreach (int i in new[] { 1, 2, 3 })
            {
                foreach (int j in new[] { 1, 2 })
                {
                    edges.Add("X" + i + j + "->X" + i + (j + 1));
                }
            }
            foreach (int i in new[] { 1, 2 })
            {
                foreach (int j in new[] { 1, 2, 3 })
                {
                    edges.Add("X" + i + j + "->X" + (i + 1) + j);
                }
            }
            Net net = dag(string.Join(" ", edges));
            List<string> others = net.variables.Where(v => v != "X31").ToList();
            Func<string[], List<string>> separated = Z => others
                .Where(v => !Z.Contains(v) && net.dsep(new[] { "X31" }, new[] { v }, Z))
                .OrderBy(v => v, StringComparer.Ordinal).ToList();
            // as in the authors' answer (which marks (c) to be checked: it is right)
            Assert.Empty(separated(new string[0]));
            Assert.Equal(new[] { "X12", "X13" }, separated(new[] { "X11" }));
            Assert.Empty(separated(new[] { "X11", "X33" }));
        }

        // every acyclic orientation of the undirected edges "A-B B-C ..."
        private static IEnumerable<string> orientations(string skeleton)
        {
            List<string[]> pairs = split(skeleton).Select(e => e.Split('-')).ToList();
            for (int flips = 0; flips < 1 << pairs.Count; flips++)
            {
                // the first pair the most significant bit, as the product of (0, 1)
                string edges = string.Join(" ", pairs.Select((p, i) =>
                    ((flips >> (pairs.Count - 1 - i)) & 1) == 0 ? p[0] + "->" + p[1] : p[1] + "->" + p[0]));
                if (acyclic(edges))
                {
                    yield return edges;
                }
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_20
        // 4e/13/EDGD
        [Fact]
        public void Ch4e13Ex20OrientingTheEdges()
        {
            Random rng = new Random(20);
            var parts = new[]
            {
                ("A-B B-C C-D C-E B-F F-G G-H", new[] { ("D", "G", ""), ("D", "E", ""), ("H", "F", "") },
                    new[] { ("D", "A", "") }),
                ("B-C C-D C-E B-F F-G G-C", new[] { ("D", "F", ""), ("D", "E", "") }, new[] { ("D", "G", "") })
            };
            foreach ((string skeleton, var holds, var fails) in parts)
            {
                List<string> found = orientations(skeleton).Where(e => satisfies(dag(e), holds, fails)).ToList();
                Assert.NotEmpty(found);
                foreach (string edges in found)
                {
                    assertNumbers(dag(edges, "", rng).joint(), holds, fails);
                }
            }
        }

        private static readonly Dictionary<int, string> PABC = new Dictionary<int, string>
        {
            { 1, "" }, { 2, "A->B" }, { 3, "A->C" }, { 4, "C->A" }, { 5, "A->B A->C C->B" }, { 6, "A->B A->C" },
            { 7, "A->C C->B" }, { 8, "B->C C->A" }
        };

        // 4e13-Probabilistic-Reasoning/ex_21
        // 4e/13/PABC
        [Fact]
        public void Ch4e13Ex21WhereTheEquationHolds()
        {
            Random rng = new Random(21);
            var holds = new List<int>();
            foreach (var g in PABC)
            {
                FullJointDistribution P = dag(g.Value, "A B C", rng).joint();
                bool numbers = events(new[] { "A", "B", "C" }).All(e =>
                    close(prob(P, on(e, new[] { "A", "B" })) * prob(P, on(e, new[] { "C" })),
                        prob(P, on(e, new[] { "A" })) * prob(P, on(e, new[] { "B", "C" }))));
                // the equation holds exactly when B is independent of A and C
                Assert.Equal(dag(g.Value, "A B C").dsep(new[] { "B" }, new[] { "A", "C" }), numbers);
                if (numbers)
                {
                    holds.Add(g.Key);
                }
            }
            Assert.Equal(new[] { 1, 3, 4 }, holds); // as in the authors' answer
        }

        private static readonly Dictionary<int, string> GTEN = new Dictionary<int, string>
        {
            { 1, "" }, { 2, "A->B" }, { 3, "B->C" }, { 4, "A->C B->C" }, { 5, "C->A C->B" }, { 6, "B->A B->C" },
            { 7, "C->A A->B" }, { 8, "C->B B->A" }, { 9, "A->B A->C B->C" }, { 10, "B->A C->A B->C" }
        };

        private static readonly Dictionary<int, string> BTEN = new Dictionary<int, string>
        {
            { 1, "C->A" }, { 2, "A->B B->C" }, { 3, "A->B C->B" }
        };

        // 4e13-Probabilistic-Reasoning/ex_22
        // 4e/13/GTEN
        [Fact]
        public void Ch4e13Ex22WhichGraphsCanRepresentEachNetwork()
        {
            Random rng = new Random(22);
            foreach (var b in BTEN)
            {
                // d-separation and fitting each G to a generic distribution of B agree
                FullJointDistribution P = dag(b.Value, "A B C", rng).joint();
                Assert.Equal(GTEN.Where(g => canRepresent(dag(g.Value, "A B C"), dag(b.Value, "A B C"))).Select(g => g.Key),
                    GTEN.Where(g => fits(dag(g.Value, "A B C"), P)).Select(g => g.Key));
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_23
        // 4e/13/DOOM
        [Fact]
        public void Ch4e13Ex23TheDoomNetwork()
        {
            var net = new Net(Net.B("E", "", 0.4), Net.B("M", "", 0.1), Net.B("S", "E M", 1.0, 0.8, 0.3, 0.1),
                Net.B("B", "M", 1.0, 0.1));
            FullJointDistribution P = net.joint();
            // as in the authors' answer
            Assert.Equal(0.4374, at(P, E("E", F, "S", F, "M", F, "B", F)), 4);
            Assert.Equal(0.19, net.ask("B", T), 4);
            Assert.Equal(0.5263, net.ask("M", T, E("B", T)), 4);
            Assert.Equal(0.5814, net.ask("M", T, E("S", T, "B", T, "E", T)), 4);
            Assert.Equal(0.4, net.ask("E", T, E("M", T)), 4);
            Assert.True(close(net.eliminate("M", T, E("S", T, "B", T, "E", T)), net.ask("M", T, E("S", T, "B", T, "E", T))));
        }

        // 4e13-Probabilistic-Reasoning/ex_24
        // 4e/13/BGEN
        [Fact]
        public void Ch4e13Ex24TheGeneticsNetwork()
        {
            var net = new Net(Net.B("G", "", 0.1), Net.B("A", "G", 1.0, 0.1), Net.B("B", "", 0.4),
                Net.B("S", "A B", 1.0, 0.9, 0.8, 0.1));
            var queries = new[] { ("A", NONE), ("A", E("B", T)), ("A", E("S", T, "B", T)), ("G", E("A", T)), ("G", E("B", T)) };
            // enumeration and elimination agree, and (a) is the product of the CPT entries
            foreach ((string X, Dictionary<string, object> e) in queries)
            {
                Assert.True(close(net.ask(X, T, e), net.eliminate(X, T, e)));
            }
            Assert.True(close(at(net.joint(), E("G", T, "A", T, "B", T, "S", T)), 0.1 * 1.0 * 0.4 * 1.0));
            // G and B are d-separated, and the numbers agree
            Assert.True(net.dsep("G", "B") && net.dsep("A", "B"));
            Assert.True(close(net.ask("G", T, E("B", T)), net.ask("G", T)));
        }

        // 4e13-Probabilistic-Reasoning/ex_25
        // 4e/13/BTST
        [Fact]
        public void Ch4e13Ex25TheBurglaryTestNetwork()
        {
            var net = new Net(Net.B("A", "", 0.1), Net.B("B", "", 0.5), Net.B("T", "A", 1.0, 0.2),
                Net.B("S", "A B", 1.0, 0.8, 1.0, 0.0));
            // as in the authors' answer
            Assert.True(close(0.36, at(net.joint(), E("A", F, "B", T, "T", F, "S", T))));
            Assert.True(close(0.1, net.ask("A", T, E("B", T))));
            Assert.True(close(5.0 / 14, net.ask("A", T, E("T", T, "S", T, "B", T))));
            Assert.True(close(0.5, net.ask("A", T, E("T", T, "S", T))));
            // (e) a common cause G of A and B removes A independent of B, and B of T
            Net aged = dag("G->A G->B A->T A->S B->S");
            Assert.False(aged.dsep("A", "B"));
            Assert.False(aged.dsep("B", "T"));
            // (f) on the net of the second figure: only (ii) guaranteed, as in the authors' answer
            Net second = dag("U->V U->W V->X W->X X->Y X->Z W->Z");
            var queries = new[] { ("V", "W", ""), ("V", "W", "U"), ("V", "W", "UY"), ("V", "Z", "UX"), ("X", "Z", "W") };
            Assert.Equal(new[] { F, T, F, F, F }, queries.Select(q => second.dsep(q.Item1, q.Item2, q.Item3)));
        }

        // 4e13-Probabilistic-Reasoning/ex_26
        // 4e/13/BJNT
        [Fact]
        public void Ch4e13Ex26TheJointOfACollider()
        {
            double pa = 0.25, pb = 0.75;
            Func<bool, bool, double> pc = (x, y) => x && y ? 1.0 : !x && y ? 0.5 : 0.0;
            var net = new Net(Net.B("A", "", pa), Net.B("B", "", pb), Net.B("C", "A B", pc(T, T), pc(T, F), pc(F, T), pc(F, F)));
            FullJointDistribution P = net.joint();
            // (a) the joint is P(A) P(B) P(C | A, B)
            foreach (var e in events(new[] { "A", "B", "C" }))
            {
                bool a = (bool)e["A"], b = (bool)e["B"], c = (bool)e["C"];
                Assert.True(close(at(P, e), (a ? pa : 1 - pa) * (b ? pb : 1 - pb) * (c ? pc(a, b) : 1 - pc(a, b))));
            }
            // (b)-(d) enumeration agrees with the sums over the joint and with elimination
            Assert.True(close(net.ask("C", T), prob(P, E("C", T))));
            Assert.True(close(net.ask("A", T, E("B", T)) * net.ask("B", T), prob(P, E("A", T, "B", T))));
            Assert.True(close(net.ask("A", T, E("B", T, "C", T)) * net.eliminate("B", T, E("C", T)),
                prob(P, E("A", T, "B", T, "C", T)) / prob(P, E("C", T))));
        }

        // 4e13-Probabilistic-Reasoning/ex_27
        // 4e/13/BJTW
        [Fact]
        public void Ch4e13Ex27QueriesOnATree()
        {
            var net = new Net(Net.B("A", "", 0.8), Net.B("B", "A", 0.8, 0.5), Net.B("C", "B", 0.8, 0.5),
                Net.B("D", "B", 0.7, 0.1));
            // as in the authors' answer
            Assert.True(close(0.8, net.ask("A", T)));
            Assert.True(close(0.008, at(net.joint(), E("A", T, "B", F, "C", F, "D", T))));
            Assert.Equal(0.615, net.ask("A", T, E("B", F, "C", F, "D", T)), 3);
        }

        // 4e13-Probabilistic-Reasoning/ex_28
        // 4e/13/PACL
        [Fact]
        public void Ch4e13Ex28PacmanAndTheGhost()
        {
            // (a), (b) P -> W with 5 pellets out of 20
            var small = new Net(Net.B("P", "", 5.0 / 20), Net.B("W", "P", 0.7, 0.2));
            Assert.True(close(small.ask("W", T), small.eliminate("W", T)));
            Assert.True(close(small.ask("P", T, E("W", T)), small.eliminate("P", T, E("W", T))));
            // (c), (d) the net of the figure
            Net.Spec[] specs =
            {
                Net.B("M", "", 0.5), Net.B("P", "", 0.25), Net.B("W", "M P", 0.6, 0.1, 0.8, 0.3), Net.B("B", "P", 0.8, 0.4)
            };
            var net = new Net(specs);
            FullJointDistribution P = net.joint();
            Assert.True(close(at(P, E("M", F, "P", T, "W", T, "B", F)), net.ask("M", F) * net.ask("P", T, E("M", F))
                * net.ask("W", T, E("M", F, "P", T)) * net.ask("B", F, E("M", F, "P", T, "W", T))));
            foreach ((string X, string Y, string Z) in new[]
                     {
                         ("W", "B", ""), ("W", "B", "P"), ("M", "P", ""), ("M", "P", "W"), ("M", "B", ""), ("M", "B", "P"),
                         ("M", "B", "W")
                     })
            {
                Assert.Equal(net.dsep(X, Y, Z), independent(P, X, Y, Net.names(Z)));
            }
            // (e)-(g) the half table of the question is the joint of the net but for its first
            // entry, .08, where the CPTs of the figure give .5 * .25 * .6 * .8 = .06
            var half = new[]
            {
                ((T, T, T, T), 0.08), ((T, T, T, F), 0.015), ((T, T, F, T), 0.04), ((T, T, F, F), 0.01),
                ((T, F, T, T), 0.015), ((T, F, T, F), 0.0225), ((T, F, F, T), 0.135), ((T, F, F, F), 0.2025)
            };
            foreach (((bool m, bool p, bool w, bool b), double q) in half)
            {
                Assert.Equal((m, p, w, b) != (T, T, T, T), close(q, at(P, E("M", m, "P", p, "W", w, "B", b))));
            }
            Assert.True(close(0.06, at(P, E("M", T, "P", T, "W", T, "B", T))));
            // and fighting or running is decided by a decision network on it
            var decision = new NetDecisionNetwork(new Net(specs.Append(NetDecisionNetwork.decision("Fight", "fight", "run"))),
                "Fight", new[] { "W" }, (a, s) => a.Equals("run") ? -1 : (bool)s("W") ? 10 : -5);
            var e = net.props(E("M", T, "B", T)).ToList();
            double win = net.ask("W", T, E("M", T, "B", T));
            Assert.True(close(10 * win - 5 * (1 - win), decision.getExpectedUtility("fight", e)));
            Assert.Equal(new[] { "fight", "run" }.OrderByDescending(a => decision.getExpectedUtility(a, e)).First(),
                decision.getBestAction(e));
        }

        private static HashSet<string> ancestors(Net bn, IEnumerable<string> variables)
        {
            var found = new HashSet<string>();
            var frontier = new Stack<string>(variables);
            while (frontier.Count > 0)
            {
                string v = frontier.Pop();
                if (found.Add(v))
                {
                    foreach (string p in bn.parentsOf(v))
                    {
                        frontier.Push(p);
                    }
                }
            }
            return found;
        }

        // 4e13-Probabilistic-Reasoning/ex_30
        // 4e/13/ELIM
        [Fact]
        public void Ch4e13Ex30PruningTheIrrelevantVariables()
        {
            Net net = dag("A->G B->G G->M C->H M->H M->I I->D I->E M->L L->F L->K M->N N->J N->O J->O " +
                          "M->P M->Q P->R Q->R", "", new Random(30));
            HashSet<string> keep = ancestors(net, new[] { "Q", "E" });
            var pruned = new Net(net.variables.Where(keep.Contains)
                .Select(v => Net.B(v, string.Join(" ", net.parentsOf(v)), net.cpt(v))));
            // the variables that are not ancestors of the query or of the evidence can be dropped
            Assert.True(close(net.eliminate("Q", T, E("E", T)), pruned.ask("Q", T, E("E", T))));
            Assert.True(keep.Count < net.variables.Count);
        }

        private static Net elmu()
        {
            return dag("U->W V->W V->X V->T W->Y X->Y T->Z", "", new Random(31));
        }

        private static int largest(List<(string, ISet<string>)> trace)
        {
            return trace.Max(t => t.Item2.Count);
        }

        private static string show(List<(string, ISet<string>)> trace)
        {
            return string.Join(" ", trace.Select(t => t.Item1 + ":" + string.Concat(t.Item2.OrderBy(v => v, StringComparer.Ordinal))));
        }

        // 4e13-Probabilistic-Reasoning/ex_31
        // 4e/13/ELMU
        [Fact]
        public void Ch4e13Ex31TheFactorsOfAnEliminationOrder()
        {
            Net net = elmu();
            var trace = new List<(string, ISet<string>)>();
            double posterior = net.eliminate("Z", T, E("Y", T), Net.names("UVWTX"), trace);
            // the factors of the authors' answer, +y left out
            Assert.Equal("U:VW V:TWX W:TX T:XZ X:Z", show(trace));
            Assert.True(close(posterior, net.ask("Z", T, E("Y", T))));
            // (d) T, X, W, U, V keeps every factor at 2 variables, the fewest of any order
            trace = new List<(string, ISet<string>)>();
            net.eliminate("Z", T, E("Y", T), Net.names("TXWUV"), trace);
            Assert.Equal(2, largest(trace));
            var best = new List<int>();
            foreach (List<string> order in permutations(Net.names("UVWTX")))
            {
                var steps = new List<(string, ISet<string>)>();
                net.eliminate("Z", T, E("Y", T), order, steps);
                best.Add(largest(steps));
            }
            Assert.Equal(2, best.Min());
        }

        // 4e13-Probabilistic-Reasoning/ex_33
        // 4e/13/ELMO
        [Fact]
        public void Ch4e13Ex33TheBestEliminationOrderByUniformCostSearch()
        {
            Net net = dag("A->B B->C B->D C->E D->E", "", new Random(33));
            var e = E("E", T, "C", T);
            List<string> hidden = net.variables.Where(v => v != "D" && !e.ContainsKey(v)).ToList();
            // a state is the string of the variables eliminated so far, an action
            // eliminates one more, and its cost is the size of the table that the
            // join step creates, i.e., of the product of the factors that mention
            // the variable, before it is summed out
            Func<object, List<string>> eliminated = s => ((string)s).Select(c => c.ToString()).ToList();
            Func<object, object, double> cost = (s1, s2) =>
            {
                var trace = new List<(string, ISet<string>)>();
                List<string> done = eliminated(s2);
                net.eliminate("D", T, e, done.Concat(hidden.Where(v => !done.Contains(v))), trace);
                var (variable, scope) = trace[((string)s1).Length];
                return Math.Pow(2, new HashSet<string>(scope) { variable }.Count);
            };
            var problem = new Problem("",
                new Actions(s => hidden.Where(v => !((string)s).Contains(v)).Select(v => (object)((string)s + v))),
                new Result(), new Goal(s => ((string)s).Length == hidden.Count), new Cost(cost));
            var search = new UniformCostSearch();
            List<AAction> actions = search.search(problem);
            // first A and then B, with cost 4 + 4 = 8, as in the authors' answer
            Assert.Equal("AB", ((Go)actions[actions.Count - 1]).to);
            Assert.Equal(8, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
            // first B and then A costs 8 + 4 = 12
            Assert.Equal(12, cost("", "B") + cost("B", "BA"));
        }

        // 4e13-Probabilistic-Reasoning/ex_34
        // 4e/13/TANB
        [Fact]
        public void Ch4e13Ex34TreeAugmentedNaiveBayes()
        {
            Net net = dag("Y->X1 Y->X2 Y->X3 Y->X4 Y->X5 Y->X6 X1->X2 X2->X3 X2->X4 X4->X5 X4->X6", "", new Random(34));
            string[] features = Enumerable.Range(1, 6).Select(i => "X" + i).ToArray();
            // (a), (b) the class of largest posterior, with no evidence and with all the features
            Assert.True(close(net.ask("Y", T), net.eliminate("Y", T)));
            foreach (var e in events(features))
            {
                Assert.True(close(net.ask("Y", T, e), net.eliminate("Y", T, e)));
            }
            // (c), (d) every order gives the same posterior; the best ones keep the factors smallest
            foreach (string X in new[] { "Y", "X3" })
            {
                var e = E("X5", T);
                double exact = net.ask(X, T, e);
                List<string> hidden = net.variables.Where(v => v != X && !e.ContainsKey(v)).ToList();
                var sizes = new List<int>();
                foreach (List<string> order in permutations(hidden))
                {
                    var trace = new List<(string, ISet<string>)>();
                    Assert.True(close(exact, net.eliminate(X, T, e, order, trace)));
                    sizes.Add(largest(trace));
                }
                Assert.True(sizes.Min() < sizes.Max());
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_35
        // 4e/13/CHEA
        [Fact]
        public void Ch4e13Ex35TheCheatingDealer()
        {
            Net.Spec[] specs =
            {
                Net.B("H", "", 0.8),
                Net.D("D", "H", new object[] { 5, 10, 11 },
                    row => (bool)row[0] ? new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 } : new[] { 0.25, 0.5, 0.25 }),
                Net.B("C", "H", 0.25, 0.8)
            };
            var net = new Net(specs);
            // (a), (d) enumeration agrees with elimination
            Assert.True(close(net.ask("H", F, E("D", 11)), net.eliminate("H", F, E("D", 11))));
            var e = E("D", 10, "C", T);
            double honest = net.ask("H", T, e);
            Assert.True(close(honest, net.eliminate("H", T, e)));
            // (c) the net asserts D independent of C given H, and nothing else
            foreach (bool h in new[] { T, F })
            {
                foreach (bool c in new[] { T, F })
                {
                    foreach (int d in new[] { 5, 10, 11 })
                    {
                        Assert.True(close(net.ask("D", d, E("H", h, "C", c)), net.ask("D", d, E("H", h))));
                    }
                }
            }
            // (e), (f) the decision network and the value of perfect information on H
            var payoff = new Dictionary<(string, bool), double>
            {
                { ("arrest", F), 4 }, { ("arrest", T), -10 }, { ("continue", F), -2 }, { ("continue", T), 1 }
            };
            var decision = new NetDecisionNetwork(new Net(specs.Append(NetDecisionNetwork.decision("Act", "arrest", "continue"))),
                "Act", new[] { "H" }, (a, s) => payoff[((string)a, (bool)s("H"))]);
            List<AssignmentProposition> evidence = net.props(e).ToList();
            foreach (string a in new[] { "arrest", "continue" })
            {
                Assert.True(close(honest * payoff[(a, T)] + (1 - honest) * payoff[(a, F)],
                    decision.getExpectedUtility(a, evidence)));
            }
            double withInfo = new[] { (T, honest), (F, 1 - honest) }.Sum(hp =>
                hp.Item2 * decision.getMaximumExpectedUtility(evidence.Append(new AssignmentProposition(net.rv("H"), hp.Item1))
                    .ToList()));
            Assert.True(withInfo - decision.getMaximumExpectedUtility(evidence) >= 0);
        }

        // 4e13-Probabilistic-Reasoning/ex_36
        // 4e/13/VELT
        [Fact]
        public void Ch4e13Ex36PointwiseProductAndSumOut()
        {
            RandVar A = new RandVar("A", new BooleanDomain()), B = new RandVar("B", new BooleanDomain()),
                D = new RandVar("D", new BooleanDomain());
            var f1 = new ProbabilityTable(new[] { 0.1, 0.5, 0.2, 0.5 }, A, B);
            var f3 = new ProbabilityTable(new[] { 0.2, 0.2, 0.5, 0.1 }, B, D);
            Factor joined = f1.pointwiseProduct(f3);
            Func<Factor, AssignmentProposition[], double> value = (f, e) => ((ProbabilityTable)f).getValue(e);
            var table = events(new[] { "A", "B", "D" }).Select(e => Math.Round(value(joined, new[]
            {
                new AssignmentProposition(A, e["A"]), new AssignmentProposition(B, e["B"]), new AssignmentProposition(D, e["D"])
            }), 4)).ToList();
            // as in the authors' answer
            Assert.Equal(new[] { 0.02, 0.02, 0.25, 0.05, 0.04, 0.04, 0.25, 0.05 }, table);
            Factor f4 = joined.sumOut(B);
            var summed = events(new[] { "A", "D" }).Select(e => Math.Round(value(f4, new[]
            {
                new AssignmentProposition(A, e["A"]), new AssignmentProposition(D, e["D"])
            }), 4)).ToList();
            Assert.Equal(new[] { 0.27, 0.07, 0.29, 0.09 }, summed);
        }

        // 4e13-Probabilistic-Reasoning/ex_37
        // 4e/13/BPAH
        [Fact]
        public void Ch4e13Ex37EliminationOnAPolytree()
        {
            Net net = dag("A->D B->E C->F D->H E->H F->H", "", new Random(37));
            var trace = new List<(string, ISet<string>)>();
            double posterior = net.eliminate("A", T, E("H", T), Net.names("BECFD"), trace);
            Assert.Equal(Net.names("BECFD"), trace.Select(t => t.Item1));
            Assert.True(close(posterior, net.ask("A", T, E("H", T))));
            // each factor is over variables still to be eliminated, or the query
            for (int i = 0; i < trace.Count; i++)
            {
                Assert.True(trace[i].Item2.IsSubsetOf(Net.names("BECFD".Substring(i + 1)).Append("A")));
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_38
        // 4e/13/LATT
        [Fact]
        public void Ch4e13Ex38EliminationOnALattice()
        {
            int m = 4, n = 5;
            var edges = new List<string>();
            for (int i = 1; i <= m; i++)
            {
                for (int j = 1; j < n; j++)
                {
                    edges.Add("V" + i + j + "->V" + i + (j + 1));
                }
            }
            for (int i = 1; i < m; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    edges.Add("V" + i + j + "->V" + (i + 1) + j);
                }
            }
            Net net = dag(string.Join(" ", edges), "", new Random(38));
            var e = E("V" + m + n, T);
            List<string> hidden = net.variables.Where(v => v != "V11" && !e.ContainsKey(v)).ToList();
            // eliminating row by row from the corner of the evidence keeps the factors small, and
            // gives the posterior of the default order of ELIMINATION-ASK
            List<string> order = hidden.OrderBy(v => -(v[1] - '0')).ThenBy(v => -(v[2] - '0')).ToList();
            var trace = new List<(string, ISet<string>)>();
            var standard = new List<(string, ISet<string>)>();
            double posterior = net.eliminate("V11", T, e, order, trace);
            Assert.True(close(posterior, net.eliminate("V11", T, e, null, standard)));
            Assert.True(largest(trace) <= largest(standard));
        }

        // 4e13-Probabilistic-Reasoning/ex_39
        // 4e/13/CUTS
        [Fact]
        public void Ch4e13Ex39CutsetConditioning()
        {
            Random rng = new Random(39);
            Net N = dag("A->B A->C A->D A->E A->G B->E C->F D->G E->H F->H G->H", "", rng);
            Net N1 = dag("B->E C->F D->G E->H F->H G->H", "", rng);
            // (a) alphabetical elimination, as in the authors' answer
            Func<List<(string, ISet<string>)>, string> widest = t =>
                string.Concat(t.OrderByDescending(s => s.Item2.Count).First().Item2.OrderBy(v => v, StringComparer.Ordinal));
            var trace = new List<(string, ISet<string>)>();
            N.eliminate("H", T, E("F", T), Net.names("ABCDEG"), trace);
            Assert.Equal("BCDEG", widest(trace));
            trace = new List<(string, ISet<string>)>();
            N1.eliminate("H", T, E("F", T), Net.names("BCDEG"), trace);
            Assert.Equal("GH", widest(trace));
            // (b) with A instantiated the factors are those of N'
            foreach (bool a in new[] { T, F })
            {
                trace = new List<(string, ISet<string>)>();
                N.eliminate("H", T, E("F", T, "A", a), Net.names("BCDEG"), trace);
                Assert.Equal(2, largest(trace));
            }
            // (c) the two instantiated results, weighted by P(a | +f), give P(H | +f)
            double combined = new[] { T, F }.Sum(a => N.eliminate("H", T, E("F", T, "A", a)) * N.ask("A", a, E("F", T)));
            Assert.True(close(combined, N.ask("H", T, E("F", T))));
        }

        // weighted model count: the sum over the models of sentence of the
        // product of the weights of their literals (weight maps each symbol to
        // its weight when true and when false)
        private static double wmc(Sentence sentence, Dictionary<string, Dictionary<bool, double>> weight)
        {
            List<PropositionSymbol> symbols = SymbolCollector.getSymbolsFrom(sentence)
                .OrderBy(s => s.getSymbol(), StringComparer.Ordinal).ToList();
            double total = 0;
            for (int mask = 0; mask < 1 << symbols.Count; mask++)
            {
                var values = new Dictionary<PropositionSymbol, bool>();
                for (int i = 0; i < symbols.Count; i++)
                {
                    values[symbols[i]] = (mask & (1 << i)) != 0;
                }
                if (new Model(values).isTrue(sentence))
                {
                    total += values.Aggregate(1.0, (x, kv) => x * weight[kv.Key.getSymbol()][kv.Value]);
                }
            }
            return total;
        }

        private static Sentence S(string s)
        {
            return new PLParser().parse(s);
        }

        // 4e13-Probabilistic-Reasoning/ex_40
        // 4e/13/WMCX
        [Fact]
        public void Ch4e13Ex40WeightedModelCounting()
        {
            // (a) the value given in the question
            var w = Net.names("ABC").ToDictionary(s => s, s => new Dictionary<bool, double> { { T, 0.7 }, { F, 0.3 } });
            Assert.True(close(0.21, wmc(S("(A | B) & (~B | ~C) & (~B | C)"), w)));
            // (b) a translation of the chain A -> B -> C: a parameter symbol R for each row of
            // each CPT, true exactly in the worlds that use that row, weighted by its entry
            Net net = dag("A->B B->C", "", new Random(40));
            var clauses = new List<string>();
            var weight = new Dictionary<string, Dictionary<bool, double>>();
            foreach (string node in net.variables)
            {
                weight[node] = new Dictionary<bool, double> { { T, 1 }, { F, 1 } };
                string[] parents = net.parentsOf(node);
                double[] cpt = net.cpt(node);
                List<object[]> rows = Net.rows(parents.Select(p => Net.BOOL).ToList());
                for (int r = 0; r < rows.Count; r++)
                {
                    foreach (bool value in new[] { T, F })
                    {
                        string R = "R" + node + (value ? "T" : "F") + string.Concat(rows[r].Select(x => (bool)x ? "T" : "F"));
                        string world = string.Join(" & ", new[] { (value ? "" : "~") + node }
                            .Concat(parents.Select((p, i) => ((bool)rows[r][i] ? "" : "~") + p)));
                        clauses.Add("(" + R + " <=> (" + world + "))");
                        double entry = cpt[r];
                        weight[R] = new Dictionary<bool, double> { { T, value ? entry : 1 - entry }, { F, 1 } };
                    }
                }
            }
            string all = string.Join(" & ", clauses);
            foreach (var evidence in new[] { NONE, E("C", T), E("A", F, "C", T) })
            {
                string ev = string.Concat(evidence.Select(kv => " & " + ((bool)kv.Value ? "" : "~") + kv.Key));
                double pTrue = wmc(S(all + " & B" + ev), weight);
                double pFalse = wmc(S(all + " & ~B" + ev), weight);
                Assert.True(close(net.ask("B", T, evidence), pTrue / (pTrue + pFalse)));
            }
        }

        // 4e13-Probabilistic-Reasoning/ex_41
        // 4e/13/BLNK
        [Fact]
        public void Ch4e13Ex41MarkovBlankets()
        {
            Net net = dag("A->E A->B B->C B->E B->F B->I C->D C->F C->G D->G D->K E->H E->I F->G F->I " +
                          "F->J G->J G->K");
            Dictionary<string, string> blankets = net.variables.ToDictionary(v => v, v => string.Concat(net.blanket(v)));
            // as in the authors' answer for A, C, G, H, I, J, K; for B, D, E, F the authors' answer
            // leaves out the other parents of a child (B: I, via E -> I and F -> I; D: F, via
            // F -> G; E: F, via F -> I; F: D and E, via D -> G and E -> I)
            var expected = new Dictionary<string, string>
            {
                { "A", "BE" }, { "B", "ACEFI" }, { "C", "BDFG" }, { "D", "CFGK" }, { "E", "ABFHI" }, { "F", "BCDEGIJ" },
                { "G", "CDFJK" }, { "H", "E" }, { "I", "BEF" }, { "J", "FG" }, { "K", "DG" }
            };
            Assert.Equal(expected.OrderBy(kv => kv.Key), blankets.OrderBy(kv => kv.Key));
            // given its blanket, each variable is d-separated from the rest
            foreach (var kv in blankets)
            {
                List<string> rest = net.variables.Where(w => w != kv.Key && !kv.Value.Contains(w)).ToList();
                Assert.True(rest.Count == 0 || net.dsep(new[] { kv.Key }, rest, Net.names(kv.Value)));
            }
        }

        private static Net xyz()
        {
            return new Net(Net.B("X", "", 2.0 / 5), Net.B("Y", "X", 2.0 / 3, 3.0 / 4), Net.B("Z", "Y", 1.0 / 3, 1.0 / 5));
        }

        private static Dictionary<RandomVariable, object> sample(Net net, Dictionary<string, object> s)
        {
            return s.ToDictionary(kv => (RandomVariable)net.rv(kv.Key), kv => kv.Value);
        }

        private static RandomVariable[] query(Net net, string X)
        {
            return new RandomVariable[] { net.rv(X) };
        }

        private static Randomizer randomizer(int seed)
        {
            return new CSharpRandomizer(new Random(seed));
        }

        // 4e13-Probabilistic-Reasoning/ex_42
        // 4e/13/XYZS
        [Fact]
        public void Ch4e13Ex42RejectionSamplingAndLikelihoodWeighting()
        {
            Net net = xyz();
            var e = E("X", T, "Z", T);
            double exact = net.ask("Y", T, e);
            // rejection keeps exactly the samples consistent with the evidence
            var samples = new[]
            {
                E("X", T, "Y", T, "Z", T), E("X", F, "Y", T, "Z", T), E("X", F, "Y", F, "Z", T), E("X", T, "Y", F, "Z", F),
                E("X", T, "Y", F, "Z", T)
            };
            Assert.All(samples, s => Assert.Equal((bool)s["X"] && (bool)s["Z"],
                RejectionSampling.isConsistent(sample(net, s), net.props(e))));
            // both samplers converge to the exact posterior
            var rejection = new RejectionSampling(new PriorSample(randomizer(42)));
            Assert.True(Math.Abs(rejection.rejectionSampling(query(net, "Y"), net.props(e), net.bn, 20000).getValue(true)
                - exact) < 0.03);
            var weighting = new LikelihoodWeighting(randomizer(42));
            Assert.True(Math.Abs(weighting.likelihoodWeighting(query(net, "Y"), net.props(e), net.bn, 20000).getValue(true)
                - exact) < 0.02);
            Assert.True(close(exact, net.eliminate("Y", T, e)));
        }

        // 4e13-Probabilistic-Reasoning/ex_43
        // 4e/13/HIJK
        [Fact]
        public void Ch4e13Ex43TheGibbsDistributionOfAVariable()
        {
            Net net = dag("A->E B->E B->F C->F C->G D->G E->H E->I F->I F->J G->J G->K", "", new Random(43));
            // as in the authors' answer
            Assert.Equal(new[] { "B", "E" }, net.blanket("A"));
            Assert.Equal(new[] { "B", "C", "E", "G", "I", "J" }, net.blanket("F"));
            Assert.Equal(new[] { "G" }, net.blanket("K"));
            // and the Gibbs distribution of each, P(X | all the others), is the product of the
            // answer: P(A | +b, +e) ~ P(A) P(+e | A, +b), P(F | ...) ~ P(F | +b, +c) P(+i | +e, F)
            // P(+j | F, +g), P(K | +g)
            Dictionary<string, object> state = net.variables.ToDictionary(v => v, v => (object)T);
            Func<string, object, Dictionary<string, object>, double> p = (X, value, ev) => net.p(X, value, union(ev, E(X, value)));
            Func<Func<object, double>, double> normalized = f => f(T) / (f(T) + f(F));
            var expected = new Dictionary<string, double>
            {
                { "A", normalized(a => p("A", a, state) * p("E", T, union(state, E("A", a)))) },
                {
                    "F", normalized(f => p("F", f, state) * p("I", T, union(state, E("F", f)))
                        * p("J", T, union(state, E("F", f))))
                },
                { "K", normalized(k => p("K", k, state)) }
            };
            foreach (var kv in expected)
            {
                Dictionary<string, object> rest = net.variables.Where(v => v != kv.Key).ToDictionary(v => v, v => (object)T);
                Assert.True(close(kv.Value, net.ask(kv.Key, T, rest)));
            }
        }

        private static Net dancing()
        {
            return new Net(Net.B("S", "", 0.9), Net.B("C", "", 0.5), Net.B("M", "S", 0.8, 0.1), Net.B("N", "S", 0.7, 0.9),
                Net.B("D", "C M N", 0.9, 0.8, 0.8, 0.2, 0.8, 0.5, 0.6, 0.1));
        }

        // 4e13-Probabilistic-Reasoning/ex_44
        // 4e/13/DANC
        [Fact]
        public void Ch4e13Ex44SamplingTheDancingNetwork()
        {
            Net net = dancing();
            // the likelihood weight of a sample is the product of the CPT entries of the evidence
            var e = E("S", F, "D", F);
            foreach (var s in new[] { E("S", F, "C", T, "M", T, "N", T, "D", F), E("S", F, "C", T, "M", F, "N", F, "D", F) })
            {
                double weight = e.Aggregate(1.0, (x, kv) => x * net.p(kv.Key, kv.Value, s));
                Assert.True(0 < weight && weight < 1);
            }
            // the samplers converge to the exact posteriors
            double exact = net.ask("M", T, e);
            Assert.True(Math.Abs(new LikelihoodWeighting(randomizer(44))
                .likelihoodWeighting(query(net, "M"), net.props(e), net.bn, 20000).getValue(true) - exact) < 0.02);
            var ds = E("D", T, "S", T);
            exact = net.ask("M", T, ds);
            Assert.True(Math.Abs(new RejectionSampling(new PriorSample(randomizer(44)))
                .rejectionSampling(query(net, "M"), net.props(ds), net.bn, 20000).getValue(true) - exact) < 0.02);
            Assert.True(close(exact, net.eliminate("M", T, ds)));
        }

        private static Net money()
        {
            object[] values = Enumerable.Range(1, 100).Select(v => (object)v).ToArray();
            Func<int, double[]> uniformBelow = k => Enumerable.Range(1, 100).Select(v => v <= k ? 1.0 / k : 0.0).ToArray();
            return new Net(Net.D("A", "", values, row => Enumerable.Repeat(1.0 / 100, 100).ToArray()),
                Net.D("B", "A", values, row => uniformBelow((int)row[0])),
                Net.D("C", "B", values, row => uniformBelow((int)row[0])),
                Net.D("D", "C", values, row => uniformBelow((int)row[0])));
        }

        // 4e13-Probabilistic-Reasoning/ex_45
        // 4e/13/MONY
        [Fact]
        public void Ch4e13Ex45TheMoneyChain()
        {
            Net net = money();
            // (b), (c) as in the authors' answer
            foreach (int b in new[] { 1, 7, 50, 100 })
            {
                Assert.True(close(net.eliminate("B", b), Enumerable.Range(b, 101 - b).Sum(a => 1.0 / a) / 100));
            }
            var given30 = E("B", 30);
            double pa30 = net.eliminate("A", 30, given30);
            for (int a = 30; a <= 100; a++)
            {
                Assert.True(close(net.eliminate("A", a, given30) * a, pa30 * 30));
            }
            // (d) rejection keeps only the first sample, with A > 50: estimate 1
            Func<int[], Dictionary<string, object>> abcd = s => E("A", s[0], "B", s[1], "C", s[2], "D", s[3]);
            var samples = new[]
            {
                new[] { 52, 21, 10, 5 }, new[] { 34, 21, 6, 3 }, new[] { 96, 48, 12, 2 }, new[] { 13, 12, 10, 1 },
                new[] { 54, 12, 11, 6 }, new[] { 91, 32, 31, 29 }
            };
            var kept = samples.Where(s => RejectionSampling.isConsistent(sample(net, abcd(s)), net.props(E("D", 5)))).ToList();
            Assert.Equal(new[] { samples[0] }, kept);
            // (e) the weights P(D = 5 | c) and the estimate, as in the authors' answer (whose
            // question renames A, B, C, D to S, J, B, X)
            samples = new[]
            {
                new[] { 52, 21, 10, 5 }, new[] { 34, 21, 4, 5 }, new[] { 87, 12, 10, 5 }, new[] { 41, 12, 5, 5 },
                new[] { 91, 32, 4, 5 }
            };
            List<double> weights = samples.Select(s => net.p("D", 5, abcd(s))).ToList();
            Assert.Equal(new[] { 0.1, 0.0, 0.1, 0.2, 0.0 }, weights.Select(x => Math.Round(x, 4)));
            Assert.True(close(0.5, samples.Select((s, i) => s[0] > 50 ? weights[i] : 0).Sum() / weights.Sum()));
            // and the exact value, for comparison
            CategoricalDistribution PA = new aima.core.probability.bayes.exact.EliminationAsk().eliminationAsk(
                query(net, "A"), net.props(E("D", 5)), net.bn);
            Assert.Equal(0.511, Enumerable.Range(51, 50).Sum(a => PA.getValue(a)), 3);
        }

        // 4e13-Probabilistic-Reasoning/ex_46
        // 4e/13/SMPL
        [Fact]
        public void Ch4e13Ex46PriorSampling()
        {
            var net = new Net(Net.B("R", "", 0.4), Net.B("E", "R", 0.3, 0.6), Net.B("W", "R", 0.9, 0.2),
                Net.B("M", "E W", 0.1, 0.45, 0.35, 0.9), Net.B("F", "W", 0.15, 0.75));
            FullJointDistribution P = net.joint();
            // the hint of the question, P(f, m) = .181, is not what the CPTs of the figure give
            Assert.Equal(0.2682, prob(P, E("F", T, "M", T)), 4);
            Assert.True(close(prob(P, E("F", T, "M", T)), net.ask("M", T, E("F", T)) * net.ask("F", T)));
            // the prior probability of a sample is the product of the CPT entries along it
            foreach (var s in new[] { E("R", T, "E", T, "W", F, "M", T, "F", T), E("R", T, "E", F, "W", T, "M", F, "F", T) })
            {
                Assert.True(close(at(P, s), net.variables.Aggregate(1.0, (x, v) => x * net.p(v, s[v], s))));
            }
            // and prior sampling draws them with that frequency
            var target = E("R", T, "E", F, "W", T, "M", F, "F", T);
            var sampler = new PriorSample(randomizer(46));
            int hits = 0;
            for (int i = 0; i < 20000; i++)
            {
                Dictionary<RandomVariable, object> x = sampler.priorSample(net.bn);
                if (target.All(kv => x[net.rv(kv.Key)].Equals(kv.Value)))
                {
                    hits++;
                }
            }
            Assert.True(Math.Abs(hits / 20000.0 - at(P, target)) < 0.005);
        }

        // 4e13-Probabilistic-Reasoning/ex_48
        // 4e/13/SMP2
        [Fact]
        public void Ch4e13Ex48SamplingWithUpstreamAndDownstreamEvidence()
        {
            var net = new Net(Net.B("A", "", 0.1), Net.B("B", "", 0.7), Net.B("C", "A B", 0.25, 0.5, 0.6, 0.2),
                Net.B("D", "C", 0.5, 0.8));
            // (a) the fraction of rejected samples is 1 - P(+a)
            var sampler = new PriorSample(randomizer(48));
            int kept = 0;
            for (int i = 0; i < 20000; i++)
            {
                kept += (bool)sampler.priorSample(net.bn)[net.rv("A")] ? 1 : 0;
            }
            Assert.True(Math.Abs(1 - kept / 20000.0 - (1 - net.ask("A", T))) < 0.01);
            // (b), (c) likelihood weighting converges to the exact posterior
            var e = E("A", T, "D", T);
            double exact = net.ask("B", F, e);
            Assert.True(Math.Abs(new LikelihoodWeighting(randomizer(48))
                .likelihoodWeighting(query(net, "B"), net.props(e), net.bn, 20000).getValue(false) - exact) < 0.02);
            // (d) Gibbs sampling handles the downstream evidence of P(C | +d)
            exact = net.ask("C", T, E("D", T));
            Assert.True(Math.Abs(new GibbsAsk(randomizer(48)).gibbsAsk(query(net, "C"), net.props(E("D", T)), net.bn, 5000)
                .getValue(true) - exact) < 0.03);
        }

        // 4e13-Probabilistic-Reasoning/ex_49
        // 4e/13/ZGZG
        [Fact]
        public void Ch4e13Ex49TheZigZagNetwork()
        {
            int k = 3;
            string edges = string.Join(" ", Enumerable.Range(1, k).Select(i => "D" + i + "->S" + i + " D" + i + "->S" + (i + 1)));
            Net net = dag(edges, "", new Random(49));
            List<string> symptoms = Enumerable.Range(1, k + 1).Select(j => "S" + j).ToList();
            // (a) D1 is independent of S4, as in the authors' answer, also in the numbers
            Assert.True(net.dsep(new[] { "D1" }, new[] { "S4" }));
            Assert.True(close(net.ask("D1", T, E("S4", T)), net.ask("D1", T)));
            // (b) P(s1, -s2 | D1) = P(s1 | D1) sum_d2 P(d2) P(-s2 | D1, d2), as in the authors' answer
            FullJointDistribution P = net.joint();
            foreach (bool d1 in new[] { T, F })
            {
                double lhs = prob(P, E("S1", T, "S2", F, "D1", d1)) / prob(P, E("D1", d1));
                double s1 = net.p("S1", T, E("D1", d1));
                double rhs = s1 * new[] { T, F }.Sum(d2 => net.p("D2", d2, NONE) * net.p("S2", F, E("D1", d1, "D2", d2)));
                Assert.True(close(lhs, rhs));
            }
            // (d) with the symptoms observed, the blanket of a disease has at most two diseases
            for (int i = 1; i <= k; i++)
            {
                Assert.True(net.blanket("D" + i).Count(v => !symptoms.Contains(v)) <= 2);
            }
            // (g) D1 is not independent of S3 given S1, S2: the expert is wrong
            Assert.False(net.dsep(new[] { "D1" }, new[] { "S3" }, new[] { "S1", "S2" }));
        }

        private static readonly Dictionary<int, string> DOOR = new Dictionary<int, string>
        {
            { 1, "Z->X Z->Y X->Y" }, { 2, "Z->X X->Y U->Z U->Y" }, { 3, "Z->Y X->Y U->Z U->X" },
            { 4, "Z->X Z->A X->A A->Y" }, { 5, "Z->X X->A A->Y U->Z U->A" }, { 6, "Z->A X->A A->Y U->Z U->X" },
            { 7, "X->Y U->Z V->Z U->X V->Y" }, { 8, "Z->Y X->Y" }, { 9, "Z->X X->Y" }, { 10, "Z->X X->Y U->X U->Y" },
            { 11, "Z->Y X->Z" }, { 12, "A->Z X->A A->Y" }, { 13, "Z->A X->A A->Y" }, { 14, "X->Z X->Y" },
            { 15, "X->Z Z->A X->Y U->A U->Y" }, { 16, "X->Z X->Y U->Z U->Y" }, { 17, "X->Z Y->Z X->Y" }, { 18, "Y->Z X->Y" }
        };

        // 4e13-Probabilistic-Reasoning/ex_52
        // 4e/13/DOOR
        [Fact]
        public void Ch4e13Ex52TheBackDoorGraphs()
        {
            Random rng = new Random(52);
            foreach (var g in DOOR)
            {
                // the back-door graph: the arrows out of X removed
                string backDoor = string.Join(" ", split(g.Value).Where(e => !e.StartsWith("X->")));
                Net net = dag(backDoor, "X Y Z", rng);
                FullJointDistribution P = net.joint();
                // d-separation of X and Y, with and without Z, agrees with the numbers
                foreach (string[] Z in new[] { new string[0], new[] { "Z" } })
                {
                    Assert.Equal(net.dsep(new[] { "X" }, new[] { "Y" }, Z), independent(P, "X", "Y", Z));
                }
            }
        }
    }
}
