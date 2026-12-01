using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.environment.wumpusworld
{
    /**
     * Factory for the functions which define the route problems of the agent in
     * the wumpus world, i.e. how the agent can move between the allowed rooms of
     * a cave.
     *
     * @author Donato Meoli
     * @author Federico Baron
     * @author Alessandro Daniele
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class WumpusFunctions
    {
        /**
         * @return an actions function which offers Forward (unless the agent
         *         faces a wall or a room which is not allowed), TurnLeft and
         *         TurnRight, in this order.
         */
        public static ActionsFunction createActionsFunction(WumpusCave cave)
        {
            return new WumpusActionsFunction(cave);
        }

        /**
         * @return a result function which moves and turns the agent as the
         *         cave allows.
         */
        public static ResultFunction createResultFunction(WumpusCave cave)
        {
            return new WumpusResultFunction(cave);
        }

        /**
         * @return a goal test which is satisfied by the given agent positions.
         */
        public static GoalTest createGoalTest(ISet<AgentPosition> goals)
        {
            return new WumpusGoalTest(goals);
        }

        /**
         * @return the Manhattan distance from a position to the nearest of the
         *         given goal positions.
         */
        public static HeuristicFunction createManhattanDistanceFunction(ISet<AgentPosition> goals)
        {
            return new ManhattanDistanceFunction(goals);
        }

        // PRIVATE

        private class WumpusActionsFunction : ActionsFunction
        {
            private readonly WumpusCave cave;

            public WumpusActionsFunction(WumpusCave cave)
            {
                this.cave = cave;
            }

            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                AgentPosition state = (AgentPosition)s;
                // Note: the order of insertion is the order in which a search
                // tries the actions.
                HashSet<aima.core.agent.Action> actions = new HashSet<aima.core.agent.Action>();
                AgentPosition pos = cave.moveForward(state);
                if (!pos.Equals(state))
                {
                    actions.Add(WumpusAction.FORWARD);
                }
                actions.Add(WumpusAction.TURN_LEFT);
                actions.Add(WumpusAction.TURN_RIGHT);
                return actions;
            }
        }

        private class WumpusResultFunction : ResultFunction
        {
            private readonly WumpusCave cave;

            public WumpusResultFunction(WumpusCave cave)
            {
                this.cave = cave;
            }

            public Object result(Object s, aima.core.agent.Action a)
            {
                AgentPosition state = (AgentPosition)s;
                AgentPosition result = state;
                if (a == WumpusAction.FORWARD)
                {
                    result = cave.moveForward(state);
                }
                else if (a == WumpusAction.TURN_LEFT)
                {
                    result = cave.turnLeft(state);
                }
                else if (a == WumpusAction.TURN_RIGHT)
                {
                    result = cave.turnRight(state);
                }
                return result;
            }
        }

        private class WumpusGoalTest : GoalTest
        {
            private readonly ISet<AgentPosition> goals;

            public WumpusGoalTest(ISet<AgentPosition> goals)
            {
                this.goals = goals;
            }

            public bool isGoalState(Object state)
            {
                return goals.Contains((AgentPosition)state);
            }
        }

        private class ManhattanDistanceFunction : HeuristicFunction
        {
            private readonly ISet<AgentPosition> goals;

            public ManhattanDistanceFunction(ISet<AgentPosition> goals)
            {
                this.goals = goals;
            }

            public double h(Object state)
            {
                AgentPosition curr = (AgentPosition)state;
                int result = int.MaxValue;
                foreach (AgentPosition goal in goals)
                {
                    result = Math.Min(result, Math.Abs(goal.getX() - curr.getX()) + Math.Abs(goal.getY() - curr.getY()));
                }
                return result;
            }
        }
    }
}
