using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 7 (logical agents).
     *
     * @author Donato Meoli
     */
    public class Exercises4e07Test
    {
        // DPLL with its pure symbol heuristic exposed
        private class PureSymbolDPLL : DPLL
        {
            public Pair<PropositionSymbol, bool> pureSymbol(List<PropositionSymbol> symbols,
                IReadOnlySet<Clause> clauses)
            {
                return findPureSymbol(symbols, clauses, new Model());
            }
        }

        private static Sentence S(string s)
        {
            return new PLParser().parse(s);
        }

        private static bool entails(string kb, string query)
        {
            KnowledgeBase knowledge = new KnowledgeBase();
            knowledge.tell(kb);
            return new TTEntails().isEntailed(knowledge, S(query));
        }

        private static bool valid(string s)
        {
            return new TTEntails().isEntailed(new KnowledgeBase(), S(s));
        }

        private static bool equivalent(string a, string b)
        {
            return valid("(" + a + ") <=> (" + b + ")");
        }

        private static bool SAT(string s)
        {
            return new DPLL().isSatisfiable(S(s));
        }

        private static string and(params string[] sentences)
        {
            return string.Join(" & ", sentences.Select(s => "(" + s + ")"));
        }

        // the models over the symbols, in the order of the product of [false, true]
        private static List<Model> models(params string[] symbols)
        {
            var result = new List<Model>();
            for (int mask = 0; mask < 1 << symbols.Length; mask++)
            {
                var values = new Dictionary<PropositionSymbol, bool>();
                for (int i = 0; i < symbols.Length; i++)
                {
                    values[new PropositionSymbol(symbols[i])] = (mask & (1 << (symbols.Length - 1 - i))) != 0;
                }
                result.Add(new Model(values));
            }
            return result;
        }

        // 4e7-Logical-Agents/ex_2
        // 4e/7/PENG
        [Fact]
        public void Ch4e07Ex02EnglishToLogic()
        {
            string[] logic = { "(C | B) & (~C | ~B)", "C & ~D", "~A | ~(B & D)", "D" };
            // A = alive, B = at (0, 1), C = at (0, 0), D = Wumpus at (0, 1), as in the authors' answer
            var english = new Dictionary<string, string>
            {
                { "Wumpus at (0, 1)", "D" },
                { "at (0, 1) and Wumpus at (0, 1) implies not alive", "(B & D) => ~A" },
                { "at (0, 0) and no Wumpus at (0, 1)", "C & ~D" },
                { "at (0, 0) or at (0, 1), not both", "(C | B) & ~(C & B)" }
            };
            var matches = english.Values.Select(s => logic.Where(f => equivalent(s, f)).ToList()).ToList();
            Assert.All(matches, m => Assert.Single(m));
            Assert.Equal(logic.OrderBy(f => f, StringComparer.Ordinal),
                matches.Select(m => m[0]).OrderBy(f => f, StringComparer.Ordinal));
        }

        // 4e7-Logical-Agents/ex_3
        // 4e/7/CNFZ
        [Fact]
        public void Ch4e07Ex03ConvertingToCnf()
        {
            var steps = new Dictionary<string, string>
            {
                { "1a", "(P <=> Q) <=> ((P => Q) & (Q => P))" },
                { "1b", "(P <=> Q) <=> ((P => Q) | (Q => P))" },
                { "1c", "(P <=> Q) <=> (P & Q)" },
                { "2a", "(P => Q) <=> (P | ~Q)" },
                { "2b", "(P => Q) <=> (~P | Q)" },
                { "2c", "(P => Q) <=> (~P & Q)" },
                { "3a", "~(P | Q) <=> (~P & ~Q)" },
                { "3b", "~(P | Q) <=> (~P | ~Q)" },
                { "3c", "~(P & Q) <=> (~P | ~Q)" },
                { "4a", "(P | (Q & R)) <=> (P | Q | R)" },
                { "4b", "(P | (Q & R)) <=> ((P | Q) & (P | R))" },
                { "4c", "(P | (Q & R)) <=> ((P & Q) | (P & R))" }
            };
            // as in the authors' answer
            Assert.Equal(new[] { "1a", "2b", "3a", "3c", "4b" },
                steps.Where(p => valid(p.Value)).Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal));
            // (b) the stages of Convert-to-CNF-ish, each equivalent to the previous one but the last
            string[] stages =
            {
                "A <=> (C | D)",
                "(A => (C | D)) & ((C | D) => A)",
                "(A | ~(C | D)) & ((C | D) | ~A)",
                "(A | (~C & ~D)) & ((C | D) | ~A)",
                "(A | ~C | ~D) & (C | D | ~A)"
            };
            Assert.Equal(new[] { true, true, true, false },
                Enumerable.Range(0, stages.Length - 1).Select(i => equivalent(stages[i], stages[i + 1])));
            // (c) the worlds where input and output differ, as in the authors' answer
            Sentence input = S(stages[0]), output = S(stages[stages.Length - 1]);
            var differ = models("A", "C", "D").Where(m => m.isTrue(input) != m.isTrue(output))
                .Select(m => string.Join(",", new[] { "A", "C", "D" }.Select(p => p + "="
                    + m.isTrue(new PropositionSymbol(p))))).ToList();
            Assert.Equal(new[] { "A=False,C=False,D=True", "A=False,C=True,D=False" }, differ);
            // the library's CNF conversion, unlike the -ish procedure, is equivalent to the input
            Assert.True(new TTEntails().isEntailed(new KnowledgeBase(),
                new ComplexSentence(input, Connective.BICONDITIONAL, ConvertToCNF.apply(input))));
        }

        // 4e7-Logical-Agents/ex_4
        // 4e/7/UNCL
        [Fact]
        public void Ch4e07Ex04TheEightClausesAreUnsatisfiable()
        {
            var clauses = (from a in new[] { "A", "~A" } from b in new[] { "B", "~B" } from c in new[] { "C", "~C" }
                select a + " | " + b + " | " + c).ToList();
            string kb = and(clauses.ToArray());
            Assert.False(SAT(kb));
            Assert.True(entails(kb, "A & ~A"));
            // without any one of the clauses the set is satisfiable
            foreach (string c in clauses)
            {
                Assert.True(SAT(and(clauses.Where(d => d != c).ToArray())));
            }
        }

        // 4e7-Logical-Agents/ex_5
        // 4e/7/DCSP
        [Fact]
        public void Ch4e07Ex05PureSymbols()
        {
            IReadOnlySet<Clause> clauses = ConvertToConjunctionOfClauses.apply(S("(C | D) & (C | ~A) & (~D | A) & (~B | A)"))
                .getClauses();
            List<PropositionSymbol> symbols = new[] { "A", "B", "C", "D" }.Select(s => new PropositionSymbol(s)).ToList();
            var literals = new HashSet<string>(clauses.SelectMany(c => c.getLiterals())
                .Select(l => (l.isPositiveLiteral() ? "" : "~") + l.getAtomicSentence()));
            var pure = symbols.Where(s => literals.Contains(s.ToString()) != literals.Contains("~" + s))
                .ToDictionary(s => s.ToString(), s => literals.Contains(s.ToString()));
            // as in the authors' answer
            Assert.Equal(new Dictionary<string, bool> { { "B", false }, { "C", true } }, pure);
            Pair<PropositionSymbol, bool> found = new PureSymbolDPLL().pureSymbol(symbols, clauses);
            Assert.Equal(pure[found.getFirst().ToString()], found.getSecond());
        }

        // 4e7-Logical-Agents/ex_6
        // 4e/7/LOGS
        [Fact]
        public void Ch4e07Ex06HypothesesAndExamples()
        {
            string H0 = "Y <=> (X1 | X2)";
            string[] E = { "(X1 & X2) => Y", "(X1 & ~X2) => Y", "(~X1 & ~X2) => ~Y" };
            List<Model> worlds = models("X1", "X2", "Y");
            // (i) every labeled example is false in exactly one model
            Assert.All(E, e => Assert.Equal(1, worlds.Count(m => !m.isTrue(S(e)))));
            // (j) the truth table of the authors' answer, and H0 entails the examples
            bool T = true, F = false;
            var table = worlds.Select(m => E.Append(H0).Select(s => m.isTrue(S(s))).ToArray()).ToList();
            var expected = new[]
            {
                new[] { T, T, T, T }, new[] { T, T, F, F }, new[] { T, T, T, F }, new[] { T, T, T, T },
                new[] { T, F, T, F }, new[] { T, T, T, T }, new[] { F, T, T, F }, new[] { T, T, T, T }
            };
            Assert.Equal(expected, table);
            string examples = and(E);
            Assert.True(entails(H0, examples));
            // (k) only (iii) implements G, as in the authors' answer: it is true exactly
            // when H entails the examples, here for H0 and for a hypothesis that misses E2
            var right = new HashSet<int> { 0, 1, 2, 3 };
            foreach (string H in new[] { H0, "Y <=> X2", "Y <=> ~X1" })
            {
                bool G = entails(H, examples);
                bool[] options =
                {
                    SAT(and(H, examples)), SAT(and(H, "~(" + examples + ")")), !SAT(and(H, "~(" + examples + ")")),
                    !SAT(and(H, examples))
                };
                right.IntersectWith(Enumerable.Range(0, 4).Where(i => options[i] == G));
            }
            Assert.Equal(new HashSet<int> { 2 }, right);
            // (l) the authors' answer says only (iv); (i) gives the label as well, since H and the
            // inputs of U fix Y: checked on U4 (label true under H0) and on a negative example
            foreach ((string U, bool label) in new[] { ("~X1 & X2", true), ("~X1 & ~X2", false) })
            {
                string UY = "(" + U + ") => Y";
                Assert.True(entails(and(H0, U), label ? "Y" : "~Y"));
                Assert.Equal(new[] { label, false, false, label },
                    new[]
                    {
                        SAT(and(H0, U, "Y")), !SAT("(" + H0 + ") | (" + UY + ")"), !SAT(and(H0, UY)),
                        !SAT(and(H0, "~(" + UY + ")"))
                    });
            }
        }
    }
}
