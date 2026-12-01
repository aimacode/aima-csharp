using System.Collections.Generic;
using aima.core.probability.proposition;

namespace aima.core.probability
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2
     * (3rd Edition: page 487).<br>
     * <br>
     * A probability distribution over finite random variables, stored as a
     * vector of values with one entry for each assignment to the variables,
     * e.g. <b>P</b>(Weather) = &lt;0.6, 0.1, 0.29, 0.01&gt;. The assignments
     * are enumerated with the first variable varying slowest and the values of
     * each domain in their order, as in the tables of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface CategoricalDistribution
    {
        /**
         * @return the random variables of the distribution, in order.
         */
        IList<RandomVariable> getFor();

        /**
         * @return true if the distribution is over the variable.
         */
        bool contains(RandomVariable rv);

        /**
         * @param assignments
         *            one value for each variable of getFor(), in its order.
         * @return the value of the distribution for the assignment.
         */
        double getValue(params object[] assignments);

        /**
         * @param assignments
         *            one assignment for each variable of getFor(), in any
         *            order.
         * @return the value of the distribution for the assignment.
         */
        double getValue(params AssignmentProposition[] assignments);

        /**
         * @return the values of the distribution (not a copy).
         */
        double[] getValues();

        void setValue(int idx, double value);

        /**
         * @return the sum of the values of the distribution.
         */
        double getSum();

        /**
         * Normalize the distribution in place, so that its values sum to 1.
         *
         * @return this distribution.
         */
        CategoricalDistribution normalize();

        /**
         * @param assignments
         *            one value for each variable of getFor(), in its order.
         * @return the index of the assignment in getValues().
         */
        int getIndex(params object[] assignments);

        /**
         * @return the marginal distribution obtained by summing out the given
         *         variables.
         */
        CategoricalDistribution marginal(params RandomVariable[] vars);

        /**
         * @return the pointwise product of this distribution and the
         *         multiplier.
         */
        CategoricalDistribution multiplyBy(CategoricalDistribution multiplier);
    }
}
