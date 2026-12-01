using System.Collections.Generic;
using aima.core.probability.proposition;

namespace aima.core.probability.bayes
{
    /**
     * A conditional probability distribution P(X<sub>i</sub> |
     * Parents(X<sub>i</sub>)) on a random variable X<sub>i</sub>, which
     * quantifies the effect of the parents on X<sub>i</sub>.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface ConditionalProbabilityDistribution
    {
        /**
         * @return the random variable the distribution is on.
         */
        RandomVariable getOn();

        /**
         * @return the parents, in order.
         */
        IList<RandomVariable> getParents();

        /**
         * @return the parents followed by getOn().
         */
        IList<RandomVariable> getFor();

        bool contains(RandomVariable rv);

        /**
         * @param eventValues
         *            the values of the parents followed by the value of
         *            getOn().
         * @return the probability of the value given the values of the
         *         parents.
         */
        double getValue(params object[] eventValues);

        /**
         * @param eventValues
         *            an assignment for each variable of getFor(), in any
         *            order.
         * @return the probability of the value given the values of the
         *         parents.
         */
        double getValue(params AssignmentProposition[] eventValues);

        /**
         * A conditioning case is a possible combination of values for the
         * parent nodes, a miniature possible world; its distribution sums to 1.
         *
         * @param parentValues
         *            the values of the parents, in order.
         * @return the distribution of getOn() for the conditioning case.
         */
        CategoricalDistribution getConditioningCase(params object[] parentValues);

        /**
         * @param parentValues
         *            an assignment for each parent, in any order.
         * @return the distribution of getOn() for the conditioning case.
         */
        CategoricalDistribution getConditioningCase(params AssignmentProposition[] parentValues);

        /**
         * @param probabilityChoice
         *            a number in [0, 1).
         * @param parentValues
         *            the values of the parents, in order.
         * @return a value of getOn() sampled with the probability choice from
         *         the distribution of the conditioning case.
         */
        object getSample(double probabilityChoice, params object[] parentValues);

        /**
         * @param probabilityChoice
         *            a number in [0, 1).
         * @param parentValues
         *            an assignment for each parent, in any order.
         * @return a value of getOn() sampled with the probability choice from
         *         the distribution of the conditioning case.
         */
        object getSample(double probabilityChoice, params AssignmentProposition[] parentValues);
    }
}
