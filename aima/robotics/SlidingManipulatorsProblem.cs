using System;
using System.Collections.Generic;
using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.robotics
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercises 25.3
     * and 25.4.<br>
     * <br>
     * The configuration space of two square blocks of side 2: A slides along
     * the x-axis and B along the y-axis, both between -limit and limit, and a
     * configuration (x, y) gives the centres of A, at (x, 0), and of B, at (0,
     * y). The blocks may touch but not overlap. The space is discretised with
     * the given step, and the heuristic, which hill climbing descends, is the
     * potential, by default that of exercise 25.4: D(A, Goal)<sup>2</sup> +
     * D(B, Goal)<sup>2</sup> + 1 / D(A, B)<sup>2</sup>. The states are
     * (double, double) tuples.
     *
     * @author Donato Meoli
     */
    public class SlidingManipulatorsProblem : Problem, ActionsFunction, ResultFunction, HeuristicFunction
    {
        /**
         * Moving A (dx) or B (dy) by one step.
         */
        public class Move : agent.Action
        {
            public readonly double dx;
            public readonly double dy;

            public Move(double dx, double dy)
            {
                this.dx = dx;
                this.dy = dy;
            }

            public bool isNoOp()
            {
                return false;
            }

            public override bool Equals(object o)
            {
                return o is Move m && m.dx == dx && m.dy == dy;
            }

            public override int GetHashCode()
            {
                return (dx, dy).GetHashCode();
            }

            public override String ToString()
            {
                return "(" + dx.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", "
                   + dy.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
            }
        }

        private readonly (double x, double y) goal;
        private readonly double limit;
        private readonly Func<(double x, double y), double> potential;
        private readonly List<Move> moves;

        public SlidingManipulatorsProblem((double x, double y) initial, (double x, double y) goal, double step = 0.5,
            Func<(double x, double y), double> potential = null, double limit = 10)
        {
            this.goal = goal;
            this.limit = limit;
            this.potential = potential ?? defaultPotential;
            moves = new List<Move> { new Move(step, 0), new Move(-step, 0), new Move(0, step), new Move(0, -step) };
            initialState = initial;
            actionsFunction = this;
            resultFunction = this;
            goalTest = new DefaultGoalTest(goal);
            stepCostFunction = new DefaultStepCostFunction();
        }

        /**
         * @return true if the blocks do not overlap (touching is allowed).
         */
        public static bool free((double x, double y) state)
        {
            return Math.Abs(state.x) >= 2 || Math.Abs(state.y) >= 2;
        }

        /**
         * @return the distance between the closest points of A and B.
         */
        public static double blocksDistance((double x, double y) state)
        {
            return Math.Sqrt(Math.Pow(Math.Max(0, Math.Abs(state.x) - 2), 2) +
                             Math.Pow(Math.Max(0, Math.Abs(state.y) - 2), 2));
        }

        /**
         * @return D(A, Goal)<sup>2</sup> + D(B, Goal)<sup>2</sup> + 1 / D(A,
         *         B)<sup>2</sup>, infinite when the blocks touch.
         */
        public double defaultPotential((double x, double y) state)
        {
            double d = blocksDistance(state);
            return Math.Pow(state.x - goal.x, 2) + Math.Pow(state.y - goal.y, 2) +
                   (d > 0 ? 1 / (d * d) : double.PositiveInfinity);
        }

        /**
         * @return minus the potential, which hill climbing maximises.
         */
        public double value((double x, double y) state)
        {
            return -potential(state);
        }

        /**
         * @return the moves of A or B by one step that stay on the rods and in
         *         free space.
         */
        public HashSet<agent.Action> actions(object s)
        {
            (double x, double y) state = ((double, double))s;
            HashSet<agent.Action> result = new HashSet<agent.Action>();
            foreach (Move m in moves)
            {
                (double x, double y) next = (state.x + m.dx, state.y + m.dy);
                if (Math.Abs(next.x) <= limit && Math.Abs(next.y) <= limit && free(next))
                {
                    result.Add(m);
                }
            }
            return result;
        }

        public object result(object s, agent.Action a)
        {
            (double x, double y) state = ((double, double))s;
            Move m = (Move)a;
            return (state.x + m.dx, state.y + m.dy);
        }

        public double h(object state)
        {
            return potential(((double, double))state);
        }
    }
}
