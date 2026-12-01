using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.vacuum
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 2.8.<br>
     * <br>
     * 
     * <pre>
     * function REFLEX-VACUUM-AGENT([location, status]) returns an action
     *   if status = Dirty then return Suck
     *   else if location = A then return Right
     *   else if location = B then return Left
     * </pre>
     * 
     * Figure 2.8 The agent program for a simple reflex agent in the two-location
     * vacuum environment. This program implements the agent function tabulated in
     * Figure 2.3.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class ReflexVacuumAgent : AbstractAgent
    {
        public ReflexVacuumAgent() : base(new ReflexVacuumAgentProgram())
        {

        }

        private class ReflexVacuumAgentProgram : AgentProgram
        {
            // function REFLEX-VACUUM-AGENT([location, status]) returns an action
            public agent.Action execute(Percept percept)
            {
                VacuumPercept vp = (VacuumPercept)percept;
                // if status = Dirty then return Suck
                if (VacuumEnvironment.LocationState.Dirty == vp.getCurrState())
                {
                    return VacuumEnvironment.ACTION_SUCK;
                }
                // else if location = A then return Right
                else if (VacuumEnvironment.LOCATION_A == vp.getCurrLocation())
                {
                    return VacuumEnvironment.ACTION_MOVE_RIGHT;
                }
                // else if location = B then return Left
                else if (VacuumEnvironment.LOCATION_B == vp.getCurrLocation())
                {
                    return VacuumEnvironment.ACTION_MOVE_LEFT;
                }
                // not reached if the environment is correct
                return NoOpAction.NO_OP;
            }
        }
    }
}
