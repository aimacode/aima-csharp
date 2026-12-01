using aima.core.agent.impl;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.online;

namespace aima.core.environment.onedim
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 4.23.<br>
     * <br>
     * The one-dimensional state space on which the book runs LRTA*: six states
     * in a row, State_1 to State_6, linked by the actions Left and Right, each
     * costing 1, and labelled with the heuristic estimates h = 8, 9, 2, 2, 4, 3
     * of the cost to reach the goal. The same space is one_dim_state_space in
     * aima-python, where the goal is State_5.
     *
     * @author Donato Meoli
     */
    public class OneDimStateSpace
    {
        public static readonly agent.Action LEFT = new DynamicAction("Left");
        public static readonly agent.Action RIGHT = new DynamicAction("Right");

        public const String STATE_1 = "State_1";
        public const String STATE_2 = "State_2";
        public const String STATE_3 = "State_3";
        public const String STATE_4 = "State_4";
        public const String STATE_5 = "State_5";
        public const String STATE_6 = "State_6";

        private static readonly List<String> STATES = new List<String> { STATE_1, STATE_2, STATE_3, STATE_4, STATE_5, STATE_6 };
        private static readonly double[] LEAST_COSTS = { 8, 9, 2, 2, 4, 3 };

        /** All the states, from left to right. */
        public static List<String> getStates()
        {
            return new List<String>(STATES);
        }

        /** The actions of a state: Right unless it is the last state, Left unless it is the first. */
        public static ActionsFunction getActionsFunction()
        {
            return new OneDimActionsFunction();
        }

        /** The state reached by moving one step to the left or to the right. */
        public static ResultFunction getResultFunction()
        {
            return new OneDimResultFunction();
        }

        /** The heuristic estimates of Figure 4.23. */
        public static HeuristicFunction getHeuristicFunction()
        {
            return new OneDimHeuristicFunction();
        }

        /** The online search problem of reaching the given goal state. */
        public static OnlineSearchProblem createOnlineSearchProblem(String goal)
        {
            return new OnlineSearchProblem(getActionsFunction(), new DefaultGoalTest(goal));
        }

        /** The offline search problem of reaching the goal from the initial state. */
        public static Problem createProblem(String initial, String goal)
        {
            return new Problem(initial, getActionsFunction(), getResultFunction(), new DefaultGoalTest(goal));
        }

        private class OneDimActionsFunction : ActionsFunction
        {
            public HashSet<agent.Action> actions(Object s)
            {
                int i = STATES.IndexOf((String)s);
                HashSet<agent.Action> result = new HashSet<agent.Action>();
                if (i < STATES.Count - 1)
                {
                    result.Add(RIGHT);
                }
                if (i > 0)
                {
                    result.Add(LEFT);
                }
                return result;
            }
        }

        private class OneDimResultFunction : ResultFunction
        {
            public Object result(Object s, agent.Action a)
            {
                int i = STATES.IndexOf((String)s);
                if (a == RIGHT && i < STATES.Count - 1)
                {
                    return STATES[i + 1];
                }
                if (a == LEFT && i > 0)
                {
                    return STATES[i - 1];
                }
                return s;
            }
        }

        private class OneDimHeuristicFunction : HeuristicFunction
        {
            public double h(Object state)
            {
                return LEAST_COSTS[STATES.IndexOf((String)state)];
            }
        }
    }
}
