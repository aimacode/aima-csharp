namespace aima.core.logic.propositional.inference
{
    /**
     * The clause database of {@link CDCL}, with the lazy data structure of the
     * two watched literals (M. W. Moskewicz, C. F. Madigan, Y. Zhao, L. Zhang
     * and S. Malik, "Chaff: Engineering an Efficient SAT Solver", DAC 2001).
     * Each clause of two or more literals watches two of them, kept in its
     * first two positions, and is visited only when one of the two becomes
     * false: until then at most n - 2 of its literals are false, so it can be
     * neither unit nor in conflict.<br>
     * <br>
     * A literal is an int, 2 v for the positive literal of the variable v and
     * 2 v + 1 for the negative one; the value of a literal is 1 (true), 0
     * (false) or -1 (unassigned).
     *
     * @author Donato Meoli
     */
    public class TwoWLClauseDatabase
    {
        private readonly List<int[]> clauses = new List<int[]>();
        // watches[l]: the clauses watching the literal l
        private readonly List<List<int>> watches = new List<List<int>>();

        public TwoWLClauseDatabase(int numberOfVariables)
        {
            for (int l = 0; l < 2 * numberOfVariables; l++)
            {
                watches.Add(new List<int>());
            }
        }

        public static int literal(int variable, bool positive)
        {
            return 2 * variable + (positive ? 0 : 1);
        }

        public static int variable(int literal)
        {
            return literal >> 1;
        }

        public static bool isPositive(int literal)
        {
            return (literal & 1) == 0;
        }

        public static int negate(int literal)
        {
            return literal ^ 1;
        }

        /**
         * Adds a clause (with no repeated literals), whose first two literals
         * become the watched ones, and returns its index. A clause of one
         * literal is stored but not watched: the solver assigns it at level 0.
         */
        public int add(int[] clause)
        {
            int index = clauses.Count;
            clauses.Add(clause);
            if (clause.Length >= 2)
            {
                watches[clause[0]].Add(index);
                watches[clause[1]].Add(index);
            }
            return index;
        }

        public int[] getClause(int index)
        {
            return clauses[index];
        }

        public int size()
        {
            return clauses.Count;
        }

        /** The indices of the clauses watching the literal. */
        public IReadOnlyList<int> getWatching(int literal)
        {
            return watches[literal];
        }

        public int getFirstWatched(int index)
        {
            return clauses[index][0];
        }

        public int getSecondWatched(int index)
        {
            int[] c = clauses[index];
            return c.Length >= 2 ? c[1] : c[0];
        }

        /**
         * Visits the clauses watching the literal that has just become false:
         * each of them either finds a new literal to watch, not false, or is
         * unit, and then its other watched literal is assigned through
         * assign(literal, clause index), or is in conflict.
         *
         * @return the index of a clause in conflict, or -1.
         */
        public int propagate(int falsified, Func<int, int> value, Action<int, int> assign)
        {
            List<int> ws = watches[falsified];
            int i = 0;
            int j = 0;
            int conflict = -1;
            while (i < ws.Count)
            {
                int ci = ws[i++];
                int[] c = clauses[ci];
                // keep the falsified literal in the second position
                if (c[0] == falsified)
                {
                    c[0] = c[1];
                    c[1] = falsified;
                }
                // the clause is already true
                if (value(c[0]) == 1)
                {
                    ws[j++] = ci;
                    continue;
                }
                // look for a new literal to watch, not false
                bool found = false;
                for (int k = 2; k < c.Length; k++)
                {
                    if (value(c[k]) != 0)
                    {
                        c[1] = c[k];
                        c[k] = falsified;
                        watches[c[1]].Add(ci);
                        found = true;
                        break;
                    }
                }
                if (found)
                {
                    continue;
                }
                ws[j++] = ci;
                if (value(c[0]) == 0)
                {
                    // every literal is false: a conflict
                    conflict = ci;
                    while (i < ws.Count)
                    {
                        ws[j++] = ws[i++];
                    }
                    break;
                }
                // the clause is unit
                assign(c[0], ci);
            }
            ws.RemoveRange(j, ws.Count - j);
            return conflict;
        }
    }
}
