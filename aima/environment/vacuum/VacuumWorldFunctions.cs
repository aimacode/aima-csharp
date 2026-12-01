using aima.core.agent;
using aima.core.search.framework.problem;
using aima.core.search.nondeterministic;

namespace aima.core.environment.vacuum
{
    /**
     * Contains useful functions for the vacuum cleaner world with two locations,
     * especially for the erratic vacuum world of section 4.3.1 (3rd Edition: page
     * 134), in which the Suck action works as follows: 1) when applied to a dirty
     * square the action cleans the square and sometimes cleans up dirt in an
     * adjacent square too; 2) when applied to a clean square the action
     * sometimes deposits dirt on the carpet.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Andrew Brown
     */
    public class VacuumWorldFunctions
    {
        /** Returns the actions Suck, Left and Right, available in every state. */
        public static ActionsFunction getActionsFunction()
        {
            return new VacuumActionsFunction();
        }

        /** Returns the goal test: both locations are clean. */
        public static GoalTest getGoalTest()
        {
            return new VacuumGoalTest();
        }

        /**
         * Returns a function which maps possible state-action pairs to lists of
         * possible successor states for the erratic vacuum world.
         */
        public static ResultsFunction createResultsFunctionFor(Agent agent)
        {
            return new ErraticVacuumResultsFunction(agent);
        }

        private class VacuumActionsFunction : ActionsFunction
        {
            public HashSet<agent.Action> actions(Object s)
            {
                return new HashSet<agent.Action>
                {
                    VacuumEnvironment.ACTION_SUCK, VacuumEnvironment.ACTION_MOVE_LEFT,
                    VacuumEnvironment.ACTION_MOVE_RIGHT
                };
            }
        }

        private class VacuumGoalTest : GoalTest
        {
            public bool isGoalState(Object s)
            {
                VacuumEnvironmentState state = (VacuumEnvironmentState)s;
                return state.getLocationState(VacuumEnvironment.LOCATION_A) == VacuumEnvironment.LocationState.Clean
                    && state.getLocationState(VacuumEnvironment.LOCATION_B) == VacuumEnvironment.LocationState.Clean;
            }
        }

        /**
         * Artificial Intelligence A Modern Approach (4th Edition): Section
         * 4.3.1.<br>
         * <br>
         * The erratic vacuum world: Suck on a dirty square cleans it and
         * sometimes cleans the adjacent square too, while Suck on a clean square
         * sometimes deposits dirt on it; Left and Right are deterministic. The
         * results are the possible successor states, the first one being the
         * outcome of the deterministic world.
         */
        public class ErraticVacuumResultsFunction : ResultsFunction
        {
            private readonly Agent vacuumAgent;

            public ErraticVacuumResultsFunction(Agent vacuumAgent)
            {
                this.vacuumAgent = vacuumAgent;
            }

            public List<Object> results(Object st, agent.Action action)
            {
                VacuumEnvironmentState state = (VacuumEnvironmentState)st;
                List<Object> results = new List<Object>();
                // add clone of state to results, modify later...
                VacuumEnvironmentState s = state.clone();
                results.Add(s);
                String currentLocation = state.getAgentLocation(vacuumAgent);
                String adjacentLocation = currentLocation == VacuumEnvironment.LOCATION_A
                    ? VacuumEnvironment.LOCATION_B
                    : VacuumEnvironment.LOCATION_A;
                if (action == VacuumEnvironment.ACTION_MOVE_RIGHT)
                {
                    s.setAgentLocation(vacuumAgent, VacuumEnvironment.LOCATION_B);
                }
                else if (action == VacuumEnvironment.ACTION_MOVE_LEFT)
                {
                    s.setAgentLocation(vacuumAgent, VacuumEnvironment.LOCATION_A);
                }
                else if (action == VacuumEnvironment.ACTION_SUCK)
                {
                    if (state.getLocationState(currentLocation) == VacuumEnvironment.LocationState.Dirty)
                    {
                        // always clean current
                        s.setLocationState(currentLocation, VacuumEnvironment.LocationState.Clean);
                        // sometimes clean adjacent as well
                        VacuumEnvironmentState s2 = s.clone();
                        s2.setLocationState(adjacentLocation, VacuumEnvironment.LocationState.Clean);
                        if (!s2.Equals(s))
                        {
                            results.Add(s2);
                        }
                    }
                    else
                    {
                        // sometimes do nothing (-> s unchanged)
                        // sometimes deposit dirt
                        VacuumEnvironmentState s2 = s.clone();
                        s2.setLocationState(currentLocation, VacuumEnvironment.LocationState.Dirty);
                        if (!s2.Equals(s))
                        {
                            results.Add(s2);
                        }
                    }
                }
                return results;
            }
        }
    }
}
