using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;
using PLiteral = aima.core.logic.propositional.kb.data.Literal;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.4.1,
     * page 387 (4th Edition: section 11.2.3), with the SATPLAN algorithm of
     * Figure 7.22.<br>
     * <br>
     * Planning as Boolean satisfiability: the planning problem is translated
     * into a CNF sentence, for t = 0, 1, ..., T<sub>max</sub>, whose models are
     * the plans of length t, and a SAT solver looks for one. As in the SATPlan
     * of aima-python, the translation is over the states reachable from the
     * initial state: a symbol S<sub>i,k</sub> says that the state is the i-th
     * one at time k and a symbol T<sub>j,k</sub> that the j-th transition is
     * taken at time k. The sentence asserts the initial state at time 0, a
     * state satisfying the goal at time t, that a transition at time k
     * implies its source state at time k and its target state at time k + 1,
     * that there is exactly one state at each time and exactly one transition
     * at each time step before t. A state is considered at time k only if it
     * is reachable in at most k steps.<br>
     * <br>
     * The SAT solver is a parameter (DPLL by default), as SAT_solver is in
     * aima-python.
     *
     * @author Donato Meoli
     */
    public class SATPlanner
    {
        private readonly SATSolver satSolver;

        public SATPlanner() : this(new DPLL())
        {

        }

        public SATPlanner(SATSolver satSolver)
        {
            this.satSolver = satSolver;
        }

        /**
         * Looks for a plan of at most tMax steps.
         *
         * @param problem
         *            the planning problem.
         * @param tMax
         *            the maximum length of the plan.
         * @return the ground actions of a shortest plan, or null if there is
         *         no plan of at most tMax steps.
         */
        public List<ActionSchema> plan(PlanningProblem problem, int tMax)
        {
            // the states reachable in at most tMax steps, with their depth, and
            // the transitions between them
            List<State> states = new List<State> { problem.getInitialState() };
            Dictionary<State, int> index = new Dictionary<State, int> { { problem.getInitialState(), 0 } };
            List<int> depth = new List<int> { 0 };
            List<Transition> transitions = new List<Transition>();
            for (int i = 0; i < states.Count; i++)
            {
                if (depth[i] >= tMax)
                {
                    continue;
                }
                foreach (ActionSchema action in problem.getReachableActions())
                {
                    if (states[i].isApplicable(action))
                    {
                        State next = states[i].result(action);
                        if (!index.TryGetValue(next, out int j))
                        {
                            j = states.Count;
                            index[next] = j;
                            states.Add(next);
                            depth.Add(depth[i] + 1);
                        }
                        transitions.Add(new Transition(i, action, j));
                    }
                }
            }

            for (int t = 0; t <= tMax; t++)
            {
                LinkedHashSet<Clause> cnf = translateToSAT(problem, states, depth, transitions, t);
                if (cnf == null)
                {
                    continue;
                }
                Model model = satSolver.solve(cnf);
                if (model != null)
                {
                    return extractSolution(model, transitions, t);
                }
            }
            return null;
        }

        // PRIVATE

        private class Transition
        {
            public readonly int from;
            public readonly ActionSchema action;
            public readonly int to;

            public Transition(int from, ActionSchema action, int to)
            {
                this.from = from;
                this.action = action;
                this.to = to;
            }
        }

        private static PropositionSymbol stateSymbol(int i, int k)
        {
            return new PropositionSymbol("S_" + i + "_" + k);
        }

        private static PropositionSymbol transitionSymbol(int j, int k)
        {
            return new PropositionSymbol("T_" + j + "_" + k);
        }

        // Returns null if no goal state is reachable in t steps.
        private static LinkedHashSet<Clause> translateToSAT(PlanningProblem problem, List<State> states,
                List<int> depth, List<Transition> transitions, int t)
        {
            LinkedHashSet<Clause> clauses = new LinkedHashSet<Clause>();
            // initial state axiom
            clauses.Add(new Clause(new PLiteral(stateSymbol(0, 0))));
            // goal state axiom
            List<PLiteral> goalStates = new List<PLiteral>();
            for (int i = 0; i < states.Count; i++)
            {
                if (depth[i] <= t && states[i].satisfies(problem.getGoal()))
                {
                    goalStates.Add(new PLiteral(stateSymbol(i, t)));
                }
            }
            if (goalStates.Count == 0)
            {
                return null;
            }
            clauses.Add(new Clause(goalStates));
            // a transition at time k goes from its source state at time k to
            // its target state at time k + 1
            for (int k = 0; k < t; k++)
            {
                List<int> transitionsAtK = new List<int>();
                for (int j = 0; j < transitions.Count; j++)
                {
                    Transition tr = transitions[j];
                    if (depth[tr.from] <= k)
                    {
                        transitionsAtK.Add(j);
                        PropositionSymbol symbol = transitionSymbol(j, k);
                        clauses.Add(new Clause(new PLiteral(symbol, false), new PLiteral(stateSymbol(tr.from, k))));
                        clauses.Add(new Clause(new PLiteral(symbol, false), new PLiteral(stateSymbol(tr.to, k + 1))));
                    }
                }
                // exactly one transition at each time step
                addExactlyOne(clauses, transitionsAtK.Select(j => transitionSymbol(j, k)).ToList());
            }
            // exactly one state at each time
            for (int k = 0; k <= t; k++)
            {
                List<PropositionSymbol> statesAtK = new List<PropositionSymbol>();
                for (int i = 0; i < states.Count; i++)
                {
                    if (depth[i] <= k)
                    {
                        statesAtK.Add(stateSymbol(i, k));
                    }
                }
                addExactlyOne(clauses, statesAtK);
            }
            return clauses;
        }

        private static void addExactlyOne(LinkedHashSet<Clause> clauses, List<PropositionSymbol> symbols)
        {
            clauses.Add(new Clause(symbols.Select(s => new PLiteral(s))));
            for (int i = 0; i < symbols.Count; i++)
            {
                for (int j = i + 1; j < symbols.Count; j++)
                {
                    clauses.Add(new Clause(new PLiteral(symbols[i], false), new PLiteral(symbols[j], false)));
                }
            }
        }

        private static List<ActionSchema> extractSolution(Model model, List<Transition> transitions, int t)
        {
            List<ActionSchema> plan = new List<ActionSchema>();
            for (int k = 0; k < t; k++)
            {
                for (int j = 0; j < transitions.Count; j++)
                {
                    if (model.isTrue(transitionSymbol(j, k)))
                    {
                        plan.Add(transitions[j].action);
                        break;
                    }
                }
            }
            return plan;
        }
    }
}
