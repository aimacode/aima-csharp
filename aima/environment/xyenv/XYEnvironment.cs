using aima.core.agent;
using aima.core.agent.impl;
using aima.core.util;

namespace aima.core.environment.xyenv
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Chapter 2.<br>
     * <br>
     * An environment on a two-dimensional grid of width x height locations,
     * labelled by (x, y) points, the XYEnvironment of aima-python. Each object
     * is at one location; walls block the locations they are at, as do the
     * locations outside the grid. An agent moves one location in a direction
     * with the actions {@link #ACTION_MOVE_NORTH} and the like, and bumps (it
     * stays where it is) if the location is blocked. It perceives its location
     * and whether its last move bumped, as the attributes {@link #LOCATION} and
     * {@link #BUMP} of a {@link DynamicPercept}.
     *
     * @author Ravi Mohan
     * @author Donato Meoli
     */
    public class XYEnvironment : AbstractEnvironment
    {
        public static readonly agent.Action ACTION_MOVE_NORTH = new DynamicAction("North");
        public static readonly agent.Action ACTION_MOVE_SOUTH = new DynamicAction("South");
        public static readonly agent.Action ACTION_MOVE_EAST = new DynamicAction("East");
        public static readonly agent.Action ACTION_MOVE_WEST = new DynamicAction("West");
        public const String LOCATION = "location";
        public const String BUMP = "bump";

        private readonly XYEnvironmentState envState;

        public XYEnvironment(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("The width and the height must be positive.");
            }
            envState = new XYEnvironmentState(width, height);
        }

        public int getWidth()
        {
            return envState.width;
        }

        public int getHeight()
        {
            return envState.height;
        }

        public override EnvironmentState getCurrentState()
        {
            return envState;
        }

        public override EnvironmentState executeAction(Agent a, agent.Action action)
        {
            XYLocation.Direction? direction = null;
            if (action == ACTION_MOVE_NORTH)
            {
                direction = XYLocation.Direction.North;
            }
            else if (action == ACTION_MOVE_SOUTH)
            {
                direction = XYLocation.Direction.South;
            }
            else if (action == ACTION_MOVE_EAST)
            {
                direction = XYLocation.Direction.East;
            }
            else if (action == ACTION_MOVE_WEST)
            {
                direction = XYLocation.Direction.West;
            }
            if (direction.HasValue)
            {
                envState.bumped[a] = !moveObject(a, direction.Value);
            }
            return envState;
        }

        public override Percept getPerceptSeenBy(Agent anAgent)
        {
            return new DynamicPercept(LOCATION, getCurrentLocationFor(anAgent),
                BUMP, envState.bumped.GetValueOrDefault(anAgent));
        }

        /** Adds the object to the environment, at the location. */
        public void addObjectToLocation(EnvironmentObject eo, XYLocation loc)
        {
            moveObjectToAbsoluteLocation(eo, loc);
        }

        /** Moves the object to the location, adding it to the environment if needed. */
        public void moveObjectToAbsoluteLocation(EnvironmentObject eo, XYLocation loc)
        {
            envState.locations[eo] = loc;
            addEnvironmentObject(eo);
        }

        /**
         * Moves the object one location in the direction, unless that location
         * is blocked.
         *
         * @return true if the object moved.
         */
        public bool moveObject(EnvironmentObject eo, XYLocation.Direction direction)
        {
            XYLocation presentLocation = getCurrentLocationFor(eo);
            if (presentLocation == null)
            {
                return false;
            }
            XYLocation locationToMoveTo = presentLocation.locationAt(direction);
            if (isBlocked(locationToMoveTo))
            {
                return false;
            }
            moveObjectToAbsoluteLocation(eo, locationToMoveTo);
            return true;
        }

        /** Returns the location of the object, null if it is not in the environment. */
        public XYLocation getCurrentLocationFor(EnvironmentObject eo)
        {
            return envState.locations.GetValueOrDefault(eo);
        }

        /** Returns the objects at the location, in the order in which they were added. */
        public List<EnvironmentObject> getObjectsAt(XYLocation loc)
        {
            return envState.locations.Where(e => e.Value.Equals(loc)).Select(e => e.Key).ToList();
        }

        /**
         * Returns the objects (the agent excluded) whose Euclidean distance from
         * the agent is at most radius.
         */
        public List<EnvironmentObject> getObjectsNear(Agent agent, int radius)
        {
            XYLocation agentLocation = getCurrentLocationFor(agent);
            return envState.locations
                .Where(e => !ReferenceEquals(e.Key, agent) && withinRadius(radius, agentLocation, e.Value))
                .Select(e => e.Key).ToList();
        }

        /** Returns true if the location is outside the grid or there is a wall at it. */
        public bool isBlocked(XYLocation loc)
        {
            if (!isInbounds(loc))
            {
                return true;
            }
            return getObjectsAt(loc).Any(eo => eo is Wall);
        }

        public bool isInbounds(XYLocation loc)
        {
            return loc.getXCoOrdinate() >= 0 && loc.getXCoOrdinate() < envState.width
                && loc.getYCoOrdinate() >= 0 && loc.getYCoOrdinate() < envState.height;
        }

        /** Puts walls around the perimeter of the grid. */
        public void makePerimeter()
        {
            for (int x = 0; x < envState.width; x++)
            {
                addWall(new XYLocation(x, 0));
                addWall(new XYLocation(x, envState.height - 1));
            }
            for (int y = 1; y < envState.height - 1; y++)
            {
                addWall(new XYLocation(0, y));
                addWall(new XYLocation(envState.width - 1, y));
            }
        }

        private void addWall(XYLocation loc)
        {
            if (!getObjectsAt(loc).Any(eo => eo is Wall))
            {
                addObjectToLocation(new Wall(), loc);
            }
        }

        private static bool withinRadius(int radius, XYLocation a, XYLocation b)
        {
            int dx = a.getXCoOrdinate() - b.getXCoOrdinate();
            int dy = a.getYCoOrdinate() - b.getYCoOrdinate();
            return dx * dx + dy * dy <= radius * radius;
        }

        /** The location of each object and whether the last move of each agent bumped. */
        public class XYEnvironmentState : EnvironmentState
        {
            internal readonly int width;
            internal readonly int height;
            internal readonly Dictionary<EnvironmentObject, XYLocation> locations =
                new Dictionary<EnvironmentObject, XYLocation>();
            internal readonly Dictionary<Agent, bool> bumped = new Dictionary<Agent, bool>();

            public XYEnvironmentState(int width, int height)
            {
                this.width = width;
                this.height = height;
            }

            public override String ToString()
            {
                return "XYEnvironmentState:" + string.Join(", ", locations.Select(e => e.Key + "@" + e.Value));
            }
        }
    }

    /** An impassable obstacle, which blocks the location it is at. */
    public class Wall : EnvironmentObject
    {
        public override String ToString()
        {
            return "Wall";
        }
    }
}
