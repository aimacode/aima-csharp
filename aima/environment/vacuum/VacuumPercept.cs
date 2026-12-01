using aima.core.agent;

namespace aima.core.environment.vacuum
{
    /**
     * Represents a percept in the Vacuum World: the name of the current location
     * and its state.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class VacuumPercept : Percept
    {
        private readonly String currLocation;
        private readonly VacuumEnvironment.LocationState currState;

        public VacuumPercept(String currLocation, VacuumEnvironment.LocationState currState)
        {
            this.currLocation = currLocation;
            this.currState = currState;
        }

        public String getCurrLocation()
        {
            return currLocation;
        }

        public VacuumEnvironment.LocationState getCurrState()
        {
            return currState;
        }

        public override bool Equals(Object obj)
        {
            return obj is VacuumPercept p && GetType() == obj.GetType()
                && currLocation == p.currLocation && currState == p.currState;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(currLocation, currState);
        }

        public override String ToString()
        {
            return "[currLocation=" + currLocation + ", currState=" + currState + "]";
        }
    }
}
