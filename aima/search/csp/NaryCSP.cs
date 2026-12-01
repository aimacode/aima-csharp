namespace aima.core.search.csp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.3.<br>
     * <br>
     * An n-ary CSP, i.e., a CSP whose constraints, typically {@link
     * NaryConstraint}s, can have any number of variables in their scope. Since
     * {@link CSP} already holds constraints of any arity, this class only adds a
     * public way to declare the variables with their domains, and the consistency
     * test of aima-python's NaryCSP (after Poole and Mackworth, Artificial
     * Intelligence: Foundations of Computational Agents, chapter 4).
     *
     * @author Donato Meoli
     */
    public class NaryCSP<VAL> : CSP<Variable, VAL>
    {
        public NaryCSP()
        {

        }

        /** Adds a variable with its domain. */
        public void addVariable(Variable var, Domain<VAL> domain)
        {
            addVariable(var);
            setDomain(var, domain);
        }

        /** Adds a variable with its domain. */
        public void addVariable(String name, params VAL[] domain)
        {
            addVariable(new Variable(name), new Domain<VAL>(domain));
        }

        /**
         * Returns true if all the constraints whose scope is assigned hold for the
         * assignment.
         */
        public bool consistent(Assignment<Variable, VAL> assignment)
        {
            return assignment.isConsistent(getConstraints());
        }
    }
}
