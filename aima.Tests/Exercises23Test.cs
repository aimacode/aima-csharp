using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.nlp.parsing;
using Xunit;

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
        }
    }
}
