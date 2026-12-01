using System.Text;
using aima.core.agent;

namespace aima.core.environment.vacuum
{
    /**
     * Represents a state in the Vacuum World.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Andrew Brown
     * @author Ruediger Lunde
     */
    public class VacuumEnvironmentState : EnvironmentState
    {
        private readonly Dictionary<String, VacuumEnvironment.LocationState> state;
        private readonly Dictionary<Agent, String> agentLocations;

        public VacuumEnvironmentState()
        {
            state = new Dictionary<String, VacuumEnvironment.LocationState>();
            agentLocations = new Dictionary<Agent, String>();
        }

        private VacuumEnvironmentState(VacuumEnvironmentState other)
        {
            state = new Dictionary<String, VacuumEnvironment.LocationState>(other.state);
            agentLocations = new Dictionary<Agent, String>(other.agentLocations);
        }

        /** Returns a copy of this state. */
        public VacuumEnvironmentState clone()
        {
            return new VacuumEnvironmentState(this);
        }

        public String getAgentLocation(Agent agent)
        {
            return agentLocations.GetValueOrDefault(agent);
        }

        public void setAgentLocation(Agent agent, String location)
        {
            agentLocations[agent] = location;
        }

        public VacuumEnvironment.LocationState getLocationState(String location)
        {
            return state.GetValueOrDefault(location, VacuumEnvironment.LocationState.Clean);
        }

        public void setLocationState(String location, VacuumEnvironment.LocationState locState)
        {
            state[location] = locState;
        }

        public override bool Equals(Object obj)
        {
            if (obj is VacuumEnvironmentState s && GetType() == obj.GetType())
            {
                return state.Count == s.state.Count
                    && state.All(e => s.state.TryGetValue(e.Key, out var v) && v == e.Value)
                    && agentLocations.Count == s.agentLocations.Count
                    && agentLocations.All(e => s.agentLocations.TryGetValue(e.Key, out var l) && l == e.Value);
            }
            return false;
        }

        public override int GetHashCode()
        {
            int hash = 0;
            foreach (var e in state)
            {
                hash ^= HashCode.Combine(e.Key, e.Value);
            }
            foreach (var e in agentLocations)
            {
                hash ^= HashCode.Combine(e.Key, e.Value);
            }
            return hash;
        }

        public override String ToString()
        {
            StringBuilder builder = new StringBuilder("{");
            foreach (var e in state.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                if (builder.Length > 1)
                {
                    builder.Append(", ");
                }
                builder.Append(e.Key).Append('=').Append(e.Value);
            }
            builder.Append('}');
            return builder.ToString();
        }
    }
}
