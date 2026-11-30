using aima.core.logic.fol.kb.data;
using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.2.1,
     * page 373 (4th Edition: section 11.2.1).<br>
     * <br>
     * Forward (progression) state-space search: the planning problem as a
     * search problem whose states are the states of the planning problem,
     * whose actions in a state are the ground actions applicable in it, whose
     * result is RESULT(s, a) = (s - DEL(a)) &cup; ADD(a) and whose goal test
     * checks whether the state satisfies the goal. Each action costs 1, and
     * {@link #getHeuristicFunction()} gives the max-level heuristic of the
     * relaxed planning graph for A* search.
     *
     * @author Donato Meoli
     */
    public class ForwardPlan : Problem
    {
        private readonly PlanningProblem planningProblem;

        public ForwardPlan(PlanningProblem planningProblem)
            : base(planningProblem.getInitialState(), new PlanActions(planningProblem),
                    new PlanResult(), new PlanGoalTest(planningProblem))
        {
            this.planningProblem = planningProblem;
        }

        public PlanningProblem getPlanningProblem()
        {
            return planningProblem;
        }

        /**
         * @return the max-level heuristic of the relaxed planning graph from a
         *         state to the goal.
         */
        public HeuristicFunction getHeuristicFunction()
        {
            return new PlanHeuristic(planningProblem);
        }

        /**
         * Returns the plan of a solution found by a search.
         *
         * @param actions
         *            the actions returned by the search.
         * @return the ground actions of the plan, in the order of execution.
         */
        public static List<ActionSchema> toPlan(List<aima.core.agent.Action> actions)
        {
            return actions.OfType<ActionSchema>().ToList();
        }

        // SUPPORTING CODE

        private class PlanActions : ActionsFunction
        {
            private readonly PlanningProblem problem;

            public PlanActions(PlanningProblem problem)
            {
                this.problem = problem;
            }

            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                State state = (State)s;
                HashSet<aima.core.agent.Action> result = new HashSet<aima.core.agent.Action>();
                foreach (ActionSchema action in problem.getReachableActions())
                {
                    if (state.isApplicable(action))
                    {
                        result.Add(action);
                    }
                }
                return result;
            }
        }

        private class PlanResult : ResultFunction
        {
            public Object result(Object s, aima.core.agent.Action a)
            {
                return ((State)s).result((ActionSchema)a);
            }
        }

        private class PlanGoalTest : GoalTest
        {
            private readonly PlanningProblem problem;

            public PlanGoalTest(PlanningProblem problem)
            {
                this.problem = problem;
            }

            public bool isGoalState(Object state)
            {
                return ((State)state).satisfies(problem.getGoal());
            }
        }

        private class PlanHeuristic : HeuristicFunction
        {
            private readonly PlanningProblem problem;

            public PlanHeuristic(PlanningProblem problem)
            {
                this.problem = problem;
            }

            public double h(Object state)
            {
                Dictionary<Literal, int> levels = MaxLevelHeuristic.literalLevels(
                        problem.getClosedWorldLiterals((State)state), problem.getReachableActions());
                return MaxLevelHeuristic.maxLevel(levels, problem.getGoal());
            }
        }
    }
}
