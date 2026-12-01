namespace aima.core.search.csp.solver.inference
{
    /**
     * Defines a common interface for backtracking inference strategies.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public interface InferenceStrategy<VAR, VAL> where VAR : Variable
    {
        /** Inference method which is called before backtracking is started. */
        InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp);

        /**
         * Inference method which is called after the assignment has (recursively)
         * been extended by a value assignment for <code>var</code>.
         */
        InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var);
    }
}
