using System;
using System.Collections.Generic;

namespace aima.core.probability.proposition
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2
     * (3rd Edition: page 486).<br>
     * <br>
     * The proposition that a random variable has a given value, e.g.
     * <i>Weather = snow</i>; observed evidence is a list of them.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class AssignmentProposition
    {
        private readonly RandomVariable termVariable;
        private object value;

        public AssignmentProposition(RandomVariable forVariable, object value)
        {
            if (null == forVariable)
            {
                throw new ArgumentException("The random variable of the assignment must be specified.");
            }
            this.termVariable = forVariable;
            setValue(value);
        }

        public RandomVariable getTermVariable()
        {
            return termVariable;
        }

        public object getValue()
        {
            return value;
        }

        public void setValue(object value)
        {
            if (null == value)
            {
                throw new ArgumentException("The value for the random variable must be specified.");
            }
            this.value = value;
        }

        /**
         * @return true if the variable has the value of this proposition in the
         *         possible world.
         */
        public bool holds(Dictionary<RandomVariable, object> possibleWorld)
        {
            return value.Equals(possibleWorld.GetValueOrDefault(termVariable));
        }

        public override string ToString()
        {
            return termVariable.getName() + " = " + value;
        }
    }
}
