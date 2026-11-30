using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.knowledge
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 19.2,
     * page 771.<br>
     * <br>
     * <pre>
     * function CURRENT-BEST-LEARNING(examples, h) returns a hypothesis or fail
     *   if examples is empty then
     *      return h
     *   e &larr; FIRST(examples)
     *   if e is consistent with h then
     *      return CURRENT-BEST-LEARNING(REST(examples), h)
     *   else if e is a false positive for h then
     *     for each h' in specializations of h consistent with examples seen so far do
     *         h'' &larr; CURRENT-BEST-LEARNING(REST(examples), h')
     *         if h'' &ne; fail then return h''
     *   else if e is a false negative for h then
     *     for each h' in generalizations of h consistent with examples seen so far do
     *         h'' &larr; CURRENT-BEST-LEARNING(REST(examples), h')
     *         if h'' &ne; fail then return h''
     *   return fail
     * </pre>
     * The current-best-hypothesis search algorithm. A specialization adds to
     * a conjunction the negated test of a value of an example seen so far; a
     * generalization drops disjuncts or tests, or adds as a new disjunct a
     * conjunction of tests of the false negative that no negative example
     * satisfies. The candidates are tried in a random order, as in
     * aima-python, so the result depends on the random generator; fail is
     * null.
     *
     * @author Donato Meoli
     */
    public static class CurrentBestLearning
    {
        public static Hypothesis learn(List<KnowledgeExample> examples, Hypothesis h, Random random)
        {
            return learn(examples, 0, h, new List<KnowledgeExample>(), random);
        }

        private static Hypothesis learn(List<KnowledgeExample> examples, int first, Hypothesis h,
            List<KnowledgeExample> examplesSoFar, Random random)
        {
            if (first == examples.Count)
            {
                return h;
            }
            KnowledgeExample e = examples[first];
            List<KnowledgeExample> soFar = new List<KnowledgeExample>(examplesSoFar) { e };
            if (h.isConsistent(e))
            {
                return learn(examples, first + 1, h, soFar, random);
            }
            List<Hypothesis> candidates = h.isFalsePositive(e) ? specializations(soFar, h) : generalizations(soFar, h);
            shuffle(candidates, random);
            foreach (Hypothesis h2 in candidates)
            {
                Hypothesis h3 = learn(examples, first + 1, h2, soFar, random);
                if (h3 != null)
                {
                    return h3;
                }
            }
            return null;
        }

        /**
         * @return the hypotheses with one more negated test in one of the
         *         conjunctions, consistent with the examples.
         */
        public static List<Hypothesis> specializations(List<KnowledgeExample> examplesSoFar, Hypothesis h)
        {
            List<Hypothesis> hypotheses = new List<Hypothesis>();
            List<Dictionary<string, string>> disjuncts = h.getDisjuncts();
            for (int i = 0; i < disjuncts.Count; i++)
            {
                foreach (KnowledgeExample e in examplesSoFar)
                {
                    foreach (string k in e.getAttributeNames())
                    {
                        if (disjuncts[i].ContainsKey(k))
                        {
                            continue;
                        }
                        List<Dictionary<string, string>> h3 = h.getDisjuncts();
                        h3[i][k] = "!" + e.get(k);
                        Hypothesis candidate = new Hypothesis(h3);
                        if (candidate.isConsistent(examplesSoFar))
                        {
                            hypotheses.Add(candidate);
                        }
                    }
                }
            }
            return hypotheses;
        }

        /**
         * @return the hypotheses without some disjuncts, or without some tests
         *         of a conjunction, consistent with the examples, and those
         *         with a new disjunct for the last example.
         */
        public static List<Hypothesis> generalizations(List<KnowledgeExample> examplesSoFar, Hypothesis h)
        {
            List<Hypothesis> hypotheses = new List<Hypothesis>();
            List<Dictionary<string, string>> disjuncts = h.getDisjuncts();
            foreach (List<int> removed in powerSet(Enumerable.Range(0, disjuncts.Count).ToList()))
            {
                Hypothesis candidate = new Hypothesis(disjuncts.Where((d, j) => !removed.Contains(j)));
                if (candidate.isConsistent(examplesSoFar))
                {
                    hypotheses.Add(candidate);
                }
            }
            for (int i = 0; i < disjuncts.Count; i++)
            {
                foreach (List<string> attrs in powerSet(disjuncts[i].Keys.ToList()))
                {
                    Dictionary<string, string> d2 = disjuncts[i].Where(kv => !attrs.Contains(kv.Key))
                        .ToDictionary(kv => kv.Key, kv => kv.Value);
                    if (new Hypothesis(d2).isConsistent(examplesSoFar))
                    {
                        List<Dictionary<string, string>> h3 = h.getDisjuncts();
                        h3[i] = d2;
                        hypotheses.Add(new Hypothesis(h3));
                    }
                }
            }
            hypotheses.AddRange(addOr(examplesSoFar, h));
            return hypotheses;
        }

        /**
         * @return the hypotheses with a new disjunct, a conjunction of tests of
         *         the last example that no negative example satisfies.
         */
        public static List<Hypothesis> addOr(List<KnowledgeExample> examplesSoFar, Hypothesis h)
        {
            List<Hypothesis> ors = new List<Hypothesis>();
            KnowledgeExample e = examplesSoFar[examplesSoFar.Count - 1];
            foreach (List<string> c in powerSet(e.getAttributeNames()))
            {
                Dictionary<string, string> d = c.ToDictionary(k => k, k => e.get(k).ToString());
                if (examplesSoFar.Where(x => !x.isPositive()).All(x => !Hypothesis.satisfies(x, d)))
                {
                    List<Dictionary<string, string>> h3 = h.getDisjuncts();
                    h3.Add(d);
                    ors.Add(new Hypothesis(h3));
                }
            }
            return ors;
        }

        /**
         * @return the nonempty subsets of the items, by size and then in the
         *         order of the items.
         */
        public static List<List<T>> powerSet<T>(List<T> items)
        {
            List<List<T>> subsets = new List<List<T>>();
            for (int size = 1; size <= items.Count; size++)
            {
                combinations(items, size, 0, new List<T>(), subsets);
            }
            return subsets;
        }

        private static void combinations<T>(List<T> items, int size, int start, List<T> current, List<List<T>> result)
        {
            if (current.Count == size)
            {
                result.Add(new List<T>(current));
                return;
            }
            for (int i = start; i < items.Count; i++)
            {
                current.Add(items[i]);
                combinations(items, size, i + 1, current, result);
                current.RemoveAt(current.Count - 1);
            }
        }

        private static void shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }
    }
}
