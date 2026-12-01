using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace aima.core.nlp.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise
     * 23.10.<br>
     * <br>
     * Converts a Grammar or a ProbGrammar into Chomsky Normal Form, where every
     * rule is X -&gt; Y Z or X -&gt; word and the start symbol never occurs on a
     * right-hand side, in the five steps of the exercise: (a) a new start symbol
     * S' takes the place of S everywhere and S -&gt; S' is added; (b) rules
     * with an empty right-hand side are not supported (the grammars of the book
     * have none); (c) a word inside a longer right-hand side is replaced by a
     * new symbol W_word with W_word -&gt; word; (d) each unit rule X -&gt; Y is
     * replaced by X -&gt; rhs for every rule Y -&gt; rhs, multiplying the
     * probabilities (a cycle of unit rules only adds derivations that already
     * exist in a Grammar, and is rejected in a ProbGrammar); (e) each X -&gt; Y
     * Z ... is split into X -&gt; Y Z' and Z' -&gt; Z ..., where the new symbol
     * is named after the symbols it stands for. Symbols that the start symbol
     * can no longer reach are dropped. The result generates the same sentences
     * (with the same probabilities, for a ProbGrammar).
     *
     * @author Donato Meoli
     */
    public static class ChomskyNormalForm
    {
        public static Grammar toCNF(Grammar grammar, String start = "S")
        {
            List<(String, List<String>, double)> rules = grammar.getNonterminals()
                .SelectMany(lhs => grammar.rewritesFor(lhs).Select(rhs => (lhs, rhs, 1.0))).ToList();
            List<(String, String, double)> lexicon = grammar.getLexicalCategories()
                .SelectMany(cat => grammar.wordsOf(cat).Select(w => (cat, w, 1.0))).ToList();
            (Dictionary<String, List<(List<String>, double)>> newRules,
                Dictionary<String, List<(String, double)>> newLexicon) = convert(rules, lexicon, start, false);
            return new Grammar(grammar.getName() + " (CNF)",
                newRules.Select(r => (r.Key, string.Join(" | ", r.Value.Select(a => string.Join(" ", a.Item1)))))
                    .ToArray(),
                newLexicon.Select(l => (l.Key, string.Join(" | ", l.Value.Select(w => w.Item1)))).ToArray());
        }

        public static ProbGrammar toCNF(ProbGrammar grammar, String start = "S")
        {
            List<(String, List<String>, double)> rules = grammar.getNonterminals()
                .SelectMany(lhs => grammar.rewritesFor(lhs).Select(r => (lhs, r.rhs, r.p))).ToList();
            List<(String, String, double)> lexicon = grammar.getLexicalCategories()
                .SelectMany(cat => grammar.wordsOf(cat).Select(w => (cat, w.word, w.p))).ToList();
            (Dictionary<String, List<(List<String>, double)>> newRules,
                Dictionary<String, List<(String, double)>> newLexicon) = convert(rules, lexicon, start, true);
            return new ProbGrammar(grammar.getName() + " (CNF)",
                newRules.Select(r => (r.Key,
                    string.Join(" | ", r.Value.Select(a => string.Join(" ", a.Item1) + " " + bracket(a.Item2)))))
                    .ToArray(),
                newLexicon.Select(l => (l.Key, string.Join(" | ", l.Value.Select(w => w.Item1 + " " + bracket(w.Item2)))))
                    .ToArray());
        }

        private static String bracket(double p)
        {
            return "[" + p.ToString("R", CultureInfo.InvariantCulture) + "]";
        }

        private static (Dictionary<String, List<(List<String>, double)>>, Dictionary<String, List<(String, double)>>)
            convert(List<(String lhs, List<String> rhs, double p)> rules, List<(String cat, String word, double p)> lexicon,
                String start, bool probabilistic)
        {
            HashSet<String> names = new HashSet<String>(rules.Select(r => r.lhs).Concat(lexicon.Select(l => l.cat)));
            Func<String, String> fresh = name =>
            {
                while (names.Contains(name))
                {
                    name += "'";
                }
                names.Add(name);
                return name;
            };

            // (a) a new start symbol, which then occurs only on the left-hand side of S -> S'
            String newStart = fresh(start + "'");
            Func<String, String> rename = s => s == start ? newStart : s;
            rules = rules.Select(r => (rename(r.lhs), r.rhs.Select(rename).ToList(), r.p)).ToList();
            lexicon = lexicon.Select(l => (rename(l.cat), l.word, l.p)).ToList();
            rules.Add((start, new List<String> { newStart }, 1.0));

            // (b) no empty right-hand sides
            if (rules.Any(r => r.rhs.Count == 0))
            {
                throw new ArgumentException("Rules with an empty right-hand side are not supported.");
            }

            // (c) words only in rules of the form X -> word
            HashSet<String> categories = new HashSet<String>(rules.Select(r => r.lhs).Concat(lexicon.Select(l => l.cat)));
            Dictionary<String, String> wordSymbols = new Dictionary<String, String>();
            List<(String lhs, List<String> rhs, double p)> stepC = new List<(String, List<String>, double)>();
            foreach ((String lhs, List<String> rhs, double p) in rules)
            {
                if (rhs.Count == 1 && !categories.Contains(rhs[0]))
                {
                    lexicon.Add((lhs, rhs[0], p));
                    continue;
                }
                foreach (String s in rhs)
                {
                    if (!categories.Contains(s) && !wordSymbols.ContainsKey(s))
                    {
                        wordSymbols[s] = fresh("W_" + s);
                        lexicon.Add((wordSymbols[s], s, 1.0));
                    }
                }
                stepC.Add((lhs, rhs.Select(s => wordSymbols.GetValueOrDefault(s, s)).ToList(), p));
            }
            rules = stepC;

            // (d) no unit rules X -> Y: X takes the rules and the words of every Y it reaches
            Dictionary<String, List<(String, double)>> units = new Dictionary<String, List<(String, double)>>();
            foreach ((String lhs, List<String> rhs, double p) in rules.Where(r => r.rhs.Count == 1))
            {
                if (!units.ContainsKey(lhs))
                {
                    units[lhs] = new List<(String, double)>();
                }
                units[lhs].Add((rhs[0], p));
            }
            List<(String, double)> reach(String X, double p, HashSet<String> chain, List<(String, double)> into)
            {
                foreach ((String Y, double q) in units.GetValueOrDefault(X) ?? new List<(String, double)>())
                {
                    if (chain.Contains(Y))
                    {
                        if (probabilistic)
                        {
                            throw new ArgumentException("A cycle of unit rules through " + Y + ".");
                        }
                        continue;
                    }
                    into.Add((Y, p * q));
                    reach(Y, p * q, new HashSet<String>(chain) { Y }, into);
                }
                return into;
            }
            Dictionary<(String, String), double> merged = new Dictionary<(String, String), double>();
            Dictionary<(String, String), double> words = new Dictionary<(String, String), double>();
            foreach (String X in rules.Select(r => r.lhs).Concat(lexicon.Select(l => l.cat)).Distinct().ToList())
            {
                List<(String, double)> reached = new List<(String, double)> { (X, 1.0) };
                reached.AddRange(reach(X, 1.0, new HashSet<String> { X }, new List<(String, double)>()));
                foreach ((String Y, double q) in reached)
                {
                    foreach ((String lhs, List<String> rhs, double p) in rules)
                    {
                        if (lhs == Y && rhs.Count > 1)
                        {
                            add(merged, (X, string.Join(" ", rhs)), q * p);
                        }
                    }
                    foreach ((String cat, String word, double p) in lexicon)
                    {
                        if (cat == Y)
                        {
                            add(words, (X, word), q * p);
                        }
                    }
                }
            }

            // (e) binary right-hand sides, sharing the new symbol of a common tail
            Dictionary<String, String> tails = new Dictionary<String, String>();
            Dictionary<(String, String), double> binary = new Dictionary<(String, String), double>();
            String tailSymbol(List<String> tail)
            {
                String key = string.Join(" ", tail);
                if (!tails.TryGetValue(key, out String symbol))
                {
                    symbol = fresh(string.Join("_", tail));
                    tails[key] = symbol;
                    String second = tail.Count == 2 ? tail[1] : tailSymbol(tail.Skip(1).ToList());
                    add(binary, (symbol, tail[0] + " " + second), 1.0);
                }
                return symbol;
            }
            foreach (KeyValuePair<(String, String), double> m in merged)
            {
                List<String> rhs = m.Key.Item2.Split(' ').ToList();
                String pair = rhs.Count == 2 ? m.Key.Item2 : rhs[0] + " " + tailSymbol(rhs.Skip(1).ToList());
                add(binary, (m.Key.Item1, pair), m.Value);
            }

            // keep only what the start symbol reaches
            HashSet<String> reachable = new HashSet<String> { start };
            Stack<String> frontier = new Stack<String>();
            frontier.Push(start);
            while (frontier.Count > 0)
            {
                String X = frontier.Pop();
                foreach ((String lhs, String rhs) in binary.Keys)
                {
                    if (lhs == X)
                    {
                        foreach (String s in rhs.Split(' '))
                        {
                            if (reachable.Add(s))
                            {
                                frontier.Push(s);
                            }
                        }
                    }
                }
            }

            Dictionary<String, List<(List<String>, double)>> newRules = new Dictionary<String, List<(List<String>, double)>>();
            foreach (KeyValuePair<(String, String), double> b in binary.Where(b => reachable.Contains(b.Key.Item1)))
            {
                if (!newRules.ContainsKey(b.Key.Item1))
                {
                    newRules[b.Key.Item1] = new List<(List<String>, double)>();
                }
                newRules[b.Key.Item1].Add((b.Key.Item2.Split(' ').ToList(), b.Value));
            }
            Dictionary<String, List<(String, double)>> newLexicon = new Dictionary<String, List<(String, double)>>();
            foreach (KeyValuePair<(String, String), double> w in words.Where(w => reachable.Contains(w.Key.Item1)))
            {
                if (!newLexicon.ContainsKey(w.Key.Item1))
                {
                    newLexicon[w.Key.Item1] = new List<(String, double)>();
                }
                newLexicon[w.Key.Item1].Add((w.Key.Item2, w.Value));
            }
            return (newRules, newLexicon);
        }

        private static void add(Dictionary<(String, String), double> sums, (String, String) key, double p)
        {
            sums[key] = sums.GetValueOrDefault(key) + p;
        }
    }
}
