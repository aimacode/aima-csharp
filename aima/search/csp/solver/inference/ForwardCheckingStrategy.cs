namespace aima.core.search.csp.solver.inference
{
    /**
     * Implements forward checking. Constraints which are not binary are ignored.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class ForwardCheckingStrategy<VAR, VAL> : InferenceStrategy<VAR, VAL> where VAR : Variable
    {
        /** The CSP is not changed at the beginning. */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp)
        {
            return new EmptyInferenceLog<VAR, VAL>();
        }

        /**
         * Removes all values from the domains of the neighbor variables of var in
         * the constraint graph which are not consistent with the new value for
         * var. It is assumed that assignment has already been extended by var.
         */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(var))
            {
                VAR neighbor = csp.getNeighbor(var, constraint);
                if (neighbor != null && !assignment.contains(neighbor)
                    && revise(neighbor, constraint, assignment, csp, log)
                    && csp.getDomain(neighbor).isEmpty())
                {
                    log.setEmptyDomainFound(true);
                    return log;
                }
            }
            return log;
        }

        /**
         * Removes all values from the domain of var which are not consistent with
         * constraint and assignment.
         */
        private bool revise(VAR var, Constraint<VAR, VAL> constraint, Assignment<VAR, VAL> assignment,
            CSP<VAR, VAL> csp, DomainLog<VAR, VAL> log)
        {
            bool revised = false;
            foreach (VAL value in csp.getDomain(var))
            {
                assignment.add(var, value);
                if (!constraint.isSatisfiedWith(assignment))
                {
                    log.storeDomainFor(var, csp.getDomain(var));
                    csp.removeValueFromDomain(var, value);
                    revised = true;
                }
                assignment.remove(var);
            }
            return revised;
        }
    }
}
