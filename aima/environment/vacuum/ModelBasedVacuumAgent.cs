using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.vacuum
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 2.4.3.<br>
     * <br>
     * A model-based reflex agent for the two-location vacuum world, the
     * ModelBasedVacuumAgent of aima-python: it acts as the
     * {@link ReflexVacuumAgent}, but it keeps a model of the status of both
     * locations, updated with each percept, and does nothing (NoOp) once it
     * knows that both are clean.
     *
     * @author Donato Meoli
     */
    public class ModelBasedVacuumAgent : AbstractAgent
    {
        public ModelBasedVacuumAgent() : base(new ModelBasedVacuumAgentProgram())
        {

        }

        private class ModelBasedVacuumAgentProgram : AgentProgram
        {
            // the last status perceived at each location, absent if unknown
            private readonly Dictionary<String, VacuumEnvironment.LocationState> model =
                new Dictionary<String, VacuumEnvironment.LocationState>();

            public agent.Action execute(Percept percept)
            {
                VacuumPercept vp = (VacuumPercept)percept;
                String location = vp.getCurrLocation();
                VacuumEnvironment.LocationState status = vp.getCurrState();
                // update the model
                model[location] = status;
                if (isKnownClean(VacuumEnvironment.LOCATION_A) && isKnownClean(VacuumEnvironment.LOCATION_B))
                {
                    return NoOpAction.NO_OP;
                }
                if (status == VacuumEnvironment.LocationState.Dirty)
                {
                    return VacuumEnvironment.ACTION_SUCK;
                }
                if (location == VacuumEnvironment.LOCATION_A)
                {
                    return VacuumEnvironment.ACTION_MOVE_RIGHT;
                }
                if (location == VacuumEnvironment.LOCATION_B)
                {
                    return VacuumEnvironment.ACTION_MOVE_LEFT;
                }
                return NoOpAction.NO_OP;
            }

            private bool isKnownClean(String location)
            {
                return model.TryGetValue(location, out VacuumEnvironment.LocationState status)
                    && status == VacuumEnvironment.LocationState.Clean;
            }
        }
    }
}
