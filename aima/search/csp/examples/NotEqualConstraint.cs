namespace aima.core.search.csp.examples
{
    /**
     * Represents a binary constraint which forbids equal values.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class NotEqualConstraint<VAR, VAL> : Constraint<VAR, VAL> where VAR : Variable
    {
        private readonly VAR var1;
        private readonly VAR var2;
        private readonly List<VAR> scope;

        public NotEqualConstraint(VAR var1, VAR var2)
        {
            this.var1 = var1;
            this.var2 = var2;
            scope = new List<VAR> { var1, var2 };
        }

        public List<VAR> getScope()
        {
            return scope;
        }

        public bool isSatisfiedWith(Assignment<VAR, VAL> assignment)
        {
            return !assignment.tryGetValue(var1, out VAL value1) || !assignment.tryGetValue(var2, out VAL value2)
                || !EqualityComparer<VAL>.Default.Equals(value1, value2);
        }

        public override String ToString()
        {
            return var1 + " != " + var2;
        }
    }
}
