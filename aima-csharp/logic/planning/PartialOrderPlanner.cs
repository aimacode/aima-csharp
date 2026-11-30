using aima.core.logic.fol.kb.data;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.4.4,
     * page 387, and Figure 10.13 (4th Edition: section 11.2.4).<br>
     * <br>
     * Partial-order planning searches the space of plans rather than the space
     * of states. A partially ordered plan is a set of actions, a set of
     * ordering constraints A &prec; B (A before B), a set of causal links
     * A --p--&gt; B (A achieves the precondition p of B, which no action may
     * negate between A and B) and a set of open preconditions. The initial
     * plan has the actions Start, whose effects are the literals of the
     * initial state (under the closed-world assumption), and Finish, whose
     * preconditions are the goal, with Start &prec; Finish and the goal as the
     * open preconditions. The planner repeatedly
     * <ol>
     * <li>resolves a threat to a causal link, i.e. an action C that negates
     * p and may come between A and B, by demotion (C &prec; A) or promotion
     * (B &prec; C);</li>
     * <li>otherwise picks an open precondition p of an action B (the one with
     * the fewest achievers) and an action A that achieves it, either already
     * in the plan or a new ground action (whose preconditions become open),
     * and adds A &prec; B and the causal link A --p--&gt; B;</li>
     * </ol>
     * until no open precondition is left. As in aima-python, the choices of
     * the achiever and of the resolution of each threat are backtracking
     * points, and the search is an iterative deepening on the number of
     * actions of the plan, with a bound on the expansions of each iteration,
     * so the planner returns a short plan and does not depend on the order of
     * hash sets.
     *
     * @author Donato Meoli
     */
    public class PartialOrderPlanner
    {
        /**
         * A causal link A --p--&gt; B: the action A achieves the precondition p
         * of the action B.
         */
        public class CausalLink
        {
            private readonly ActionSchema from;
            private readonly Literal precondition;
            private readonly ActionSchema to;

            public CausalLink(ActionSchema from, Literal precondition, ActionSchema to)
            {
                this.from = from;
                this.precondition = precondition;
                this.to = to;
            }

            public ActionSchema getFrom()
            {
                return from;
            }

            public Literal getPrecondition()
            {
                return precondition;
            }

            public ActionSchema getTo()
            {
                return to;
            }

            public override bool Equals(Object obj)
            {
                if (this == obj)
                {
                    return true;
                }
                if (obj == null || GetType() != obj.GetType())
                {
                    return false;
                }
                CausalLink other = (CausalLink)obj;
                return from.Equals(other.from) && precondition.Equals(other.precondition) && to.Equals(other.to);
            }

            public override int GetHashCode()
            {
                return unchecked(((17 * 37 + from.GetHashCode()) * 37 + precondition.GetHashCode()) * 37 + to.GetHashCode());
            }

            public override String ToString()
            {
                return from.getFullName() + " --" + precondition + "--> " + to.getFullName();
            }
        }

        private const int MAX_PLAN_ACTIONS = 12;
        private const int MAX_EXPANSIONS = 20000;

        private readonly PlanningProblem problem;
        private readonly ActionSchema start;
        private readonly ActionSchema finish;
        private readonly List<ActionSchema> expandedActions;

        private HashSet<ActionSchema> actions = new HashSet<ActionSchema>();
        private HashSet<(ActionSchema, ActionSchema)> constraints = new HashSet<(ActionSchema, ActionSchema)>();
        private List<CausalLink> causalLinks = new List<CausalLink>();
        private HashSet<(Literal, ActionSchema)> agenda = new HashSet<(Literal, ActionSchema)>();
        private int budget;

        public PartialOrderPlanner(PlanningProblem problem)
        {
            this.problem = problem;
            start = new ActionSchema("Start", null, new List<Literal>(),
                    problem.getClosedWorldLiterals(problem.getInitialState()));
            finish = new ActionSchema("Finish", null, problem.getGoal(), new List<Literal>());
            actions.Add(start);
            actions.Add(finish);
            constraints.Add((start, finish));
            foreach (Literal precondition in finish.getPrecondition())
            {
                agenda.Add((precondition, finish));
            }
            expandedActions = problem.getReachableActions();
        }

        public ActionSchema getStart()
        {
            return start;
        }

        public ActionSchema getFinish()
        {
            return finish;
        }

        public IReadOnlySet<ActionSchema> getActions()
        {
            return actions;
        }

        public IReadOnlySet<(ActionSchema, ActionSchema)> getConstraints()
        {
            return constraints;
        }

        public List<CausalLink> getCausalLinks()
        {
            return causalLinks;
        }

        /**
         * Finds the open precondition with the fewest achieving actions (a
         * most-constrained-variable heuristic), ties broken by name.
         *
         * @return the open precondition, the action that needs it and its
         *         achievers (in the plan or not), or null if some open
         *         precondition has no achiever, a dead end for the current
         *         plan.
         */
        public (Literal precondition, ActionSchema action, List<ActionSchema> achievers)? findOpenPrecondition()
        {
            List<ActionSchema> possibleActions = sorted(actions).Concat(expandedActions.Where(a => !actions.Contains(a))).ToList();
            List<(Literal, ActionSchema)> sortedAgenda = agenda
                    .OrderBy(e => e.Item1.ToString(), StringComparer.Ordinal)
                    .ThenBy(e => key(e.Item2), StringComparer.Ordinal).ToList();
            Dictionary<Literal, List<ActionSchema>> achievers = new Dictionary<Literal, List<ActionSchema>>();
            (Literal, ActionSchema)? chosen = null;
            foreach ((Literal precondition, ActionSchema act) in sortedAgenda)
            {
                if (achievers.ContainsKey(precondition))
                {
                    continue;
                }
                List<ActionSchema> list = possibleActions.Where(a => a.getEffect().Contains(precondition)).ToList();
                if (list.Count == 0)
                {
                    return null;
                }
                achievers[precondition] = list;
                if (chosen == null || list.Count < achievers[chosen.Value.Item1].Count)
                {
                    chosen = (precondition, act);
                }
            }
            if (chosen == null)
            {
                return null;
            }
            return (chosen.Value.Item1, chosen.Value.Item2, achievers[chosen.Value.Item1]);
        }

        /**
         * Runs the planner.
         *
         * @return true if a plan was found; it is then given by the actions,
         *         the constraints and the causal links of the planner.
         */
        public bool execute()
        {
            var pristine = snapshot();
            for (int limit = 1; limit <= MAX_PLAN_ACTIONS; limit++)
            {
                restore(pristine);
                budget = MAX_EXPANSIONS;
                if (search(limit))
                {
                    return true;
                }
            }
            restore(pristine);
            return false;
        }

        /**
         * @return the actions of the plan in levels: each level holds the
         *         actions (sorted by name) whose predecessors are all in the
         *         previous levels, from Start to Finish.
         */
        public List<List<ActionSchema>> toposort()
        {
            List<List<ActionSchema>> levels = new List<List<ActionSchema>>();
            HashSet<ActionSchema> placed = new HashSet<ActionSchema>();
            List<ActionSchema> remaining = sorted(actions);
            while (remaining.Count > 0)
            {
                List<ActionSchema> level = remaining
                        .Where(a => constraints.All(c => !c.Item2.Equals(a) || c.Item1.Equals(a) || placed.Contains(c.Item1)))
                        .ToList();
                if (level.Count == 0)
                {
                    throw new InvalidOperationException("The ordering constraints are cyclic");
                }
                levels.Add(level);
                placed.UnionWith(level);
                remaining = remaining.Where(a => !placed.Contains(a)).ToList();
            }
            return levels;
        }

        /**
         * @return a linearization of the plan, Start and Finish excluded.
         */
        public List<ActionSchema> getPlan()
        {
            return toposort().SelectMany(level => level).Where(a => !a.Equals(start) && !a.Equals(finish)).ToList();
        }

        /**
         * @return true if the directed graph with the given edges has a cycle.
         */
        public static bool cyclic<T>(IEnumerable<(T, T)> graph)
        {
            Dictionary<T, List<T>> successors = new Dictionary<T, List<T>>();
            foreach ((T from, T to) in graph)
            {
                if (!successors.TryGetValue(from, out List<T> list))
                {
                    list = new List<T>();
                    successors[from] = list;
                }
                list.Add(to);
            }
            HashSet<T> path = new HashSet<T>();
            HashSet<T> done = new HashSet<T>();
            foreach (T vertex in successors.Keys.ToList())
            {
                if (visit(vertex, successors, path, done))
                {
                    return true;
                }
            }
            return false;
        }

        /**
         * @return true if the effect negates the precondition.
         */
        public static bool isThreat(Literal precondition, Literal effect)
        {
            return effect.Equals(precondition.getComplementaryLiteral());
        }

        // PRIVATE

        private static bool visit<T>(T vertex, Dictionary<T, List<T>> successors, HashSet<T> path, HashSet<T> done)
        {
            if (done.Contains(vertex))
            {
                return false;
            }
            path.Add(vertex);
            foreach (T next in successors.GetValueOrDefault(vertex, new List<T>()))
            {
                if (path.Contains(next) || visit(next, successors, path, done))
                {
                    return true;
                }
            }
            path.Remove(vertex);
            done.Add(vertex);
            return false;
        }

        private static String key(ActionSchema action)
        {
            return action.getFullName() + " " + action;
        }

        private static List<ActionSchema> sorted(IEnumerable<ActionSchema> actions)
        {
            return actions.OrderBy(key, StringComparer.Ordinal).ToList();
        }

        // Adds the ordering if it is allowed (nothing before Start or after
        // Finish) and keeps the constraints acyclic.
        private HashSet<(ActionSchema, ActionSchema)> addConstraint((ActionSchema, ActionSchema) constraint,
                HashSet<(ActionSchema, ActionSchema)> current)
        {
            if (constraint.Item1.Equals(finish) || constraint.Item2.Equals(start))
            {
                return current;
            }
            HashSet<(ActionSchema, ActionSchema)> result = new HashSet<(ActionSchema, ActionSchema)>(current);
            result.Add(constraint);
            return cyclic(result) ? current : result;
        }

        // True if the constraints force target after source.
        private bool reachable(ActionSchema source, ActionSchema target)
        {
            Stack<ActionSchema> stack = new Stack<ActionSchema>();
            HashSet<ActionSchema> seen = new HashSet<ActionSchema>();
            stack.Push(source);
            while (stack.Count > 0)
            {
                ActionSchema node = stack.Pop();
                if (node.Equals(target))
                {
                    return true;
                }
                if (!seen.Add(node))
                {
                    continue;
                }
                foreach ((ActionSchema a, ActionSchema b) in constraints)
                {
                    if (a.Equals(node))
                    {
                        stack.Push(b);
                    }
                }
            }
            return false;
        }

        // A causal link threatened by an action not yet ordered before its
        // source or after its target, or null.
        private (ActionSchema, CausalLink)? openThreat()
        {
            List<ActionSchema> sortedActions = sorted(actions);
            foreach (CausalLink link in causalLinks)
            {
                foreach (ActionSchema action in sortedActions)
                {
                    if (action.Equals(link.getFrom()) || action.Equals(link.getTo()))
                    {
                        continue;
                    }
                    if (action.getEffect().Any(e => isThreat(link.getPrecondition(), e))
                            && !(reachable(action, link.getFrom()) || reachable(link.getTo(), action)))
                    {
                        return (action, link);
                    }
                }
            }
            return null;
        }

        private (HashSet<ActionSchema>, HashSet<(ActionSchema, ActionSchema)>, List<CausalLink>, HashSet<(Literal, ActionSchema)>) snapshot()
        {
            return (new HashSet<ActionSchema>(actions), new HashSet<(ActionSchema, ActionSchema)>(constraints),
                    new List<CausalLink>(causalLinks), new HashSet<(Literal, ActionSchema)>(agenda));
        }

        private void restore((HashSet<ActionSchema>, HashSet<(ActionSchema, ActionSchema)>, List<CausalLink>, HashSet<(Literal, ActionSchema)>) s)
        {
            actions = new HashSet<ActionSchema>(s.Item1);
            constraints = new HashSet<(ActionSchema, ActionSchema)>(s.Item2);
            causalLinks = new List<CausalLink>(s.Item3);
            agenda = new HashSet<(Literal, ActionSchema)>(s.Item4);
        }

        // Completes the partial plan, backtracking on failure, with at most
        // limit actions besides Start and Finish.
        private bool search(int limit)
        {
            if (budget <= 0)
            {
                return false;
            }
            budget--;

            // first, resolve a threat to a causal link, by demotion or promotion
            var threat = openThreat();
            if (threat != null)
            {
                ActionSchema action = threat.Value.Item1;
                CausalLink link = threat.Value.Item2;
                var saved = snapshot();
                foreach ((ActionSchema, ActionSchema) ordering in new[] { (action, link.getFrom()), (link.getTo(), action) })
                {
                    HashSet<(ActionSchema, ActionSchema)> newConstraints = addConstraint(ordering, constraints);
                    if (newConstraints.Contains(ordering))
                    {
                        constraints = newConstraints;
                        if (search(limit))
                        {
                            return true;
                        }
                    }
                    restore(saved);
                }
                return false;
            }

            // no threats: a plan without open preconditions is a solution
            if (agenda.Count == 0)
            {
                return true;
            }

            var open = findOpenPrecondition();
            if (open == null)
            {
                return false;
            }
            Literal g = open.Value.precondition;
            ActionSchema act1 = open.Value.action;
            int introduced = actions.Count - 2;
            var before = snapshot();
            List<ActionSchema> candidates = open.Value.achievers.Distinct()
                    .OrderBy(a => actions.Contains(a) ? 0 : 1)
                    .ThenBy(key, StringComparer.Ordinal).ToList();
            foreach (ActionSchema act0 in candidates)
            {
                // an action cannot achieve its own precondition (e.g.
                // Remove(Spare, Ground) of the spare tire problem, whose
                // effect At(Spare, Ground) is also its precondition)
                if (act0.Equals(act1))
                {
                    continue;
                }
                bool isNew = !actions.Contains(act0);
                if (isNew && introduced >= limit)
                {
                    continue;
                }
                agenda.Remove((g, act1));
                actions.Add(act0);
                constraints = addConstraint((start, act0), constraints);
                constraints = addConstraint((act0, act1), constraints);
                // the causal link requires act0 after Start and before act1
                if (reachable(act0, act1) && (act0.Equals(start) || reachable(start, act0)))
                {
                    CausalLink link = new CausalLink(act0, g, act1);
                    if (!causalLinks.Contains(link))
                    {
                        causalLinks.Add(link);
                    }
                    if (isNew)
                    {
                        foreach (Literal precondition in act0.getPrecondition())
                        {
                            agenda.Add((precondition, act0));
                        }
                    }
                    if (search(limit))
                    {
                        return true;
                    }
                }
                restore(before);
            }
            return false;
        }
    }
}
