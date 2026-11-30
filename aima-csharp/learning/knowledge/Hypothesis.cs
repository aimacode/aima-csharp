using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.knowledge
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 19.1.
     * <br>
     * <br>
     * An example for the logical formulation of learning: the values of its
     * attributes and of its goal (a classification, true or false, for the
     * hypotheses of Section 19.1 of the 3rd edition).
     *
     * @author Donato Meoli
     */
    public class KnowledgeExample
    {
        private readonly List<string> names = new List<string>();
        private readonly Dictionary<string, object> values = new Dictionary<string, object>();
        private readonly object goal;

        /**
         * @param attributes
         *            the attributes and their values, in order.
         * @param goal
         *            the value of the goal.
         */
        public KnowledgeExample(IEnumerable<(string name, object value)> attributes, object goal)
        {
            foreach ((string name, object value) a in attributes)
            {
                names.Add(a.name);
                values[a.name] = a.value;
            }
            this.goal = goal;
        }

        public List<string> getAttributeNames()
        {
            return new List<string>(names);
        }

        public object get(string attribute)
        {
            if (!values.TryGetValue(attribute, out object value))
            {
                throw new ArgumentException("No such attribute " + attribute);
            }
            return value;
        }

        public object getGoal()
        {
            return goal;
        }

        /**
         * @return true if the goal is true.
         */
        public bool isPositive()
        {
            return goal is bool b && b;
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            KnowledgeExample other = (KnowledgeExample)o;
            return Equals(goal, other.goal) && values.Count == other.values.Count
                && values.All(kv => other.values.TryGetValue(kv.Key, out object v) && Equals(v, kv.Value));
        }

        public override int GetHashCode()
        {
            int hashCode = goal == null ? 0 : goal.GetHashCode();
            foreach (KeyValuePair<string, object> kv in values)
            {
                hashCode = unchecked(hashCode + (kv.Key.GetHashCode() ^ (kv.Value == null ? 0 : kv.Value.GetHashCode())));
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "{" + string.Join(", ", names.Select(n => n + ": " + values.GetValueOrDefault(n))) + ", GOAL: " + goal + "}";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 19.1.
     * <br>
     * <br>
     * A hypothesis in disjunctive normal form: a disjunction of conjunctions,
     * each a set of tests of an attribute, attribute = value or, with the
     * value written "!value", attribute &ne; value. An example is classified
     * as positive if it satisfies one of the conjunctions; the empty
     * conjunction is satisfied by every example, the empty disjunction by
     * none.
     *
     * @author Donato Meoli
     */
    public class Hypothesis
    {
        private readonly List<Dictionary<string, string>> disjuncts;

        public Hypothesis(params Dictionary<string, string>[] disjuncts)
        {
            this.disjuncts = disjuncts.Select(d => new Dictionary<string, string>(d)).ToList();
        }

        public Hypothesis(IEnumerable<Dictionary<string, string>> disjuncts) : this(disjuncts.ToArray())
        {

        }

        public List<Dictionary<string, string>> getDisjuncts()
        {
            return disjuncts.Select(d => new Dictionary<string, string>(d)).ToList();
        }

        public int size()
        {
            return disjuncts.Count;
        }

        /**
         * @return true if the example satisfies the conjunction.
         */
        public static bool satisfies(KnowledgeExample e, Dictionary<string, string> conjunction)
        {
            foreach (KeyValuePair<string, string> test in conjunction)
            {
                string value = e.get(test.Key).ToString();
                if (test.Value.StartsWith("!"))
                {
                    if (value == test.Value.Substring(1))
                    {
                        return false;
                    }
                }
                else if (value != test.Value)
                {
                    return false;
                }
            }
            return true;
        }

        /**
         * @return the classification of the example by the hypothesis.
         */
        public bool guess(KnowledgeExample e)
        {
            return disjuncts.Any(d => satisfies(e, d));
        }

        public bool isConsistent(KnowledgeExample e)
        {
            return e.isPositive() == guess(e);
        }

        public bool isFalsePositive(KnowledgeExample e)
        {
            return guess(e) && !e.isPositive();
        }

        public bool isFalseNegative(KnowledgeExample e)
        {
            return e.isPositive() && !guess(e);
        }

        public bool isConsistent(IEnumerable<KnowledgeExample> examples)
        {
            return examples.All(e => isConsistent(e));
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            Hypothesis other = (Hypothesis)o;
            if (disjuncts.Count != other.disjuncts.Count)
            {
                return false;
            }
            for (int i = 0; i < disjuncts.Count; i++)
            {
                Dictionary<string, string> a = disjuncts[i];
                Dictionary<string, string> b = other.disjuncts[i];
                if (a.Count != b.Count || !a.All(kv => b.TryGetValue(kv.Key, out string v) && v == kv.Value))
                {
                    return false;
                }
            }
            return true;
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            foreach (Dictionary<string, string> d in disjuncts)
            {
                int h = 0;
                foreach (KeyValuePair<string, string> kv in d)
                {
                    h = unchecked(h + (kv.Key.GetHashCode() ^ kv.Value.GetHashCode()));
                }
                hashCode = unchecked(31 * hashCode + h);
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "[" + string.Join(" | ", disjuncts.Select(d => "{" + string.Join(", ",
                d.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + ": " + kv.Value)) + "}")) + "]";
        }
    }
}
