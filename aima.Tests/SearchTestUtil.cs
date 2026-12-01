using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.map;
using aima.core.search.framework.problem;
using Xunit;

namespace aima.test
{
    /**
     * Helpers shared by the search tests.
     *
     * @author Donato Meoli
     */
    public static class SearchTestUtil
    {
        /** The problem of travelling on the map from one location to another. */
        public static Problem mapProblem(Map map, String from, String to)
        {
            return new Problem(from, MapFunctionFactory.getActionsFunction(map), MapFunctionFactory.getResultFunction(),
                new DefaultGoalTest(to), new MapStepCostFunction(map));
        }

        /** The locations visited by a list of MoveToAction, separated by commas. */
        public static String locations(List<aima.core.agent.Action> actions)
        {
            return string.Join(", ", actions.Select(a => ((MoveToAction)a).getToLocation()));
        }

        /** Applies the actions from the initial state and returns the final state. */
        public static Object apply(Problem problem, List<aima.core.agent.Action> actions)
        {
            Object state = problem.getInitialState();
            foreach (aima.core.agent.Action a in actions)
            {
                if (!a.isNoOp())
                {
                    // actions are compared by the state they lead to, as they are
                    // created anew by each call of the actions function
                    Object next = problem.getResultFunction().result(state, a);
                    Object from = state;
                    Assert.Contains(problem.getActionsFunction().actions(from),
                        b => next.Equals(problem.getResultFunction().result(from, b)));
                    state = next;
                }
            }
            return state;
        }

        /** Checks that the actions are applicable in turn and lead to a goal state. */
        public static void assertSolves(Problem problem, List<aima.core.agent.Action> actions)
        {
            Assert.NotEmpty(actions);
            Assert.True(problem.isGoalState(apply(problem, actions)));
        }
    }
}
