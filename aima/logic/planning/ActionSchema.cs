using System.Text;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 367.<br>
     * <br>
     * Actions are described by a set of action schemas that implicitly define
     * the ACTIONS(s) and RESULT(s, a) functions needed to do a problem-solving
     * search.<br>
     * <br>
     * The schema consists of the action name, a list of all the variables used
     * in the schema, a precondition and an effect. A ground action schema is
     * also an action of the agent framework, so that the state-space planners
     * of section 10.2 (4th Edition: section 11.2) can search with it.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     * @author Ruediger Lunde
     */
    public class ActionSchema : aima.core.agent.Action
    {
        /**
         * Name for persistence actions.
         */
        public const String NO_OP = "No-op";

        private readonly String name; // action name
        private readonly List<Term> variables; // list of variables
        private readonly List<Literal> precondition; // PRECONDITION: treated as a conjunction of fluents
        private readonly List<Literal> effect; // EFFECT: treated as a conjunction of fluents
        private readonly List<Literal> effectsPositiveLiterals = new List<Literal>();
        private readonly List<Literal> effectsNegativeLiterals = new List<Literal>();

        public ActionSchema(String name, List<Term> variables, List<Literal> precondition, List<Literal> effect)
        {
            this.name = name;
            this.variables = variables ?? new List<Term>();
            this.precondition = precondition;
            this.effect = effect;
            this.sortEffects();
        }

        public ActionSchema(String name, List<Term> variables, String precondition, String effect)
            : this(name, variables, Utils.parse(precondition), Utils.parse(effect))
        {

        }

        public String getName()
        {
            return name;
        }

        public String getFullName()
        {
            StringBuilder result = new StringBuilder(name);
            result.Append("(");
            String sep = "";
            foreach (Term v in variables)
            {
                result.Append(sep).Append(v);
                sep = ", ";
            }
            result.Append(")");
            return result.ToString();
        }

        /**
         * @return true for the persistence actions of the planning graph.
         */
        public bool isNoOp()
        {
            return NO_OP.Equals(name);
        }

        public List<Term> getVariables()
        {
            return variables;
        }

        public List<Literal> getPrecondition()
        {
            return precondition;
        }

        public List<Literal> getEffect()
        {
            return effect;
        }

        public List<Literal> getEffectsPositiveLiterals()
        {
            return effectsPositiveLiterals;
        }

        public List<Literal> getEffectsNegativeLiterals()
        {
            return effectsNegativeLiterals;
        }

        public override String ToString()
        {
            StringBuilder result = new StringBuilder();
            result.Append("Action ").Append(this.getFullName()).Append("\n\tPRECOND: ");
            String and = "";
            foreach (Literal pre in precondition)
            {
                result.Append(and).Append(pre);
                and = "^";
            }
            result.Append("\n\tEFFECT: ");
            and = "";
            foreach (Literal eff in effect)
            {
                result.Append(and).Append(eff);
                and = "^";
            }
            return result.ToString();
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
            ActionSchema other = (ActionSchema)obj;
            return this.getName().Equals(other.getName())
                    && sameElements(this.getPrecondition(), other.getPrecondition())
                    && sameElements(this.getEffect(), other.getEffect());
        }

        public override int GetHashCode()
        {
            // Note: unlike the conjunctions, which are compared as sets, the
            // name is part of the hash code, as of the equality.
            int hashCode = 17 * name.GetHashCode();
            foreach (Literal literal in precondition.Distinct())
            {
                hashCode = unchecked(hashCode + 37 * literal.GetHashCode());
            }
            foreach (Literal literal in effect.Distinct())
            {
                hashCode = unchecked(hashCode + 41 * literal.GetHashCode());
            }
            return hashCode;
        }

        /**
         * This function generates ground actions from a given actionschema.
         *
         * @param constants
         *            The list of constants from which to generate ground
         *            actions, one for each variable of the schema.
         * @return A ground action.
         */
        public ActionSchema getActionBySubstitution(List<Constant> constants)
        {
            List<Literal> newPrecondition = new List<Literal>();
            List<Literal> newEffect = new List<Literal>();
            foreach (Literal pre in precondition)
            {
                newPrecondition.Add(substitute(pre, constants));
            }
            foreach (Literal eff in effect)
            {
                newEffect.Add(substitute(eff, constants));
            }
            return new ActionSchema(this.getName(), new List<Term>(constants), newPrecondition, newEffect);
        }

        /**
         * To extract constants from an action.
         *
         * @return A list of constants from the acton.
         */
        public List<Constant> getConstants()
        {
            List<Constant> constants = new List<Constant>();
            foreach (Constant constant in extractConstant(precondition))
            {
                if (!constants.Contains(constant))
                {
                    constants.Add(constant);
                }
            }
            foreach (Constant constant in extractConstant(effect))
            {
                if (!constants.Contains(constant))
                {
                    constants.Add(constant);
                }
            }
            return constants;
        }

        public List<Constant> extractConstant(List<Literal> list)
        {
            List<Constant> result = new List<Constant>();
            foreach (Literal literal in list)
            {
                foreach (Term term in literal.getAtomicSentence().getArgs())
                {
                    if (term is Constant)
                    {
                        result.Add((Constant)term);
                    }
                }
            }
            return result;
        }

        // PRIVATE

        private void sortEffects()
        {
            foreach (Literal eff in effect)
            {
                if (eff.isNegativeLiteral())
                {
                    effectsNegativeLiterals.Add(eff);
                }
                else
                {
                    effectsPositiveLiterals.Add(eff);
                }
            }
        }

        private Literal substitute(Literal literal, List<Constant> constants)
        {
            List<Term> newTerms = new List<Term>();
            foreach (Term variable in literal.getAtomicSentence().getArgs())
            {
                if (variable is Variable)
                {
                    newTerms.Add(constants[variables.LastIndexOf(variable)]);
                }
                else
                {
                    newTerms.Add(variable);
                }
            }
            return new Literal(new Predicate(literal.getAtomicSentence().getSymbolicName(), newTerms),
                    literal.isNegativeLiteral());
        }

        // The two lists contain the same literals, as in a set.
        private static bool sameElements(List<Literal> l1, List<Literal> l2)
        {
            return l1.All(l2.Contains) && l2.All(l1.Contains);
        }
    }
}
