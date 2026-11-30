using aima.core.logic.fol.kb.data;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 10.9,
     * page 383 (4th Edition: section 11.2.4).<br>
     * <br>
     *
     * <pre>
     * function GRAPHPLAN(problem) returns solution or failure
     *
     *   graph &larr; INITIAL-PLANNING-GRAPH(problem)
     *   goals &larr; CONJUNCTS(problem.GOAL)
     *   nogoods &larr; an empty hash table
     *   for tl = 0 to &infin; do
     *     if goals all non-mutex in S<sub>t</sub> of graph then
     *       solution &larr; EXTRACT-SOLUTION(graph, goals, NUMLEVELS(graph), nogoods)
     *       if solution &ne; failure then return solution
     *     if graph and nogoods have both leveled off then return failure
     *     graph &larr; EXPAND-GRAPH(graph, problem)
     * </pre>
     *
     * Figure 10.9 The GRAPHPLAN algorithm. GRAPHPLAN calls EXPAND-GRAPH to add
     * a level until either a solution is found by EXTRACT-SOLUTION, or no
     * solution is possible.<br>
     * <br>
     * EXTRACT-SOLUTION is a backward search from the goals at the last level:
     * for each goal it chooses an achiever of the previous action level (the
     * persistence action first) so that the chosen actions are pairwise not
     * mutex, and recurses on their preconditions at the previous state level.
     * A set of goals that cannot be achieved at a level is recorded as a
     * nogood. GRAPHPLAN fails when the graph has leveled off at a level n and
     * a stage has passed without new nogoods at level n (Blum and Furst,
     * "Fast planning through planning graph analysis", 1997).<br>
     * <br>
     * The solution is a list of steps, each a set of actions (persistence
     * actions excluded) that can be executed in any order;
     * {@link Linearize} turns it into a total-order plan.
     *
     * @author Donato Meoli
     */
    public class GraphPlan
    {
        private readonly PlanningGraph graph;
        private readonly HashSet<String> nogoods = new HashSet<String>();
        private readonly Dictionary<int, int> nogoodsPerLevel = new Dictionary<int, int>();

        public GraphPlan(PlanningProblem problem)
        {
            graph = new PlanningGraph(problem);
        }

        public PlanningGraph getGraph()
        {
            return graph;
        }

        /**
         * function GRAPHPLAN(problem) returns solution or failure
         *
         * @return the steps of the plan, each a list of actions sorted by
         *         name, or null for failure.
         */
        public List<List<ActionSchema>> execute()
        {
            List<Literal> goals = graph.getProblem().getGoal().Distinct().ToList();
            int leveledOffAt = -1;
            int previousNogoods = -1;
            while (true)
            {
                int t = graph.numLevels() - 1;
                if (graph.containsNonMutex(t, goals))
                {
                    List<List<ActionSchema>> solution = extractSolution(new HashSet<Literal>(goals), t);
                    if (solution != null)
                    {
                        return solution;
                    }
                }
                if (leveledOffAt < 0 && graph.hasLeveledOff())
                {
                    leveledOffAt = t;
                }
                if (leveledOffAt >= 0)
                {
                    int currentNogoods = nogoodsPerLevel.GetValueOrDefault(leveledOffAt, 0);
                    if (!graph.containsNonMutex(t, goals) || currentNogoods == previousNogoods)
                    {
                        return null;
                    }
                    previousNogoods = currentNogoods;
                }
                graph.expandGraph();
            }
        }

        // PRIVATE

        private List<List<ActionSchema>> extractSolution(HashSet<Literal> goals, int level)
        {
            if (level == 0)
            {
                return new List<List<ActionSchema>>();
            }
            String key = level + ":" + String.Join("^", goals.Select(g => g.ToString()).OrderBy(s => s, StringComparer.Ordinal));
            if (nogoods.Contains(key))
            {
                return null;
            }
            List<Literal> sortedGoals = goals.OrderBy(g => g.ToString(), StringComparer.Ordinal).ToList();
            List<List<ActionSchema>> solution = assign(sortedGoals, 0, new List<ActionSchema>(), level);
            if (solution == null)
            {
                nogoods.Add(key);
                nogoodsPerLevel[level] = nogoodsPerLevel.GetValueOrDefault(level, 0) + 1;
            }
            return solution;
        }

        // Chooses the achievers of the goals from index i on, consistently
        // with the actions already chosen, then recurses on the preconditions.
        private List<List<ActionSchema>> assign(List<Literal> goals, int i, List<ActionSchema> chosen, int level)
        {
            if (i == goals.Count)
            {
                HashSet<Literal> subgoals = new HashSet<Literal>();
                foreach (ActionSchema action in chosen)
                {
                    subgoals.UnionWith(action.getPrecondition());
                }
                List<List<ActionSchema>> plan = extractSolution(subgoals, level - 1);
                if (plan != null)
                {
                    plan.Add(chosen.Where(a => !a.isNoOp())
                            .OrderBy(a => a.getFullName(), StringComparer.Ordinal).ToList());
                }
                return plan;
            }
            Literal goal = goals[i];
            if (chosen.Any(a => a.getEffect().Contains(goal)))
            {
                return assign(goals, i + 1, chosen, level);
            }
            foreach (ActionSchema action in graph.getAchievers(level - 1, goal))
            {
                if (chosen.All(c => !graph.areMutex(level - 1, c, action)))
                {
                    chosen.Add(action);
                    List<List<ActionSchema>> plan = assign(goals, i + 1, chosen, level);
                    chosen.RemoveAt(chosen.Count - 1);
                    if (plan != null)
                    {
                        return plan;
                    }
                }
            }
            return null;
        }
    }
}
