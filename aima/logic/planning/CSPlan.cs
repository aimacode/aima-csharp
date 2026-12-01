using aima.core.logic.fol.kb.data;
using aima.core.search.csp;
using aima.core.search.csp.solver;
using CspVariable = aima.core.search.csp.Variable;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.4.3.<br>
     * <br>
     * Planning as a constraint satisfaction problem (CSPlan in aima-python). For a
     * plan of T actions, the CSP has a variable action_t for each step t from 0
     * to T - 1, whose values are the ground actions, and a variable F_t with
     * values 0 and 1 for each fluent F and step t from 0 to T. Unary constraints
     * fix the fluents at step 0 to the initial state (closed world) and those of
     * the goal at step T; for each ground action A, the precondition constraints
     * say that action_t = A implies the preconditions of A at step t, the effect
     * constraints that it implies its effects at step t + 1, and the frame
     * constraints that F_t = F_t+1 unless action_t is one of the actions which
     * have F or its negation among their effects. The CSP is built and solved for
     * T = 1, 2, ... up to the given solution length, and the first solution gives
     * the plan; a goal which holds in the initial state gives the empty plan (of
     * length T = 0) for any solution length, as SATPLAN does.<br>
     * <br>
     * The predicates which appear in no effect are static: the ground actions
     * whose static preconditions do not hold in the initial state are dropped, as
     * aima-python does with the domain of the actions, and the static literals
     * are left out of the CSP.
     *
     * @author Donato Meoli
     */
    public class CSPlan
    {
        /** Solves the CSPs with arc consistency and domain splitting by search (ac_search_solver with sat_up). */
        public static List<ActionSchema> csPlan(PlanningProblem problem, int solutionLength)
        {
            return csPlan(problem, solutionLength,
                csp => ACSearchSolver<CspVariable, int>.acSearchSolver(csp, GacHeuristics.satUp<CspVariable, int>()));
        }

        /**
         * Returns a plan of at most solutionLength actions, the shortest one found
         * by the CSP solver, or null if there is none.
         */
        public static List<ActionSchema> csPlan(PlanningProblem problem, int solutionLength,
            Func<CSP<CspVariable, int>, Assignment<CspVariable, int>> cspSolver)
        {
            HashSet<String> fluentPredicates = new HashSet<String>();
            foreach (ActionSchema schema in problem.getActionSchemas())
            {
                foreach (Literal effect in schema.getEffect())
                {
                    fluentPredicates.Add(effect.getAtomicSentence().getSymbolicName());
                }
            }
            Func<Literal, bool> isFluent = literal => fluentPredicates.Contains(literal.getAtomicSentence().getSymbolicName());
            State initialState = problem.getInitialState();
            if (!initialState.satisfies(problem.getGoal().Where(l => !isFluent(l)).ToList()))
            {
                return null;
            }
            // the plan of length 0 comes first, as in SATPLAN (for t = 0 to T_max)
            if (initialState.satisfies(problem.getGoal()))
            {
                return new List<ActionSchema>();
            }
            List<ActionSchema> actions = problem.getPropositionalisedActions()
                .Where(a => initialState.satisfies(a.getPrecondition().Where(l => !isFluent(l)).ToList()))
                .ToList();
            // the fluents, as positive literals, in the order in which they are met
            List<Literal> atoms = new List<Literal>();
            HashSet<Literal> seen = new HashSet<Literal>();
            IEnumerable<Literal> literals = initialState.getFluents().Concat(problem.getGoal())
                .Concat(actions.SelectMany(a => a.getPrecondition().Concat(a.getEffect())));
            foreach (Literal literal in literals)
            {
                if (isFluent(literal) && seen.Add(atom(literal)))
                {
                    atoms.Add(atom(literal));
                }
            }
            HashSet<Literal> initialFluents = new HashSet<Literal>(initialState.getFluents());
            for (int horizon = 0; horizon < solutionLength; horizon++)
            {
                NaryCSP<int> csp = new NaryCSP<int>();
                for (int stage = 0; stage <= horizon; stage++)
                {
                    csp.addVariable(actionVar(stage), new Domain<int>(Enumerable.Range(0, actions.Count).ToList()));
                }
                foreach (Literal fluent in atoms)
                {
                    for (int stage = 0; stage <= horizon + 1; stage++)
                    {
                        csp.addVariable(fluentVar(fluent, stage), new Domain<int>(0, 1));
                    }
                }
                // initial state constraints
                foreach (Literal fluent in atoms)
                {
                    csp.addConstraint(new NaryConstraint<CspVariable, int>(new List<CspVariable> { fluentVar(fluent, 0) },
                        NaryConstraints.equalTo(initialFluents.Contains(fluent) ? 1 : 0), "initial"));
                }
                // goal state constraints
                foreach (Literal literal in problem.getGoal().Where(isFluent))
                {
                    csp.addConstraint(new NaryConstraint<CspVariable, int>(
                        new List<CspVariable> { fluentVar(atom(literal), horizon + 1) },
                        NaryConstraints.equalTo(literal.isPositiveLiteral() ? 1 : 0), "goal"));
                }
                for (int k = 0; k < actions.Count; k++)
                {
                    int action = k;
                    for (int stage = 0; stage <= horizon; stage++)
                    {
                        // precondition constraints: action_t = A implies the preconditions at t
                        foreach (Literal literal in actions[action].getPrecondition().Where(isFluent))
                        {
                            csp.addConstraint(ifThen(fluentVar(atom(literal), stage), actionVar(stage), action,
                                literal.isPositiveLiteral() ? 1 : 0, "precondition"));
                        }
                        // effect constraints: action_t = A implies the effects at t + 1
                        foreach (Literal literal in actions[action].getEffect())
                        {
                            csp.addConstraint(ifThen(fluentVar(atom(literal), stage + 1), actionVar(stage), action,
                                literal.isPositiveLiteral() ? 1 : 0, "effect"));
                        }
                    }
                }
                // frame constraints: F_t = F_t+1 unless action_t has F or its negation among its effects
                foreach (Literal fluent in atoms)
                {
                    HashSet<int> affecting = new HashSet<int>();
                    for (int k = 0; k < actions.Count; k++)
                    {
                        if (actions[k].getEffect().Any(effect => atom(effect).Equals(fluent)))
                        {
                            affecting.Add(k);
                        }
                    }
                    for (int stage = 0; stage <= horizon; stage++)
                    {
                        csp.addConstraint(new NaryConstraint<CspVariable, int>(
                            new List<CspVariable> { fluentVar(fluent, stage), actionVar(stage), fluentVar(fluent, stage + 1) },
                            v => affecting.Contains(v[1]) || v[0] == v[2], "frame"));
                    }
                }
                Assignment<CspVariable, int> solution = cspSolver(csp);
                if (solution != null)
                {
                    List<ActionSchema> plan = new List<ActionSchema>();
                    for (int stage = 0; stage <= horizon; stage++)
                    {
                        plan.Add(actions[solution.getValue(actionVar(stage))]);
                    }
                    return plan;
                }
            }
            return null;
        }

        // the constraint: if the action variable is the action, the fluent has the value
        private static NaryConstraint<CspVariable, int> ifThen(CspVariable fluent, CspVariable actionVariable, int action,
            int value, String name)
        {
            return new NaryConstraint<CspVariable, int>(new List<CspVariable> { fluent, actionVariable },
                v => v[1] != action || v[0] == value, name);
        }

        private static Literal atom(Literal literal)
        {
            return literal.isPositiveLiteral() ? literal : literal.getComplementaryLiteral();
        }

        private static CspVariable actionVar(int stage)
        {
            return new CspVariable("action_" + stage);
        }

        private static CspVariable fluentVar(Literal fluent, int stage)
        {
            return new CspVariable(fluent + "_" + stage);
        }
    }
}
