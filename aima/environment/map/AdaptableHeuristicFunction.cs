using aima.core.search.framework;

namespace aima.core.environment.map
{
    /**
     * This class extends heuristic functions in two ways: It maintains a goal and a
     * map to estimate distance to goal for states in route planning problems, and
     * it provides a method to adapt to different goals.
     * 
     * @author Shobhit Lamba
     * @author Ruediger Lunde
     */
    public abstract class AdaptableHeuristicFunction : HeuristicFunction
    {
        /** The Current Goal. */
        protected Object goal;
        /** The map to be used for distance to goal estimates. */
        protected Map map;

        /**
         * Modifies goal and map information and returns the modified heuristic
         * function.
         */
        public AdaptableHeuristicFunction adaptToGoal(Object goal, Map map)
        {
            this.goal = goal;
            this.map = map;
            return this;
        }

        public abstract double h(Object state);
    }
}
