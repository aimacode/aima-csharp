namespace aima.core.search.csp.examples
{
    /**
     * Represents a binary constraint which forbids two integer values to have
     * the specified absolute difference.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class DiffNotEqualConstraint : Constraint<Variable, int>
    {
        private readonly Variable var1;
        private readonly Variable var2;
        private readonly int diff;
        private readonly List<Variable> scope;

        public DiffNotEqualConstraint(Variable var1, Variable var2, int diff)
        {
            this.var1 = var1;
            this.var2 = var2;
            this.diff = diff;
            scope = new List<Variable> { var1, var2 };
        }

        public List<Variable> getScope()
        {
            return scope;
        }

        public bool isSatisfiedWith(Assignment<Variable, int> assignment)
        {
            return !assignment.tryGetValue(var1, out int value1) || !assignment.tryGetValue(var2, out int value2)
                || Math.Abs(value1 - value2) != diff;
        }

        public override String ToString()
        {
            return "|" + var1 + " - " + var2 + "| != " + diff;
        }
    }
}
