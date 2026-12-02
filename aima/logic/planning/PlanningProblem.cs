using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;
using aima.core.util;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 383.<br>
     * <br>
     * A set of action schemas serves as a definition of a planning domain. A
     * specific problem within the domain is defined with the addition of an
     * initial state and a goal. The initial state is a conjunction of ground
     * atoms. The goal is just like a precondition: a conjunction of literals
     * (positive or negative) that may contain variables, such as At(p, SFO)
     * &and; Plane(p). Any variables are treated as existentially quantified, so
     * this goal is to have any plane at SFO. The problem is solved when we can
     * find a sequence of actions that end in a state s that entails the goal.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     * @author Ruediger Lunde
     */
    public class PlanningProblem
    {
        private readonly State initialState;
        private readonly LinkedHashSet<ActionSchema> actionSchemas;
        private readonly List<Literal> goal;

        private List<ActionSchema> propositionalisedActionSchemas;

        public PlanningProblem(State initialState, List<Literal> goal, IEnumerable<ActionSchema> actionSchemas)
        {
            this.initialState = initialState;
            this.actionSchemas = new LinkedHashSet<ActionSchema>(actionSchemas);
            this.goal = goal;
        }

        public PlanningProblem(State initialState, List<Literal> goal, params ActionSchema[] actions)
            : this(initialState, goal, (IEnumerable<ActionSchema>)actions)
        {

        }

        public State getInitialState()
        {
            return initialState;
        }

        public IReadOnlySet<ActionSchema> getActionSchemas()
        {
            return actionSchemas;
        }

        public List<Literal> getGoal()
        {
            return goal;
        }

        /**
         * @return Constants for a particular problem domain.
         */
        public List<Constant> getProblemConstants()
        {
            List<Constant> constants = new List<Constant>();
            addConstants(constants, getInitialState().getFluents());
            addConstants(constants, getGoal());
            foreach (ActionSchema actionSchema in getActionSchemas())
            {
                foreach (Constant constant in actionSchema.getConstants())
                {
                    if (!constants.Contains(constant))
                    {
                        constants.Add(constant);
                    }
                }
            }
            return constants;
        }

        /**
         * Note: Here, all variables are replaced by different constants. It is
         * assumed that preconditions contain x != y literals for every pair of
         * variables.
         *
         * @return Propositionalises all the actionschemas to return a set of
         *         possible ground actions
         */
        public List<ActionSchema> getPropositionalisedActions()
        {
            if (propositionalisedActionSchemas == null)
            {
                List<Constant> problemConstants = getProblemConstants();
                propositionalisedActionSchemas = new List<ActionSchema>();
                foreach (ActionSchema actionSchema in getActionSchemas())
                {
                    int numberOfVars = actionSchema.getVariables().Count;
                    foreach (List<Constant> constants in PermutationGenerator.generatePermutations(problemConstants, numberOfVars))
                    {
                        propositionalisedActionSchemas.Add(actionSchema.getActionBySubstitution(constants));
                    }
                }
            }
            return propositionalisedActionSchemas;
        }

        /**
         * Returns the ground actions that are reachable in the relaxed problem
         * that ignores the delete lists and the negative preconditions, i.e.
         * those whose positive preconditions can all become true from the
         * initial state. The others can never be applied, so the planners of
         * chapter 10 (4th Edition: chapter 11) consider only these, as
         * aima-python's expand_actions does with the domain of the actions.
         *
         * @return the reachable ground actions, in the order of
         *         {@link #getPropositionalisedActions()}.
         */
        public List<ActionSchema> getReachableActions()
        {
            if (reachableActions == null)
            {
                HashSet<Literal> reached = new HashSet<Literal>(initialState.getFluents().Where(l => l.isPositiveLiteral()));
                List<ActionSchema> candidates = getPropositionalisedActions();
                bool[] added = new bool[candidates.Count];
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (!added[i] && candidates[i].getPrecondition()
                                .Where(l => l.isPositiveLiteral()).All(reached.Contains))
                        {
                            added[i] = true;
                            changed = true;
                            reached.UnionWith(candidates[i].getEffectsPositiveLiterals());
                        }
                    }
                }
                reachableActions = new List<ActionSchema>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (added[i])
                    {
                        reachableActions.Add(candidates[i]);
                    }
                }
            }
            return reachableActions;
        }

        /**
         * Returns the ground atoms (as positive literals) of the problem: those
         * of the initial state, of the goal and of the preconditions and
         * effects of the reachable ground actions.
         *
         * @return the atoms, sorted by their names.
         */
        public List<Literal> getAtoms()
        {
            if (atoms == null)
            {
                HashSet<Literal> result = new HashSet<Literal>();
                IEnumerable<Literal> literals = initialState.getFluents().Concat(goal);
                foreach (ActionSchema action in getReachableActions())
                {
                    literals = literals.Concat(action.getPrecondition()).Concat(action.getEffect());
                }
                foreach (Literal literal in literals)
                {
                    result.Add(literal.isPositiveLiteral() ? literal : literal.getComplementaryLiteral());
                }
                atoms = result.OrderBy(l => l.ToString(), StringComparer.Ordinal).ToList();
            }
            return atoms;
        }

        /**
         * Returns the literals that hold in a state under the closed-world
         * assumption: its fluents, and the negation of every atom of the
         * problem that is not one of them.
         *
         * @param state
         *            a state of the problem.
         * @return the positive and negative literals true in the state.
         */
        public List<Literal> getClosedWorldLiterals(State state)
        {
            HashSet<Literal> fluents = new HashSet<Literal>(state.getFluents());
            List<Literal> result = new List<Literal>(state.getFluents());
            foreach (Literal atom in getAtoms())
            {
                if (!fluents.Contains(atom))
                {
                    result.Add(atom.getComplementaryLiteral());
                }
            }
            return result;
        }

        // PRIVATE

        private List<ActionSchema> reachableActions;
        private List<Literal> atoms;

        private static void addConstants(List<Constant> constants, List<Literal> literals)
        {
            foreach (Literal literal in literals)
            {
                foreach (Term term in literal.getAtomicSentence().getArgs())
                {
                    if (term is Constant && !constants.Contains((Constant)term))
                    {
                        constants.Add((Constant)term);
                    }
                }
            }
        }
    }
}
