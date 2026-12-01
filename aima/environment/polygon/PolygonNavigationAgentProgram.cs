using aima.core.agent;

namespace aima.core.environment.polygon
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 4.12
     * (4th Edition: Exercise 4.EXPL).<br>
     * <br>
     * A problem-solving agent for the PolygonWorld. It knows the obstacles and
     * the goal but not its own position, which it finds by matching the percept
     * (the visible vertices, relative to itself) with the map; it then follows a
     * shortest path to the goal, and at the goal returns the zero vector. When it
     * finds itself where it did not plan to be (a motion error), it recovers by
     * one of three schemes: BACK goes back to where the failed move started and
     * resumes the old plan, ROUTE heads for the closest point of the old route
     * and resumes from there, and REPLAN plans a new route to the goal. The agent
     * writes its commentary in its log.
     *
     * @author Donato Meoli
     */
    public class PolygonNavigationAgentProgram : AgentProgram
    {
        public enum Recovery
        {
            BACK, ROUTE, REPLAN
        }

        private readonly List<PolygonObstacle> obstacles;
        private readonly (double, double) goal;
        private readonly Recovery recovery;
        private readonly double tolerance;
        private readonly List<(double, double)> vertices;
        // the points still to visit
        private List<(double, double)> route = new List<(double, double)>();
        // where the last move should have taken the agent, and where it started
        private (double, double)? expected, previous;
        private (double, double)? state;
        private readonly List<string> log = new List<string>();

        public PolygonNavigationAgentProgram(List<PolygonObstacle> obstacles, (double, double) goal,
            Recovery recovery = Recovery.REPLAN, double tolerance = 1e-6)
        {
            this.obstacles = obstacles;
            this.goal = goal;
            this.recovery = recovery;
            this.tolerance = tolerance;
            vertices = obstacles.SelectMany(o => o.getVertices()).ToList();
        }

        /** Where the agent believes it is, or null before it has localised. */
        public (double, double)? getState()
        {
            return state;
        }

        public List<string> getLog()
        {
            return log;
        }

        /**
         * Localises: the position p such that the vertices visible from p,
         * relative to p, are exactly the percept (each location is assumed to
         * have a different view).
         */
        private (double, double)? localise((double, double)? current, List<(double, double)> percept)
        {
            if (percept.Count == 0)
            {
                return current;
            }
            List<(double, double)> seen = percept.OrderBy(v => v.Item1).ThenBy(v => v.Item2).ToList();
            foreach ((double, double) v in vertices)
            {
                (double, double) p = (v.Item1 - seen[0].Item1, v.Item2 - seen[0].Item2);
                List<(double, double)> view = vertices.Where(w => PolygonObstacle.visible(obstacles, p, w))
                    .Select(w => (w.Item1 - p.Item1, w.Item2 - p.Item2))
                    .OrderBy(w => w.Item1).ThenBy(w => w.Item2).ToList();
                if (view.Count == seen.Count
                    && view.Zip(seen, (a, b) => PolygonObstacle.distance(a, b)).All(d => d < tolerance))
                {
                    return p;
                }
            }
            return current;
        }

        private List<(double, double)> path((double, double) start, (double, double) to)
        {
            return PolygonNavigation.shortestPath(start, to, obstacles) ?? new List<(double, double)>();
        }

        private bool at((double, double) p, (double, double)? q)
        {
            return q.HasValue && PolygonObstacle.distance(p, q.Value) < tolerance;
        }

        /** Rebuilds the route after a motion error, by the chosen scheme. */
        private void recover((double, double) position)
        {
            List<(double, double)> old = new List<(double, double)> { expected.Value };
            old.AddRange(route);
            if (recovery == Recovery.BACK)
            {
                route = path(position, previous.Value);
                route.AddRange(old);
            }
            else if (recovery == Recovery.ROUTE)
            {
                int closest = 0;
                for (int i = 1; i < old.Count; i++)
                {
                    if (PolygonObstacle.distance(position, old[i]) < PolygonObstacle.distance(position, old[closest]))
                    {
                        closest = i;
                    }
                }
                route = path(position, old[closest]);
                route.AddRange(old.Skip(closest + 1));
            }
            else
            {
                route = path(position, goal);
            }
            log.Add("motion error: at " + position + " instead of " + expected.Value + ", " + recovery);
        }

        public aima.core.agent.Action execute(Percept percept)
        {
            state = localise(state, ((PolygonWorld.VisibleVerticesPercept)percept).vertices);
            if (!state.HasValue)
            {
                return new PolygonWorld.MoveByAction(0, 0);
            }
            (double, double) position = state.Value;
            if (at(position, goal))
            {
                log.Add("at the goal");
                route = new List<(double, double)>();
                expected = null;
                return new PolygonWorld.MoveByAction(0, 0);
            }
            if (expected.HasValue && !at(position, expected))
            {
                recover(position);
            }
            if (route.Count == 0)
            {
                log.Add("localised at " + position + ", planning");
                route = path(position, goal);
            }
            if (route.Count == 0)
            {
                return new PolygonWorld.MoveByAction(0, 0);
            }
            previous = position;
            expected = route[0];
            route.RemoveAt(0);
            return new PolygonWorld.MoveByAction(expected.Value.Item1 - position.Item1,
                expected.Value.Item2 - position.Item2);
        }
    }
}
