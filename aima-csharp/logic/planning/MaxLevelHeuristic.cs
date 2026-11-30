using aima.core.logic.fol.kb.data;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.3.1,
     * page 382 (4th Edition: section 11.3.1).<br>
     * <br>
     * The max-level heuristic of the planning graph: the level at which all
     * the literals of a goal first appear in the planning graph of the
     * relaxed problem, which ignores the delete lists and the mutex links (so
     * the levels only grow). The level of a literal is the number of steps of
     * the relaxed problem needed to achieve it, so the heuristic is
     * admissible. aima-python computes the ignore delete lists heuristic of
     * ForwardPlan and BackwardPlan with the length of the plan that GraphPlan
     * finds for the relaxed problem; here the levels are computed directly.
     *
     * @author Donato Meoli
     */
    public class MaxLevelHeuristic
    {
        /**
         * Returns the level of the literals in the relaxed planning graph.
         *
         * @param literals
         *            the literals true at level 0 (under the closed-world
         *            assumption, the negations of the absent atoms too).
         * @param actions
         *            the ground actions.
         * @return the first level of each literal that appears in the graph.
         */
        public static Dictionary<Literal, int> literalLevels(IEnumerable<Literal> literals, List<ActionSchema> actions)
        {
            Dictionary<Literal, int> levels = new Dictionary<Literal, int>();
            foreach (Literal literal in literals)
            {
                levels[literal] = 0;
            }
            bool[] applied = new bool[actions.Count];
            int level = 0;
            bool changed = true;
            while (changed)
            {
                changed = false;
                level++;
                List<Literal> added = new List<Literal>();
                for (int i = 0; i < actions.Count; i++)
                {
                    if (!applied[i] && actions[i].getPrecondition().All(levels.ContainsKey))
                    {
                        applied[i] = true;
                        added.AddRange(actions[i].getEffect());
                    }
                }
                foreach (Literal literal in added)
                {
                    if (!levels.ContainsKey(literal))
                    {
                        levels[literal] = level;
                        changed = true;
                    }
                }
            }
            return levels;
        }

        /**
         * Returns the max-level heuristic of a goal.
         *
         * @param levels
         *            the levels of the literals, by {@link #literalLevels}.
         * @param goal
         *            the conjunction of literals to achieve.
         * @return the greatest level of the literals of the goal, or infinity
         *         if one of them never appears.
         */
        public static double maxLevel(Dictionary<Literal, int> levels, IEnumerable<Literal> goal)
        {
            int result = 0;
            foreach (Literal literal in goal)
            {
                if (!levels.TryGetValue(literal, out int level))
                {
                    return double.PositiveInfinity;
                }
                result = Math.Max(result, level);
            }
            return result;
        }
    }
}
