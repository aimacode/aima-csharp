using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.nlp.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.3
     * (3rd Edition: Section 23.2).<br>
     * <br>
     * Bottom-up parsing as a search problem: a state is a sequence of words
     * and categories, the actions first replace each word with one of its
     * lexical categories, and then, once only categories are left, replace a
     * span that is the right-hand side of a rule with its left-hand side; the
     * goal is the single category S. The search is A* with the number of
     * symbols left as the heuristic, or beam search keeping the b shortest
     * states of each step (the ties broken by comparing the symbols, as in
     * aima-python).
     *
     * @author Donato Meoli
     */
    public class TextParsing
    {
        private readonly Grammar grammar;
        private readonly String goal;
        // the left-hand sides of each right-hand side of the rules
        private readonly Dictionary<String, List<String>> combinations = new Dictionary<String, List<String>>();

        public TextParsing(Grammar grammar, String goal = "S")
        {
            this.grammar = grammar;
            this.goal = goal;
            foreach (String lhs in grammar.getNonterminals())
            {
                foreach (List<String> rhs in grammar.rewritesFor(lhs))
                {
                    String key = string.Join(" ", rhs);
                    if (!combinations.TryGetValue(key, out List<String> list))
                    {
                        list = new List<String>();
                        combinations[key] = list;
                    }
                    list.Add(lhs);
                }
            }
        }

        /**
         * @return the states that follow the state.
         */
        public List<List<String>> actions(List<String> state)
        {
            List<List<String>> actions = new List<List<String>>();
            for (int i = 0; i < state.Count; i++)
            {
                foreach (String X in grammar.categoriesOf(state[i]))
                {
                    List<String> next = new List<String>(state);
                    next[i] = X;
                    actions.Add(next);
                }
            }
            if (actions.Count == 0)
            {
                for (int start = 0; start < state.Count; start++)
                {
                    for (int end = start; end <= state.Count; end++)
                    {
                        String span = string.Join(" ", state.Skip(start).Take(end - start));
                        foreach (String c in combinations.GetValueOrDefault(span) ?? new List<String>())
                        {
                            List<String> next = state.Take(start).ToList();
                            next.Add(c);
                            next.AddRange(state.Skip(end));
                            actions.Add(next);
                        }
                    }
                }
            }
            return actions;
        }

        /**
         * @return true if A* search reduces the words to the goal.
         */
        public bool astarSearchParsing(List<String> words)
        {
            PriorityQueue<List<String>, int> frontier = new PriorityQueue<List<String>, int>();
            frontier.Enqueue(words, 2 * words.Count);
            while (frontier.Count > 0)
            {
                List<String> state = frontier.Dequeue();
                foreach (List<String> next in actions(state))
                {
                    if (next.Count == 1 && next[0] == goal)
                    {
                        return true;
                    }
                    if (!next.SequenceEqual(state))
                    {
                        frontier.Enqueue(next, 2 * next.Count);
                    }
                }
            }
            return false;
        }

        /**
         * @return true if beam search, with beam width b, reduces the words
         *         to the goal.
         */
        public bool beamSearchParsing(List<String> words, int b = 3)
        {
            List<List<String>> frontier = new List<List<String>> { words };
            while (frontier.Count > 0)
            {
                List<List<String>> next = new List<List<String>>();
                foreach (List<String> state in frontier)
                {
                    if (state.Count == 1 && state[0] == goal)
                    {
                        return true;
                    }
                    foreach (List<String> child in actions(state))
                    {
                        if (!child.SequenceEqual(state) && !next.Any(n => n.SequenceEqual(child)))
                        {
                            next.Add(child);
                        }
                    }
                }
                next.Sort(compare);
                frontier = next.Take(b).ToList();
            }
            return false;
        }

        // the shorter state first, then the order of the symbols
        private static int compare(List<String> a, List<String> b)
        {
            if (a.Count != b.Count)
            {
                return a.Count.CompareTo(b.Count);
            }
            for (int i = 0; i < a.Count; i++)
            {
                int c = string.CompareOrdinal(a[i], b[i]);
                if (c != 0)
                {
                    return c;
                }
            }
            return 0;
        }

        public override String ToString()
        {
            return "TextParsing(" + grammar + ")";
        }
    }
}
