namespace aima.core.environment.twoply
{
    /**
     * A state of the two-ply game of Figure 5.2: the name of a node of the game
     * tree.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class TwoPlyGameState
    {
        private readonly String location;

        public TwoPlyGameState(String location)
        {
            this.location = location;
        }

        public String getLocation()
        {
            return location;
        }

        public override bool Equals(Object obj)
        {
            return obj is TwoPlyGameState other && location == other.location;
        }

        public override int GetHashCode()
        {
            return location.GetHashCode();
        }

        public override String ToString()
        {
            return location;
        }
    }
}
