using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.util;

namespace aima.core.environment.grid
{
    /**
     * Shortest-path finding on a two-dimensional grid, the GridProblem of
     * aima-python. A state is the cell (x, y), with 0 &lt;= x &lt; width and
     * 0 &lt;= y &lt; height; the agent steps between the cells which are on the
     * grid and are not obstacles, 4-connected by default or 8-connected with
     * {@link GridDirection#EIGHT}. Every step costs 1, and as a heuristic
     * function it gives the Manhattan distance to the goal, which is admissible
     * for the 4-connected grid.
     *
     * @author Donato Meoli
     */
    public class GridProblem : Problem, ActionsFunction, ResultFunction, HeuristicFunction
    {
        private readonly XYLocation goal;
        private readonly int width;
        private readonly int height;
        private readonly HashSet<XYLocation> obstacles;
        private readonly IReadOnlyList<GridDirection> directions;

        public GridProblem(XYLocation initial, XYLocation goal, int width, int height, IEnumerable<XYLocation> obstacles)
            : this(initial, goal, width, height, obstacles, GridDirection.FOUR)
        {

        }

        public GridProblem(XYLocation initial, XYLocation goal, int width, int height, IEnumerable<XYLocation> obstacles,
            IReadOnlyList<GridDirection> directions)
        {
            this.goal = goal;
            this.width = width;
            this.height = height;
            this.obstacles = new HashSet<XYLocation>(obstacles);
            this.directions = directions;
            initialState = initial;
            actionsFunction = this;
            resultFunction = this;
            goalTest = new DefaultGoalTest(goal);
            stepCostFunction = new DefaultStepCostFunction();
        }

        /** True if the cell is on the grid and is not an obstacle. */
        public bool isPassable(XYLocation cell)
        {
            int x = cell.getXCoOrdinate();
            int y = cell.getYCoOrdinate();
            return x >= 0 && x < width && y >= 0 && y < height && !obstacles.Contains(cell);
        }

        public HashSet<agent.Action> actions(Object s)
        {
            XYLocation cell = (XYLocation)s;
            HashSet<agent.Action> result = new HashSet<agent.Action>();
            foreach (GridDirection d in directions)
            {
                if (isPassable(d.apply(cell)))
                {
                    result.Add(d);
                }
            }
            return result;
        }

        public Object result(Object s, agent.Action a)
        {
            return ((GridDirection)a).apply((XYLocation)s);
        }

        public double h(Object state)
        {
            XYLocation cell = (XYLocation)state;
            return Math.Abs(cell.getXCoOrdinate() - goal.getXCoOrdinate())
                + Math.Abs(cell.getYCoOrdinate() - goal.getYCoOrdinate());
        }
    }
}
