using aima.core.search.csp.solver.inference;

namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.5.<br>
     * <br>
     * 
     * <pre>
     * function BACKTRACKING-SEARCH(csp) returns a solution or failure
     *   return BACKTRACK(csp, {})
     * 
     * function BACKTRACK(csp, assignment) returns a solution or failure
     *   if assignment is complete then return assignment
     *   var &lt;- SELECT-UNASSIGNED-VARIABLE(csp, assignment)
     *   for each value in ORDER-DOMAIN-VALUES(csp, var, assignment) do
     *     if value is consistent with assignment then
     *       add {var = value} to assignment
     *       inferences &lt;- INFERENCE(csp, var, assignment)
     *       if inferences != failure then
     *         add inferences to csp
     *         result &lt;- BACKTRACK(csp, assignment)
     *         if result != failure then return result
     *         remove inferences from csp
     *       remove {var = value} from assignment
     *   return failure
     * </pre>
     * 
     * Figure 6.5 A simple backtracking algorithm for constraint satisfaction
     * problems. The algorithm is modeled on the recursive depth-first search of
     * Chapter 3. The functions SELECT-UNASSIGNED-VARIABLE and ORDER-DOMAIN-VALUES
     * implement the general-purpose heuristics discussed in section 6.3. The
     * INFERENCE function can optionally impose arc-, path-, or k-consistency, as
     * desired. If a value choice leads to failure (noticed either by INFERENCE or
     * by BACKTRACK), then value assignments (including those made by INFERENCE)
     * are retracted and a new value is tried.<br>
     * <br>
     * This class works as a template for the backtracking search with
     * customizable variable selection, value ordering and inference. The
     * consistency of a value is checked after adding it to the assignment, on the
     * constraints of var.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public abstract class AbstractBacktrackingSolver<VAR, VAL> : CspSolver<VAR, VAL> where VAR : Variable
    {
        /** Applies a recursive backtracking search to solve the CSP. */
        // function BACKTRACKING-SEARCH(csp) returns a solution or failure
        public override Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp)
        {
            // return BACKTRACK(csp, {})
            return backtrack(csp, new Assignment<VAR, VAL>());
        }

        // function BACKTRACK(csp, assignment) returns a solution or failure
        private Assignment<VAR, VAL> backtrack(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment)
        {
            // if assignment is complete then return assignment
            if (assignment.isComplete(csp.getVariables()))
            {
                return assignment;
            }
            // var <- SELECT-UNASSIGNED-VARIABLE(csp, assignment)
            VAR var = selectUnassignedVariable(csp, assignment);
            // for each value in ORDER-DOMAIN-VALUES(csp, var, assignment) do
            foreach (VAL value in orderDomainValues(csp, assignment, var))
            {
                // add {var = value} to assignment
                assignment.add(var, value);
                fireStateChanged(csp, assignment, var);
                // if value is consistent with assignment then
                if (assignment.isConsistent(csp.getConstraints(var)))
                {
                    // inferences <- INFERENCE(csp, var, assignment)
                    InferenceLog<VAR, VAL> log = inference(csp, assignment, var);
                    if (!log.isEmpty())
                    {
                        fireStateChanged(csp, null, null);
                    }
                    // if inferences != failure then
                    if (!log.inconsistencyFound())
                    {
                        // result <- BACKTRACK(csp, assignment)
                        Assignment<VAR, VAL> result = backtrack(csp, assignment);
                        // if result != failure then return result
                        if (result != null)
                        {
                            return result;
                        }
                    }
                    // remove inferences from csp
                    log.undo(csp);
                }
                // remove {var = value} from assignment
                assignment.remove(var);
            }
            // return failure
            return null;
        }

        /** Primitive operation, selecting a not yet assigned variable. */
        protected abstract VAR selectUnassignedVariable(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment);

        /** Primitive operation, ordering the domain values of the specified variable. */
        protected abstract IEnumerable<VAL> orderDomainValues(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var);

        /**
         * Primitive operation, which tries to optimize the CSP representation with
         * respect to a new assignment.
         * 
         * @param var
         *            The variable which has just been assigned.
         * @return An object which provides information about (1) whether changes
         *         have been performed, (2) possibly inferred empty domains, and
         *         (3) how to restore the original CSP.
         */
        protected abstract InferenceLog<VAR, VAL> inference(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var);
    }
}
