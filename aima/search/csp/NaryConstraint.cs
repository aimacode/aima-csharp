namespace aima.core.search.csp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.3.<br>
     * <br>
     * A constraint given by its scope, a tuple of variables, and a condition, a
     * function of the tuple of their values. The scope can hold any number of
     * variables, so that the constraint can be unary, binary or global (e.g., the
     * Alldiff constraint); as the other constraints of this package, it is
     * satisfied by an assignment which leaves some variable of the scope
     * unassigned. This is the Constraint class of aima-python's csp.py, which comes
     * from the n-ary CSPs of Poole and Mackworth, Artificial Intelligence:
     * Foundations of Computational Agents, chapter 4.
     *
     * @author Donato Meoli
     */
    public class NaryConstraint<VAR, VAL> : Constraint<VAR, VAL> where VAR : Variable
    {
        private readonly List<VAR> scope;
        private readonly Func<VAL[], bool> condition;
        private readonly String name;

        public NaryConstraint(List<VAR> scope, Func<VAL[], bool> condition, String name)
        {
            this.scope = new List<VAR>(scope);
            this.condition = condition;
            this.name = name;
        }

        public NaryConstraint(List<VAR> scope, Func<VAL[], bool> condition) : this(scope, condition, "condition")
        {

        }

        public List<VAR> getScope()
        {
            return scope;
        }

        /**
         * Returns the value of the condition for the values of the scope; all the
         * variables of the scope must be assigned.
         */
        public bool holds(Assignment<VAR, VAL> assignment)
        {
            VAL[] values = new VAL[scope.Count];
            for (int i = 0; i < scope.Count; i++)
            {
                if (!assignment.tryGetValue(scope[i], out values[i]))
                {
                    throw new ArgumentException("Variable " + scope[i] + " is not assigned.");
                }
            }
            return condition(values);
        }

        public bool isSatisfiedWith(Assignment<VAR, VAL> assignment)
        {
            VAL[] values = new VAL[scope.Count];
            for (int i = 0; i < scope.Count; i++)
            {
                if (!assignment.tryGetValue(scope[i], out values[i]))
                {
                    return true;
                }
            }
            return condition(values);
        }

        public override String ToString()
        {
            return name + "(" + String.Join(", ", scope) + ")";
        }
    }

    /**
     * The conditions of the n-ary constraints of aima-python's csp.py
     * (all_diff_constraint, is_word_constraint, meet_at_constraint,
     * adjacent_constraint, sum_constraint, is_constraint and ne_constraint), to be
     * given to a {@link NaryConstraint}.
     */
    public static class NaryConstraints
    {
        /** True if all the values are different (the Alldiff constraint of section 6.1.3). */
        public static bool allDiff<VAL>(VAL[] values)
        {
            return values.Distinct().Count() == values.Length;
        }

        /** True if the letters, concatenated, form one of the words. */
        public static Func<String[], bool> isWord(ICollection<String> words)
        {
            return letters => words.Contains(String.Concat(letters));
        }

        /** True if the two words meet at the positions p1 and p2, i.e., they have the same letter there. */
        public static Func<String[], bool> meetAt(int p1, int p2)
        {
            return w => w[0][p1] == w[1][p2];
        }

        /** True if the two values are adjacent numbers. */
        public static bool adjacent(int[] values)
        {
            return Math.Abs(values[0] - values[1]) == 1;
        }

        /** True if the sum of the values is n. */
        public static Func<int[], bool> sum(int n)
        {
            return values => values.Sum() == n;
        }

        /** True if the (single) value is equal to val; is_constraint in aima-python. */
        public static Func<VAL[], bool> equalTo<VAL>(VAL val)
        {
            return values => EqualityComparer<VAL>.Default.Equals(values[0], val);
        }

        /** True if the (single) value is not equal to val; ne_constraint in aima-python. */
        public static Func<VAL[], bool> notEqualTo<VAL>(VAL val)
        {
            return values => !EqualityComparer<VAL>.Default.Equals(values[0], val);
        }
    }
}
