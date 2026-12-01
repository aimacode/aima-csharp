using System.Text;
using aima.core.util;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 236.<br>
     * <br>
     * Create a grid of rooms, the cave of the wumpus world, with the positions of
     * the agent at the start, of the wumpus, of the gold and of the pits. The
     * cave can also be restricted to a subset of allowed rooms, which is how
     * the routes of the agent are planned through safe rooms only.
     *
     * @author Donato Meoli
     * @author Federico Baron
     * @author Alessandro Daniele
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class WumpusCave
    {
        private readonly int caveXDimension; // starts bottom left -> right
        private readonly int caveYDimension; // starts bottom left ^ up

        private AgentPosition start = new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH);
        private Room wumpus;
        private Room gold;
        private readonly LinkedHashSet<Room> pits = new LinkedHashSet<Room>();

        private readonly LinkedHashSet<Room> allowedRooms;

        /**
         * Default Constructor. Create a Wumpus Cave of default dimensions 4x4.
         */
        public WumpusCave() : this(4, 4)
        {

        }

        /**
         * Create a grid of rooms of dimensions x and y, representing the
         * wumpus's cave.
         *
         * @param caveXDimension
         *            the cave's x dimension.
         * @param caveYDimension
         *            the cave's y dimension.
         */
        public WumpusCave(int caveXDimension, int caveYDimension)
        {
            if (caveXDimension < 1)
            {
                throw new ArgumentException("Cave must have x dimension >= 1");
            }
            if (caveYDimension < 1)
            {
                throw new ArgumentException("Case must have y dimension >= 1");
            }
            this.caveXDimension = caveXDimension;
            this.caveYDimension = caveYDimension;
            allowedRooms = getAllRooms();
        }

        /**
         * Constructor which sets up the cave from a configuration string.
         *
         * @param config
         *            a string of 2 characters per room, from the upper left to
         *            the lower right room, where S stands for the start (facing
         *            north), W for the wumpus, G for the gold and P for a pit,
         *            e.g. for a 2x2 cave "W . S G ".
         */
        public WumpusCave(int caveXDimension, int caveYDimension, String config) : this(caveXDimension, caveYDimension)
        {
            if (config.Length != 2 * caveXDimension * caveYDimension)
            {
                throw new InvalidOperationException("Wrong configuration length.");
            }
            for (int i = 0; i < config.Length; i++)
            {
                char c = config[i];
                Room r = new Room(i / 2 % caveXDimension + 1, caveYDimension - i / 2 / caveXDimension);
                switch (c)
                {
                    case 'S':
                        start = new AgentPosition(r.getX(), r.getY(), AgentPosition.Orientation.FACING_NORTH);
                        break;
                    case 'W':
                        wumpus = r;
                        break;
                    case 'G':
                        gold = r;
                        break;
                    case 'P':
                        pits.Add(r);
                        break;
                }
            }
        }

        /**
         * Limits possible movement within the cave (for route planning).
         *
         * @param allowedRooms
         *            the set of legal rooms that can be reached within the
         *            cave.
         */
        public WumpusCave setAllowed(IEnumerable<Room> allowedRooms)
        {
            this.allowedRooms.Clear();
            this.allowedRooms.UnionWith(allowedRooms);
            return this;
        }

        /**
         * A random dimension x dimension cave: the wumpus and the gold in random
         * rooms other than the start [1,1], and a pit with the given probability
         * in every other room except the start and the gold.
         */
        public static WumpusCave random(int dimension, double pitProbability, Random random)
        {
            WumpusCave cave = new WumpusCave(dimension, dimension);
            Room start = cave.getStart().getRoom();
            Func<Room> room = () =>
            {
                while (true)
                {
                    Room r = new Room(random.Next(1, dimension + 1), random.Next(1, dimension + 1));
                    if (!r.Equals(start))
                    {
                        return r;
                    }
                }
            };
            cave.setWumpus(room());
            cave.setGold(room());
            for (int x = 1; x <= dimension; x++)
            {
                for (int y = 1; y <= dimension; y++)
                {
                    if (random.NextDouble() < pitProbability)
                    {
                        cave.setPit(new Room(x, y), true);
                    }
                }
            }
            return cave;
        }

        public void setWumpus(Room room)
        {
            wumpus = room;
        }

        public void setGold(Room room)
        {
            gold = room;
        }

        public void setPit(Room room, bool b)
        {
            if (!b)
            {
                pits.Remove(room);
            }
            else if (!room.Equals(start.getRoom()) && !room.Equals(gold))
            {
                pits.Add(room);
            }
        }

        public int getCaveXDimension()
        {
            return caveXDimension;
        }

        public int getCaveYDimension()
        {
            return caveYDimension;
        }

        public AgentPosition getStart()
        {
            return start;
        }

        public Room getWumpus()
        {
            return wumpus;
        }

        public Room getGold()
        {
            return gold;
        }

        public bool isPit(Room room)
        {
            return pits.Contains(room);
        }

        public AgentPosition moveForward(AgentPosition position)
        {
            int x = position.getX();
            int y = position.getY();
            AgentPosition.Orientation orientation = position.getOrientation();
            if (orientation == AgentPosition.Orientation.FACING_NORTH)
            {
                y++;
            }
            else if (orientation == AgentPosition.Orientation.FACING_SOUTH)
            {
                y--;
            }
            else if (orientation == AgentPosition.Orientation.FACING_EAST)
            {
                x++;
            }
            else if (orientation == AgentPosition.Orientation.FACING_WEST)
            {
                x--;
            }
            Room room = new Room(x, y);
            return allowedRooms.Contains(room) ? new AgentPosition(x, y, orientation) : position;
        }

        public AgentPosition turnLeft(AgentPosition position)
        {
            AgentPosition.Orientation orientation = null;
            AgentPosition.Orientation current = position.getOrientation();
            if (current == AgentPosition.Orientation.FACING_NORTH)
            {
                orientation = AgentPosition.Orientation.FACING_WEST;
            }
            else if (current == AgentPosition.Orientation.FACING_SOUTH)
            {
                orientation = AgentPosition.Orientation.FACING_EAST;
            }
            else if (current == AgentPosition.Orientation.FACING_EAST)
            {
                orientation = AgentPosition.Orientation.FACING_NORTH;
            }
            else if (current == AgentPosition.Orientation.FACING_WEST)
            {
                orientation = AgentPosition.Orientation.FACING_SOUTH;
            }
            return new AgentPosition(position.getX(), position.getY(), orientation);
        }

        public AgentPosition turnRight(AgentPosition position)
        {
            AgentPosition.Orientation orientation = null;
            AgentPosition.Orientation current = position.getOrientation();
            if (current == AgentPosition.Orientation.FACING_NORTH)
            {
                orientation = AgentPosition.Orientation.FACING_EAST;
            }
            else if (current == AgentPosition.Orientation.FACING_SOUTH)
            {
                orientation = AgentPosition.Orientation.FACING_WEST;
            }
            else if (current == AgentPosition.Orientation.FACING_EAST)
            {
                orientation = AgentPosition.Orientation.FACING_SOUTH;
            }
            else if (current == AgentPosition.Orientation.FACING_WEST)
            {
                orientation = AgentPosition.Orientation.FACING_NORTH;
            }
            return new AgentPosition(position.getX(), position.getY(), orientation);
        }

        public LinkedHashSet<Room> getAllRooms()
        {
            LinkedHashSet<Room> allRooms = new LinkedHashSet<Room>();
            for (int x = 1; x <= caveXDimension; x++)
            {
                for (int y = 1; y <= caveYDimension; y++)
                {
                    allRooms.Add(new Room(x, y));
                }
            }
            return allRooms;
        }

        public override String ToString()
        {
            StringBuilder builder = new StringBuilder();
            for (int y = caveYDimension; y >= 1; y--)
            {
                for (int x = 1; x <= caveXDimension; x++)
                {
                    Room r = new Room(x, y);
                    String txt = "";
                    if (r.Equals(start.getRoom()))
                    {
                        txt += "S";
                    }
                    if (r.Equals(gold))
                    {
                        txt += "G";
                    }
                    if (r.Equals(wumpus))
                    {
                        txt += "W";
                    }
                    if (isPit(r))
                    {
                        txt += "P";
                    }

                    if (txt.Length == 0)
                    {
                        txt = ". ";
                    }
                    else if (txt.Length == 1)
                    {
                        txt += " ";
                    }
                    else if (txt.Length > 2)
                    {
                        // cannot represent...
                        txt = txt.Substring(0, 2);
                    }
                    builder.Append(txt);
                }
                builder.Append("\n");
            }
            return builder.ToString();
        }
    }
}
