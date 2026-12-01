using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.knowledge
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 19.3,
     * page 773.<br>
     * <br>
     * <pre>
     * function VERSION-SPACE-LEARNING(examples) returns a version space
     *   local variables: V, the version space: the set of all hypotheses
     *
     *   V &larr; the set of all hypotheses
     *   for each example e in examples do
     *      if V is not empty then V &larr; VERSION-SPACE-UPDATE(V, e)
     *   return V
     *
     * function VERSION-SPACE-UPDATE(V, e) returns an updated version space
     *   V &larr; {h &isin; V : h is consistent with e}
     * </pre>
     * The version space learning algorithm, over the hypotheses built from
     * the values of the examples: each value of an attribute in a positive
     * example gives the test attribute = value, in a negative example the
     * test attribute &ne; value; a conjunction tests one value of each
     * attribute of a set of attributes (the empty one being always true), and
     * a hypothesis is the disjunction of a set of conjunctions (the empty one
     * being always false), so that with no examples the version space holds
     * at least these two hypotheses. As the space is exponential, it is meant
     * for small problems.
     *
     * @author Donato Meoli
     */
    public static class VersionSpaceLearning
    {
        public static List<Hypothesis> learn(List<KnowledgeExample> examples)
        {
            List<Hypothesis> V = allHypotheses(examples);
            foreach (KnowledgeExample e in examples)
            {
                if (V.Count > 0)
                {
                    V = update(V, e);
                }
            }
            return V;
        }

        public static List<Hypothesis> update(List<Hypothesis> V, KnowledgeExample e)
        {
            return V.Where(h => h.isConsistent(e)).ToList();
        }

        public static List<Hypothesis> allHypotheses(List<KnowledgeExample> examples)
        {
            List<(string attribute, List<string> values)> values = valuesTable(examples);
            // the empty conjunction, which is always true
            List<Dictionary<string, string>> conjunctions = new List<Dictionary<string, string>>
            {
                new Dictionary<string, string>()
            };
            foreach (List<(string attribute, List<string> values)> subset in CurrentBestLearning.powerSet(values))
            {
                conjunctions.AddRange(attributeCombinations(subset, 0));
            }
            // the empty disjunction, which is always false
            List<Hypothesis> hypotheses = new List<Hypothesis> { new Hypothesis() };
            hypotheses.AddRange(CurrentBestLearning.powerSet(conjunctions).Select(s => new Hypothesis(s)));
            return hypotheses;
        }

        /**
         * @return for each attribute, in the order of the examples, its tests:
         *         "value" for the values of the positive examples, "!value"
         *         for those of the negative ones.
         */
        public static List<(string attribute, List<string> values)> valuesTable(List<KnowledgeExample> examples)
        {
            List<(string, List<string>)> table = new List<(string, List<string>)>();
            Dictionary<string, List<string>> byAttribute = new Dictionary<string, List<string>>();
            foreach (KnowledgeExample e in examples)
            {
                foreach (string k in e.getAttributeNames())
                {
                    if (!byAttribute.TryGetValue(k, out List<string> list))
                    {
                        list = new List<string>();
                        byAttribute[k] = list;
                        table.Add((k, list));
                    }
                    string test = (e.isPositive() ? "" : "!") + e.get(k);
                    if (!list.Contains(test))
                    {
                        list.Add(test);
                    }
                }
            }
            return table;
        }

        // the conjunctions with one test for each attribute of the subset
        private static List<Dictionary<string, string>> attributeCombinations(
            List<(string attribute, List<string> values)> subset, int i)
        {
            if (i == subset.Count)
            {
                return new List<Dictionary<string, string>> { new Dictionary<string, string>() };
            }
            List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
            foreach (string v in subset[i].values)
            {
                foreach (Dictionary<string, string> rest in attributeCombinations(subset, i + 1))
                {
                    Dictionary<string, string> d = new Dictionary<string, string>(rest);
                    d[subset[i].attribute] = v;
                    result.Add(d);
                }
            }
            return result;
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 19.8,
     * page 786.<br>
     * <br>
     * <pre>
     * function MINIMAL-CONSISTENT-DET(E, A) returns a set of attributes
     *   inputs: E, a set of examples
     *           A, a set of attributes, of size n
     *
     *   for i = 0 to n do
     *     for each subset A<sub>i</sub> of A of size i do
     *       if CONSISTENT-DET?(A<sub>i</sub>, E) then return A<sub>i</sub>
     *
     * function CONSISTENT-DET?(A, E) returns a truth value
     *   inputs: A, a set of attributes
     *           E, a set of examples
     *   local variables: H, a hash table
     *
     *   for each example e in E do
     *     if some example in H has the same values as e for the attributes A
     *        but a different classification then return false
     *     store the class of e in H, indexed by the values for attributes A of the example e
     *   return true
     * </pre>
     * An algorithm for finding a minimal consistent determination.
     *
     * @author Donato Meoli
     */
    public static class MinimalConsistentDet
    {
        public static HashSet<string> find(List<KnowledgeExample> E, List<string> A)
        {
            for (int i = 0; i <= A.Count; i++)
            {
                List<List<string>> subsets = i == 0 ? new List<List<string>> { new List<string>() }
                    : CurrentBestLearning.powerSet(A).Where(s => s.Count == i).ToList();
                foreach (List<string> Ai in subsets)
                {
                    if (consistentDet(Ai, E))
                    {
                        return new HashSet<string>(Ai);
                    }
                }
            }
            return null;
        }

        public static bool consistentDet(List<string> A, List<KnowledgeExample> E)
        {
            Dictionary<string, object> H = new Dictionary<string, object>();
            foreach (KnowledgeExample e in E)
            {
                string key = string.Join("\u0001", A.Select(a => e.get(a)));
                if (H.TryGetValue(key, out object goal) && !Equals(goal, e.getGoal()))
                {
                    return false;
                }
                H[key] = e.getGoal();
            }
            return true;
        }
    }
}
