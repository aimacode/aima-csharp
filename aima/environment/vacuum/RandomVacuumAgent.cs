using aima.core.agent;
using aima.core.agent.impl;
using aima.core.agent.impl.aprog;

namespace aima.core.environment.vacuum
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 2.4.<br>
     * <br>
     * A vacuum agent which chooses at random among Left, Right and Suck, the
     * RandomVacuumAgent of aima-python. Unlike in aima-python, NoOp is not among
     * the choices, since the {@link VacuumEnvironment} of this library ends the
     * run as soon as an agent does nothing.
     *
     * @author Donato Meoli
     */
    public class RandomVacuumAgent : AbstractAgent
    {
        public RandomVacuumAgent() : this(new Random())
        {

        }

        public RandomVacuumAgent(Random random)
            : base(new RandomAgentProgram(new List<agent.Action>
            {
                VacuumEnvironment.ACTION_MOVE_LEFT, VacuumEnvironment.ACTION_MOVE_RIGHT, VacuumEnvironment.ACTION_SUCK
            }, random))
        {

        }
    }
}
