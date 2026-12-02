namespace aima.core.logic.planning.hierarchicalsearch
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 11.8 (3rd
     * Edition: Figure 11.5, page 409).<br>
     * <br>
     *
     * <pre>
     * function HIERARCHICAL-SEARCH(problem, hierarchy) returns a solution or failure
     *   frontier &larr; a FIFO queue with [Act] as the only element
     *   while true do
     *     if IS-EMPTY(frontier) then return failure
     *     plan &larr; POP(frontier) // chooses the shallowest plan in frontier
     *     hla &larr; the first HLA in plan, or null if none
     *     prefix,suffix &larr; the action subsequences before and after hla in plan
     *     outcome &larr; RESULT(problem.INITIAL, prefix)
     *     if hla is null then // so plan is primitive and outcome is its result
     *       if problem.IS-GOAL(outcome) then return plan
     *     else for each sequence in REFINEMENTS(hla, outcome, hierarchy) do
     *       add APPEND(prefix, sequence, suffix) to frontier
     * </pre>
     *
     * Figure 11.8 A breadth-first implementation of hierarchical forward
     * planning search. The initial plan supplied to the algorithm is [Act]. The
     * REFINEMENTS function returns a set of action sequences, one for each
     * refinement of the HLA whose preconditions are satisfied by the specified
     * state, outcome.<br>
     * <br>
     * Note: the hierarchy is given by the refinements of each
     * {@link HighLevelAction}, and the precondition of a refinement is the one
     * of its first step. Like the pseudocode, the search may not terminate on a
     * recursive hierarchy whose goal is unreachable.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public class HierarchicalSearchAlgorithm
    {
        /**
         * function HIERARCHICAL-SEARCH(problem, hierarchy) returns a solution,
         * or failure, starting from the plan [Act], where Act refines to any
         * primitive action of the problem followed by Act, or to nothing.
         *
         * @param problem
         *            The planning problem.
         * @return A list of actions representing the plan, or null for
         *         failure.
         */
        public List<ActionSchema> hierarchicalSearch(PlanningProblem problem)
        {
            return hierarchicalSearch(problem, new List<ActionSchema> { PlanningProblemFactory.getHlaAct(problem) });
        }

        /**
         * function HIERARCHICAL-SEARCH(problem, hierarchy) returns a solution,
         * or failure, starting from the given plan.
         *
         * @param problem
         *            The planning problem.
         * @param initialPlan
         *            The plan the frontier starts with, e.g. [Act].
         * @return A list of actions representing the plan, or null for
         *         failure.
         */
        public List<ActionSchema> hierarchicalSearch(PlanningProblem problem, List<ActionSchema> initialPlan)
        {
            // frontier <- a FIFO queue with [Act] as the only element
            Queue<List<ActionSchema>> frontier = new Queue<List<ActionSchema>>();
            frontier.Enqueue(new List<ActionSchema>(initialPlan));
            // while true do
            while (true)
            {
                // if IS-EMPTY(frontier) then return failure
                if (frontier.Count == 0)
                {
                    return null;
                }
                // plan <- POP(frontier) /* chooses the shallowest plan in frontier */
                List<ActionSchema> plan = frontier.Dequeue();
                // hla <- the first HLA in plan, or null if none
                int i = 0;
                while (i < plan.Count && !(plan[i] is HighLevelAction))
                {
                    i++;
                }
                HighLevelAction hla = i < plan.Count ? (HighLevelAction)plan[i] : null;
                // prefix,suffix <- the action subsequences before and after hla in plan
                List<ActionSchema> prefix = plan.GetRange(0, i);
                List<ActionSchema> suffix = i < plan.Count ? plan.GetRange(i + 1, plan.Count - i - 1) : new List<ActionSchema>();
                // outcome <- RESULT(problem.INITIAL, prefix), a failure (and
                // the plan is dropped) when the prefix cannot be executed
                if (!Linearize.isExecutable(problem.getInitialState(), prefix))
                {
                    continue;
                }
                State outcome = problem.getInitialState().result(prefix);
                // if hla is null then /* so plan is primitive and outcome is its result */
                if (hla == null)
                {
                    // if problem.IS-GOAL(outcome) then return plan
                    if (outcome.satisfies(problem.getGoal()))
                    {
                        return plan;
                    }
                }
                else
                {
                    // else for each sequence in REFINEMENTS(hla, outcome, hierarchy) do
                    foreach (List<ActionSchema> sequence in refinements(hla, outcome))
                    {
                        // add APPEND(prefix, sequence, suffix) to frontier
                        List<ActionSchema> list = new List<ActionSchema>(prefix);
                        list.AddRange(sequence);
                        list.AddRange(suffix);
                        frontier.Enqueue(list);
                    }
                }
            }
        }

        /**
         * The REFINEMENTS function returns a set of action sequences, one for
         * each refinement of the HLA whose preconditions are satisfied by the
         * specified state, outcome.
         *
         * @param hla
         *            The hla to which the refinements are to be applied.
         * @param outcome
         *            The state in which the refinements are to be applied.
         * @return List of all refinements of the current hla in a given outcome
         *         state.
         */
        public List<List<ActionSchema>> refinements(HighLevelAction hla, State outcome)
        {
            List<List<ActionSchema>> result = new List<List<ActionSchema>>();
            foreach (List<ActionSchema> refinement in hla.getRefinements())
            {
                if (refinement.Count == 0 || outcome.isApplicable(refinement[0]))
                {
                    result.Add(refinement);
                }
            }
            return result;
        }
    }
}
