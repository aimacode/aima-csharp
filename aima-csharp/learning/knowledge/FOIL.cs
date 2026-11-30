using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.knowledge
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 19.5.2.
     * <br>
     * <br>
     * A literal of FOIL, a predicate applied to terms: the terms that start
     * with a lowercase letter are variables, the others constants, as in
     * Father(x, Anne).
     *
     * @author Donato Meoli
     */
    public class Literal
    {
        private readonly string predicate;
        private readonly List<string> terms;

        public Literal(string predicate, params string[] terms)
        {
            this.predicate = predicate;
            this.terms = terms.ToList();
        }

        /**
         * @return the literal of "Father(x, y)".
         */
        public static Literal parse(string s)
        {
            int open = s.IndexOf('(');
            string predicate = s.Substring(0, open).Trim();
            string[] terms = s.Substring(open + 1, s.LastIndexOf(')') - open - 1).Split(',')
                .Select(t => t.Trim()).Where(t => t.Length > 0).ToArray();
            return new Literal(predicate, terms);
        }

        public static bool isVariable(string term)
        {
            return char.IsLower(term[0]);
        }

        public string getPredicate()
        {
            return predicate;
        }

        public List<string> getTerms()
        {
            return new List<string>(terms);
        }

        public int arity()
        {
            return terms.Count;
        }

        public IEnumerable<string> variables()
        {
            return terms.Where(isVariable);
        }

        /**
         * @return the literal with the variables bound by the substitution
         *         replaced by their values.
         */
        public Literal subst(Dictionary<string, string> theta)
        {
            return new Literal(predicate, terms.Select(t => isVariable(t) ? theta.GetValueOrDefault(t) ?? t : t).ToArray());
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
            Literal other = (Literal)o;
            return predicate == other.predicate && terms.SequenceEqual(other.terms);
        }

        public override int GetHashCode()
        {
            int hashCode = predicate.GetHashCode();
            foreach (string t in terms)
            {
                hashCode = unchecked(31 * hashCode + t.GetHashCode());
            }
            return hashCode;
        }

        public override string ToString()
        {
            return predicate + "(" + string.Join(", ", terms) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 19.5.2.
     * <br>
     * <br>
     * A Horn clause learned by FOIL: the target, the head, and the literals
     * of its body.
     *
     * @author Donato Meoli
     */
    public class HornClause
    {
        private readonly Literal head;
        private readonly List<Literal> body;

        public HornClause(Literal head, List<Literal> body)
        {
            this.head = head;
            this.body = body;
        }

        public Literal getHead()
        {
            return head;
        }

        public List<Literal> getBody()
        {
            return new List<Literal>(body);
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
            HornClause other = (HornClause)o;
            return head.Equals(other.head) && body.SequenceEqual(other.body);
        }

        public override int GetHashCode()
        {
            int hashCode = head.GetHashCode();
            foreach (Literal l in body)
            {
                hashCode = unchecked(31 * hashCode + l.GetHashCode());
            }
            return hashCode;
        }

        public override string ToString()
        {
            return string.Join(" & ", body) + " => " + head;
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 19.12,
     * page 793.<br>
     * <br>
     * <pre>
     * function FOIL(examples, target) returns a set of Horn clauses
     *   inputs: examples, set of examples
     *           target, a literal for the goal predicate
     *   local variables: clauses, set of clauses, initially empty
     *
     *   while examples contains positive examples do
     *     clause &larr; NEW-CLAUSE(examples, target)
     *     remove positive examples covered by clause from examples
     *     add clause to clauses
     *   return clauses
     *
     * function NEW-CLAUSE(examples, target) returns a Horn clause
     *   local variables: clause, a clause with target as head and an empty body
     *                    l, a literal to be added to the clause
     *                    extended_examples, a set of examples with values for new variables
     *
     *   extended_examples &larr; examples
     *   while extended_examples contains negative examples do
     *     l &larr; CHOOSE-LITERAL(NEW-LITERALS(clause), extended_examples)
     *     append l to the body of clause
     *     extended_examples &larr; set of examples created by applying EXTEND-EXAMPLE
     *       to each example in extended_examples
     *   return clause
     *
     * function EXTEND-EXAMPLE(example, literal) returns a set of examples
     *   if example satisfies literal
     *     then return the set of examples created by extending example with
     *       each possible constant value for each new variable in literal
     *   else return the empty set
     * </pre>
     * The FOIL algorithm for learning sets of first-order Horn clauses from
     * examples, over a knowledge base of ground facts (to which the examples
     * covered by each learned clause are added as facts of the target). An
     * example is a substitution of the variables of the target. The new
     * literals apply each predicate of the knowledge base to the variables of
     * the clause and to new ones, at least one of the clause; the literal
     * chosen is the first of maximum gain T (log<sub>2</sub>(p<sub>1</sub> /
     * (p<sub>1</sub> + n<sub>1</sub>)) - log<sub>2</sub>(p<sub>0</sub> /
     * (p<sub>0</sub> + n<sub>0</sub>))), where p and n count the positive
     * and negative bindings before and after the literal and T the positive
     * examples still covered.
     *
     * @author Donato Meoli
     */
    public class FOILContainer
    {
        private readonly List<Literal> facts = new List<Literal>();
        private readonly HashSet<Literal> factSet = new HashSet<Literal>();
        // the predicates with their arities, in the order of the facts
        private readonly List<(string predicate, int arity)> predicates = new List<(string predicate, int arity)>();
        private int counter;

        public FOILContainer(IEnumerable<Literal> facts = null)
        {
            foreach (Literal f in facts ?? Enumerable.Empty<Literal>())
            {
                tell(f);
            }
        }

        /**
         * Adds a ground fact to the knowledge base.
         */
        public void tell(Literal fact)
        {
            if (fact.variables().Any())
            {
                throw new ArgumentException("Not a ground fact: " + fact);
            }
            if (factSet.Add(fact))
            {
                facts.Add(fact);
            }
            if (!predicates.Contains((fact.getPredicate(), fact.arity())))
            {
                predicates.Add((fact.getPredicate(), fact.arity()));
            }
        }

        /**
         * @return the substitutions of the variables of the literal that make
         *         it one of the facts.
         */
        public IEnumerable<Dictionary<string, string>> ask(Literal query)
        {
            List<string> q = query.getTerms();
            foreach (Literal f in facts)
            {
                if (f.getPredicate() != query.getPredicate() || f.arity() != query.arity())
                {
                    continue;
                }
                List<string> values = f.getTerms();
                Dictionary<string, string> theta = new Dictionary<string, string>();
                bool matches = true;
                for (int i = 0; i < q.Count && matches; i++)
                {
                    if (Literal.isVariable(q[i]))
                    {
                        if (theta.TryGetValue(q[i], out string bound) && bound != values[i])
                        {
                            matches = false;
                        }
                        theta[q[i]] = values[i];
                    }
                    else if (q[i] != values[i])
                    {
                        matches = false;
                    }
                }
                if (matches)
                {
                    yield return theta;
                }
            }
        }

        public List<HornClause> foil(List<Dictionary<string, string>> positive, List<Dictionary<string, string>> negative,
            Literal target)
        {
            List<HornClause> clauses = new List<HornClause>();
            List<Dictionary<string, string>> pos = positive;
            while (pos.Count > 0)
            {
                HornClause clause = newClause(pos, negative, target, out List<Dictionary<string, string>> extendedPositive);
                pos = updateExamples(target, pos, extendedPositive);
                clauses.Add(clause);
            }
            return clauses;
        }

        /**
         * @param extendedPositive
         *            on return, the positive examples extended by the clause.
         * @return a clause that covers some positive examples and no negative
         *         one.
         */
        public HornClause newClause(List<Dictionary<string, string>> positive, List<Dictionary<string, string>> negative,
            Literal target, out List<Dictionary<string, string>> extendedPositive)
        {
            List<Literal> body = new List<Literal>();
            List<Dictionary<string, string>> pos = positive;
            List<Dictionary<string, string>> neg = negative;
            while (neg.Count > 0)
            {
                Literal l = chooseLiteral(newLiterals(target, body), pos, neg);
                body.Add(l);
                pos = pos.SelectMany(e => extendExample(e, l)).ToList();
                neg = neg.SelectMany(e => extendExample(e, l)).ToList();
            }
            extendedPositive = pos;
            return new HornClause(target, body);
        }

        /**
         * @return the extensions of the example, with the values of the new
         *         variables of the literal, that satisfy it.
         */
        public IEnumerable<Dictionary<string, string>> extendExample(Dictionary<string, string> example, Literal literal)
        {
            foreach (Dictionary<string, string> theta in ask(literal.subst(example)))
            {
                Dictionary<string, string> extended = new Dictionary<string, string>(theta);
                foreach (KeyValuePair<string, string> kv in example)
                {
                    extended[kv.Key] = kv.Value;
                }
                yield return extended;
            }
        }

        /**
         * @return the literals of the predicates of the knowledge base over
         *         the variables of the clause and new ones, with at least one
         *         variable of the clause, not already in its body.
         */
        public List<Literal> newLiterals(Literal head, List<Literal> body)
        {
            List<string> shared = new List<string>();
            foreach (Literal l in new[] { head }.Concat(body))
            {
                foreach (string v in l.variables())
                {
                    if (!shared.Contains(v))
                    {
                        shared.Add(v);
                    }
                }
            }
            List<Literal> literals = new List<Literal>();
            foreach ((string predicate, int arity) p in predicates)
            {
                List<string> terms = new List<string>(shared);
                for (int i = 0; i < p.arity - 1; i++)
                {
                    terms.Add("v_" + (++counter));
                }
                foreach (List<string> args in product(terms, p.arity))
                {
                    if (args.Any(a => shared.Contains(a)))
                    {
                        Literal l = new Literal(p.predicate, args.ToArray());
                        if (!body.Contains(l))
                        {
                            literals.Add(l);
                        }
                    }
                }
            }
            return literals;
        }

        /**
         * @return the first literal of maximum gain.
         */
        public Literal chooseLiteral(List<Literal> literals, List<Dictionary<string, string>> positive,
            List<Dictionary<string, string>> negative)
        {
            Literal best = null;
            double bestGain = double.NegativeInfinity;
            foreach (Literal l in literals)
            {
                double g = gain(l, positive, negative);
                if (best == null || g > bestGain)
                {
                    best = l;
                    bestGain = g;
                }
            }
            return best;
        }

        public double gain(Literal l, List<Dictionary<string, string>> positive, List<Dictionary<string, string>> negative)
        {
            int prePos = positive.Count;
            int preNeg = negative.Count;
            List<Dictionary<string, string>> postPos = positive.SelectMany(e => extendExample(e, l)).ToList();
            List<Dictionary<string, string>> postNeg = negative.SelectMany(e => extendExample(e, l)).ToList();
            if (prePos + preNeg == 0 || postPos.Count + postNeg.Count == 0)
            {
                return -1;
            }
            int T = positive.Count(e => postPos.Any(d => represents(d, e)));
            return T * (Math.Log2((double)postPos.Count / (postPos.Count + postNeg.Count) + 1e-12)
                - Math.Log2((double)prePos / (prePos + preNeg)));
        }

        /**
         * Adds to the knowledge base the examples covered by the extended
         * ones, as facts of the target.
         *
         * @return the examples not covered.
         */
        public List<Dictionary<string, string>> updateExamples(Literal target, List<Dictionary<string, string>> examples,
            List<Dictionary<string, string>> extendedExamples)
        {
            List<Dictionary<string, string>> uncovered = new List<Dictionary<string, string>>();
            foreach (Dictionary<string, string> e in examples)
            {
                if (extendedExamples.Any(d => represents(d, e)))
                {
                    tell(target.subst(e));
                }
                else
                {
                    uncovered.Add(e);
                }
            }
            return uncovered;
        }

        public bool contains(Literal fact)
        {
            return factSet.Contains(fact);
        }

        // the extended example agrees with the example on its variables
        private static bool represents(Dictionary<string, string> extended, Dictionary<string, string> example)
        {
            return example.All(kv => extended.TryGetValue(kv.Key, out string v) && v == kv.Value);
        }

        private static IEnumerable<List<string>> product(List<string> terms, int repeat)
        {
            if (repeat == 0)
            {
                yield return new List<string>();
                yield break;
            }
            foreach (List<string> rest in product(terms, repeat - 1))
            {
                foreach (string t in terms)
                {
                    List<string> args = new List<string>(rest) { t };
                    yield return args;
                }
            }
        }

        public override string ToString()
        {
            return "FOILContainer(" + facts.Count + " facts)";
        }
    }
}
