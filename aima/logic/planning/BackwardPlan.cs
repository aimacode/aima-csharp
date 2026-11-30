using aima.core.logic.fol.kb.data;
using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.2.2,
     * page 374 (4th Edition: section 11.2.2).<br>
     * <br>
     * Backward (regression) relevant-states search: the planning problem as a
     * search problem whose states are descriptions of sets of states, i.e.
     * conjunctions of literals, starting from the goal. An action is relevant
     * to a description g if one of its effects is in g and none of its
     * effects negates a literal of g (and its preconditions do not negate a
     * literal of g that it does not achieve); the regression of g through it
     * is g' = (g - EFFECT(a)) &cup; PRECOND(a). The search ends when the
     * initial state satisfies the description. Each action costs 1, and
     * {@link #getHeuristicFunction()} gives the max-level heuristic of the
     * relaxed planning graph from the initial state.<br>
     * <br>
     * The descriptions are represented by {@link State}s whose fluents are the
     * literals of the conjunction (positive or negative), and a search returns
     * the actions from the goal back to the initial state: {@link #toPlan}
     * reverses them into the order of execution.
     *
     * @author Donato Meoli
     */
    public class BackwardPlan : Problem
    {
        private readonly PlanningProblem planningProblem;

        public BackwardPlan(PlanningProblem planningProblem)
            : base(new State(planningProblem.getGoal()), new RelevantActions(planningProblem),
                    new Regression(), new InitialStateTest(planningProblem))
        {
            this.planningProblem = planningProblem;
        }

        public PlanningProblem getPlanningProblem()
        {
            return planningProblem;
        }

        /**
         * @return the max-level heuristic of the relaxed planning graph from
         *         the initial state to a description.
         */
        public HeuristicFunction getHeuristicFunction()
        {
            return new PlanHeuristic(MaxLevelHeuristic.literalLevels(
                    planningProblem.getClosedWorldLiterals(planningProblem.getInitialState()),
                    planningProblem.getReachableActions()));
        }

        /**
         * Returns the plan of a solution found by a search.
         *
         * @param actions
         *            the actions returned by the search, from the goal back.
         * @return the ground actions of the plan, in the order of execution.
         */
        public static List<ActionSchema> toPlan(List<aima.core.agent.Action> actions)
        {
            List<ActionSchema> plan = actions.OfType<ActionSchema>().ToList();
            plan.Reverse();
            return plan;
        }

        /**
         * @return true if the action is relevant to the description g.
         */
        public static bool isRelevant(ActionSchema action, State g)
        {
            HashSet<Literal> goal = new HashSet<Literal>(g.getFluents());
            HashSet<Literal> effects = new HashSet<Literal>(action.getEffect());
            return action.getEffect().Any(goal.Contains)
                    && !action.getEffect().Any(e => goal.Contains(e.getComplementaryLiteral()))
                    && !action.getPrecondition().Any(p => goal.Contains(p.getComplementaryLiteral())
                            && !effects.Contains(p.getComplementaryLiteral()));
        }

        /**
         * @return the regression g' = (g - EFFECT(a)) &cup; PRECOND(a) of the
         *         description g through the action a.
         */
        public static State regress(State g, ActionSchema action)
        {
            HashSet<Literal> effects = new HashSet<Literal>(action.getEffect());
            List<Literal> literals = g.getFluents().Where(l => !effects.Contains(l)).ToList();
            literals.AddRange(action.getPrecondition());
            return new State(literals);
        }

        // SUPPORTING CODE

        private class RelevantActions : ActionsFunction
        {
            private readonly PlanningProblem problem;

            public RelevantActions(PlanningProblem problem)
            {
                this.problem = problem;
            }

            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                State g = (State)s;
                HashSet<aima.core.agent.Action> result = new HashSet<aima.core.agent.Action>();
                foreach (ActionSchema action in problem.getReachableActions())
                {
                    if (isRelevant(action, g) && isConsistent(regress(g, action)))
                    {
                        result.Add(action);
                    }
                }
                return result;
            }

            // A description with a literal and its negation describes no state.
            private static bool isConsistent(State g)
            {
                HashSet<Literal> literals = new HashSet<Literal>(g.getFluents());
                return !g.getFluents().Any(l => literals.Contains(l.getComplementaryLiteral()));
            }
        }

        private class Regression : ResultFunction
        {
            public Object result(Object s, aima.core.agent.Action a)
            {
                return regress((State)s, (ActionSchema)a);
            }
        }

        private class InitialStateTest : GoalTest
        {
            private readonly PlanningProblem problem;

            public InitialStateTest(PlanningProblem problem)
            {
                this.problem = problem;
            }

            public bool isGoalState(Object state)
            {
                return problem.getInitialState().satisfies(((State)state).getFluents());
            }
        }

        private class PlanHeuristic : HeuristicFunction
        {
            private readonly Dictionary<Literal, int> levels;

            public PlanHeuristic(Dictionary<Literal, int> levels)
            {
                this.levels = levels;
            }

            public double h(Object state)
            {
                return MaxLevelHeuristic.maxLevel(levels, ((State)state).getFluents());
            }
        }
    }
}
