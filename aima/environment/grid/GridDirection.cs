using aima.core.agent.impl;
using aima.core.util;

namespace aima.core.environment.grid
{
    /**
     * A move on a two-dimensional grid of cells, as the directions4 and
     * directions8 of aima-python's search module: W, N, E and S, and, for the
     * 8-connected grid, also NW, NE, SE and SW. The cell (x, y) has (x, y + 1) to
     * the north. The directions are singletons, so they are compared by
     * reference.
     *
     * @author Donato Meoli
     */
    public class GridDirection : DynamicAction
    {
        public static readonly GridDirection W = new GridDirection("W", -1, 0);
        public static readonly GridDirection N = new GridDirection("N", 0, 1);
        public static readonly GridDirection E = new GridDirection("E", 1, 0);
        public static readonly GridDirection S = new GridDirection("S", 0, -1);
        public static readonly GridDirection NW = new GridDirection("NW", -1, 1);
        public static readonly GridDirection NE = new GridDirection("NE", 1, 1);
        public static readonly GridDirection SE = new GridDirection("SE", 1, -1);
        public static readonly GridDirection SW = new GridDirection("SW", -1, -1);

        /** The 4-connected moves, in the order of aima-python's directions4. */
        public static readonly IReadOnlyList<GridDirection> FOUR = new List<GridDirection> { W, N, E, S };

        /** The 8-connected moves, in the order of aima-python's directions8. */
        public static readonly IReadOnlyList<GridDirection> EIGHT = new List<GridDirection> { W, N, E, S, NW, NE, SE, SW };

        private readonly int dx;
        private readonly int dy;

        private GridDirection(String name, int dx, int dy) : base(name)
        {
            this.dx = dx;
            this.dy = dy;
        }

        public int getDx()
        {
            return dx;
        }

        public int getDy()
        {
            return dy;
        }

        /** The cell reached from the given cell with this move. */
        public XYLocation apply(XYLocation cell)
        {
            return new XYLocation(cell.getXCoOrdinate() + dx, cell.getYCoOrdinate() + dy);
        }

        public override String ToString()
        {
            return getName();
        }
    }
}
