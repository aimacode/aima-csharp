using System;
using System.Collections.Generic;
using aima.core.environment.vacuum;
using aima.core.search.nondeterministic;
using Xunit;

namespace aima.test
{
    /**
     * Tests the AND-OR search algorithm on the erratic vacuum world, in which a
     * two-square office is cleaned by a vacuum that randomly (1) cleans the
     * square, (2) cleans both squares, or (3) dirties the square it meant to
     * clean.
     *
     * @author Donato Meoli
     */
    public class AndOrSearchTest
    {
        private readonly ReflexVacuumAgent agent = new ReflexVacuumAgent();

        private VacuumEnvironmentState state(VacuumEnvironment.LocationState a, VacuumEnvironment.LocationState b,
            String location)
        {
            var s = new VacuumEnvironmentState();
            s.setLocationState(VacuumEnvironment.LOCATION_A, a);
            s.setLocationState(VacuumEnvironment.LOCATION_B, b);
            s.setAgentLocation(agent, location);
            return s;
        }

        private NondeterministicProblem problem(VacuumEnvironmentState initial)
        {
            return new NondeterministicProblem(initial, VacuumWorldFunctions.getActionsFunction(),
                VacuumWorldFunctions.createResultsFunctionFor(agent), VacuumWorldFunctions.getGoalTest());
        }

        /**
         * Follows the plan from the step and the state along every possible
         * outcome of the actions, and checks that each branch ends in a goal
         * state.
         */
        private static void assertPlanSucceeds(NondeterministicProblem problem, Plan plan, int step, Object state,
            int depth)
        {
            Assert.True(depth < 50, "the plan does not terminate");
            Assert.NotNull(plan);
            if (step == plan.size())
            {
                Assert.True(problem.isGoalState(state));
            }
            else if (plan.isActionStep(step))
            {
                foreach (Object outcome in problem.getResultsFunction().results(state, plan.getAction(step)))
                {
                    assertPlanSucceeds(problem, plan, step + 1, outcome, depth + 1);
                }
            }
            else
            {
                assertPlanSucceeds(problem, plan.getPlan(step, state), 0, state, depth + 1);
            }
        }

        [Fact]
        public void EqualStatesAreEqual()
        {
            var s1 = state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty,
                VacuumEnvironment.LOCATION_A);
            var s2 = state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty,
                VacuumEnvironment.LOCATION_A);
            Assert.Equal(s1, s2);
            Assert.Equal(s1.GetHashCode(), s2.GetHashCode());
        }

        [Fact]
        public void PathContainsEqualStates()
        {
            var path = new Path();
            path.Add(state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty,
                VacuumEnvironment.LOCATION_A));
            path.Add(state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Clean,
                VacuumEnvironment.LOCATION_B));
            Assert.Contains((Object)state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Clean,
                VacuumEnvironment.LOCATION_B), path);
            Assert.DoesNotContain((Object)state(VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LocationState.Clean,
                VacuumEnvironment.LOCATION_B), path);
        }

        [Theory]
        [InlineData(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LOCATION_A)]
        [InlineData(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LOCATION_B)]
        [InlineData(VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LOCATION_A)]
        [InlineData(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LOCATION_A)]
        public void AndOrSearchFindsAPlanForEveryOutcome(VacuumEnvironment.LocationState a,
            VacuumEnvironment.LocationState b, String location)
        {
            var initial = state(a, b, location);
            var p = problem(initial);
            Plan plan = new AndOrSearch().search(p);
            Assert.NotNull(plan);
            Assert.False(plan.isEmpty());
            assertPlanSucceeds(p, plan, 0, initial, 0);
        }

        [Fact]
        public void TheEmptyPlanAtTheGoal()
        {
            var initial = state(VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LocationState.Clean,
                VacuumEnvironment.LOCATION_A);
            Plan plan = new AndOrSearch().search(problem(initial));
            Assert.True(plan.isEmpty());
        }

        [Fact]
        public void FailureWithoutAnyWayToTheGoal()
        {
            var initial = state(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty,
                VacuumEnvironment.LOCATION_A);
            var p = new NondeterministicProblem(initial, VacuumWorldFunctions.getActionsFunction(),
                new StuckResults(), VacuumWorldFunctions.getGoalTest());
            Assert.Null(new AndOrSearch().search(p));
        }

        // every action leaves the state as it is
        private class StuckResults : ResultsFunction
        {
            public List<Object> results(Object s, aima.core.agent.Action a)
            {
                return new List<Object> { s };
            }
        }

        [Fact]
        public void ErraticVacuumWorldResults()
        {
            const VacuumEnvironment.LocationState D = VacuumEnvironment.LocationState.Dirty;
            const VacuumEnvironment.LocationState C = VacuumEnvironment.LocationState.Clean;
            const String A = VacuumEnvironment.LOCATION_A;
            const String B = VacuumEnvironment.LOCATION_B;
            var results = new VacuumWorldFunctions.ErraticVacuumResultsFunction(agent);
            // Suck on a dirty square cleans it, and sometimes the adjacent one too
            Assert.Equal(new List<Object> { state(C, D, A), state(C, C, A) },
                results.results(state(D, D, A), VacuumEnvironment.ACTION_SUCK));
            Assert.Equal(new List<Object> { state(C, C, A) },
                results.results(state(D, C, A), VacuumEnvironment.ACTION_SUCK));
            // Suck on a clean square sometimes deposits dirt on it
            Assert.Equal(new List<Object> { state(C, D, A), state(D, D, A) },
                results.results(state(C, D, A), VacuumEnvironment.ACTION_SUCK));
            Assert.Equal(new List<Object> { state(C, C, B), state(C, D, B) },
                results.results(state(C, C, B), VacuumEnvironment.ACTION_SUCK));
            // the moves are deterministic
            Assert.Equal(new List<Object> { state(C, C, B) },
                results.results(state(C, C, A), VacuumEnvironment.ACTION_MOVE_RIGHT));
            Assert.Equal(new List<Object> { state(D, C, A) },
                results.results(state(D, C, B), VacuumEnvironment.ACTION_MOVE_LEFT));
        }
    }
}
