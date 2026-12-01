using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace aima.core.nlp.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.2
     * (3rd Edition: Section 22.2).<br>
     * <br>
     * A context-free grammar: rewrite rules from each nonterminal category to
     * alternative sequences of categories, and a lexicon from each lexical
     * category to its words, as the grammar E<sub>0</sub> of the wumpus world
     * (Figure 23.2). Rules and lexicon are written as in aima-python, e.g.,
     * ("NP", "Pronoun | Article Noun") and ("Article", "the | a | an").
     *
     * @author Donato Meoli
     */
    public class Grammar
    {
        private readonly String name;
        // the categories in the order in which they are given
        private readonly List<String> nonterminals = new List<String>();
        private readonly Dictionary<String, List<List<String>>> rules = new Dictionary<String, List<List<String>>>();
        private readonly List<String> lexicalCategories = new List<String>();
        private readonly Dictionary<String, List<String>> lexicon = new Dictionary<String, List<String>>();
        private readonly Dictionary<String, List<String>> categories = new Dictionary<String, List<String>>();

        public Grammar(String name, (String lhs, String rhs)[] rules, (String lhs, String words)[] lexicon)
        {
            this.name = name;
            foreach ((String lhs, String rhs) r in rules)
            {
                nonterminals.Add(r.lhs);
                this.rules[r.lhs] = parseRules(r.rhs);
            }
            foreach ((String lhs, String words) l in lexicon)
            {
                lexicalCategories.Add(l.lhs);
                List<String> words = parseLexicon(l.words);
                this.lexicon[l.lhs] = words;
                foreach (String w in words)
                {
                    if (!categories.TryGetValue(w, out List<String> cats))
                    {
                        cats = new List<String>();
                        categories[w] = cats;
                    }
                    cats.Add(l.lhs);
                }
            }
        }

        /**
         * @return the alternatives of "B C | D E": [[B, C], [D, E]].
         */
        public static List<List<String>> parseRules(String rhs)
        {
            return rhs.Split('|').Select(alt => alt.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList()).ToList();
        }

        /**
         * @return the words of "the | a | an".
         */
        public static List<String> parseLexicon(String words)
        {
            return words.Split('|').Select(w => w.Trim()).ToList();
        }

        public String getName()
        {
            return name;
        }

        /**
         * @return the right-hand sides the category can be rewritten as (none
         *         for a lexical category).
         */
        public List<List<String>> rewritesFor(String category)
        {
            return rules.GetValueOrDefault(category) ?? new List<List<String>>();
        }

        public bool hasRulesFor(String category)
        {
            return rules.ContainsKey(category);
        }

        /**
         * @return true if the word is of the category.
         */
        public bool isa(String word, String category)
        {
            return categoriesOf(word).Contains(category);
        }

        /**
         * @return the lexical categories of the word.
         */
        public List<String> categoriesOf(String word)
        {
            return categories.GetValueOrDefault(word) ?? new List<String>();
        }

        public List<String> getNonterminals()
        {
            return new List<String>(nonterminals);
        }

        public List<String> wordsOf(String category)
        {
            return lexicon.GetValueOrDefault(category) ?? new List<String>();
        }

        /**
         * @return the lexical categories, in the order in which they are given.
         */
        public List<String> getLexicalCategories()
        {
            return new List<String>(lexicalCategories);
        }

        /**
         * @return the rules X -&gt; Y Z of a grammar in Chomsky normal form.
         */
        public List<(String X, String Y, String Z)> cnfRules()
        {
            List<(String, String, String)> cnf = new List<(String, String, String)>();
            foreach (String X in nonterminals)
            {
                foreach (List<String> rhs in rewritesFor(X))
                {
                    if (rhs.Count != 2)
                    {
                        throw new InvalidOperationException("The rule " + X + " -> " + string.Join(" ", rhs) + " is not in CNF.");
                    }
                    cnf.Add((X, rhs[0], rhs[1]));
                }
            }
            return cnf;
        }

        /**
         * @return a random sentence of the category, each category replaced by
         *         one of its rules or words chosen at random.
         */
        public String generateRandom(Random random, String S = "S")
        {
            List<String> into = new List<String>();
            rewrite(S.Split(' ', StringSplitOptions.RemoveEmptyEntries), into, random);
            return string.Join(" ", into);
        }

        private void rewrite(IEnumerable<String> tokens, List<String> into, Random random)
        {
            foreach (String token in tokens)
            {
                if (rules.TryGetValue(token, out List<List<String>> alternatives))
                {
                    rewrite(alternatives[random.Next(alternatives.Count)], into, random);
                }
                else if (lexicon.TryGetValue(token, out List<String> words))
                {
                    into.Add(words[random.Next(words.Count)]);
                }
                else
                {
                    into.Add(token);
                }
            }
        }

        public override String ToString()
        {
            return "<Grammar " + name + ">";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.2
     * (3rd Edition: Section 23.2.1).<br>
     * <br>
     * A probabilistic context-free grammar: each rule and each word of the
     * lexicon has a probability, written in brackets, e.g., ("A", "B C [0.3]
     * | D E [0.7]"). A random sentence comes with its probability, the product
     * of those of the rules and words used.
     *
     * @author Donato Meoli
     */
    public class ProbGrammar
    {
        private readonly String name;
        private readonly List<String> nonterminals = new List<String>();
        private readonly Dictionary<String, List<(List<String> rhs, double p)>> rules =
            new Dictionary<String, List<(List<String> rhs, double p)>>();
        private readonly List<String> lexicalCategories = new List<String>();
        private readonly Dictionary<String, List<(String word, double p)>> lexicon =
            new Dictionary<String, List<(String word, double p)>>();
        private readonly Dictionary<String, List<(String category, double p)>> categories =
            new Dictionary<String, List<(String category, double p)>>();

        public ProbGrammar(String name, (String lhs, String rhs)[] rules, (String lhs, String words)[] lexicon)
        {
            this.name = name;
            foreach ((String lhs, String rhs) r in rules)
            {
                nonterminals.Add(r.lhs);
                this.rules[r.lhs] = parseProbRules(r.rhs);
            }
            foreach ((String lhs, String words) l in lexicon)
            {
                lexicalCategories.Add(l.lhs);
                List<(String word, double p)> words = parseProbLexicon(l.words);
                this.lexicon[l.lhs] = words;
                foreach ((String word, double p) w in words)
                {
                    if (!categories.TryGetValue(w.word, out List<(String category, double p)> cats))
                    {
                        cats = new List<(String category, double p)>();
                        categories[w.word] = cats;
                    }
                    cats.Add((l.lhs, w.p));
                }
            }
        }

        /**
         * @return the alternatives of "B C [0.3] | D E [0.7]" with their
         *         probabilities.
         */
        public static List<(List<String> rhs, double p)> parseProbRules(String rhs)
        {
            List<(List<String>, double)> result = new List<(List<String>, double)>();
            foreach (String alt in rhs.Split('|'))
            {
                List<String> tokens = alt.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                result.Add((tokens.Take(tokens.Count - 1).ToList(), probability(tokens[tokens.Count - 1])));
            }
            return result;
        }

        /**
         * @return the words of "the [0.5] | a [0.25] | an [0.25]" with their
         *         probabilities.
         */
        public static List<(String word, double p)> parseProbLexicon(String words)
        {
            List<(String, double)> result = new List<(String, double)>();
            foreach (String alt in words.Split('|'))
            {
                String[] tokens = alt.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                result.Add((tokens[0], probability(tokens[tokens.Length - 1])));
            }
            return result;
        }

        private static double probability(String bracketed)
        {
            return double.Parse(bracketed.Substring(1, bracketed.Length - 2), CultureInfo.InvariantCulture);
        }

        public String getName()
        {
            return name;
        }

        public List<(List<String> rhs, double p)> rewritesFor(String category)
        {
            return rules.GetValueOrDefault(category) ?? new List<(List<String> rhs, double p)>();
        }

        public List<String> getNonterminals()
        {
            return new List<String>(nonterminals);
        }

        /**
         * @return the lexical categories, in the order in which they are given.
         */
        public List<String> getLexicalCategories()
        {
            return new List<String>(lexicalCategories);
        }

        /**
         * @return the words of the category with their probabilities.
         */
        public List<(String word, double p)> wordsOf(String category)
        {
            return lexicon.GetValueOrDefault(category) ?? new List<(String word, double p)>();
        }

        public bool isa(String word, String category)
        {
            return (categories.GetValueOrDefault(word) ?? new List<(String category, double p)>())
                .Any(c => c.category == category);
        }

        /**
         * @return the rules X -&gt; Y Z [p] of a grammar in Chomsky normal
         *         form.
         */
        public List<(String X, String Y, String Z, double p)> cnfRules()
        {
            List<(String, String, String, double)> cnf = new List<(String, String, String, double)>();
            foreach (String X in nonterminals)
            {
                foreach ((List<String> rhs, double p) r in rewritesFor(X))
                {
                    if (r.rhs.Count != 2)
                    {
                        throw new InvalidOperationException("A rule of " + X + " is not in CNF.");
                    }
                    cnf.Add((X, r.rhs[0], r.rhs[1], r.p));
                }
            }
            return cnf;
        }

        /**
         * @return the grammar in Chomsky normal form as the ProbCNFGrammar of
         *         CYK-PARSE.
         */
        public ProbCNFGrammar toProbCNFGrammar()
        {
            ProbCNFGrammar g = new ProbCNFGrammar();
            foreach ((String X, String Y, String Z, double p) r in cnfRules())
            {
                g.addGrammarRule(r.X, r.Y, r.Z, r.p);
            }
            foreach (String category in lexicalCategories)
            {
                foreach ((String word, double p) w in lexicon.GetValueOrDefault(category))
                {
                    g.addLexicalRule(category, w.word, w.p);
                }
            }
            return g;
        }

        /**
         * @return a random sentence of the category, with the rules and words
         *         chosen with their probabilities, and its probability.
         */
        public (String sentence, double p) generateRandom(Random random, String S = "S")
        {
            List<String> into = new List<String>();
            double p = rewrite(S.Split(' ', StringSplitOptions.RemoveEmptyEntries), into, random);
            return (string.Join(" ", into), p);
        }

        private double rewrite(IEnumerable<String> tokens, List<String> into, Random random)
        {
            double p = 1;
            foreach (String token in tokens)
            {
                if (rules.TryGetValue(token, out List<(List<String> rhs, double p)> alternatives))
                {
                    (List<String> rhs, double p) choice = weightedChoice(alternatives, a => a.p, random);
                    p *= choice.p * rewrite(choice.rhs, into, random);
                }
                else if (lexicon.TryGetValue(token, out List<(String word, double p)> words))
                {
                    (String word, double p) choice = weightedChoice(words, w => w.p, random);
                    into.Add(choice.word);
                    p *= choice.p;
                }
                else
                {
                    into.Add(token);
                }
            }
            return p;
        }

        private static T weightedChoice<T>(List<T> choices, Func<T, double> weight, Random random)
        {
            double r = random.NextDouble() * choices.Sum(weight);
            foreach (T c in choices)
            {
                r -= weight(c);
                if (r < 0)
                {
                    return c;
                }
            }
            return choices[choices.Count - 1];
        }

        public override String ToString()
        {
            return "<ProbGrammar " + name + ">";
        }
    }
}
