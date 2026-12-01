using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.vacuum
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 2.2.<br>
     * <br>
     * Let the world contain just two locations. Each location may or may not
     * contain dirt, and the agent may be in one location or the other. There are 8
     * possible world states. The agent has three possible actions in this version
     * of the vacuum world: <em>Left</em>, <em>Right</em>, and <em>Suck</em>.
     * Assume for the moment, that sucking is 100% effective. The goal is to clean
     * up all the dirt.
     * 
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     * @author Mike Stampone
     * @author Ruediger Lunde
     */
    public class VacuumEnvironment : AbstractEnvironment
    {
        // Allowable Actions within the Vacuum Environment
        public static readonly agent.Action ACTION_MOVE_LEFT = new DynamicAction("Left");
        public static readonly agent.Action ACTION_MOVE_RIGHT = new DynamicAction("Right");
        public static readonly agent.Action ACTION_SUCK = new DynamicAction("Suck");
        public const String LOCATION_A = "A";
        public const String LOCATION_B = "B";

        public enum LocationState
        {
            Clean, Dirty
        }

        private readonly List<String> locations = new List<String> { LOCATION_A, LOCATION_B };
        protected VacuumEnvironmentState envState = new VacuumEnvironmentState();
        protected bool done = false;

        /**
         * Constructs a vacuum environment with two locations A and B, in which
         * dirt is placed as specified.
         */
        public VacuumEnvironment(LocationState locAState, LocationState locBState)
        {
            envState.setLocationState(LOCATION_A, locAState);
            envState.setLocationState(LOCATION_B, locBState);
        }

        public void addAgent(Agent a, String location)
        {
            envState.setAgentLocation(a, location);
            addAgent(a);
        }

        public override EnvironmentState getCurrentState()
        {
            return envState;
        }

        public override EnvironmentState executeAction(Agent a, agent.Action action)
        {
            String loc = envState.getAgentLocation(a);
            if (action == ACTION_MOVE_RIGHT)
            {
                int i = locations.IndexOf(loc);
                if (i < locations.Count - 1)
                {
                    envState.setAgentLocation(a, locations[i + 1]);
                }
                updatePerformanceMeasure(a, -1);
            }
            else if (action == ACTION_MOVE_LEFT)
            {
                int i = locations.IndexOf(loc);
                if (i > 0)
                {
                    envState.setAgentLocation(a, locations[i - 1]);
                }
                updatePerformanceMeasure(a, -1);
            }
            else if (action == ACTION_SUCK)
            {
                if (envState.getLocationState(loc) == LocationState.Dirty)
                {
                    envState.setLocationState(loc, LocationState.Clean);
                    updatePerformanceMeasure(a, 10);
                }
            }
            else if (action.isNoOp())
            {
                // In the Vacuum Environment we consider things done if the
                // agent returns no action.
                done = true;
            }
            return envState;
        }

        public override Percept getPerceptSeenBy(Agent anAgent)
        {
            String loc = envState.getAgentLocation(anAgent);
            return new VacuumPercept(loc, envState.getLocationState(loc));
        }

        public override bool isDone()
        {
            return base.isDone() || done;
        }

        public List<String> getLocations()
        {
            return locations;
        }

        public LocationState getLocationState(String location)
        {
            return envState.getLocationState(location);
        }

        public String getAgentLocation(Agent a)
        {
            return envState.getAgentLocation(a);
        }
    }
}
