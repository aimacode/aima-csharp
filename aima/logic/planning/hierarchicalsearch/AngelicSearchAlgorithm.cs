using aima.core.util;

namespace aima.core.logic.planning.hierarchicalsearch
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 11.11 (3rd
     * Edition: Figure 11.8).<br>
     * <br>
     *
     * <pre>
     * function ANGELIC-SEARCH(problem, hierarchy, initialPlan) returns solution or fail
     *   frontier &larr; a FIFO queue with initialPlan as the only element
     *   while true do
     *     if EMPTY?(frontier) then return fail
     *     plan &larr; POP(frontier) // chooses the shallowest node in frontier
     *     if REACH<sup>+</sup>(problem.INITIAL, plan) intersects problem.GOAL then
     *       if plan is primitive then return plan // REACH<sup>+</sup> is exact for primitive plans
     *       guaranteed &larr; REACH<sup>&minus;</sup>(problem.INITIAL, plan) &cap; problem.GOAL
     *       if guaranteed &ne; { } and MAKING-PROGRESS(plan, initialPlan) then
     *         finalState &larr; any element of guaranteed
     *         return DECOMPOSE(hierarchy, problem.INITIAL, plan, finalState)
     *       hla &larr; some HLA in plan
     *       prefix,suffix &larr; the action subsequences before and after hla in plan
     *       outcome &larr; RESULT(problem.INITIAL, prefix)
     *       for each sequence in REFINEMENTS(hla, outcome, hierarchy) do
     *         frontier &larr; INSERT(APPEND(prefix, sequence, suffix), frontier)
     *
     * --------------------------------------------------------------------------------
     *
     * function DECOMPOSE(hierarchy, s<sub>0</sub>, plan, s<sub>f</sub>) returns a solution
     *   solution &larr; an empty plan
     *   while plan is not empty do
     *     action &larr; REMOVE-LAST(plan)
     *     s<sub>i</sub> &larr; a state in REACH<sup>&minus;</sup>(s<sub>0</sub>, plan) such that s<sub>f</sub> &isin; REACH<sup>&minus;</sup>(s<sub>i</sub>, action)
     *     problem &larr; a problem with INITIAL = s<sub>i</sub> and GOAL = s<sub>f</sub>
     *     solution &larr; APPEND(ANGELIC-SEARCH(problem, hierarchy, action), solution)
     *     s<sub>f</sub> &larr; s<sub>i</sub>
     *   return solution
     * </pre>
     *
     * Figure 11.11 A hierarchical planning algorithm that uses angelic
     * semantics to identify and commit to high-level plans that work while
     * avoiding high-level plans that don't. The predicate MAKING-PROGRESS
     * checks to make sure that we aren't stuck in an infinite regression of
     * refinements. At top level, call ANGELIC-SEARCH with [Act] as the
     * initialPlan.<br>
     * <br>
     * Note: the hierarchy is given by the refinements of each
     * {@link HighLevelAction}, as in {@link HierarchicalSearchAlgorithm}. The
     * reachable sets of an {@link AngelicHighLevelAction} come from its
     * optimistic and pessimistic descriptions, while those of a primitive
     * action, and of an HLA without angelic descriptions, are the single
     * state given by its precondition and effect. The HLA refined is the first
     * one of the plan, so that the prefix is primitive and its outcome is
     * defined; a plan makes progress when it is not the initial plan; DECOMPOSE
     * fails if one of the angelic searches it calls fails.
     *
     * @author Donato Meoli
     */
    public class AngelicSearchAlgorithm
    {
        private readonly HierarchicalSearchAlgorithm hierarchicalSearch = new HierarchicalSearchAlgorithm();

        /**
         * function ANGELIC-SEARCH(problem, hierarchy, initialPlan) returns
         * solution or fail
         *
         * @param problem
         *            the planning problem.
         * @param initialPlan
         *            the initial plan, e.g. [Act].
         * @return a primitive plan solving the problem, or null for failure.
         */
        public List<ActionSchema> angelicSearch(PlanningProblem problem, List<ActionSchema> initialPlan)
        {
            return angelicSearch(problem.getInitialState(), s => s.satisfies(problem.getGoal()), initialPlan);
        }

        /**
         * function ANGELIC-SEARCH(problem, hierarchy, initialPlan) returns
         * solution or fail
         *
         * @param initial
         *            the initial state of the problem.
         * @param isGoal
         *            the goal test of the problem.
         * @param initialPlan
         *            the initial plan.
         * @return a primitive plan reaching a goal state from the initial
         *         state, or null for failure.
         */
        public List<ActionSchema> angelicSearch(State initial, Func<State, bool> isGoal, List<ActionSchema> initialPlan)
        {
            // frontier <- a FIFO queue with initialPlan as the only element
            Queue<List<ActionSchema>> frontier = new Queue<List<ActionSchema>>();
            frontier.Enqueue(new List<ActionSchema>(initialPlan));
            // while true do
            while (true)
            {
                // if EMPTY?(frontier) then return fail
                if (frontier.Count == 0)
                {
                    return null;
                }
                // plan <- POP(frontier) /* chooses the shallowest node in frontier */
                List<ActionSchema> plan = frontier.Dequeue();
                // if REACH+(problem.INITIAL, plan) intersects problem.GOAL then
                if (reachOptimistic(initial, plan).Any(isGoal))
                {
                    // if plan is primitive then return plan /* REACH+ is exact for primitive plans */
                    if (isPrimitive(plan))
                    {
                        return plan;
                    }
                    // guaranteed <- REACH-(problem.INITIAL, plan) & problem.GOAL
                    List<State> guaranteed = reachPessimistic(initial, plan).Where(isGoal).ToList();
                    // if guaranteed != {} and MAKING-PROGRESS(plan, initialPlan) then
                    if (guaranteed.Count > 0 && makingProgress(plan, initialPlan))
                    {
                        // finalState <- any element of guaranteed
                        State finalState = guaranteed[0];
                        // return DECOMPOSE(hierarchy, problem.INITIAL, plan, finalState)
                        return decompose(initial, plan, finalState);
                    }
                    // hla <- some HLA in plan
                    int i = plan.FindIndex(a => a is HighLevelAction);
                    HighLevelAction hla = (HighLevelAction)plan[i];
                    // prefix,suffix <- the action subsequences before and after hla in plan
                    List<ActionSchema> prefix = plan.GetRange(0, i);
                    List<ActionSchema> suffix = plan.GetRange(i + 1, plan.Count - i - 1);
                    // outcome <- RESULT(problem.INITIAL, prefix), a failure
                    // (and the plan is dropped) when the prefix cannot be executed
                    if (!Linearize.isExecutable(initial, prefix))
                    {
                        continue;
                    }
                    State outcome = initial.result(prefix);
                    // for each sequence in REFINEMENTS(hla, outcome, hierarchy) do
                    foreach (List<ActionSchema> sequence in hierarchicalSearch.refinements(hla, outcome))
                    {
                        // frontier <- INSERT(APPEND(prefix, sequence, suffix), frontier)
                        List<ActionSchema> refined = new List<ActionSchema>(prefix);
                        refined.AddRange(sequence);
                        refined.AddRange(suffix);
                        frontier.Enqueue(refined);
                    }
                }
            }
        }

        /**
         * function DECOMPOSE(hierarchy, s<sub>0</sub>, plan, s<sub>f</sub>)
         * returns a solution
         *
         * @param s0
         *            the initial state.
         * @param plan
         *            a plan whose pessimistic reachable set from s0 contains
         *            sf.
         * @param sf
         *            the final state.
         * @return a primitive plan from s0 to sf, or null for failure.
         */
        public List<ActionSchema> decompose(State s0, List<ActionSchema> plan, State sf)
        {
            // solution <- an empty plan
            List<ActionSchema> solution = new List<ActionSchema>();
            List<ActionSchema> rest = new List<ActionSchema>(plan);
            // while plan is not empty do
            while (rest.Count > 0)
            {
                // action <- REMOVE-LAST(plan)
                ActionSchema action = rest[rest.Count - 1];
                rest.RemoveAt(rest.Count - 1);
                // si <- a state in REACH-(s0, plan) such that sf in REACH-(si, action)
                State finalState = sf;
                State si = reachPessimistic(s0, rest)
                        .FirstOrDefault(s => reach(s, action, false).Contains(finalState));
                if (si == null)
                {
                    return null;
                }
                // problem <- a problem with INITIAL = si and GOAL = sf
                // solution <- APPEND(ANGELIC-SEARCH(problem, hierarchy, action), solution)
                List<ActionSchema> actionSolution = angelicSearch(si, s => s.Equals(finalState),
                        new List<ActionSchema> { action });
                if (actionSolution == null)
                {
                    return null;
                }
                solution.InsertRange(0, actionSolution);
                // sf <- si
                sf = si;
            }
            return solution;
        }

        /**
         * @return REACH<sup>+</sup>(s, plan), the states which the plan can
         *         reach from s under the optimistic descriptions of its HLAs.
         */
        public ISet<State> reachOptimistic(State s, List<ActionSchema> plan)
        {
            return reach(s, plan, true);
        }

        /**
         * @return REACH<sup>&minus;</sup>(s, plan), the states which the plan
         *         surely reaches from s under the pessimistic descriptions of
         *         its HLAs.
         */
        public ISet<State> reachPessimistic(State s, List<ActionSchema> plan)
        {
            return reach(s, plan, false);
        }

        /**
         * @return true if no action of the plan is an HLA.
         */
        public bool isPrimitive(List<ActionSchema> plan)
        {
            return !plan.Any(a => a is HighLevelAction);
        }

        /**
         * MAKING-PROGRESS(plan, initialPlan): prevents an infinite regression of
         * refinements, which happens when the plan whose pessimistic reachable
         * set intersects the goal is decomposed in the same circumstances.
         *
         * @return true if the plan is not the initial plan.
         */
        public bool makingProgress(List<ActionSchema> plan, List<ActionSchema> initialPlan)
        {
            return !plan.SequenceEqual(initialPlan);
        }

        // PRIVATE

        private ISet<State> reach(State s, List<ActionSchema> plan, bool optimistic)
        {
            ISet<State> states = new LinkedHashSet<State> { s };
            foreach (ActionSchema action in plan)
            {
                LinkedHashSet<State> next = new LinkedHashSet<State>();
                foreach (State state in states)
                {
                    next.UnionWith(reach(state, action, optimistic));
                }
                states = next;
            }
            return states;
        }

        private ISet<State> reach(State s, ActionSchema action, bool optimistic)
        {
            List<ActionSchema> alternatives;
            if (action is AngelicHighLevelAction)
            {
                AngelicHighLevelAction angelic = (AngelicHighLevelAction)action;
                alternatives = optimistic ? angelic.getOptimisticActions() : angelic.getPessimisticActions();
            }
            else
            {
                alternatives = new List<ActionSchema> { action };
            }
            LinkedHashSet<State> result = new LinkedHashSet<State>();
            foreach (ActionSchema alternative in alternatives)
            {
                if (s.isApplicable(alternative))
                {
                    result.Add(s.result(alternative));
                }
            }
            return result;
        }
    }
}
