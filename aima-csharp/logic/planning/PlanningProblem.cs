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
     * @author samagra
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

        // PRIVATE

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
