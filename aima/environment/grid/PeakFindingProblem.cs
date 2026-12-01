using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.util;

namespace aima.core.environment.grid
{
    /**
     * The problem of finding the highest peak in a limited grid, the
     * PeakFindingProblem of aima-python on which it tests the local search
     * algorithms of Section 4.1 of the book. A state is the cell (x, y), with
     * 0 &lt;= x &lt; rows and 0 &lt;= y &lt; columns, whose value is grid[x, y];
     * the moves are the directions which stay within the grid. No state is a
     * goal: the problem is meant for local search, which returns the local
     * maximum it reaches. As a heuristic function it gives h = -value, so that
     * the local search algorithms of this library, which climb towards a lower
     * h, climb towards a higher value.
     *
     * @author Donato Meoli
     */
    public class PeakFindingProblem : Problem, ActionsFunction, ResultFunction, HeuristicFunction
    {
        private readonly double[,] grid;
        private readonly IReadOnlyList<GridDirection> directions;

        public PeakFindingProblem(XYLocation initial, double[,] grid) : this(initial, grid, GridDirection.FOUR)
        {

        }

        public PeakFindingProblem(XYLocation initial, double[,] grid, IReadOnlyList<GridDirection> directions)
        {
            if (grid.GetLength(0) == 0 || grid.GetLength(1) == 0)
            {
                throw new ArgumentException("The grid must not be empty.", nameof(grid));
            }
            this.grid = grid;
            this.directions = directions;
            initialState = initial;
            actionsFunction = this;
            resultFunction = this;
            goalTest = new NoGoalTest();
            stepCostFunction = new DefaultStepCostFunction();
        }

        /** The value of a cell. */
        public double value(Object state)
        {
            XYLocation cell = (XYLocation)state;
            return grid[cell.getXCoOrdinate(), cell.getYCoOrdinate()];
        }

        public HashSet<agent.Action> actions(Object s)
        {
            XYLocation cell = (XYLocation)s;
            HashSet<agent.Action> result = new HashSet<agent.Action>();
            foreach (GridDirection d in directions)
            {
                if (isInside(d.apply(cell)))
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
            return -value(state);
        }

        private bool isInside(XYLocation cell)
        {
            int x = cell.getXCoOrdinate();
            int y = cell.getYCoOrdinate();
            return x >= 0 && x < grid.GetLength(0) && y >= 0 && y < grid.GetLength(1);
        }

        private class NoGoalTest : GoalTest
        {
            public bool isGoalState(Object state)
            {
                return false;
            }
        }
    }
}
