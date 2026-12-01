using aima.core.agent.impl;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;

namespace aima.core.environment.polygon
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 3.9
     * (4th Edition: Exercise 3.16).<br>
     * <br>
     * The shortest path between two points of a plane with convex polygonal
     * obstacles: the states are the start, the goal and the vertices of the
     * obstacles, and an action goes straight to a state that is visible from the
     * current one, at the cost of the distance.
     *
     * @author Donato Meoli
     */
    public static class PolygonNavigation
    {
        /** The action of going straight to a point. */
        public class GoToPointAction : DynamicAction
        {
            public readonly (double, double) point;

            public GoToPointAction((double, double) point) : base("GoTo(" + point.Item1 + "," + point.Item2 + ")")
            {
                this.point = point;
            }
        }

        private class Actions : ActionsFunction
        {
            private readonly List<(double, double)> points;
            private readonly List<PolygonObstacle> obstacles;

            public Actions(List<(double, double)> points, List<PolygonObstacle> obstacles)
            {
                this.points = points;
                this.obstacles = obstacles;
            }

            public HashSet<aima.core.agent.Action> actions(object state)
            {
                (double, double) p = ((double, double))state;
                HashSet<aima.core.agent.Action> result = new HashSet<aima.core.agent.Action>();
                foreach ((double, double) q in points)
                {
                    if (!q.Equals(p) && PolygonObstacle.visible(obstacles, p, q))
                    {
                        result.Add(new GoToPointAction(q));
                    }
                }
                return result;
            }
        }

        private class Result : ResultFunction
        {
            public object result(object state, aima.core.agent.Action action)
            {
                return ((GoToPointAction)action).point;
            }
        }

        private class StepCost : StepCostFunction
        {
            public double c(object s, aima.core.agent.Action a, object sDelta)
            {
                return PolygonObstacle.distance(((double, double))s, ((double, double))sDelta);
            }
        }

        /** The straight-line distance to the goal, an admissible heuristic. */
        public class StraightLineHeuristic : HeuristicFunction
        {
            private readonly (double, double) goal;

            public StraightLineHeuristic((double, double) goal)
            {
                this.goal = goal;
            }

            public double h(object state)
            {
                return PolygonObstacle.distance(((double, double))state, goal);
            }
        }

        public static Problem createProblem((double, double) start, (double, double) goal,
            List<PolygonObstacle> obstacles)
        {
            List<(double, double)> points = new List<(double, double)> { goal };
            points.AddRange(obstacles.SelectMany(o => o.getVertices()));
            return new Problem(start, new Actions(points, obstacles), new Result(), new DefaultGoalTest(goal),
                new StepCost());
        }

        /**
         * @return the points after start on a shortest path from start to goal
         *         (empty if start is the goal), found by A* with the
         *         straight-line distance, or null if there is no path.
         */
        public static List<(double, double)> shortestPath((double, double) start, (double, double) goal,
            List<PolygonObstacle> obstacles)
        {
            if (PolygonObstacle.distance(start, goal) < 1e-12)
            {
                return new List<(double, double)>();
            }
            List<aima.core.agent.Action> actions = new AStarSearch(new GraphSearch(), new StraightLineHeuristic(goal))
                .search(createProblem(start, goal, obstacles));
            if (actions.Count == 0)
            {
                return null;
            }
            return actions.OfType<GoToPointAction>().Select(a => a.point).ToList();
        }

        /** The length of the polygonal line from start through the points. */
        public static double length((double, double) start, IEnumerable<(double, double)> points)
        {
            double total = 0;
            (double, double) at = start;
            foreach ((double, double) p in points)
            {
                total += PolygonObstacle.distance(at, p);
                at = p;
            }
            return total;
        }
    }
}
