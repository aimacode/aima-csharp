using aima.core.search.csp.solver.inference;

namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.5.<br>
     * <br>
     * A backtracking search for CSPs (see {@link AbstractBacktrackingSolver})
     * whose variable selection, value ordering and inference can be configured:
     * by default, the first unassigned variable is chosen, the values come in the
     * order of the domain, and no inference is made. With an inference strategy,
     * the strategy is applied once to a copy of the CSP before the search starts
     * (AC-3 then makes the whole CSP arc-consistent), and after each assignment
     * (AC-3 then maintains arc consistency, which is the MAC algorithm).
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class FlexibleBacktrackingSolver<VAR, VAL> : AbstractBacktrackingSolver<VAR, VAL> where VAR : Variable
    {
        private VariableSelectionStrategy<VAR, VAL> varSelectionStrategy;
        private ValueOrderingStrategy<VAR, VAL> valOrderingStrategy;
        private InferenceStrategy<VAR, VAL> inferenceStrategy;

        /** Selects the algorithm for SELECT-UNASSIGNED-VARIABLE. */
        public FlexibleBacktrackingSolver<VAR, VAL> set(VariableSelectionStrategy<VAR, VAL> varStrategy)
        {
            varSelectionStrategy = varStrategy;
            return this;
        }

        /** Selects the algorithm for ORDER-DOMAIN-VALUES. */
        public FlexibleBacktrackingSolver<VAR, VAL> set(ValueOrderingStrategy<VAR, VAL> valStrategy)
        {
            valOrderingStrategy = valStrategy;
            return this;
        }

        /** Selects the algorithm for INFERENCE. */
        public FlexibleBacktrackingSolver<VAR, VAL> set(InferenceStrategy<VAR, VAL> iStrategy)
        {
            inferenceStrategy = iStrategy;
            return this;
        }

        /**
         * Selects MRV&amp;DEG for variable selection, LCV for value ordering and
         * AC3 for inference.
         */
        public FlexibleBacktrackingSolver<VAR, VAL> setAll()
        {
            return set(CspHeuristics.mrvDeg<VAR, VAL>()).set(CspHeuristics.lcv<VAR, VAL>())
                .set(new AC3Strategy<VAR, VAL>());
        }

        /**
         * Applies an initial inference step and then calls the super class
         * implementation.
         */
        public override Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp)
        {
            if (inferenceStrategy != null)
            {
                // do not change the original CSP!
                csp = csp.copyDomains();
                InferenceLog<VAR, VAL> log = inferenceStrategy.apply(csp);
                if (!log.isEmpty())
                {
                    fireStateChanged(csp, null, null);
                    if (log.inconsistencyFound())
                    {
                        return null;
                    }
                }
            }
            return base.solve(csp);
        }

        /** Primitive operation, selecting a not yet assigned variable. */
        protected override VAR selectUnassignedVariable(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment)
        {
            List<VAR> vars = csp.getVariables().Where(v => !assignment.contains(v)).ToList();
            if (varSelectionStrategy != null)
            {
                vars = varSelectionStrategy.apply(csp, vars);
            }
            return vars[0];
        }

        /** Primitive operation, ordering the domain values of the specified variable. */
        protected override IEnumerable<VAL> orderDomainValues(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            return valOrderingStrategy != null ? valOrderingStrategy.apply(csp, assignment, var) : csp.getDomain(var);
        }

        /** Primitive operation, which tries to optimize the CSP representation with respect to a new assignment. */
        protected override InferenceLog<VAR, VAL> inference(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            return inferenceStrategy != null
                ? inferenceStrategy.apply(csp, assignment, var)
                : new EmptyInferenceLog<VAR, VAL>();
        }
    }
}
