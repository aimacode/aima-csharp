using System.Text;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.kb.data
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 253.<br>
     * <br>
     * A Clause: A disjunction of literals. Here we view a Clause as a set of
     * literals. This respects the restriction, under resolution, that a
     * resulting clause should contain only 1 copy of a resulting literal. In
     * addition, clauses, as implemented, are immutable.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class Clause
    {
        public static readonly Clause EMPTY = new Clause();
        //
        private readonly LinkedHashSet<Literal> literals = new LinkedHashSet<Literal>();
        //
        private readonly LinkedHashSet<PropositionSymbol> cachedPositiveSymbols = new LinkedHashSet<PropositionSymbol>();
        private readonly LinkedHashSet<PropositionSymbol> cachedNegativeSymbols = new LinkedHashSet<PropositionSymbol>();
        private readonly LinkedHashSet<PropositionSymbol> cachedSymbols = new LinkedHashSet<PropositionSymbol>();
        //
        private bool? cachedIsTautologyResult = null;
        private String cachedStringRep = null;
        private int cachedHashCode = -1;

        /**
         * Default constructor - i.e. the empty clause, which is 'False'.
         */
        public Clause() : this(new List<Literal>())
        {

        }

        /**
         * Construct a clause from the given literals. Note: literals the are
         * always 'False' (i.e. False or ~True) are not added to the
         * instantiated clause.
         *
         * @param literals
         *            the literals to be added to the clause.
         */
        public Clause(params Literal[] literals) : this((IEnumerable<Literal>)literals)
        {

        }

        /**
         * Construct a clause from the given literals. Note: literals the are
         * always 'False' (i.e. False or ~True) are not added to the
         * instantiated clause.
         *
         * @param literals
         *            the literals to be added to the clause.
         */
        public Clause(IEnumerable<Literal> literals)
        {
            foreach (Literal l in literals)
            {
                if (l.isAlwaysFalse())
                {
                    // Don't add literals of the form
                    // False | ~True
                    continue;
                }
                if (this.literals.Add(l))
                {
                    // Only add to caches if not already added
                    if (l.isPositiveLiteral())
                    {
                        this.cachedPositiveSymbols.Add(l.getAtomicSentence());
                    }
                    else
                    {
                        this.cachedNegativeSymbols.Add(l.getAtomicSentence());
                    }
                }
            }
            cachedSymbols.UnionWith(cachedPositiveSymbols);
            cachedSymbols.UnionWith(cachedNegativeSymbols);
        }

        /**
         * If a clause is empty - a disjunction of no disjuncts - it is
         * equivalent to 'False' because a disjunction is true only if at least
         * one of its disjuncts is true.
         *
         * @return true if an empty clause, false otherwise.
         */
        public bool isFalse()
        {
            return isEmpty();
        }

        /**
         * @return true if the clause is empty (i.e. 'False'), false otherwise.
         */
        public bool isEmpty()
        {
            return literals.Count == 0;
        }

        /**
         * Determine if a clause is unit, i.e. contains a single literal.
         *
         * @return true if the clause is unit, false otherwise.
         */
        public bool isUnitClause()
        {
            return literals.Count == 1;
        }

        /**
         * Determine if a definite clause. A definite clause is a disjunction of
         * literals of which <i>exactly one is positive</i>. <q>For example, the
         * clause (&not;L<sub>1,1</sub> &or; &not;Breeze &or; B<sub>1,1</sub>)
         * is a definite clause, whereas (&not;B<sub>1,1</sub> &or;
         * P<sub>1,2</sub> &or; P<sub>2,1</sub>) is not.</q>
         *
         * @return true if a definite clause, false otherwise.
         */
        public bool isDefiniteClause()
        {
            return cachedPositiveSymbols.Count == 1;
        }

        /**
         * Determine if an implication definite clause. An implication definite
         * clause is disjunction of literals of which exactly 1 is positive and
         * there is 1 or more negative literals.
         *
         * @return true if an implication definite clause, false otherwise.
         */
        public bool isImplicationDefiniteClause()
        {
            return isDefiniteClause() && cachedNegativeSymbols.Count >= 1;
        }

        /**
         * Determine if a Horn clause. A horn clause is a disjunction of literals
         * of which <i>at most one is positive</i>.
         *
         * @return true if a Horn clause, false otherwise.
         */
        public bool isHornClause()
        {
            return !isEmpty() && cachedPositiveSymbols.Count <= 1;
        }

        /**
         * Clauses with no positive literals are called <b>goal clauses</b>.
         *
         * @return true if a Goal clause, false otherwise.
         */
        public bool isGoalClause()
        {
            return !isEmpty() && cachedPositiveSymbols.Count == 0;
        }

        /**
         * Determine if the clause represents a tautology, of which the
         * following are examples:<br>
         *
         * <pre>
         * {..., True, ...}
         * {..., ~False, ...}
         * {..., P, ..., ~P, ...}
         * </pre>
         *
         * @return true if the clause represents a tautology, false otherwise.
         */
        public bool isTautology()
        {
            if (cachedIsTautologyResult == null)
            {
                foreach (Literal l in literals)
                {
                    if (l.isAlwaysTrue())
                    {
                        // {..., True, ...} is a tautology.
                        // {..., ~False, ...} is a tautology
                        cachedIsTautologyResult = true;
                    }
                }
                // If we still don't know
                if (cachedIsTautologyResult == null)
                {
                    // P | ~P is always true.
                    cachedIsTautologyResult = cachedPositiveSymbols.Overlaps(cachedNegativeSymbols);
                }
            }
            return cachedIsTautologyResult.Value;
        }

        /**
         * @return the number of literals contained by the clause.
         */
        public int getNumberLiterals()
        {
            return literals.Count;
        }

        /**
         * @return the number of positive literals contained by the clause.
         */
        public int getNumberPositiveLiterals()
        {
            return cachedPositiveSymbols.Count;
        }

        /**
         * @return the number of negative literals contained by the clause.
         */
        public int getNumberNegativeLiterals()
        {
            return cachedNegativeSymbols.Count;
        }

        /**
         * @return the set of literals making up the clause.
         */
        public IReadOnlySet<Literal> getLiterals()
        {
            return literals;
        }

        /**
         * @return the set of symbols from the clause's positive and negative
         *         literals.
         */
        public IReadOnlySet<PropositionSymbol> getSymbols()
        {
            return cachedSymbols;
        }

        /**
         * @return the set of symbols from the clause's positive literals.
         */
        public IReadOnlySet<PropositionSymbol> getPositiveSymbols()
        {
            return cachedPositiveSymbols;
        }

        /**
         * @return the set of symbols from the clause's negative literals.
         */
        public IReadOnlySet<PropositionSymbol> getNegativeSymbols()
        {
            return cachedNegativeSymbols;
        }

        /**
         * @return true if the given symbol occurs in a positive literal of the
         *         clause.
         */
        public bool hasPositiveSymbol(PropositionSymbol symbol)
        {
            return cachedPositiveSymbols.Contains(symbol);
        }

        /**
         * @return true if the given symbol occurs in a negative literal of the
         *         clause.
         */
        public bool hasNegativeSymbol(PropositionSymbol symbol)
        {
            return cachedNegativeSymbols.Contains(symbol);
        }

        public override String ToString()
        {
            if (cachedStringRep == null)
            {
                StringBuilder sb = new StringBuilder();
                bool first = true;
                sb.Append("{");
                foreach (Literal l in literals)
                {
                    if (first)
                    {
                        first = false;
                    }
                    else
                    {
                        sb.Append(", ");
                    }
                    sb.Append(l);
                }
                sb.Append("}");
                cachedStringRep = sb.ToString();
            }
            return cachedStringRep;
        }

        public override bool Equals(Object othObj)
        {
            if (null == othObj)
            {
                return false;
            }
            if (this == othObj)
            {
                return true;
            }
            if (!(othObj is Clause))
            {
                return false;
            }
            Clause othClause = (Clause)othObj;
            return othClause.literals.Count == this.literals.Count && othClause.literals.SetEquals(this.literals);
        }

        public override int GetHashCode()
        {
            if (cachedHashCode == -1)
            {
                // As for a set, the hash code does not depend on the order of the literals.
                int hash = 0;
                foreach (Literal l in literals)
                {
                    hash = unchecked(hash + l.GetHashCode());
                }
                cachedHashCode = hash;
            }
            return cachedHashCode;
        }
    }
}
