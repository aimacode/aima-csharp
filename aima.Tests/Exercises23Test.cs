using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.nlp.data.grammars;
using aima.core.nlp.parsing;
using aima.core.nlp.text;
using aima.core.util;
using Xunit;
using ArbitraryTokenDomain = aima.core.probability.domain.ArbitraryTokenDomain;
using AssignmentProposition = aima.core.probability.proposition.AssignmentProposition;
using HMM = aima.core.probability.hmm.impl.HMM;
using RandVar = aima.core.probability.util.RandVar;
using Viterbi = aima.core.probability.hmm.exact.Viterbi;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 23 (3rd edition), Natural Language
     * for Communication.
     *
     * @author Donato Meoli
     */
    public class Exercises23Test
    {
        // the number of parse trees of words[i..j) as the category, by
        // enumeration of the derivations (the grammars have no unary cycles)
        private static long Count(Grammar g, string category, List<string> words, int i, int j,
            Dictionary<(string, int, int), long> memo)
        {
            if (memo.TryGetValue((category, i, j), out long known))
            {
                return known;
            }
            long count = j == i + 1 && g.isa(words[i], category) ? 1 : 0;
            foreach (List<string> rhs in g.rewritesFor(category))
            {
                count += Split(g, rhs, 0, words, i, j, memo);
            }
            memo[(category, i, j)] = count;
            return count;
        }

        // the number of ways the symbols rhs[k..] derive words[i..j), each
        // symbol at least one word
        private static long Split(Grammar g, List<string> rhs, int k, List<string> words, int i, int j,
            Dictionary<(string, int, int), long> memo)
        {
            int rest = rhs.Count - k - 1;
            if (rest == 0)
            {
                return i < j ? Count(g, rhs[k], words, i, j, memo) : 0;
            }
            long count = 0;
            for (int m = i + 1; m <= j - rest; m++)
            {
                long first = Count(g, rhs[k], words, i, m, memo);
                if (first > 0)
                {
                    count += first * Split(g, rhs, k + 1, words, m, j, memo);
                }
            }
            return count;
        }

        private static long Count(Grammar g, string sentence)
        {
            List<string> words = sentence.Split(' ').ToList();
            return Count(g, "S", words, 0, words.Count, new Dictionary<(string, int, int), long>());
        }

        // the words at the leaves of a parse
        private static List<string> Yield(Chart.Edge edge)
        {
            List<string> words = new List<string>();
            foreach (object f in edge.found)
            {
                if (f is Chart.Edge e)
                {
                    words.AddRange(Yield(e));
                }
                else
                {
                    words.Add((((string, string))f).Item2);
                }
            }
            return words;
        }

        private static void AssertParses(Grammar g, string sentence)
        {
            List<Chart.Edge> parses = new Chart(g).parses(sentence);
            Assert.Equal(Count(g, sentence), parses.Count);
            Assert.Equal(parses.Count, parses.Distinct().Count());
            foreach (Chart.Edge parse in parses)
            {
                Assert.Equal(sentence, string.Join(" ", Yield(parse)));
            }
        }

        // 23-Natural-Language-For-Communication/ex_7
        [Fact]
        public void Ch23Ex7WhichGrammarsGenerateTheSentence()
        {
            (string, string)[] lexicon =
            {
                ("Pronoun", "someone"), ("Verb", "walked"), ("Adv", "slowly"), ("Prep", "to"), ("Article", "the"),
                ("Noun", "supermarket")
            };
            Grammar A = new Grammar("A", new[]
            {
                ("S", "NP VP"), ("NP", "Pronoun | Article Noun | Noun"), ("VP", "VP PP | VP Adv Adv | Verb"), ("PP", "Prep NP")
            }, lexicon);
            Grammar B = new Grammar("B", new[]
            {
                ("S", "NP VP"), ("NP", "Pronoun | Noun | Article NP"), ("VP", "Verb Vmod"), ("Vmod", "Adv Vmod | Adv"),
                ("Adv", "PP"), ("PP", "Prep NP")
            }, lexicon);
            Grammar C = new Grammar("C", new[]
            {
                ("S", "NP VP"), ("NP", "Pronoun | Article NP | Noun"), ("VP", "Verb Adv"), ("Adv", "Adv Adv | PP"),
                ("PP", "Prep NP")
            }, lexicon);
            string sentence = "someone walked slowly to the supermarket";
            foreach (Grammar g in new[] { A, B, C })
            {
                AssertParses(g, sentence);
            }
            // a single adverb cannot follow the verb in A
            Assert.Equal(0, Count(A, sentence));
            Assert.Equal(1, Count(B, sentence));
            Assert.Equal(1, Count(C, sentence));
            // as in the community answer: the six example sentences of each grammar (three
            // English, three not) with the extended lexicon
            (string, string)[] extended =
            {
                ("Pronoun", "someone | she"), ("Verb", "walked | slept | ran"), ("Adv", "slowly | soundly | very | quickly | quietly"),
                ("Prep", "to | in | after"), ("Article", "the | a"), ("Noun", "supermarket | dog | dogs | park | station | cat | dinner | garden")
            };
            var examples = new Dictionary<string, string[]>
            {
                ["A"] = new[] { "the dog slept in the park", "she ran very quickly to the station", "the cat slept very soundly after dinner",
                    "dog slept in park after the dinner", "she slept soundly very in the park", "a dogs slept in the garden" },
                ["B"] = new[] { "the dog ran quickly after the cat", "she slept soundly in the garden", "a cat walked in the park after dinner",
                    "the the dog slept in the park", "dog ran quickly to the station", "she slept quickly soundly slowly in the park" },
                ["C"] = new[] { "a cat slept quietly in the garden", "someone walked to the station after dinner",
                    "she ran to the park very quickly", "a the dog slept in the park", "she ran to the station quickly quickly",
                    "a dogs ran quickly to the station" }
            };
            var rules = new Dictionary<string, (string, string)[]>
            {
                ["A"] = new[] { ("S", "NP VP"), ("NP", "Pronoun | Article Noun | Noun"), ("VP", "VP PP | VP Adv Adv | Verb"), ("PP", "Prep NP") },
                ["B"] = new[] { ("S", "NP VP"), ("NP", "Pronoun | Noun | Article NP"), ("VP", "Verb Vmod"), ("Vmod", "Adv Vmod | Adv"),
                    ("Adv", "PP"), ("PP", "Prep NP") },
                ["C"] = new[] { ("S", "NP VP"), ("NP", "Pronoun | Article NP | Noun"), ("VP", "Verb Adv"), ("Adv", "Adv Adv | PP"),
                    ("PP", "Prep NP") }
            };
            foreach (var entry in examples)
            {
                Chart chart = new Chart(new Grammar(entry.Key, rules[entry.Key], extended));
                Assert.All(entry.Value, s => Assert.True(s.Split(' ').Length >= 6 && chart.parses(s).Count > 0, s));
            }
            Assert.Empty(new Chart(new Grammar("B", rules["B"], extended)).parses("she slept"));
        }

        // 23-Natural-Language-For-Communication/ex_11
        [Fact]
        public void Ch23Ex11AllTheParsesOfAnAmbiguousSentence()
        {
            Grammar g = new Grammar("Toy", new[]
            {
                ("S", "NP VP"), ("NP", "Noun | NP And NP | NP PP"), ("VP", "Verb | VP And VP | VP PP"), ("PP", "Prep NP")
            }, new[]
            {
                ("Noun", "Sally | pools | streams | swims"), ("Prep", "in"), ("Verb", "pools | streams | swims"), ("And", "and")
            });
            string sentence = "Sally swims in streams and pools";
            AssertParses(g, sentence);
            Assert.True(Count(g, sentence) > 1);
            // as in the community answer: two trees, and 22 entries of CYK on the CNF of the grammar
            Assert.Equal(2, Count(g, sentence));
            Grammar cnf = ChomskyNormalForm.toCNF(g);
            ProbCNFGrammar asPcfg = new ProbCNFGrammar();
            foreach ((string X, string Y, string Z) in cnf.cnfRules())
            {
                asPcfg.addGrammarRule(X, Y, Z, 1.0);
            }
            foreach (string category in cnf.getLexicalCategories())
            {
                foreach (string word in cnf.wordsOf(category))
                {
                    asPcfg.addLexicalRule(category, word, 1.0);
                }
            }
            new CYK().cykParse(sentence.Split(' ').ToList(), asPcfg, out Dictionary<(string, int, int), double> P);
            Assert.Equal(22, P.Count(e => e.Value > 0));
        }

        // 23-Natural-Language-For-Communication/ex_13
        [Fact]
        public void Ch23Ex13CYKChoosesTheMoreProbableParse()
        {
            // the PCFG in Chomsky normal form: the unary NP rules folded into
            // the lexical ones
            ProbCNFGrammar g = new ProbCNFGrammar()
                .addGrammarRule("S", "NP", "VP", 1.0)
                .addGrammarRule("VP", "Verb", "NP", 0.8)
                .addGrammarRule("VP", "Modal", "Verb", 0.2)
                .addLexicalRule("NP", "can", 0.6 * 0.1)
                .addLexicalRule("NP", "fish", 0.6 * 0.3)
                .addLexicalRule("NP", "I", 0.4 * 0.4)
                .addLexicalRule("Verb", "can", 0.01)
                .addLexicalRule("Verb", "fish", 0.1)
                .addLexicalRule("Modal", "can", 0.3);
            // I (can fish), with can a modal, and I can (fish), with can a verb
            double modal = 1.0 * (0.4 * 0.4) * (0.2 * 0.3 * 0.1);
            double verb = 1.0 * (0.4 * 0.4) * (0.8 * 0.01 * (0.6 * 0.3));
            Dictionary<(string, int, int), Tree> T = new CYK().cykParse(new List<string> { "I", "can", "fish" }, g,
                out Dictionary<(string, int, int), double> P);
            Assert.Equal(Math.Max(modal, verb), P[("S", 1, 3)], 15);
            Assert.Equal("(S (NP I) (VP (Modal can) (Verb fish)))", T[("S", 1, 3)].ToString());
            // the conditional probability of the parse given the sentence
            Assert.True(modal / (modal + verb) > 0.5);
            // as in the community answer: the two priors, their sum, and the posteriors
            ProbCNFGrammar withoutModal = new ProbCNFGrammar()
                .addGrammarRule("S", "NP", "VP", 1.0)
                .addGrammarRule("VP", "Verb", "NP", 0.8)
                .addLexicalRule("NP", "can", 0.6 * 0.1)
                .addLexicalRule("NP", "fish", 0.6 * 0.3)
                .addLexicalRule("NP", "I", 0.4 * 0.4)
                .addLexicalRule("Verb", "can", 0.01)
                .addLexicalRule("Verb", "fish", 0.1);
            new CYK().cykParse(new List<string> { "I", "can", "fish" }, withoutModal, out Dictionary<(string, int, int), double> Q);
            double modalTree = P[("S", 1, 3)], verbTree = Q[("S", 1, 3)];
            Assert.Equal(0.00096, modalTree, 15);
            Assert.Equal(0.0002304, verbTree, 15);
            Assert.Equal(0.0011904, modalTree + verbTree, 15);
            Assert.Equal((0.806, 0.194), (Math.Round(modalTree / (modalTree + verbTree), 3), Math.Round(verbTree / (modalTree + verbTree), 3)));
        }

        // all the strings over {a, b} of length 1 to n
        private static List<string> Strings(int n)
        {
            List<string> all = new List<string>();
            List<string> current = new List<string> { "" };
            for (int length = 1; length <= n; length++)
            {
                current = current.SelectMany(s => new[] { s + "a", s + "b" }).ToList();
                all.AddRange(current);
            }
            return all;
        }

        // 23-Natural-Language-For-Communication/ex_6
        [Fact]
        public void Ch23Ex6GrammarsOfFormalLanguages()
        {
            (string, string)[] lexicon = { ("A", "a"), ("B", "b") };
            Chart anbn = new Chart(new Grammar("anbn", new[] { ("S", "A S B | A B") }, lexicon));
            Chart palindromes = new Chart(new Grammar("palindromes", new[] { ("S", "A S A | B S B | A A | B B") }, lexicon));
            foreach (string s in Strings(8))
            {
                string words = string.Join(" ", s.ToCharArray());
                int n = s.Length / 2;
                bool isAnBn = s.Length % 2 == 0 && s == new string('a', n) + new string('b', n);
                bool isPalindrome = s.Length % 2 == 0 && s == new string(s.Reverse().ToArray());
                Assert.True(isAnBn == (anbn.parses(words).Count > 0), s);
                Assert.True(isPalindrome == (palindromes.parses(words).Count > 0), s);
            }
            // as in the community answer: the noncontracting grammar for ww, with shadows A, B,
            // end markers AE, BE and hatted letters ah, bh, generates exactly the 30 strings ww
            // up to length 8
            var rewrites = new List<(string[], string[])>
            {
                (new[] { "S" }, new[] { "a", "A", "S" }), (new[] { "S" }, new[] { "b", "B", "S" }), (new[] { "S" }, new[] { "a", "AE" }),
                (new[] { "S" }, new[] { "b", "BE" }), (new[] { "AE" }, new[] { "ah" }), (new[] { "BE" }, new[] { "bh" }),
                (new[] { "ah" }, new[] { "a" }), (new[] { "bh" }, new[] { "b" })
            };
            foreach (string X in new[] { "A", "B" })
            {
                foreach (string y in new[] { "a", "b" })
                {
                    rewrites.Add((new[] { X, y }, new[] { y, X }));
                    rewrites.Add((new[] { X, y + "h" }, new[] { X.ToLower() + "h", y }));
                }
            }
            Assert.All(rewrites, r => Assert.True(r.Item2.Length >= r.Item1.Length));
            var seen = new HashSet<string> { "S" };
            var frontier = new Stack<List<string>>();
            frontier.Push(new List<string> { "S" });
            var generated = new HashSet<string>();
            while (frontier.Count > 0)
            {
                List<string> form = frontier.Pop();
                if (form.All(x => x == "a" || x == "b"))
                {
                    generated.Add(string.Concat(form));
                    continue;
                }
                foreach (var (lhs, rhs) in rewrites)
                {
                    for (int i = 0; i + lhs.Length <= form.Count; i++)
                    {
                        if (form.Skip(i).Take(lhs.Length).SequenceEqual(lhs))
                        {
                            List<string> next = form.Take(i).Concat(rhs).Concat(form.Skip(i + lhs.Length)).ToList();
                            if (next.Count <= 8 && seen.Add(string.Join(" ", next)))
                            {
                                frontier.Push(next);
                            }
                        }
                    }
                }
            }
            var ww = new HashSet<string>(Enumerable.Range(1, 4).SelectMany(n => Enumerable.Range(0, 1 << n)
                .Select(m => string.Concat(Enumerable.Range(0, n).Select(i => (m >> i & 1) == 0 ? "a" : "b")))).Select(w => w + w));
            Assert.True(generated.SetEquals(ww));
            Assert.Equal(30, generated.Count);
        }

        // the probability that the start symbol generates the words, for a
        // PCFG given as lhs -> [(rhs, p)], by the inside algorithm extended
        // to rules of any length, empty ones included (the grammars have no
        // cycle of nullable symbols); the symbols without rules are words
        private static double InsideProbability(Dictionary<string, List<(List<string> rhs, double p)>> rules,
            string start, List<string> words)
        {
            HashSet<string> nullable = new HashSet<string>();
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (KeyValuePair<string, List<(List<string> rhs, double p)>> r in rules)
                {
                    if (!nullable.Contains(r.Key) && r.Value.Any(alt => alt.rhs.All(nullable.Contains)))
                    {
                        nullable.Add(r.Key);
                        changed = true;
                    }
                }
            }
            Dictionary<(string, int, int), double> memo = new Dictionary<(string, int, int), double>();
            Func<string, int, int, double> inside = null;
            Func<List<string>, int, int, int, double> sequence = null;
            inside = (symbol, i, j) =>
            {
                if (!rules.ContainsKey(symbol))
                {
                    return j == i + 1 && words[i] == symbol ? 1.0 : 0.0;
                }
                if (!memo.TryGetValue((symbol, i, j), out double p))
                {
                    p = rules[symbol].Sum(alt => alt.p * sequence(alt.rhs, 0, i, j));
                    memo[(symbol, i, j)] = p;
                }
                return p;
            };
            // the probability that rhs[k..] generates words[i..j)
            sequence = (rhs, k, i, j) =>
            {
                if (k == rhs.Count)
                {
                    return i == j ? 1.0 : 0.0;
                }
                double total = 0;
                for (int m = i; m <= j; m++)
                {
                    if (m == i && !nullable.Contains(rhs[k]))
                    {
                        continue;
                    }
                    if (m == j && !rhs.Skip(k + 1).All(nullable.Contains))
                    {
                        continue;
                    }
                    double first = inside(rhs[k], i, m);
                    if (first > 0)
                    {
                        total += first * sequence(rhs, k + 1, m, j);
                    }
                }
                return total;
            };
            return inside(start, 0, words.Count);
        }

        // a grammar from lines "p: X -> Y Z", a lexical rule when the right
        // side is a single lowercase word, with the probability of each rule
        // "X -> Y Z" and the rules for the inside algorithm
        private static Grammar Pcfg(string[] lines, out Dictionary<string, double> P,
            out Dictionary<string, List<(List<string> rhs, double p)>> rules)
        {
            P = new Dictionary<string, double>();
            rules = new Dictionary<string, List<(List<string>, double)>>();
            List<(string lhs, string rhs)> syntax = new List<(string, string)>();
            List<(string lhs, string word)> lexicon = new List<(string, string)>();
            foreach (string line in lines)
            {
                string[] parts = line.Split(": ");
                string[] rule = parts[1].Split("->");
                string lhs = rule[0].Trim();
                List<string> rhs = rule[1].Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                double p = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                P[lhs + " -> " + string.Join(" ", rhs)] = p;
                if (!rules.ContainsKey(lhs))
                {
                    rules[lhs] = new List<(List<string>, double)>();
                }
                rules[lhs].Add((rhs, p));
                if (rhs.Count == 1 && char.IsLower(rhs[0][0]))
                {
                    lexicon.Add((lhs, rhs[0]));
                }
                else
                {
                    syntax.Add((lhs, string.Join(" ", rhs)));
                }
            }
            // the alternatives of a category joined by |
            return new Grammar("pcfg",
                syntax.GroupBy(r => r.lhs).Select(g => (g.Key, string.Join(" | ", g.Select(r => r.rhs)))).ToArray(),
                lexicon.GroupBy(r => r.lhs).Select(g => (g.Key, string.Join(" | ", g.Select(r => r.word)))).ToArray());
        }

        // the probability of the parse tree of a chart edge: the product of
        // its rule and word probabilities
        private static double TreeProbability(Chart.Edge edge, Dictionary<string, double> P)
        {
            double p = P[edge.lhs + " -> " + string.Join(" ", edge.found.Select(f => f is Chart.Edge e ? e.lhs
                : (((string, string))f).Item1))];
            foreach (object f in edge.found)
            {
                if (f is Chart.Edge e)
                {
                    p *= TreeProbability(e, P);
                }
                else
                {
                    (string category, string word) = ((string, string))f;
                    p *= P[category + " -> " + word];
                }
            }
            return p;
        }

        // 23-Natural-Language-For-Communication/ex_2
        [Fact]
        public void Ch23Ex2AnHmmAsAProbabilisticGrammar()
        {
            string[] S = { "A", "B" }, W = { "x", "y" };
            Dictionary<string, double> prior = new Dictionary<string, double> { ["A"] = 0.6, ["B"] = 0.4 };
            Dictionary<(string, string), double> T = new Dictionary<(string, string), double>
            {
                [("A", "A")] = 0.7, [("A", "B")] = 0.3, [("B", "A")] = 0.2, [("B", "B")] = 0.8
            };
            Dictionary<(string, string), double> O = new Dictionary<(string, string), double>
            {
                [("A", "x")] = 0.9, [("A", "y")] = 0.1, [("B", "x")] = 0.3, [("B", "y")] = 0.7
            };
            // S -> N_s with the prior of s; N_s -> w N_t emits w in s and
            // moves to t; N_s -> w emits the last word
            Dictionary<string, List<(List<string> rhs, double p)>> rules =
                new Dictionary<string, List<(List<string>, double)>>
                {
                    ["S"] = S.Select(s => (new List<string> { "N_" + s }, prior[s])).ToList()
                };
            foreach (string s in S)
            {
                rules["N_" + s] = W.SelectMany(w => S.Select(t => (new List<string> { w, "N_" + t }, O[(s, w)] * T[(s, t)])))
                    .Concat(W.Select(w => (new List<string> { w }, O[(s, w)]))).ToList();
            }
            List<List<string>> sentences = new List<List<string>> { new List<string>() };
            for (int length = 1; length <= 4; length++)
            {
                sentences = sentences.SelectMany(x => W.Select(w => x.Append(w).ToList())).ToList();
                foreach (List<string> sentence in sentences)
                {
                    // the forward algorithm of the HMM
                    double[] f = S.Select(s => prior[s] * O[(s, sentence[0])]).ToArray();
                    foreach (string w in sentence.Skip(1))
                    {
                        f = S.Select(t => S.Select((s, i) => f[i] * T[(s, t)]).Sum() * O[(t, w)]).ToArray();
                    }
                    Assert.Equal(f.Sum(), InsideProbability(rules, "S", sentence), 12);
                }
            }
        }

        // 23-Natural-Language-For-Communication/ex_3
        [Fact]
        public void Ch23Ex3TheVerbPhraseGrammar()
        {
            Grammar g = Pcfg(new[]
            {
                "0.1: VP -> Verb", "0.2: VP -> Copula Adjective", "0.5: VP -> Verb The Noun", "0.2: VP -> VP Adverb",
                "1: The -> the", "0.5: Verb -> is", "0.5: Verb -> shoots", "0.8: Copula -> is", "0.2: Copula -> seems",
                "0.5: Adjective -> unwell", "0.5: Adjective -> well", "0.5: Adverb -> well", "0.5: Adverb -> badly",
                "0.6: Noun -> duck", "0.4: Noun -> well"
            }, out Dictionary<string, double> P, out Dictionary<string, List<(List<string> rhs, double p)>> rules);
            Chart chart = new Chart(g);
            foreach ((string phrase, bool isVP) in new[]
            {
                ("shoots the duck well well well", true), ("seems the well well", false),
                ("shoots the unwell well badly", false)
            })
            {
                Assert.Equal(isVP, chart.parses(phrase, "VP").Count > 0);
                Assert.Equal(isVP, InsideProbability(rules, "VP", phrase.Split(' ').ToList()) > 0);
            }
            List<Chart.Edge> parses = chart.parses("is well well", "VP");
            Assert.Equal(2, parses.Count);
            Assert.All(parses, e => Assert.Equal("is well well", string.Join(" ", Yield(e))));
            double expected = 0.2 * 0.2 * 0.1 * 0.5 * 0.5 * 0.5 + 0.2 * 0.2 * 0.8 * 0.5 * 0.5;
            Assert.Equal(expected, parses.Sum(e => TreeProbability(e, P)), 15);
            Assert.Equal(expected, InsideProbability(rules, "VP", new List<string> { "is", "well", "well" }), 15);
            // as in the community answer
            Assert.Equal(1.5e-4, InsideProbability(rules, "VP", "shoots the duck well well well".Split(' ').ToList()), 15);
            Assert.Equal(0.0085, expected, 15);
            // the probability of a VP of exactly n words, by dynamic programming on the
            // lengths (the grammar has no empty rule), against the sum over the strings
            var memo = new Dictionary<(string, int), double>();
            double Length(string symbol, int n)
            {
                if (!rules.ContainsKey(symbol))
                {
                    return n == 1 ? 1 : 0;
                }
                if (!memo.TryGetValue((symbol, n), out double p))
                {
                    p = rules[symbol].Sum(alt => alt.p * Sequence(alt.rhs, 0, n));
                    memo[(symbol, n)] = p;
                }
                return p;
            }
            double Sequence(List<string> rhs, int k, int n)
            {
                if (k == rhs.Count)
                {
                    return n == 0 ? 1 : 0;
                }
                double total = 0;
                for (int m = 1; m <= n - (rhs.Count - k - 1); m++)
                {
                    total += Length(rhs[k], m) * Sequence(rhs, k + 1, n - m);
                }
                return total;
            }
            List<string> vocabulary = rules.Values.SelectMany(alts => alts.SelectMany(alt => alt.rhs)).Where(s => !rules.ContainsKey(s))
                .Distinct().ToList();
            List<List<string>> strings = new List<List<string>> { new List<string>() };
            for (int n = 1; n <= 3; n++)
            {
                strings = strings.SelectMany(s => vocabulary.Select(w => new List<string>(s) { w })).ToList();
                Assert.Equal(strings.Sum(s => InsideProbability(rules, "VP", s)), Length("VP", n), 12);
            }
            Assert.Equal(new[] { 0.1, 0.22, 0.544 }, new[] { 1, 2, 3 }.Select(n => Math.Round(Length("VP", n), 6)));
            Assert.Equal(0.544 * Math.Pow(0.2, 7), Length("VP", 10), 15);
        }

        // 23-Natural-Language-For-Communication/ex_4
        [Fact]
        public void Ch23Ex4TheNounPhraseGrammarWithAnEmptyRule()
        {
            Grammar g = Pcfg(new[]
            {
                "0.6: NP -> Det AdjString Noun", "0.4: NP -> Det NounNounCompound", "0.5: AdjString -> Adj AdjString",
                "0.5: AdjString -> ", "1: NounNounCompound -> Noun Noun", "0.8: Det -> the", "0.2: Det -> a",
                "0.5: Adj -> small", "0.5: Adj -> green", "0.6: Noun -> village", "0.4: Noun -> green"
            }, out Dictionary<string, double> P, out Dictionary<string, List<(List<string> rhs, double p)>> rules);
            Chart chart = new Chart(g);
            foreach ((string phrase, bool isNP) in new[]
            {
                ("a small green village", true), ("a green green green", true), ("a small village green", false)
            })
            {
                Assert.Equal(isNP, chart.parses(phrase, "NP").Count > 0);
                Assert.Equal(isNP, InsideProbability(rules, "NP", phrase.Split(' ').ToList()) > 0);
            }
            List<Chart.Edge> parses = chart.parses("the green green", "NP");
            Assert.Equal(2, parses.Count);
            Assert.All(parses, e => Assert.Equal("the green green", string.Join(" ", Yield(e))));
            double expected = 0.6 * 0.8 * (0.5 * 0.5 * 0.5) * 0.4 + 0.4 * 0.8 * 1 * 0.4 * 0.4;
            Assert.Equal(expected, parses.Sum(e => TreeProbability(e, P)), 15);
            Assert.Equal(expected, InsideProbability(rules, "NP", new List<string> { "the", "green", "green" }), 15);
            // as in the community answer
            Assert.Equal(0.00225, InsideProbability(rules, "NP", "a small green village".Split(' ').ToList()), 15);
            Assert.Equal(0.0015, InsideProbability(rules, "NP", "a green green green".Split(' ').ToList()), 15);
            Assert.Equal(0.024, 0.6 * 0.8 * (0.5 * 0.5 * 0.5) * 0.4, 15);
            Assert.Equal(0.0512, 0.4 * 0.8 * 1 * 0.4 * 0.4, 15);
            Assert.Equal(0.0752, expected, 15);
            // the empty AdjString also completes a second rule that expects it
            // at the same position
            Grammar two = new Grammar("two", new[]
            {
                ("NP", "Det AdjString Noun | Det AdjString Noun Noun"), ("AdjString", "Adj AdjString | ")
            }, new[] { ("Det", "the"), ("Adj", "small"), ("Noun", "village | green") });
            Assert.Single(new Chart(two).parses("the village green", "NP"));
            Assert.Single(new Chart(two).parses("the small village green", "NP"));
        }

        // 23-Natural-Language-For-Communication/ex_12
        [Fact]
        public void Ch23Ex12SubjectVerbAgreement()
        {
            // the first-person and third-person forms as separate categories
            Grammar g = new Grammar("agreement", new[]
            {
                ("S", "NP1 VP1 | NP3 VP3"), ("VP1", "Verb1 NP1 | Verb1 NP3"), ("VP3", "Verb3 NP1 | Verb3 NP3"),
                ("NP3", "Article Noun")
            }, new[]
            {
                ("NP1", "I"), ("Verb1", "smell"), ("Verb3", "smells"), ("Article", "the"), ("Noun", "wumpus")
            });
            Chart chart = new Chart(g);
            Assert.Single(chart.parses("I smell the wumpus"));
            Assert.Empty(chart.parses("I smells the wumpus"));
            Assert.Single(chart.parses("the wumpus smells I"));
            Assert.Empty(chart.parses("the wumpus smell I"));
            // the grammar of the community answer, with the pronouns in the object case
            Chart answer = new Chart(new Grammar("agreement", new[]
            {
                ("S", "NPplain VPplain | NP3 VP3"), ("NPplain", "PronounPlain"), ("NP3", "PronounThird | Article Noun"),
                ("VPplain", "VerbPlain NP | VerbPlain"), ("VP3", "VerbThird NP | VerbThird"), ("NP", "PronounObject | Article Noun")
            }, new[]
            {
                ("PronounPlain", "I | you | we | they"), ("PronounThird", "he | she | it"),
                ("PronounObject", "me | you | him | her | it | us | them"), ("Article", "the | a"), ("Noun", "wumpus | pit"),
                ("VerbPlain", "smell | shoot"), ("VerbThird", "smells | shoots")
            }));
            Assert.NotEmpty(answer.parses("I smell the wumpus"));
            Assert.NotEmpty(answer.parses("it smells the pit"));
            Assert.Empty(answer.parses("I smells the wumpus"));
            Assert.Empty(answer.parses("it smell the pit"));
            // as in the community answer
            Assert.NotEmpty(answer.parses("they shoot it"));
            Assert.NotEmpty(answer.parses("he smells me"));
            Assert.Empty(answer.parses("they shoots it"));
            Assert.Empty(answer.parses("he smell me"));
        }

        // all the strings over the letters of length 1 to n, as words
        // separated by blanks
        private static List<List<string>> Strings(string[] letters, int n)
        {
            List<List<string>> all = new List<List<string>>();
            List<List<string>> current = new List<List<string>> { new List<string>() };
            for (int length = 1; length <= n; length++)
            {
                current = current.SelectMany(s => letters.Select(l => s.Append(l).ToList())).ToList();
                all.AddRange(current);
            }
            return all;
        }

        // 23-Natural-Language-For-Communication/ex_14
        [Fact]
        public void Ch23Ex14AnAugmentedGrammarForAnBnCn()
        {
            // the augmentation S -> As(n) Bs(n) Cs(n), Xs(1) -> X,
            // Xs(n + 1) -> X Xs(n), with the argument n instantiated up to
            // the longest string tested
            const int maxN = 6;
            List<(string, string)> rules = new List<(string, string)>
            {
                ("S", string.Join(" | ", Enumerable.Range(1, maxN).Select(n => "As" + n + " Bs" + n + " Cs" + n)))
            };
            foreach (string x in new[] { "A", "B", "C" })
            {
                rules.Add((x + "s1", x));
                for (int n = 2; n <= maxN; n++)
                {
                    rules.Add((x + "s" + n, x + " " + x + "s" + (n - 1)));
                }
            }
            Chart chart = new Chart(new Grammar("abc", rules.ToArray(), new[] { ("A", "a"), ("B", "b"), ("C", "c") }));
            Func<int, int, int, string> abc = (na, nb, nc) => string.Join(" ",
                Enumerable.Repeat("a", na).Concat(Enumerable.Repeat("b", nb)).Concat(Enumerable.Repeat("c", nc)));
            foreach (List<string> s in Strings(new[] { "a", "b", "c" }, 6))
            {
                int n = s.Count / 3;
                bool expected = s.Count % 3 == 0 && string.Join(" ", s) == abc(n, n, n);
                Assert.True(expected == (chart.parses(s).Count > 0), string.Join(" ", s));
            }
            for (int n = 3; n <= 5; n++)
            {
                Assert.Single(chart.parses(abc(n, n, n)));
                Assert.Empty(chart.parses(abc(n + 1, n - 1, n)));
                Assert.Empty(chart.parses(abc(n - 1, n, n + 1)));
                Assert.Empty(chart.parses(string.Join(" ", Enumerable.Repeat("a", n).Concat(Enumerable.Repeat("c", n))
                    .Concat(Enumerable.Repeat("b", n)))));
            }
            // as in the community answer
            Assert.NotEmpty(chart.parses("a a b b c c"));
            Assert.Empty(chart.parses("a a b b b c"));
        }

        // 23-Natural-Language-For-Communication/ex_15
        [Fact]
        public void Ch23Ex15ArticleNounAgreement()
        {
            Grammar g = new Grammar("E1", new[]
            {
                ("NP", "NounPl | ArticleSg NounSg | ArticleAny NounSg | ArticleAny NounPl")
            }, new[]
            {
                ("NounSg", "agent"), ("NounPl", "agents"), ("ArticleSg", "a | an"), ("ArticleAny", "the")
            });
            Chart chart = new Chart(g);
            foreach ((string phrase, bool isNP) in new[]
            {
                ("agents", true), ("an agent", true), ("agent", false), ("an agents", false), ("the agent", true),
                ("the agents", true)
            })
            {
                Assert.True(isNP == (chart.parses(phrase, "NP").Count > 0), phrase);
            }
            // the grammar of the community answer, with "an" before a vowel
            Chart answer = new Chart(new Grammar("E1 agreement", new[]
            {
                ("NP", "NounPlural | ArticleAny NounPlural | ArticleSg NounSg | AnSg NounSgVowel | ArticleAny NounSgVowel"),
                ("S", "NP Verb")
            }, new[]
            {
                ("NounSg", "wumpus | pit"), ("NounSgVowel", "agent"), ("NounPlural", "agents | wumpuses | pits"), ("ArticleAny", "the"),
                ("ArticleSg", "a | the"), ("AnSg", "an"), ("Verb", "stinks")
            }));
            foreach ((string phrase, bool isNP) in new[]
            {
                ("agents", true), ("an agent", true), ("agent", false), ("an agents", false), ("a pit", true), ("the agents", true),
                // as in the community answer
                ("the agent", true), ("a agent", false), ("an pit", false), ("a agents", false)
            })
            {
                Assert.True(isNP == (answer.parses(phrase, "NP").Count > 0), phrase);
            }
        }

        // 23-Natural-Language-For-Communication/ex_19
        [Fact]
        public void Ch23Ex19TheDistortionsOfAPhraseAlignment()
        {
            // d_i = START(f_i) - END(f_{i-1}) - 1, for the French spans (start, end) of the
            // phrases f_1..f_n listed in the order of the English phrases
            Func<(int, int)[], int[]> distortions = spans =>
            {
                int[] ends = new[] { 0 }.Concat(spans.Select(s => s.Item2)).ToArray();
                return spans.Select((s, i) => s.Item1 - ends[i] - 1).ToArray();
            };
            // Figure 23.13: Il y a un (1-4), malodorant (6), wumpus (5), qui dort (7-8), a 2 2 (9-11)
            var figure = new[] { (1, 4), (6, 6), (5, 5), (7, 8), (9, 11) };
            Assert.Equal(new[] { 0, 1, -2, 1, 0 }, distortions(figure));
            Assert.Equal(0, distortions(figure).Sum());
            // "the red car" -> "la voiture rouge": la (1), rouge (3), voiture (2)
            var redCar = new[] { (1, 1), (3, 3), (2, 2) };
            Assert.Equal(new[] { 0, 1, -2 }, distortions(redCar));
            Assert.Equal(-1, distortions(redCar).Sum()); // as in the community answer
            // in general the sum is END(f_n) - N
            int[] lengths = { 1, 2, 1, 3 };
            foreach (int[] perm in Permutations(new List<string> { "0", "1", "2", "3" }).Select(p => p.Select(int.Parse).ToArray()))
            {
                var starts = new Dictionary<int, int>();
                int pos = 1;
                foreach (int k in perm)
                {
                    starts[k] = pos;
                    pos += lengths[k];
                }
                var spans = Enumerable.Range(0, 4).Select(k => (starts[k], starts[k] + lengths[k] - 1)).ToArray();
                Assert.Equal(spans[3].Item2 - lengths.Sum(), distortions(spans).Sum()); // as in the community answer
            }
        }

        // all the orders of the words
        private static IEnumerable<List<string>> Permutations(List<string> words)
        {
            if (words.Count <= 1)
            {
                yield return new List<string>(words);
                yield break;
            }
            for (int i = 0; i < words.Count; i++)
            {
                List<string> rest = new List<string>(words);
                rest.RemoveAt(i);
                foreach (List<string> p in Permutations(rest))
                {
                    p.Insert(0, words[i]);
                    yield return p;
                }
            }
        }

        // 23-Natural-Language-For-Communication/ex_20
        [Fact]
        public void Ch23Ex20ABigramModelRecoversTheOrderOfShortPhrases()
        {
            List<string> text = TextUtils.words(AimaData.readText("EN-text", "pride.txt"));
            List<string> train = text.Take(100000).ToList(), test = text.Skip(100000).ToList();
            Dictionary<(string, string), int> bigrams = new Dictionary<(string, string), int>();
            Dictionary<string, int> unigrams = new Dictionary<string, int>();
            for (int i = 0; i < train.Count; i++)
            {
                unigrams[train[i]] = unigrams.GetValueOrDefault(train[i]) + 1;
                if (i > 0)
                {
                    bigrams[(train[i - 1], train[i])] = bigrams.GetValueOrDefault((train[i - 1], train[i])) + 1;
                }
            }
            int vocabulary = unigrams.Count + 1;
            // the log probability of a word sequence, add-one smoothing
            Func<List<string>, double> logP = s => Enumerable.Range(1, s.Count - 1).Sum(i =>
                Math.Log((bigrams.GetValueOrDefault((s[i - 1], s[i])) + 1.0)
                    / (unigrams.GetValueOrDefault(s[i - 1]) + vocabulary)));
            Random random = new Random(20);
            int recovered = 0, phrases = 200;
            for (int k = 0; k < phrases; k++)
            {
                List<string> phrase = test.Skip(random.Next(test.Count - 4)).Take(4).ToList();
                List<string> best = null;
                double bestLogP = double.NegativeInfinity;
                foreach (List<string> order in Permutations(phrase))
                {
                    double lp = logP(order);
                    if (lp > bestLogP)
                    {
                        best = order;
                        bestLogP = lp;
                    }
                }
                if (best.SequenceEqual(phrase))
                {
                    recovered++;
                }
            }
            // a random order is right once in 24
            Assert.True(recovered >= 40, recovered + " of " + phrases);
            // as in the community answer
            List<string> sentence = "i have never seen a better programming language".Split(' ').ToList();
            List<string> top = Permutations(sentence).OrderByDescending(o => Math.Round(logP(o), 9)).First();
            Assert.Equal("programming language never seen i have a better", string.Join(" ", top));
        }

        // 23-Natural-Language-For-Communication/ex_10
        [Fact]
        public void Ch23Ex10ConversionOfE0ToChomskyNormalForm()
        {
            Grammar e0 = GrammarExamples.E0();
            Grammar cnf = ChomskyNormalForm.toCNF(e0);
            HashSet<string> symbols = new HashSet<string>(cnf.getNonterminals().Concat(cnf.getLexicalCategories()));
            foreach (string lhs in cnf.getNonterminals())
            {
                Assert.All(cnf.rewritesFor(lhs), rhs =>
                {
                    Assert.Equal(2, rhs.Count);
                    Assert.All(rhs, s => Assert.True(symbols.Contains(s), s));
                    Assert.DoesNotContain("S", rhs);
                });
            }
            // CYK-PARSE needs probabilities: 1 for every rule turns it into a recogniser
            ProbCNFGrammar asPcfg = new ProbCNFGrammar();
            foreach ((string X, string Y, string Z) in cnf.cnfRules())
            {
                asPcfg.addGrammarRule(X, Y, Z, 1.0);
            }
            foreach (string category in cnf.getLexicalCategories())
            {
                foreach (string word in cnf.wordsOf(category))
                {
                    asPcfg.addLexicalRule(category, word, 1.0);
                }
            }
            Func<List<string>, bool> cykAccepts = words =>
            {
                new CYK().cykParse(words, asPcfg, out Dictionary<(string, int, int), double> P);
                return P.GetValueOrDefault(("S", 1, words.Count)) > 0;
            };
            // words with the same categories are interchangeable: one of each kind, all strings up to 4
            Dictionary<string, string> kinds = new Dictionary<string, string>();
            foreach (string word in e0.getLexicalCategories().SelectMany(c => e0.wordsOf(c)))
            {
                string key = string.Join(",", e0.categoriesOf(word).Distinct().OrderBy(c => c, StringComparer.Ordinal));
                if (!kinds.ContainsKey(key))
                {
                    kinds[key] = word;
                }
            }
            List<string> representatives = kinds.Values.OrderBy(w => w, StringComparer.Ordinal).ToList();
            Chart original = new Chart(e0), converted = new Chart(cnf);
            int sentences = 0;
            List<List<string>> strings = new List<List<string>> { new List<string>() };
            for (int n = 1; n <= 4; n++)
            {
                strings = strings.SelectMany(s => representatives.Select(w => new List<string>(s) { w })).ToList();
                foreach (List<string> s in strings)
                {
                    bool accepted = original.parses(s).Count > 0;
                    Assert.Equal(accepted, converted.parses(s).Count > 0);
                    Assert.Equal(accepted, cykAccepts(s));
                    sentences += accepted ? 1 : 0;
                }
            }
            Assert.True(sentences > 100);
            // longer sentences, generated at random with a bound on the depth
            Random random = new Random(10);
            List<string> generate(string symbol, int depth)
            {
                if (e0.wordsOf(symbol).Count > 0 && (!e0.hasRulesFor(symbol) || random.NextDouble() < 0.5))
                {
                    List<string> words = e0.wordsOf(symbol);
                    return new List<string> { words[random.Next(words.Count)] };
                }
                if (depth == 0)
                {
                    return null;
                }
                List<List<string>> alternatives = e0.rewritesFor(symbol);
                List<string> output = new List<string>();
                foreach (string s in alternatives[random.Next(alternatives.Count)])
                {
                    List<string> part = generate(s, depth - 1);
                    if (part == null)
                    {
                        return null;
                    }
                    output.AddRange(part);
                }
                return output;
            }
            List<List<string>> longer = new List<List<string>>();
            for (int attempt = 0; attempt < 5000 && longer.Count < 10; attempt++)
            {
                List<string> s = generate("S", 6);
                if (s != null && s.Count >= 5 && s.Count <= 8)
                {
                    longer.Add(s);
                }
            }
            Assert.Equal(10, longer.Count);
            foreach (List<string> s in longer)
            {
                Assert.NotEmpty(original.parses(s));
                Assert.NotEmpty(converted.parses(s));
                Assert.True(cykAccepts(s));
            }
            // as in the community answer: 15 binary rules, 17 words for NP and 12 for VP, and
            // no lexical category left for Pronoun, Name and Verb
            Assert.Equal("15 17 12", cnf.cnfRules().Count + " " + cnf.wordsOf("NP").Count + " " + cnf.wordsOf("VP").Count);
            Assert.Empty(cnf.getLexicalCategories().Intersect(new[] { "Pronoun", "Name", "Verb" }));
            Assert.Equal("Article Noun | Digit Digit | NP PP | NP RelClause",
                string.Join(" | ", cnf.rewritesFor("NP").Select(rhs => string.Join(" ", rhs)).OrderBy(r => r, StringComparer.Ordinal)));
        }

        // 23-Natural-Language-For-Communication/ex_21
        [Fact]
        public void Ch23Ex21ViterbiOnThePhoneModel()
        {
            // the phone HMM for [m]; the HMM starts from X_0, so a silent Start state enters Onset
            string[] states = { "Start", "Onset", "Mid", "End", "Final" };
            double[][] transition =
            {
                new[] { 0, 1, 0, 0, 0.0 }, new[] { 0, 0.3, 0.7, 0, 0 }, new[] { 0, 0, 0.9, 0.1, 0 },
                new[] { 0, 0, 0, 0.4, 0.6 }, new[] { 0, 0, 0, 0, 1.0 }
            };
            Dictionary<string, Dictionary<string, double>> emission = new Dictionary<string, Dictionary<string, double>>
            {
                ["Onset"] = new Dictionary<string, double> { ["C1"] = 0.5, ["C2"] = 0.2, ["C3"] = 0.3 },
                ["Mid"] = new Dictionary<string, double> { ["C3"] = 0.2, ["C4"] = 0.7, ["C5"] = 0.1 },
                ["End"] = new Dictionary<string, double> { ["C4"] = 0.1, ["C6"] = 0.5, ["C7"] = 0.4 }
            };
            Func<string, int, double> sensor = (e, i) =>
                emission.TryGetValue(states[i], out Dictionary<string, double> d) ? d.GetValueOrDefault(e) : 0.0;
            string[] codes = Enumerable.Range(1, 7).Select(k => "C" + k).ToArray();
            Dictionary<object, Matrix> sensorModel = new Dictionary<object, Matrix>();
            foreach (string c in codes)
            {
                double[][] diagonal = Enumerable.Range(0, 5)
                    .Select(i => Enumerable.Range(0, 5).Select(j => i == j ? sensor(c, i) : 0.0).ToArray()).ToArray();
                sensorModel[c] = new Matrix(diagonal);
            }
            RandVar X = new RandVar("Phone", new ArbitraryTokenDomain(states));
            RandVar E = new RandVar("Code", new ArbitraryTokenDomain(codes));
            HMM hmm = new HMM(X, new Matrix(transition), sensorModel, HMM.columnVector(new double[] { 1, 0, 0, 0, 0 }));
            string[] ev = { "C1", "C2", "C3", "C4", "C4", "C6", "C7" };
            Func<int[], double> joint = sequence =>
            {
                double p = 1.0;
                int previous = 0;
                for (int t = 0; t < ev.Length; t++)
                {
                    p *= transition[previous][sequence[t]] * sensor(ev[t], sequence[t]);
                    previous = sequence[t];
                }
                return p;
            };
            List<object> best = new Viterbi(hmm).mostLikelySequence(
                ev.Select(e => new List<AssignmentProposition> { new AssignmentProposition(E, e) }).ToList(),
                out double[] probabilities);
            // the best of all the 5^7 paths, by enumeration
            double bestJoint = 0;
            int[] path = new int[ev.Length];
            for (int code = 0; code < (int)Math.Pow(5, ev.Length); code++)
            {
                for (int t = 0, c = code; t < ev.Length; t++, c /= 5)
                {
                    path[t] = c % 5;
                }
                bestJoint = Math.Max(bestJoint, joint(path));
            }
            Assert.True(bestJoint > 0);
            Assert.Equal(bestJoint, joint(best.Select(s => Array.IndexOf(states, (string)s)).ToArray()));
            Assert.Equal(new List<object> { "Onset", "Onset", "Mid", "Mid", "Mid", "End", "End" }, best);
            double expected = (0.5 * 0.2 * 0.2 * 0.7 * 0.7 * 0.5 * 0.4) * (0.3 * 0.7 * 0.9 * 0.9 * 0.1 * 0.4);
            Assert.True(Math.Abs(bestJoint - expected) < 1e-12 * expected);
            Assert.True(Math.Abs(expected - 1.33358e-5) < 1e-5 * 1.33358e-5);
            // Viterbi gives the probability of the best path divided by P(C1) = 0.5
            Assert.True(Math.Abs(probabilities[ev.Length - 1] * 0.5 - expected) < 1e-12 * expected);
            // as in the community answer: the Viterbi messages, the 5 possible paths, the
            // second best, the total probability, and the best path ending in Final
            Assert.Equal(new[] { 0.5, 0.03, 0.0042, 0.002646, 0.00166698, 0.000083349, 0.000013336 },
                probabilities.Select(m => Math.Round(m * 0.5, 9)));
            var paths = new List<double>();
            for (int code = 0; code < (int)Math.Pow(5, ev.Length); code++)
            {
                for (int t = 0, c = code; t < ev.Length; t++, c /= 5)
                {
                    path[t] = c % 5;
                }
                double p = joint(path);
                if (p > 0)
                {
                    paths.Add(p);
                }
            }
            paths = paths.OrderByDescending(p => p).ToList();
            Assert.Equal(5, paths.Count);
            Assert.Equal(6.67e-6, Math.Round(paths[1], 8));
            Assert.Equal(2.13e-5, Math.Round(paths.Sum(), 7));
            Assert.Equal(8.00e-6, Math.Round(bestJoint * 0.6, 8));
        }
    }
}
