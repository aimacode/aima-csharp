using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.wumpusworld;
using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using Xunit;

namespace aima.test
{
    // The exercises of chapter 7 (Logical Agents) of aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises07Test
    {
        private static Sentence S(string s)
        {
            return new PLParser().parse(s);
        }

        private static KnowledgeBase kbOf(params string[] sentences)
        {
            KnowledgeBase kb = new KnowledgeBase();
            foreach (string s in sentences)
            {
                kb.tell(s);
            }
            return kb;
        }

        private static bool ttEntails(KnowledgeBase kb, string query)
        {
            return new TTEntails().isEntailed(kb, S(query));
        }

        private static bool resolutionEntails(KnowledgeBase kb, string query)
        {
            return new PLResolution().isEntailed(kb, S(query));
        }

        private static bool dpllEntails(KnowledgeBase kb, string query)
        {
            return new DPLL().isEntailed(kb, S(query));
        }

        private static bool valid(Sentence s)
        {
            return new TTEntails().isEntailed(new KnowledgeBase(), s);
        }

        private static bool satisfiable(Sentence s)
        {
            return new DPLL().isSatisfiable(s);
        }

        private static Sentence not(Sentence s)
        {
            return new ComplexSentence(Connective.NOT, s);
        }

        private static Sentence iff(Sentence a, Sentence b)
        {
            return new ComplexSentence(a, Connective.BICONDITIONAL, b);
        }

        private static List<PropositionSymbol> symbols(params string[] names)
        {
            return names.Select(n => new PropositionSymbol(n)).ToList();
        }

        // every complete model over the symbols
        private static IEnumerable<Model> models(List<PropositionSymbol> symbols)
        {
            for (int mask = 0; mask < (1 << symbols.Count); mask++)
            {
                Dictionary<PropositionSymbol, bool> values = new Dictionary<PropositionSymbol, bool>();
                for (int i = 0; i < symbols.Count; i++)
                {
                    values[symbols[i]] = (mask & (1 << i)) != 0;
                }
                yield return new Model(values);
            }
        }

        private static int countModels(Sentence s, List<PropositionSymbol> symbols)
        {
            return models(symbols).Count(m => m.isTrue(s));
        }

        // counts the models over the symbols by repeated calls of DPLL, each
        // adding a clause that blocks the (possibly partial) model just found
        private static int dpllCount(Sentence s, List<PropositionSymbol> symbols)
        {
            int count = 0;
            Sentence current = s;
            while (true)
            {
                Model model = new DPLL().solve(ConvertToConjunctionOfClauses.apply(current).getClauses());
                if (model == null)
                {
                    return count;
                }
                List<Sentence> block = new List<Sentence>();
                foreach (PropositionSymbol p in symbols)
                {
                    bool? value = model.getValue(p);
                    if (value != null)
                    {
                        block.Add(value.Value ? not(p) : p);
                    }
                }
                count += 1 << (symbols.Count - block.Count);
                current = new ComplexSentence(current, Connective.AND, Sentence.newDisjunction(block));
            }
        }

        // the verdict of tt_entails, after checking that DPLL and resolution agree
        private static bool entailsByAll(KnowledgeBase kb, string query)
        {
            bool tt = ttEntails(kb, query);
            Assert.Equal(tt, dpllEntails(kb, query));
            Assert.Equal(tt, resolutionEntails(kb, query));
            return tt;
        }

        // 7-Logical-Agents/ex_1
        [Fact]
        public void Ch07Ex01WumpusKBEntailsNoPitIn22AndAWumpusIn13()
        {
            string[] kb = { "~P11", "~W11", "~B12", "B12 <=> P11 | P22 | P13", "B21", "B21 <=> P11 | P22 | P31",
                "~S21", "S21 <=> W11 | W22 | W31", "S12", "S12 <=> W11 | W22 | W13" };
            Sentence kbSentence = kbOf(kb).asSentence();
            // the 32 worlds: a pit or not in [1,3], [2,2] and [3,1], and the
            // wumpus in none or one of them, with the percepts as observed
            string[] wumpus = { null, "W13", "W22", "W31" };
            int worlds = 0;
            int kbWorlds = 0;
            for (int pits = 0; pits < 8; pits++)
            {
                foreach (string w in wumpus)
                {
                    Dictionary<PropositionSymbol, bool> values = new Dictionary<PropositionSymbol, bool>
                    {
                        [new PropositionSymbol("P13")] = (pits & 1) != 0,
                        [new PropositionSymbol("P22")] = (pits & 2) != 0,
                        [new PropositionSymbol("P31")] = (pits & 4) != 0,
                        [new PropositionSymbol("W13")] = w == "W13",
                        [new PropositionSymbol("W22")] = w == "W22",
                        [new PropositionSymbol("W31")] = w == "W31",
                        [new PropositionSymbol("P11")] = false,
                        [new PropositionSymbol("W11")] = false,
                        [new PropositionSymbol("B12")] = false,
                        [new PropositionSymbol("B21")] = true,
                        [new PropositionSymbol("S21")] = false,
                        [new PropositionSymbol("S12")] = true
                    };
                    Model model = new Model(values);
                    worlds++;
                    if (model.isTrue(kbSentence))
                    {
                        kbWorlds++;
                        Assert.True(model.isTrue(S("~P22")));
                        Assert.True(model.isTrue(S("W13")));
                    }
                }
            }
            Assert.Equal(32, worlds);
            Assert.True(kbWorlds > 0);
            Assert.True(entailsByAll(kbOf(kb), "~P22"));
            Assert.True(entailsByAll(kbOf(kb), "W13"));
            // the non-entailment by truth tables and by DPLL
            Assert.False(ttEntails(kbOf(kb), "P22"));
            Assert.False(dpllEntails(kbOf(kb), "P22"));
        }

        // 7-Logical-Agents/ex_2
        [Fact]
        public void Ch07Ex02UnicornIsHornedAndMagicalButNotProvablyMythical()
        {
            KnowledgeBase kb = kbOf("Mythical => Immortal", "~Mythical => ~Immortal & Mammal",
                "Immortal | Mammal => Horned", "Horned => Magical");
            Assert.False(entailsByAll(kb, "Mythical"));
            Assert.False(entailsByAll(kb, "~Mythical"));
            Assert.True(entailsByAll(kb, "Magical"));
            Assert.True(entailsByAll(kb, "Horned"));
        }

        // 7-Logical-Agents/ex_3
        [Fact]
        public void Ch07Ex03PartialModelsDecideOnlyWhatEveryCompletionAgreesOn()
        {
            List<PropositionSymbol> abc = symbols("A", "B", "C");
            string[] sentences = { "A | B", "A & B", "A => B", "A <=> B", "(A | B) & ~C", "A | ~A", "(A & ~A) | B" };
            foreach (string text in sentences)
            {
                Sentence s = S(text);
                // each symbol true, false or unassigned: 27 partial models
                for (int code = 0; code < 27; code++)
                {
                    Dictionary<PropositionSymbol, bool> values = new Dictionary<PropositionSymbol, bool>();
                    List<PropositionSymbol> unassigned = new List<PropositionSymbol>();
                    int c = code;
                    foreach (PropositionSymbol p in abc)
                    {
                        if (c % 3 == 2)
                        {
                            unassigned.Add(p);
                        }
                        else
                        {
                            values[p] = c % 3 == 1;
                        }
                        c /= 3;
                    }
                    Model partial = new Model(values);
                    List<bool> completions = new List<bool>();
                    foreach (Model rest in models(unassigned))
                    {
                        Dictionary<PropositionSymbol, bool> all = new Dictionary<PropositionSymbol, bool>(values);
                        foreach (PropositionSymbol p in unassigned)
                        {
                            all[p] = rest.isTrue(p);
                        }
                        completions.Add(new Model(all).isTrue(s));
                    }
                    if (partial.isTrue(s))
                    {
                        Assert.All(completions, v => Assert.True(v));
                    }
                    if (partial.isFalse(s))
                    {
                        Assert.All(completions, v => Assert.False(v));
                    }
                }
            }
            // A | ~A is true in every completion, but undecided in the empty model
            Assert.True(new Model().isUnknown(S("A | ~A")));
            Assert.True(valid(S("A | ~A")));
            // while A | B is decided by A alone
            Assert.True(new Model().union(new PropositionSymbol("A"), true).isTrue(S("A | B")));
        }

        private static void claimsAgree(string[][] claims, bool[] expected)
        {
            DPLL dpll = new DPLL();
            for (int i = 0; i < claims.Length; i++)
            {
                string[] claim = claims[i];
                bool verdict;
                if (claim[0] == "entails")
                {
                    verdict = entailsByAll(kbOf(claim[1]), claim[2]);
                }
                else if (claim[0] == "equivalent")
                {
                    verdict = entailsByAll(kbOf(claim[1]), claim[2]) && entailsByAll(kbOf(claim[2]), claim[1]);
                    Assert.Equal(verdict, valid(iff(S(claim[1]), S(claim[2]))));
                }
                else if (claim[0] == "satisfiable")
                {
                    verdict = dpll.isSatisfiable(S(claim[1]));
                    Assert.Equal(verdict, !valid(not(S(claim[1]))));
                    // an unsatisfiable KB entails a contradiction
                    Assert.Equal(verdict, !resolutionEntails(kbOf(claim[1]), "Z & ~Z"));
                }
                else
                {
                    // the same number of models over A, B, C
                    List<PropositionSymbol> abc = symbols("A", "B", "C");
                    int n1 = countModels(S(claim[1]), abc);
                    int n2 = countModels(S(claim[2]), abc);
                    Assert.Equal(n1, dpllCount(S(claim[1]), abc));
                    Assert.Equal(n2, dpllCount(S(claim[2]), abc));
                    verdict = n1 == n2;
                }
                Assert.True(expected[i] == verdict, "claim " + (i + 1));
            }
        }

        // 7-Logical-Agents/ex_4
        [Fact]
        public void Ch07Ex04TwelveClaimsAgreeAcrossTheInferenceProcedures()
        {
            string[][] claims =
            {
                new[] { "entails", "False", "True" },
                new[] { "entails", "True", "False" },
                new[] { "entails", "A & B", "A <=> B" },
                new[] { "entails", "A <=> B", "A | B" },
                new[] { "entails", "A <=> B", "~A | B" },
                new[] { "entails", "(A & B) => C", "(A => C) | (B => C)" },
                new[] { "equivalent", "C | (~A & ~B)", "(A => C) & (B => C)" },
                new[] { "entails", "(A | B) & (~C | ~D | E)", "A | B" },
                new[] { "entails", "(A | B) & (~C | ~D | E)", "(A | B) & (~D | E)" },
                new[] { "satisfiable", "(A | B) & ~(A => B)" },
                new[] { "satisfiable", "(A <=> B) & (~A | B)" },
                new[] { "models", "(A <=> B) <=> C", "A <=> B" }
            };
            claimsAgree(claims, new[] { true, false, true, false, true, true, true, true, false, true, true, true });
        }

        // 7-Logical-Agents/ex_5
        [Fact]
        public void Ch07Ex05TwelveClaimsAgreeAcrossTheInferenceProcedures()
        {
            string[][] claims =
            {
                new[] { "entails", "False", "True" },
                new[] { "entails", "True", "False" },
                new[] { "entails", "A & B", "A <=> B" },
                new[] { "entails", "A <=> B", "A | B" },
                new[] { "entails", "A <=> B", "~A | B" },
                new[] { "entails", "(A | B) & (~C | ~D | E)", "(A | B | C) & (B & C & D => E)" },
                new[] { "entails", "(A | B) & (~C | ~D | E)", "(A | B) & (~D | E)" },
                new[] { "satisfiable", "(A | B) & ~(A => B)" },
                new[] { "entails", "(A & B) => C", "(A => C) | (B => C)" },
                new[] { "equivalent", "C | (~A & ~B)", "(A => C) & (B => C)" },
                new[] { "satisfiable", "(A <=> B) & (~A | B)" },
                new[] { "models", "(A <=> B) <=> C", "A <=> B" }
            };
            claimsAgree(claims, new[] { true, false, true, false, true, true, false, true, true, true, true, true });
        }

        private static string randomSentence(Random random, int depth)
        {
            string[] symbols = { "A", "B", "C" };
            if (depth == 0 || random.Next(3) == 0)
            {
                return (random.Next(2) == 0 ? "~" : "") + symbols[random.Next(symbols.Length)];
            }
            string[] connectives = { "&", "|", "=>", "<=>" };
            return "(" + randomSentence(random, depth - 1) + " " + connectives[random.Next(connectives.Length)] + " "
                + randomSentence(random, depth - 1) + ")";
        }

        // 7-Logical-Agents/ex_6
        [Fact]
        public void Ch07Ex06EntailmentIsValidityOfTheImplicationAndUnsatisfiability()
        {
            Random random = new Random(6);
            for (int i = 0; i < 60; i++)
            {
                string a = randomSentence(random, 3);
                string b = randomSentence(random, 3);
                bool entails = ttEntails(kbOf(a), b);
                Assert.Equal(entails, valid(S("(" + a + ") => (" + b + ")")));
                Assert.Equal(entails, !satisfiable(S("(" + a + ") & ~(" + b + ")")));
                // alpha is valid iff True entails it; False entails everything
                Assert.Equal(valid(S(a)), ttEntails(kbOf("True"), a));
                Assert.True(ttEntails(kbOf("False"), a));
                // equivalence is validity of the biconditional
                Assert.Equal(entails && ttEntails(kbOf(b), a), valid(iff(S(a), S(b))));
            }
        }

        // the triples of random sentences on which the premise of an assertion holds
        private static IEnumerable<string[]> randomTriples(int seed)
        {
            Random random = new Random(seed);
            for (int i = 0; i < 150; i++)
            {
                yield return new[] { randomSentence(random, 2), randomSentence(random, 2), randomSentence(random, 2) };
            }
        }

        // 7-Logical-Agents/ex_7
        [Fact]
        public void Ch07Ex07ValidAssertionHoldsAndTheOthersHaveCounterexamples()
        {
            foreach (string[] t in randomTriples(7))
            {
                // if alpha |= gamma or beta |= gamma then alpha & beta |= gamma
                if (ttEntails(kbOf(t[0]), t[2]) || ttEntails(kbOf(t[1]), t[2]))
                {
                    Assert.True(ttEntails(kbOf(t[0], t[1]), t[2]));
                }
            }
            // A & B |= A & B, but neither A nor B does
            Assert.True(ttEntails(kbOf("A", "B"), "A & B"));
            Assert.False(ttEntails(kbOf("A"), "A & B"));
            Assert.False(ttEntails(kbOf("B"), "A & B"));
            // A | B |= A | B, but it entails neither A nor B
            Assert.True(ttEntails(kbOf("A | B"), "A | B"));
            Assert.False(ttEntails(kbOf("A | B"), "A"));
            Assert.False(ttEntails(kbOf("A | B"), "B"));
        }

        // 7-Logical-Agents/ex_8
        [Fact]
        public void Ch07Ex08ValidAssertionsHoldAndTheOtherHasACounterexample()
        {
            foreach (string[] t in randomTriples(8))
            {
                if (ttEntails(kbOf(t[0]), t[2]) || ttEntails(kbOf(t[1]), t[2]))
                {
                    Assert.True(ttEntails(kbOf(t[0], t[1]), t[2]));
                }
                if (ttEntails(kbOf(t[0]), "(" + t[1] + ") & (" + t[2] + ")"))
                {
                    Assert.True(ttEntails(kbOf(t[0]), t[1]));
                    Assert.True(ttEntails(kbOf(t[0]), t[2]));
                }
            }
            Assert.True(ttEntails(kbOf("A | B"), "A | B"));
            Assert.False(ttEntails(kbOf("A | B"), "A"));
            Assert.False(ttEntails(kbOf("A | B"), "B"));
        }

        // 7-Logical-Agents/ex_9
        [Fact]
        public void Ch07Ex09ModelCountsByEnumerationAndByDPLLAgree()
        {
            List<PropositionSymbol> abcd = symbols("A", "B", "C", "D");
            string[] sentences = { "B | C", "~A | ~B | ~C | ~D", "(A => B) & A & ~B & C & D" };
            int[] counts = sentences.Select(s => countModels(S(s), abcd)).ToArray();
            for (int i = 0; i < sentences.Length; i++)
            {
                Assert.Equal(counts[i], dpllCount(S(sentences[i]), abcd));
            }
            Assert.Equal(new[] { 12, 15, 0 }, counts);
        }

        // 7-Logical-Agents/ex_11
        [Fact]
        public void Ch07Ex11TheStandardEquivalencesAreValid()
        {
            string[][] equivalences =
            {
                new[] { "A & B", "B & A" },
                new[] { "A | B", "B | A" },
                new[] { "(A & B) & G", "A & (B & G)" },
                new[] { "(A | B) | G", "A | (B | G)" },
                new[] { "~(~A)", "A" },
                new[] { "A => B", "~B => ~A" },
                new[] { "A => B", "~A | B" },
                new[] { "A <=> B", "(A => B) & (B => A)" },
                new[] { "~(A & B)", "~A | ~B" },
                new[] { "~(A | B)", "~A & ~B" },
                new[] { "A & (B | G)", "(A & B) | (A & G)" },
                new[] { "A | (B & G)", "(A | B) & (A | G)" }
            };
            foreach (string[] e in equivalences)
            {
                Assert.True(valid(iff(S(e[0]), S(e[1]))), e[0] + " <=> " + e[1]);
            }
            // and a non-equivalence is not valid
            Assert.False(valid(iff(S("A => B"), S("B => A"))));
        }

        // valid, unsatisfiable or neither, by tt_true and by DPLL
        private static string classify(string text)
        {
            Sentence s = S(text);
            bool isValid = valid(s);
            bool isSatisfiable = satisfiable(s);
            // valid iff its negation is unsatisfiable, and valid implies satisfiable
            Assert.Equal(isValid, !satisfiable(not(s)));
            Assert.True(!isValid || isSatisfiable);
            Assert.Equal(isSatisfiable, !valid(not(s)));
            return isValid ? "valid" : isSatisfiable ? "neither" : "unsatisfiable";
        }

        // 7-Logical-Agents/ex_12
        [Fact]
        public void Ch07Ex12ValidityAndSatisfiabilityAreConsistent()
        {
            string[] sentences =
            {
                "Smoke => Smoke", "Smoke => Fire", "(Smoke => Fire) => (~Smoke => ~Fire)", "Smoke | Fire | ~Fire",
                "((Smoke & Heat) => Fire) <=> ((Smoke => Fire) | (Heat => Fire))",
                "(Smoke => Fire) => ((Smoke & Heat) => Fire)", "Big | Dumb | (Big => Dumb)"
            };
            Assert.Equal(new[] { "valid", "neither", "neither", "valid", "valid", "valid", "valid" },
                sentences.Select(classify));
        }

        // 7-Logical-Agents/ex_13
        [Fact]
        public void Ch07Ex13ValidityAndSatisfiabilityAreConsistent()
        {
            string[] sentences =
            {
                "Smoke => Smoke", "Smoke => Fire", "(Smoke => Fire) => (~Smoke => ~Fire)", "Smoke | Fire | ~Fire",
                "((Smoke & Heat) => Fire) <=> ((Smoke => Fire) | (Heat => Fire))", "Big | Dumb | (Big => Dumb)",
                "(Big & Dumb) | ~Dumb"
            };
            Assert.Equal(new[] { "valid", "neither", "neither", "valid", "valid", "valid", "neither" },
                sentences.Select(classify));
            Assert.Equal("unsatisfiable", classify("Smoke & ~Smoke"));
        }

        private static readonly string[] CLAUSAL_25 = { "A <=> (B | E)", "E => D", "C & F => ~B", "E => B", "B => F", "B => C" };
        private static readonly string[] CLAUSAL_26 = { "A <=> (C | E)", "E => D", "B & F => ~C", "E => C", "C => F", "C => B" };

        // 7-Logical-Agents/ex_15
        [Fact]
        public void Ch07Ex15ResolutionProvesNotAAndNotB()
        {
            KnowledgeBase kb = kbOf(CLAUSAL_25);
            Assert.True(resolutionEntails(kb, "~A & ~B"));
            Assert.True(ttEntails(kb, "~A & ~B"));
            Assert.False(ttEntails(kb, "~D"));
        }

        // 7-Logical-Agents/ex_16
        [Fact]
        public void Ch07Ex16ClausesAreEquivalentToTheirImplicativeForm()
        {
            for (int m = 1; m <= 4; m++)
            {
                string[] ps = Enumerable.Range(1, m).Select(i => "P" + i).ToArray();
                string clause = string.Join(" | ", ps.Select(p => "~" + p)) + " | Q";
                string implication = "(" + string.Join(" & ", ps) + ") => Q";
                Assert.True(valid(iff(S(clause), S(implication))));
                // Kowalski form, with n positive literals
                for (int n = 1; n <= 3; n++)
                {
                    string[] qs = Enumerable.Range(1, n).Select(i => "Q" + i).ToArray();
                    string general = string.Join(" | ", ps.Select(p => "~" + p)) + " | " + string.Join(" | ", qs);
                    string kowalski = "(" + string.Join(" & ", ps) + ") => (" + string.Join(" | ", qs) + ")";
                    Assert.True(valid(iff(S(general), S(kowalski))));
                }
            }
        }

        // 7-Logical-Agents/ex_17
        [Fact]
        public void Ch07Ex17OnlyOneCandidateSaysWhatThePunditsSay()
        {
            Sentence reference = S("R => (E <=> C)");
            string[] candidates = { "(R & E) <=> C", "R => (E <=> C)", "R => ((C => E) | ~E)" };
            Assert.Equal(new[] { false, true, false }, candidates.Select(c => valid(iff(S(c), reference))).ToArray());
            // the third candidate is valid, so it says nothing
            Assert.True(valid(S(candidates[2])));
        }

        private static string implicationChain(int n)
        {
            return string.Join(" & ", Enumerable.Range(1, n - 1).Select(i => "(~X" + i + " | X" + (i + 1) + ")"));
        }

        // 7-Logical-Agents/ex_18
        [Fact]
        public void Ch07Ex18ImplicationChainOfFiveHasSixSolutions()
        {
            List<PropositionSymbol> xs = symbols("X1", "X2", "X3", "X4", "X5");
            Assert.Equal(6, countModels(S(implicationChain(5)), xs));
            Assert.Equal(6, dpllCount(S(implicationChain(5)), xs));
        }

        // 7-Logical-Agents/ex_19
        [Fact]
        public void Ch07Ex19ImplicationChainOfFourHasFiveSolutions()
        {
            List<PropositionSymbol> xs = symbols("X1", "X2", "X3", "X4");
            Assert.Equal(5, countModels(S(implicationChain(4)), xs));
            Assert.Equal(5, dpllCount(S(implicationChain(4)), xs));
        }

        private static string threeClause(string[] vars, int signs)
        {
            return "(" + string.Join(" | ", vars.Select((v, i) => ((signs >> i) & 1) == 1 ? "~" + v : v)) + ")";
        }

        // 7-Logical-Agents/ex_20
        [Fact]
        public void Ch07Ex20FiveThreeClausesAreSatisfiableButAllEightSignsAreNot()
        {
            string[] abc = { "A", "B", "C" };
            // every set of five distinct clauses over A, B, C
            for (int set = 0; set < 256; set++)
            {
                if (Enumerable.Range(0, 8).Count(i => ((set >> i) & 1) == 1) != 5)
                {
                    continue;
                }
                string sentence = string.Join(" & ", Enumerable.Range(0, 8).Where(i => ((set >> i) & 1) == 1)
                    .Select(i => threeClause(abc, i)));
                Assert.True(satisfiable(S(sentence)), sentence);
            }
            // seeded sets of five clauses over four symbols
            string[] symbols4 = { "A", "B", "C", "D" };
            Random random = new Random(20);
            for (int i = 0; i < 100; i++)
            {
                List<string> clauses = new List<string>();
                for (int j = 0; j < 5; j++)
                {
                    string[] vars = symbols4.OrderBy(v => random.Next()).Take(3).ToArray();
                    clauses.Add(threeClause(vars, random.Next(8)));
                }
                Assert.True(satisfiable(S(string.Join(" & ", clauses))));
            }
            string all = string.Join(" & ", Enumerable.Range(0, 8).Select(i => threeClause(abc, i)));
            Assert.False(satisfiable(S(all)));
            Assert.True(resolutionEntails(kbOf(all), "Z & ~Z"));
        }

        // 7-Logical-Agents/ex_21
        [Fact]
        public void Ch07Ex21ResolutionDerivesGFromThe2CNF()
        {
            KnowledgeBase kb = kbOf("(A | B) & (~A | C) & (~B | D) & (~C | G) & (~D | G)");
            Assert.True(resolutionEntails(kb, "G"));
            Assert.True(ttEntails(kb, "G"));
            Assert.False(resolutionEntails(kb, "C"));
            Assert.False(ttEntails(kb, "C"));
        }

        // 7-Logical-Agents/ex_23
        [Fact]
        public void Ch07Ex23TheFoodDrinksPartySentenceIsValid()
        {
            string lhs = "(Food => Party) | (Drinks => Party)";
            string rhs = "(Food & Drinks) => Party";
            string sentence = "(" + lhs + ") => (" + rhs + ")";
            Assert.Equal("valid", classify(sentence));
            // the CNF of each side is equivalent to it, and the two are equivalent
            Assert.True(valid(iff(ConvertToCNF.apply(S(lhs)), S(lhs))));
            Assert.True(valid(iff(ConvertToCNF.apply(S(rhs)), S(rhs))));
            Assert.True(valid(iff(ConvertToCNF.apply(S(lhs)), ConvertToCNF.apply(S(rhs)))));
            Assert.True(resolutionEntails(new KnowledgeBase(), sentence));
        }

        private static Sentence dnf(Sentence s, List<PropositionSymbol> symbols, out List<List<Sentence>> terms)
        {
            terms = new List<List<Sentence>>();
            foreach (Model m in models(symbols))
            {
                if (m.isTrue(s))
                {
                    terms.Add(symbols.Select(p => m.isTrue(p) ? (Sentence)p : not(p)).ToList());
                }
            }
            return Sentence.newDisjunction(terms.Select(t => Sentence.newConjunction(t)).ToList());
        }

        // a DNF is satisfiable iff one of its terms has no complementary literals
        private static bool dnfSatisfiable(List<List<Sentence>> terms)
        {
            return terms.Any(t => !t.Any(l => l.isNotSentence() && t.Contains(l.getSimplerSentence(0))));
        }

        // 7-Logical-Agents/ex_24
        [Fact]
        public void Ch07Ex24DNFConversionAndSatisfiability()
        {
            List<PropositionSymbol> abc = symbols("A", "B", "C");
            foreach (string text in new[] { "(A => B) & (B => C) & (C => ~A)", "A <=> (B | ~C)", "(A => B) & (B => C) & (C => ~A) & A" })
            {
                Sentence s = S(text);
                Sentence d = dnf(s, abc, out List<List<Sentence>> terms);
                Assert.True(valid(iff(s, d)), text);
                Assert.Equal(satisfiable(s), dnfSatisfiable(terms));
            }
            dnf(S("(A => B) & (B => C) & (C => ~A)"), abc, out List<List<Sentence>> chain);
            Assert.True(dnfSatisfiable(chain));
            // every model of the chain has A false
            Assert.All(chain, t => Assert.Contains(not(new PropositionSymbol("A")), t));
        }

        // 7-Logical-Agents/ex_25
        [Fact]
        public void Ch07Ex25ClausalFormIsEquivalentAndDPLLFindsAModel()
        {
            clausalFormAndModel(CLAUSAL_25);
        }

        // 7-Logical-Agents/ex_26
        [Fact]
        public void Ch07Ex26ClausalFormIsEquivalentAndDPLLFindsAModel()
        {
            clausalFormAndModel(CLAUSAL_26);
        }

        private static void clausalFormAndModel(string[] sentences)
        {
            Sentence conjunction = Sentence.newConjunction(sentences.Select(S).ToList());
            Assert.True(valid(iff(ConvertToCNF.apply(conjunction), conjunction)));
            Model model = new DPLL().solve(ConvertToConjunctionOfClauses.apply(conjunction).getClauses());
            Assert.NotNull(model);
            // any completion of the model satisfies every sentence
            Dictionary<PropositionSymbol, bool> values = new Dictionary<PropositionSymbol, bool>();
            foreach (PropositionSymbol p in SymbolCollector.getSymbolsFrom(conjunction))
            {
                values[p] = model.getValue(p) ?? false;
            }
            Model complete = new Model(values);
            foreach (string s in sentences)
            {
                Assert.True(complete.isTrue(S(s)), s);
            }
        }

        private static List<List<string>> subsets(List<string> items, int size)
        {
            List<List<string>> result = new List<List<string>>();
            if (size == 0)
            {
                result.Add(new List<string>());
                return result;
            }
            for (int i = 0; i <= items.Count - size; i++)
            {
                foreach (List<string> rest in subsets(items.Skip(i + 1).ToList(), size - 1))
                {
                    rest.Insert(0, items[i]);
                    result.Add(rest);
                }
            }
            return result;
        }

        // exactly k of the variables are true, in CNF: no k + 1 of them are all
        // true and no n - k + 1 of them are all false
        private static Sentence exactly(int k, List<string> vars)
        {
            List<Sentence> clauses = new List<Sentence>();
            foreach (List<string> s in subsets(vars, k + 1))
            {
                clauses.Add(S(string.Join(" | ", s.Select(v => "~" + v))));
            }
            foreach (List<string> s in subsets(vars, vars.Count - k + 1))
            {
                clauses.Add(S(string.Join(" | ", s)));
            }
            return Sentence.newConjunction(clauses);
        }

        private static int binomial(int n, int k)
        {
            int result = 1;
            for (int i = 1; i <= k; i++)
            {
                result = result * (n - k + i) / i;
            }
            return result;
        }

        // 7-Logical-Agents/ex_28
        [Fact]
        public void Ch07Ex28KOfNEncodingAndAMinesweeperProof()
        {
            List<string> neighbours = new List<string> { "X1", "X2", "X3", "X4", "X5" };
            for (int k = 0; k <= neighbours.Count; k++)
            {
                Assert.Equal(binomial(5, k), countModels(exactly(k, neighbours), symbols(neighbours.ToArray())));
            }
            // a 1 x 5 board: [1] and [3] probed, each showing 1
            Sentence kb = Sentence.newConjunction(S("~X1"), S("~X3"),
                exactly(1, new List<string> { "X2" }), exactly(1, new List<string> { "X2", "X4" }));
            // [4] is safe and [2] is a mine, while [5] is unknown
            Assert.False(satisfiable(new ComplexSentence(kb, Connective.AND, S("X4"))));
            Assert.False(satisfiable(new ComplexSentence(kb, Connective.AND, S("~X2"))));
            Assert.True(satisfiable(new ComplexSentence(kb, Connective.AND, S("X5"))));
            Assert.True(satisfiable(new ComplexSentence(kb, Connective.AND, S("~X5"))));
        }

        private static string randomKCNF(Random random, int k, int n, int m)
        {
            List<string> clauses = new List<string>();
            for (int j = 0; j < m; j++)
            {
                IEnumerable<int> vars = Enumerable.Range(1, n).OrderBy(v => random.Next()).Take(k);
                clauses.Add("(" + string.Join(" | ", vars.Select(v => (random.Next(2) == 0 ? "~" : "") + "V" + v)) + ")");
            }
            return string.Join(" & ", clauses);
        }

        // 7-Logical-Agents/ex_27
        [Fact]
        public void Ch07Ex27FourCNFIsSatisfiableAtLeastAsOftenAsThreeCNF()
        {
            Random random = new Random(27);
            foreach (int n in new[] { 4, 6, 8 })
            {
                int sat3 = 0;
                int sat4 = 0;
                for (int i = 0; i < 30; i++)
                {
                    if (satisfiable(S(randomKCNF(random, 3, n, n))))
                    {
                        sat3++;
                    }
                    if (satisfiable(S(randomKCNF(random, 4, n, n))))
                    {
                        sat4++;
                    }
                }
                Assert.True(sat4 >= sat3, "n = " + n);
            }
        }

        // 7-Logical-Agents/ex_30
        [Fact]
        public void Ch07Ex30ForwardChainingAndDPLLProveQ()
        {
            string[] horn = { "P => Q", "L & M => P", "B & L => M", "A & P => L", "A & B => L", "A", "B" };
            Assert.True(new PLFCEntails().isEntailed(kbOf(horn), new PropositionSymbol("Q")));
            Sentence kbAndNotQ = new ComplexSentence(kbOf(horn).asSentence(), Connective.AND, S("~Q"));
            Assert.False(satisfiable(kbAndNotQ));
            Assert.True(dpllEntails(kbOf(horn), "Q"));
            // without B the query fails for both
            string[] withoutB = horn.Where(s => s != "B").ToArray();
            Assert.False(new PLFCEntails().isEntailed(kbOf(withoutB), new PropositionSymbol("Q")));
            Assert.False(dpllEntails(kbOf(withoutB), "Q"));
        }

        // 7-Logical-Agents/ex_33
        [Fact]
        public void Ch07Ex33DoingANothingKeepsTheState()
        {
            KnowledgeBase kb = kbOf("S1 <=> (S0 & A0) | (~S0 & B0)", "A0 | B0", "~(A0 & B0)", "~S0", "A0");
            Assert.True(resolutionEntails(kb, "~S1"));
            Assert.True(ttEntails(kb, "~S1"));
            // while b flips the state
            KnowledgeBase flip = kbOf("S1 <=> (S0 & A0) | (~S0 & B0)", "A0 | B0", "~(A0 & B0)", "~S0", "B0");
            Assert.True(resolutionEntails(flip, "S1"));
        }
            /** What the whole history of percepts entails: the literals of every perceived square. */
        private static Dictionary<(char, int, int), bool> fullKB(OneCNFWumpusAgent agent)
        {
            Dictionary<(char, int, int), bool> literals = new Dictionary<(char, int, int), bool>();
            foreach (KeyValuePair<(int, int), (bool, bool)> o in agent.getObservations())
            {
                (int x, int y) = o.Key;
                literals[('B', x, y)] = o.Value.Item1;
                literals[('S', x, y)] = o.Value.Item2;
                literals[('P', x, y)] = false;
                literals[('W', x, y)] = false;
            }
            return WumpusBeliefs.entailedLiterals(4, literals);
        }

        private static (int, int) squareOf(WumpusEnvironment env, OneCNFWumpusAgent agent)
        {
            Room room = env.getAgentPosition(agent).getRoom();
            return (room.getX(), room.getY());
        }

        private static bool isTrue(Dictionary<(char, int, int), bool> literals, char kind, (int, int) square)
        {
            return literals.TryGetValue((kind, square.Item1, square.Item2), out bool v) && v;
        }

        // 7-Logical-Agents/ex_35
        [Fact]
        public void Ch07Ex35HybridAgentWithAOneCnfBeliefState()
        {
            // the world of Figure 7.2: [2,1] is breezy, [1,2] is not, so only the full KB knows P(3,1)
            Dictionary<bool, Dictionary<(char, int, int), bool>> beliefs =
                new Dictionary<bool, Dictionary<(char, int, int), bool>>();
            foreach (bool extra in new[] { false, true })
            {
                WumpusCave cave = new WumpusCave(4, 4);
                cave.setWumpus(new Room(1, 3));
                cave.setGold(new Room(2, 3));
                foreach (Room pit in new[] { new Room(3, 1), new Room(3, 3), new Room(4, 4) })
                {
                    cave.setPit(pit, true);
                }
                OneCNFWumpusAgent agent = new OneCNFWumpusAgent(4, extra);
                WumpusEnvironment env = new WumpusEnvironment(cave);
                env.addAgent(agent);
                HashSet<(int, int)> firstSquares = new HashSet<(int, int)> { (1, 1), (2, 1), (1, 2) };
                for (int step = 0; step < 50 && !agent.getObservations().Keys.ToHashSet().SetEquals(firstSquares); step++)
                {
                    env.step();
                }
                Assert.True(agent.getObservations().Keys.ToHashSet().SetEquals(firstSquares));
                beliefs[extra] = agent.getBelief();
                Assert.True(isTrue(fullKB(agent), 'P', (3, 1)));
                Assert.True(isTrue(fullKB(agent), 'W', (1, 3)));
            }
            Assert.False(beliefs[false].ContainsKey(('P', 3, 1)));
            Assert.True(isTrue(beliefs[false], 'W', (1, 3)));
            Assert.True(isTrue(beliefs[true], 'P', (3, 1)));
            // on random caves the 1-CNF belief state is sound, and with B and S it is complete
            Dictionary<bool, int> unsafeEntries = new Dictionary<bool, int> { [false] = 0, [true] = 0 };
            for (int seed = 0; seed < 120; seed++)
            {
                foreach (bool extra in new[] { false, true })
                {
                    OneCNFWumpusAgent agent = new OneCNFWumpusAgent(4, extra);
                    WumpusEnvironment env = new WumpusEnvironment(WumpusCave.random(4, 0.2, new Random(seed)));
                    env.addAgent(agent);
                    for (int step = 0; step < 200 && !env.isDone(); step++)
                    {
                        Dictionary<(char, int, int), bool> known = fullKB(agent);
                        (int, int) before = squareOf(env, agent);
                        env.step();
                        (int, int) square = squareOf(env, agent);
                        if (!square.Equals(before) && (isTrue(known, 'P', square) || isTrue(known, 'W', square)))
                        {
                            unsafeEntries[extra]++;
                        }
                        if (!agent.isAlive())
                        {
                            continue;
                        }
                        Assert.Equal(square, agent.getLocation());
                        Dictionary<(char, int, int), bool> full = fullKB(agent);
                        Dictionary<(char, int, int), bool> belief = agent.getBelief()
                            .Where(l => l.Key.Item1 == 'P' || l.Key.Item1 == 'W')
                            .ToDictionary(l => l.Key, l => l.Value);
                        Assert.All(belief, l => Assert.True(full.TryGetValue(l.Key, out bool v) && v == l.Value));
                        if (extra)
                        {
                            Assert.Equal(full.Count, belief.Count);
                        }
                    }
                }
            }
            // only the agent without the extra symbols walks into squares the full KB proves unsafe
            Assert.Equal(0, unsafeEntries[true]);
            Assert.True(unsafeEntries[false] > 0);
        }
    }
}
