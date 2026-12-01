using aima.core.agent;
using aima.core.agent.impl;
using aima.core.agent.impl.aprog;

namespace aima.core.environment.vacuum
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 2.3.<br>
     * <br>
     * A {@link TableDrivenAgentProgram} for the two-location vacuum world, whose
     * table is the partial tabulation of the agent function of Figure 2.3: the
     * actions for the percept sequences of length 1, and for those of length 2
     * and 3 which the agent meets when it starts from a dirty square. As in
     * aima-python's TableDrivenVacuumAgent, a percept sequence which is not in the
     * table gives NoOp, which ends the run in the {@link VacuumEnvironment}.
     *
     * @author Donato Meoli
     */
    public class TableDrivenVacuumAgent : AbstractAgent
    {
        public TableDrivenVacuumAgent() : base(new TableDrivenAgentProgram(createTable()))
        {

        }

        private static Dictionary<List<Percept>, agent.Action> createTable()
        {
            Percept aClean = new VacuumPercept(VacuumEnvironment.LOCATION_A, VacuumEnvironment.LocationState.Clean);
            Percept aDirty = new VacuumPercept(VacuumEnvironment.LOCATION_A, VacuumEnvironment.LocationState.Dirty);
            Percept bClean = new VacuumPercept(VacuumEnvironment.LOCATION_B, VacuumEnvironment.LocationState.Clean);
            Percept bDirty = new VacuumPercept(VacuumEnvironment.LOCATION_B, VacuumEnvironment.LocationState.Dirty);
            agent.Action left = VacuumEnvironment.ACTION_MOVE_LEFT;
            agent.Action right = VacuumEnvironment.ACTION_MOVE_RIGHT;
            agent.Action suck = VacuumEnvironment.ACTION_SUCK;
            return new Dictionary<List<Percept>, agent.Action>
            {
                { new List<Percept> { aClean }, right },
                { new List<Percept> { aDirty }, suck },
                { new List<Percept> { bClean }, left },
                { new List<Percept> { bDirty }, suck },
                { new List<Percept> { aDirty, aClean }, right },
                { new List<Percept> { aClean, bDirty }, suck },
                { new List<Percept> { bClean, aDirty }, suck },
                { new List<Percept> { bDirty, bClean }, left },
                { new List<Percept> { aDirty, aClean, bDirty }, suck },
                { new List<Percept> { bDirty, bClean, aDirty }, suck },
            };
        }
    }
}
