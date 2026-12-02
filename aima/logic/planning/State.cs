using aima.core.logic.fol.kb.data;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 367.<br>
     * <br>
     * Each state is represented as a conjunction of fluents that are ground,
     * functionless atoms. For example, Poor &and; Unknown might represent the
     * state of a hapless agent, and a state in a package delivery problem might
     * be At(Truck1, Melbourne) &and; At(Truck2, Sydney). The fluents are kept
     * sorted, so that equal states have equal lists of fluents.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     * @author Ruediger Lunde
     */
    public class State
    {
        private readonly List<Literal> fluents;

        public State(List<Literal> fluents)
        {
            this.fluents = fluents.Distinct().OrderBy(l => l.ToString(), StringComparer.Ordinal).ToList();
        }

        public State(String fluents) : this(Utils.parse(fluents))
        {

        }

        /**
         * Returns the state obtained by the application of an applicable action
         * to the current state.<br>
         * <br>
         * The result of executing action a in state s is defined as a state s'
         * which is represented by the set of fluents formed by starting with s,
         * removing the fluents that appear as negative literals in the action's
         * effects (what we call the delete list or DEL(a)), and adding the
         * fluents that are positive literals in the action's effects (what we
         * call the add list or ADD(a)):<br>
         * RESULT(s, a) = (s - DEL(a)) &cup; ADD(a).
         *
         * @param action
         *            The applicable action.
         * @return The new state; RESULT(s, a) is defined only for an action
         *         applicable in s (section 11.1), so an action whose
         *         preconditions do not hold raises an ArgumentException.
         */
        public State result(ActionSchema action)
        {
            if (!isApplicable(action))
            {
                throw new ArgumentException("The action " + action.getFullName() + " is not applicable in " + this);
            }
            List<Literal> result = new List<Literal>(fluents);
            foreach (Literal literal in action.getEffect())
            {
                if (literal.isNegativeLiteral())
                {
                    result.Remove(literal.getComplementaryLiteral());
                }
                else if (!result.Contains(literal))
                {
                    result.Add(literal);
                }
            }
            return new State(result);
        }

        /**
         * Returns the state obtained by the application of a list of applicable
         * actions to the current state. This method does not change the
         * original state and in fact returns a new state representing the
         * changed state.
         */
        public State result(List<ActionSchema> actions)
        {
            State state = this;
            foreach (ActionSchema action in actions)
            {
                state = state.result(action);
            }
            return state;
        }

        /**
         * Checks if the action is applicable in a state.<br>
         * <br>
         * We say that action a is applicable in state s if the preconditions
         * are satisfied by s.
         *
         * @param action
         *            an action
         * @return a boolean stating if the action is applicable.
         */
        public bool isApplicable(ActionSchema action)
        {
            return satisfies(action.getPrecondition());
        }

        /**
         * @return true if the state satisfies the conjunction of literals, i.e.
         *         it contains the fluents of the positive literals and not those
         *         of the negative ones.
         */
        public bool satisfies(List<Literal> literals)
        {
            foreach (Literal literal in literals)
            {
                if (literal.isPositiveLiteral()
                        ? !fluents.Contains(literal)
                        : fluents.Contains(literal.getComplementaryLiteral()))
                {
                    return false;
                }
            }
            return true;
        }

        public List<Literal> getFluents()
        {
            return fluents;
        }

        public override bool Equals(Object obj)
        {
            if (obj == null || GetType() != obj.GetType())
            {
                return false;
            }
            return fluents.SequenceEqual(((State)obj).getFluents());
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            foreach (Literal fluent in fluents)
            {
                hashCode = unchecked(37 * hashCode + fluent.GetHashCode());
            }
            return hashCode;
        }

        public override String ToString()
        {
            return String.Join("^", fluents);
        }
    }
}
