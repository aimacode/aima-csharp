using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.uninformed;

namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.2.2.<br>
     * <br>
     * The search problem of arc consistency with domain splitting, after Poole and
     * Mackworth, Artificial Intelligence: Foundations of Computational Agents,
     * chapter 4, as in aima-python's csp.py (ACSearchSolver and
     * ac_search_solver). A state maps the variables to their domains, made
     * generalized arc consistent by {@link ACSolver}; its successors split the
     * first domain with more than one value in two halves, keeping each half which
     * stays consistent after GAC; a goal leaves a single value in each domain.
     * {@link #acSearchSolver} solves the problem by depth-first tree search.
     *
     * @author Donato Meoli
     */
    public class ACSearchSolver<VAR, VAL> : Problem where VAR : Variable
    {
        private readonly CSP<VAR, VAL> csp;
        private readonly ACSolver<VAR, VAL> cons;

        public ACSearchSolver(CSP<VAR, VAL> csp) : this(csp, GacHeuristics.satUp<VAR, VAL>())
        {

        }

        public ACSearchSolver(CSP<VAR, VAL> csp, GacHeuristic<VAR, VAL> heuristic)
        {
            this.csp = csp;
            cons = new ACSolver<VAR, VAL>(heuristic);
            if (!cons.gac(csp, null, null, out Dictionary<VAR, Domain<VAL>> domains, out int checks))
            {
                throw new ArgumentException("CSP is inconsistent");
            }
            initialState = domains;
            actionsFunction = new SplitActionsFunction(this);
            resultFunction = new SplitResultFunction();
            goalTest = new SingletonDomainsGoalTest();
            stepCostFunction = new DefaultStepCostFunction();
        }

        /**
         * Solves the CSP by depth-first tree search of the problem, or returns null
         * if it has no solution (ac_search_solver).
         */
        public static Assignment<VAR, VAL> acSearchSolver(CSP<VAR, VAL> csp, GacHeuristic<VAR, VAL> heuristic)
        {
            ACSearchSolver<VAR, VAL> problem;
            try
            {
                problem = new ACSearchSolver<VAR, VAL>(csp, heuristic);
            }
            catch (ArgumentException)
            {
                return null;
            }
            List<aima.core.agent.Action> actions = new DepthFirstSearch(new TreeSearch()).search(problem);
            if (SearchUtils.isFailure(actions))
            {
                return null;
            }
            Dictionary<VAR, Domain<VAL>> solution = actions[actions.Count - 1] is SplitAction split
                ? split.getDomains()
                : (Dictionary<VAR, Domain<VAL>>)problem.getInitialState();
            Assignment<VAR, VAL> result = new Assignment<VAR, VAL>();
            foreach (VAR var in csp.getVariables())
            {
                result.add(var, solution[var].get(0));
            }
            return result;
        }

        public static Assignment<VAR, VAL> acSearchSolver(CSP<VAR, VAL> csp)
        {
            return acSearchSolver(csp, GacHeuristics.satUp<VAR, VAL>());
        }

        /** Returns the successor states of the domains, obtained by splitting a domain and enforcing GAC. */
        public List<Dictionary<VAR, Domain<VAL>>> successors(Dictionary<VAR, Domain<VAL>> domains)
        {
            List<Dictionary<VAR, Domain<VAL>>> result = new List<Dictionary<VAR, Domain<VAL>>>();
            VAR splitVar = csp.getVariables().FirstOrDefault(v => domains[v].size() > 1);
            if (splitVar != null)
            {
                (Domain<VAL> dom1, Domain<VAL> dom2) = ACSolver<VAR, VAL>.partitionDomain(domains[splitVar]);
                List<(VAR variable, Constraint<VAR, VAL> constraint)> toDo = cons.newToDo(csp, splitVar, null);
                foreach (Domain<VAL> dom in new List<Domain<VAL>> { dom1, dom2 })
                {
                    Dictionary<VAR, Domain<VAL>> newDomains = new Dictionary<VAR, Domain<VAL>>(domains);
                    newDomains[splitVar] = dom;
                    if (cons.gac(csp, newDomains, toDo, out Dictionary<VAR, Domain<VAL>> consDomains, out int checks))
                    {
                        result.Add(consDomains);
                    }
                }
            }
            return result;
        }

        // the action which leads to the given reduced domains
        private class SplitAction : aima.core.agent.Action
        {
            private readonly Dictionary<VAR, Domain<VAL>> domains;

            public SplitAction(Dictionary<VAR, Domain<VAL>> domains)
            {
                this.domains = domains;
            }

            public Dictionary<VAR, Domain<VAL>> getDomains()
            {
                return domains;
            }

            public bool isNoOp()
            {
                return false;
            }

            public override String ToString()
            {
                return "{" + String.Join(", ", domains.Select(e => e.Key + "=" + e.Value)) + "}";
            }
        }

        private class SplitActionsFunction : ActionsFunction
        {
            private readonly ACSearchSolver<VAR, VAL> problem;

            public SplitActionsFunction(ACSearchSolver<VAR, VAL> problem)
            {
                this.problem = problem;
            }

            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                HashSet<aima.core.agent.Action> result = new HashSet<aima.core.agent.Action>();
                foreach (Dictionary<VAR, Domain<VAL>> domains in problem.successors((Dictionary<VAR, Domain<VAL>>)s))
                {
                    result.Add(new SplitAction(domains));
                }
                return result;
            }
        }

        private class SplitResultFunction : ResultFunction
        {
            public Object result(Object s, aima.core.agent.Action a)
            {
                return ((SplitAction)a).getDomains();
            }
        }

        private class SingletonDomainsGoalTest : GoalTest
        {
            public bool isGoalState(Object state)
            {
                return ((Dictionary<VAR, Domain<VAL>>)state).Values.All(domain => domain.size() == 1);
            }
        }
    }
}
