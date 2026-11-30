using aima.core.util;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.3.2,
     * page 383 (4th Edition: section 11.2.4).<br>
     * <br>
     * Turns the partially ordered solution of {@link GraphPlan}, a list of
     * steps whose actions are not mutex, into a total-order plan: the actions
     * of each step are put in the first order (among the permutations of the
     * step, in the order of their names) in which they can be applied one
     * after the other from the state reached by the previous steps (the
     * Linearize class of aima-python).
     *
     * @author Donato Meoli
     */
    public class Linearize
    {
        private readonly PlanningProblem problem;

        public Linearize(PlanningProblem problem)
        {
            this.problem = problem;
        }

        /**
         * Finds a total-order solution of the problem with GraphPlan.
         *
         * @return the ground actions of the plan, or null for failure.
         */
        public List<ActionSchema> execute()
        {
            List<List<ActionSchema>> steps = new GraphPlan(problem).execute();
            return steps == null ? null : linearize(problem.getInitialState(), steps);
        }

        /**
         * Orders the actions of each step of a partially ordered plan.
         *
         * @param state
         *            the state the plan starts from.
         * @param steps
         *            the steps of the plan.
         * @return the total-order plan, or null if the actions of some step
         *         cannot be applied in any order.
         */
        public static List<ActionSchema> linearize(State state, List<List<ActionSchema>> steps)
        {
            List<ActionSchema> plan = new List<ActionSchema>();
            foreach (List<ActionSchema> step in steps)
            {
                List<ActionSchema> actions = step.Where(a => !a.isNoOp()).ToList();
                List<ActionSchema> ordered = null;
                foreach (List<ActionSchema> permutation in PermutationGenerator.generatePermutations(actions, actions.Count))
                {
                    if (isExecutable(state, permutation))
                    {
                        ordered = permutation;
                        break;
                    }
                }
                if (ordered == null)
                {
                    return null;
                }
                state = state.result(ordered);
                plan.AddRange(ordered);
            }
            return plan;
        }

        /**
         * @return true if the actions can be applied one after the other from
         *         the state.
         */
        public static bool isExecutable(State state, List<ActionSchema> actions)
        {
            foreach (ActionSchema action in actions)
            {
                if (!state.isApplicable(action))
                {
                    return false;
                }
                state = state.result(action);
            }
            return true;
        }
    }
}
