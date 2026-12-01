using System.Text;
using aima.core.util;

namespace aima.core.logic.propositional.kb.data
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 253.<br>
     * <br>
     * A conjunction of clauses, where each clause is a disjunction of literals.
     * Here we represent a conjunction of clauses as a set of clauses, where
     * each clause is a set of literals. In addition, a conjunction of clauses,
     * as implemented, are immutable.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class ConjunctionOfClauses
    {
        private readonly LinkedHashSet<Clause> clauses = new LinkedHashSet<Clause>();
        //
        private String cachedStringRep = null;
        private int cachedHashCode = -1;

        /**
         * Constructor.
         *
         * @param conjunctionOfClauses
         *            a collection of clauses that represent a conjunction.
         */
        public ConjunctionOfClauses(IEnumerable<Clause> conjunctionOfClauses)
        {
            this.clauses.UnionWith(conjunctionOfClauses);
        }

        /**
         * @return the number of clauses contained by this conjunction.
         */
        public int getNumberOfClauses()
        {
            return clauses.Count;
        }

        /**
         * @return the set of clauses contained by this conjunction.
         */
        public IReadOnlySet<Clause> getClauses()
        {
            return clauses;
        }

        /**
         * Create a new conjunction of clauses by taking the clauses from the
         * current conjunction and adding additional clauses to it.
         *
         * @param additionalClauses
         *            the additional clauses to be added to the existing set of
         *            clauses in order to create a new conjunction.
         * @return a new conjunction of clauses containing the existing and
         *         additional clauses passed in.
         */
        public ConjunctionOfClauses extend(IEnumerable<Clause> additionalClauses)
        {
            LinkedHashSet<Clause> extendedClauses = new LinkedHashSet<Clause>(clauses);
            extendedClauses.UnionWith(additionalClauses);
            return new ConjunctionOfClauses(extendedClauses);
        }

        public override String ToString()
        {
            if (cachedStringRep == null)
            {
                StringBuilder sb = new StringBuilder();
                bool first = true;
                sb.Append("{");
                foreach (Clause c in clauses)
                {
                    if (first)
                    {
                        first = false;
                    }
                    else
                    {
                        sb.Append(", ");
                    }
                    sb.Append(c);
                }
                sb.Append("}");
                cachedStringRep = sb.ToString();
            }
            return cachedStringRep;
        }

        public override int GetHashCode()
        {
            if (cachedHashCode == -1)
            {
                // As for a set, the hash code does not depend on the order of the clauses.
                int hash = 0;
                foreach (Clause c in clauses)
                {
                    hash = unchecked(hash + c.GetHashCode());
                }
                cachedHashCode = hash;
            }
            return cachedHashCode;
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
            if (!(othObj is ConjunctionOfClauses))
            {
                return false;
            }
            ConjunctionOfClauses othConjunctionOfClauses = (ConjunctionOfClauses)othObj;
            return othConjunctionOfClauses.clauses.Count == this.clauses.Count
                    && othConjunctionOfClauses.clauses.SetEquals(this.clauses);
        }
    }
}
