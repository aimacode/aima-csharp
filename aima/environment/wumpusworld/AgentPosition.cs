namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 237.<br>
     * <br>
     * The position of an agent in the wumpus world: the room it is in and the
     * direction it is facing.
     *
     * @author Donato Meoli
     * @author Federico Baron
     * @author Alessandro Daniele
     * @author Ciaran O'Reilly
     */
    public class AgentPosition
    {
        /**
         * The four directions an agent can face.
         */
        public sealed class Orientation
        {
            public static readonly Orientation FACING_NORTH = new Orientation("FacingNorth");
            public static readonly Orientation FACING_SOUTH = new Orientation("FacingSouth");
            public static readonly Orientation FACING_EAST = new Orientation("FacingEast");
            public static readonly Orientation FACING_WEST = new Orientation("FacingWest");

            public static IEnumerable<Orientation> Values
            {
                get
                {
                    yield return FACING_NORTH;
                    yield return FACING_SOUTH;
                    yield return FACING_EAST;
                    yield return FACING_WEST;
                }
            }

            private readonly String symbol;

            private Orientation(String sym)
            {
                symbol = sym;
            }

            public String getSymbol()
            {
                return symbol;
            }

            public override String ToString()
            {
                return symbol;
            }
        }

        private readonly Room room;
        private readonly Orientation orientation;

        public AgentPosition(int x, int y, Orientation orientation) : this(new Room(x, y), orientation)
        {

        }

        public AgentPosition(Room room, Orientation orientation)
        {
            this.room = room;
            this.orientation = orientation;
        }

        public Room getRoom()
        {
            return room;
        }

        public int getX()
        {
            return room.getX();
        }

        public int getY()
        {
            return room.getY();
        }

        public Orientation getOrientation()
        {
            return orientation;
        }

        public override String ToString()
        {
            return room.ToString() + "->" + orientation.getSymbol();
        }

        public override bool Equals(Object obj)
        {
            if (obj != null && GetType() == obj.GetType())
            {
                AgentPosition other = (AgentPosition)obj;
                return (getX() == other.getX()) && (getY() == other.getY())
                        && (orientation == other.getOrientation());
            }
            return false;
        }

        public override int GetHashCode()
        {
            int result = 17;
            result = 37 * result + room.GetHashCode();
            result = 43 * result + orientation.getSymbol().GetHashCode();
            return result;
        }
    }
}
