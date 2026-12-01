namespace aima.core.search.csp.solver
{
    /**
     * Base class for CSP solver implementations. Solving a CSP means finding an
     * assignment, which is consistent and complete with respect to a CSP. This
     * class provides infrastructure for maintaining a set of listeners, which
     * are notified about the progress of the solver.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public abstract class CspSolver<VAR, VAL> where VAR : Variable
    {
        private readonly List<CspListener<VAR, VAL>> listeners = new List<CspListener<VAR, VAL>>();

        /**
         * Computes a solution to the given CSP, which specifies values for all
         * variables of the CSP such that all constraints are satisfied; returns
         * null if no solution is found.
         */
        public abstract Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp);

        /** Adds a CSP listener to the solver. */
        public void addCspListener(CspListener<VAR, VAL> listener)
        {
            listeners.Add(listener);
        }

        /** Removes a CSP listener from the solver. */
        public void removeCspListener(CspListener<VAR, VAL> listener)
        {
            listeners.Remove(listener);
        }

        /** Informs all registered listeners about a state change. */
        protected void fireStateChanged(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR variable)
        {
            foreach (CspListener<VAR, VAL> listener in listeners)
            {
                listener.stateChanged(csp, assignment, variable);
            }
        }
    }
}
