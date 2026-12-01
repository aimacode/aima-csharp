using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.polygon
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 4.12
     * (4th Edition: Exercise 4.EXPL).<br>
     * <br>
     * The navigation problem of exercise 3.9 as an environment: convex polygonal
     * obstacles in a width x height rectangle and a fixed goal. The percept is the
     * list of the positions, relative to the agent, of the visible vertices, and
     * an action is a vector: the agent moves along it until it first meets an
     * obstacle. With probability error the agent ends instead at another visible
     * vertex chosen at random (or does not move, if there is none). An agent at
     * the goal that returns the zero vector gains 1000 and is teleported to a
     * random point outside the obstacles; every unit of distance costs 1. The
     * environment counts the goals reached and the distance travelled.
     *
     * @author Donato Meoli
     */
    public class PolygonWorld : AbstractEnvironment
    {
        /** The action of moving by a vector. */
        public class MoveByAction : DynamicAction
        {
            public readonly double dx, dy;

            public MoveByAction(double dx, double dy) : base("MoveBy(" + dx + "," + dy + ")")
            {
                this.dx = dx;
                this.dy = dy;
            }
        }

        /** The positions of the visible vertices, relative to the agent. */
        public class VisibleVerticesPercept : Percept
        {
            public readonly List<(double, double)> vertices;

            public VisibleVerticesPercept(List<(double, double)> vertices)
            {
                this.vertices = vertices;
            }
        }

        private readonly List<PolygonObstacle> obstacles;
        private readonly (double, double) goal;
        private readonly double width, height, error;
        private readonly Random random;
        private readonly Dictionary<Agent, (double, double)> locations = new Dictionary<Agent, (double, double)>();
        private int goalsReached;
        private double distance;

        public PolygonWorld(IEnumerable<IEnumerable<(double, double)>> polygons, (double, double) goal,
            Random random, double error = 0.0, double width = 10, double height = 10)
        {
            obstacles = polygons.Select(p => new PolygonObstacle(p)).ToList();
            this.goal = goal;
            this.random = random;
            this.error = error;
            this.width = width;
            this.height = height;
        }

        public List<PolygonObstacle> getObstacles()
        {
            return obstacles;
        }

        public int getGoalsReached()
        {
            return goalsReached;
        }

        public double getDistance()
        {
            return distance;
        }

        /** Adds the agent at the given location, or at a random one outside the obstacles. */
        public void addAgent(Agent agent, (double, double)? location)
        {
            addAgent(agent);
            locations[agent] = location ?? randomLocation();
        }

        public (double, double) getLocation(Agent agent)
        {
            if (!locations.TryGetValue(agent, out (double, double) location))
            {
                location = randomLocation();
                locations[agent] = location;
            }
            return location;
        }

        public void setLocation(Agent agent, (double, double) location)
        {
            locations[agent] = location;
        }

        /** The vertices of the obstacles that can be seen from p. */
        public List<(double, double)> visibleVertices((double, double) p)
        {
            return obstacles.SelectMany(o => o.getVertices())
                .Where(v => PolygonObstacle.visible(obstacles, p, v)).ToList();
        }

        /** A random point of the world that is not inside an obstacle. */
        public (double, double) randomLocation()
        {
            while (true)
            {
                (double, double) point = (random.NextDouble() * width, random.NextDouble() * height);
                if (!obstacles.Any(o => o.contains(point)))
                {
                    return point;
                }
            }
        }

        public override EnvironmentState getCurrentState()
        {
            return null;
        }

        public override Percept getPerceptSeenBy(Agent anAgent)
        {
            (double x, double y) = getLocation(anAgent);
            return new VisibleVerticesPercept(visibleVertices((x, y)).Select(v => (v.Item1 - x, v.Item2 - y)).ToList());
        }

        public override EnvironmentState executeAction(Agent agent, aima.core.agent.Action action)
        {
            if (!(action is MoveByAction move))
            {
                return getCurrentState();
            }
            (double, double) p = getLocation(agent);
            if (move.dx == 0 && move.dy == 0)
            {
                if (PolygonObstacle.distance(p, goal) < 1e-6)
                {
                    updatePerformanceMeasure(agent, 1000);
                    goalsReached++;
                    locations[agent] = randomLocation();
                }
                return getCurrentState();
            }
            (double, double) q = (p.Item1 + move.dx, p.Item2 + move.dy);
            if (random.NextDouble() < error)
            {
                List<(double, double)> others = visibleVertices(p)
                    .Where(v => PolygonObstacle.distance(v, q) > 1e-6 && !v.Equals(p)).ToList();
                q = others.Count > 0 ? others[random.Next(others.Count)] : p;
            }
            double t = 1.0;
            foreach (PolygonObstacle o in obstacles)
            {
                double? e = o.entry(p, q);
                if (e.HasValue && e.Value < t)
                {
                    t = e.Value;
                }
            }
            (double, double) destination = (p.Item1 + t * (q.Item1 - p.Item1), p.Item2 + t * (q.Item2 - p.Item2));
            double travelled = PolygonObstacle.distance(p, destination);
            updatePerformanceMeasure(agent, -travelled);
            distance += travelled;
            locations[agent] = destination;
            return getCurrentState();
        }
    }
}
