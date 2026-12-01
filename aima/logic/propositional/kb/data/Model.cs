using System.Text;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.kb.data
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): pages 240,
     * 245.<br>
     * <br>
     * Models are mathematical abstractions, each of which simply fixes the
     * truth or falsehood of every relevant sentence. In propositional logic, a
     * model simply fixes the <b>truth value</b> - <em>true</em> or
     * <em>false</em> - for every proposition symbol.<br>
     * <br>
     * Models as implemented here can represent partial assignments to the set
     * of proposition symbols in a Knowledge Base (i.e. a partial model). A
     * value of null means that the value of a symbol, or of a sentence, is
     * unknown under the model.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class Model : PLVisitor<bool?, bool?>
    {
        private readonly Dictionary<PropositionSymbol, bool> assignments = new Dictionary<PropositionSymbol, bool>();

        /**
         * Default Constructor.
         */
        public Model()
        {

        }

        public Model(IDictionary<PropositionSymbol, bool> values)
        {
            foreach (KeyValuePair<PropositionSymbol, bool> e in values)
            {
                assignments[e.Key] = e.Value;
            }
        }

        public bool? getValue(PropositionSymbol symbol)
        {
            if (assignments.TryGetValue(symbol, out bool value))
            {
                return value;
            }
            return null;
        }

        public bool isTrue(PropositionSymbol symbol)
        {
            return getValue(symbol) == true;
        }

        public bool isFalse(PropositionSymbol symbol)
        {
            return getValue(symbol) == false;
        }

        /**
         * @return a new model with the same assignments as this one.
         */
        public Model copy()
        {
            return new Model(this.assignments);
        }

        public Model union(PropositionSymbol symbol, bool b)
        {
            Model m = new Model(this.assignments);
            m.assignments[symbol] = b;
            return m;
        }

        public Model unionInPlace(PropositionSymbol symbol, bool b)
        {
            assignments[symbol] = b;
            return this;
        }

        public bool remove(PropositionSymbol p)
        {
            return assignments.Remove(p);
        }

        public bool isTrue(Sentence s)
        {
            return s.accept<bool?, bool?>(this, null) == true;
        }

        public bool isFalse(Sentence s)
        {
            return s.accept<bool?, bool?>(this, null) == false;
        }

        public bool isUnknown(Sentence s)
        {
            return s.accept<bool?, bool?>(this, null) == null;
        }

        public Model flip(PropositionSymbol s)
        {
            if (isTrue(s))
            {
                return union(s, false);
            }
            if (isFalse(s))
            {
                return union(s, true);
            }
            return this;
        }

        public IReadOnlyCollection<PropositionSymbol> getAssignedSymbols()
        {
            return assignments.Keys;
        }

        /**
         * Determine if the model satisfies a set of clauses.
         *
         * @param clauses
         *            a set of propositional clauses.
         * @return if the model satisfies the clauses, false otherwise.
         */
        public bool satisfies(IEnumerable<Clause> clauses)
        {
            foreach (Clause c in clauses)
            {
                // All must to be true
                if (determineValue(c) != true)
                {
                    return false;
                }
            }
            return true;
        }

        /**
         * Determine based on the current assignments within the model, whether
         * a clause is known to be true, false, or unknown.
         *
         * @param c
         *            a propositional clause.
         * @return true, if the clause is known to be true under the model's
         *         assignments. false, if the clause is known to be false under
         *         the model's assignments. null, if it is unknown whether the
         *         clause is true or false under the model's current
         *         assignments.
         */
        public bool? determineValue(Clause c)
        {
            bool? result = null; // i.e. unknown
            if (c.isTautology())
            {
                // Test independent of the model's assignments.
                result = true;
            }
            else if (c.isFalse())
            {
                // Test independent of the model's assignments.
                result = false;
            }
            else
            {
                bool unassignedSymbols = false;
                foreach (Literal literal in c.getLiterals())
                {
                    PropositionSymbol symbol = literal.getAtomicSentence();
                    if (!assignments.TryGetValue(symbol, out bool value))
                    {
                        unassignedSymbols = true;
                    }
                    else if (value == literal.isPositiveLiteral())
                    {
                        result = true;
                        break;
                    }
                }
                if (result == null && !unassignedSymbols)
                {
                    // If truth not determined and there are no
                    // unassigned symbols then we can determine falsehood
                    // (i.e. all of its literals are assigned false under the
                    // model)
                    result = false;
                }
            }
            return result;
        }

        public override String ToString()
        {
            // Sorted by symbol, so that the representation does not depend on
            // the order of the assignments.
            StringBuilder sb = new StringBuilder("{");
            bool first = true;
            foreach (KeyValuePair<PropositionSymbol, bool> e in assignments.OrderBy(kv => kv.Key.getSymbol(), StringComparer.Ordinal))
            {
                if (!first)
                {
                    sb.Append(", ");
                }
                first = false;
                sb.Append(e.Key).Append('=').Append(e.Value ? "true" : "false");
            }
            sb.Append("}");
            return sb.ToString();
        }

        // START-PLVisitor

        public bool? visitPropositionSymbol(PropositionSymbol s, bool? arg)
        {
            if (s.isAlwaysTrue())
            {
                return true;
            }
            if (s.isAlwaysFalse())
            {
                return false;
            }
            return getValue(s);
        }

        public bool? visitUnarySentence(ComplexSentence fs, bool? arg)
        {
            bool? negatedValue = fs.getSimplerSentence(0).accept<bool?, bool?>(this, null);
            return (negatedValue != null) ? (bool?)!negatedValue.Value : null;
        }

        public bool? visitBinarySentence(ComplexSentence bs, bool? arg)
        {
            bool? firstValue = bs.getSimplerSentence(0).accept<bool?, bool?>(this, null);
            bool? secondValue = bs.getSimplerSentence(1).accept<bool?, bool?>(this, null);
            bool bothValuesKnown = firstValue != null && secondValue != null;
            Connective connective = bs.getConnective();
            if (connective == Connective.AND)
            {
                return firstValue == false || secondValue == false ? (bool?)false : (bothValuesKnown ? (bool?)true : null);
            }
            else if (connective == Connective.OR)
            {
                return firstValue == true || secondValue == true ? (bool?)true : (bothValuesKnown ? (bool?)false : null);
            }
            else if (connective == Connective.IMPLICATION)
            {
                return firstValue == false || secondValue == true ? (bool?)true : (bothValuesKnown ? (bool?)false : null);
            }
            else if (connective == Connective.BICONDITIONAL)
            {
                return bothValuesKnown ? (bool?)(firstValue == secondValue) : null;
            }
            return null;
        }

        // END-PLVisitor
    }
}
