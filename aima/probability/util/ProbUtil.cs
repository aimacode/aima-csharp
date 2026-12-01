using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using aima.core.probability.bayes;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.util
{
    /**
     * Utilities shared by the probabilistic inference algorithms.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class ProbUtil
    {
        /**
         * The tolerance used when checking that distributions sum to 1.
         */
        public const double DEFAULT_ROUNDING_THRESHOLD = 1e-8;

        private static readonly Regex LEGAL_RAND_VAR_NAME_PATTERN = new Regex("^[A-Za-z0-9_-]+$");
        private static readonly Regex LEGAL_LEADING_CHAR_RAND_VAR_NAME_PATTERN = new Regex("^[A-Z]");

        /**
         * Check if the name is valid for a random variable: letters, digits, '-'
         * and '_', starting with an upper case letter.
         *
         * @exception ArgumentException
         *                if the name is not valid.
         */
        public static void checkValidRandomVariableName(string name)
        {
            if (null == name || !LEGAL_RAND_VAR_NAME_PATTERN.IsMatch(name))
            {
                throw new ArgumentException("Name of RandomVariable must be specified and contain no leading, trailing or embedded spaces or special characters.");
            }
            if (!LEGAL_LEADING_CHAR_RAND_VAR_NAME_PATTERN.IsMatch(name))
            {
                throw new ArgumentException("Name must start with a leading upper case letter.");
            }
        }

        /**
         * @return the number of entries of a table over the variables, i.e.
         *         the product of the sizes of their (finite) domains.
         */
        public static int expectedSizeOfProbabilityTable(params RandomVariable[] vars)
        {
            // initially 1, as this will represent constant assignments
            int expectedSizeOfDistribution = 1;
            if (null != vars)
            {
                foreach (RandomVariable rv in vars)
                {
                    if (!(rv.getDomain() is FiniteDomain))
                    {
                        throw new ArgumentException("Cannot have an infinite domain for a variable in this calculation: " + rv);
                    }
                    expectedSizeOfDistribution *= rv.getDomain().size();
                }
            }
            return expectedSizeOfDistribution;
        }

        /**
         * @return the number of entries of a categorical distribution over the
         *         variables.
         */
        public static int expectedSizeOfCategoricalDistribution(params RandomVariable[] vars)
        {
            return expectedSizeOfProbabilityTable(vars);
        }

        /**
         * @param probabilityChoice
         *            a number in [0, 1).
         * @param Xi
         *            a random variable with a finite domain.
         * @param distribution
         *            the distribution of Xi.
         * @return the value of Xi at which the cumulative distribution reaches
         *         the probability choice.
         */
        public static object sample(double probabilityChoice, RandomVariable Xi, double[] distribution)
        {
            FiniteDomain fd = (FiniteDomain)Xi.getDomain();
            if (fd.size() != distribution.Length)
            {
                throw new ArgumentException("Size of domain Xi " + fd.size()
                    + " is not equal to the size of the distribution " + distribution.Length);
            }
            int i = 0;
            double total = distribution[0];
            while (probabilityChoice > total && i < distribution.Length - 1)
            {
                i++;
                total += distribution[i];
            }
            return fd.getValueAt(i);
        }

        /**
         * @return a random sample from <b>P</b>(X<sub>i</sub> |
         *         parents(X<sub>i</sub>)), with the values of the parents taken
         *         from the event.
         */
        public static object randomSample(Node Xi, Dictionary<RandomVariable, object> evnt, Randomizer r)
        {
            return Xi.getCPD().getSample(r.nextDouble(), getEventValuesForParents(Xi, evnt));
        }

        /**
         * @return a random sample from <b>P</b>(X<sub>i</sub> |
         *         mb(X<sub>i</sub>)), where mb(X<sub>i</sub>) is the Markov
         *         blanket of X<sub>i</sub>, whose values are taken from the
         *         event.
         */
        public static object mbRandomSample(Node Xi, Dictionary<RandomVariable, object> evnt, Randomizer r)
        {
            return sample(r.nextDouble(), Xi.getRandomVariable(), mbDistribution(Xi, evnt));
        }

        /**
         * The distribution of a variable given its Markov blanket is
         * proportional to the probability of the variable given its parents
         * times the probability of each child given its parents (Section 13.4.2
         * of the 4th edition, Equation 14.12 of the 3rd):<br>
         * <br>
         * P(x'<sub>i</sub> | mb(X<sub>i</sub>)) = &alpha; P(x'<sub>i</sub> |
         * parents(X<sub>i</sub>)) &prod;<sub>Y<sub>j</sub> &isin;
         * Children(X<sub>i</sub>)</sub> P(y<sub>j</sub> |
         * parents(Y<sub>j</sub>))
         *
         * @return <b>P</b>(X<sub>i</sub> | mb(X<sub>i</sub>)), with the values
         *         of the Markov blanket taken from the event.
         */
        public static double[] mbDistribution(Node Xi, Dictionary<RandomVariable, object> evnt)
        {
            FiniteDomain fd = (FiniteDomain)Xi.getRandomVariable().getDomain();
            double[] X = new double[fd.size()];
            // a copy of the event in which Xi takes each of its values, so
            // that the children see it
            Dictionary<RandomVariable, object> generatedEvent = new Dictionary<RandomVariable, object>(evnt);
            for (int i = 0; i < fd.size(); i++)
            {
                generatedEvent[Xi.getRandomVariable()] = fd.getValueAt(i);
                double cprob = 1.0;
                foreach (Node Yj in Xi.getChildren())
                {
                    cprob *= Yj.getCPD().getValue(getEventValuesForXiGivenParents(Yj, generatedEvent));
                }
                X[i] = Xi.getCPD().getValue(getEventValuesForXiGivenParents(Xi, fd.getValueAt(i), evnt)) * cprob;
            }
            return Util.normalize(X);
        }

        /**
         * @return the values of the parents of Xi in the event, in the order
         *         of the parents.
         */
        public static object[] getEventValuesForParents(Node Xi, Dictionary<RandomVariable, object> evnt)
        {
            object[] parentValues = new object[Xi.getParents().Count];
            int i = 0;
            foreach (Node pn in Xi.getParents())
            {
                parentValues[i] = evnt.GetValueOrDefault(pn.getRandomVariable());
                i++;
            }
            return parentValues;
        }

        /**
         * @return the values of the parents of Xi in the event followed by the
         *         value of Xi itself.
         */
        public static object[] getEventValuesForXiGivenParents(Node Xi, Dictionary<RandomVariable, object> evnt)
        {
            return getEventValuesForXiGivenParents(Xi, evnt.GetValueOrDefault(Xi.getRandomVariable()), evnt);
        }

        /**
         * @return the values of the parents of Xi in the event followed by
         *         xDelta, the value given to Xi.
         */
        public static object[] getEventValuesForXiGivenParents(Node Xi, object xDelta, Dictionary<RandomVariable, object> evnt)
        {
            object[] values = new object[Xi.getParents().Count + 1];
            int idx = 0;
            foreach (Node pn in Xi.getParents())
            {
                values[idx] = evnt.GetValueOrDefault(pn.getRandomVariable());
                idx++;
            }
            values[idx] = xDelta;
            return values;
        }

        /**
         * @return the assignments of the evidence to variables of X (onX true)
         *         or to the other variables (onX false).
         */
        public static AssignmentProposition[] splitEvidence(RandomVariable[] X, AssignmentProposition[] e, bool onX)
        {
            List<AssignmentProposition> result = new List<AssignmentProposition>();
            foreach (AssignmentProposition ap in e)
            {
                if ((Array.IndexOf(X, ap.getTermVariable()) >= 0) == onX)
                {
                    result.Add(ap);
                }
            }
            return result.ToArray();
        }

        /**
         * Set to 0 the entries of the table that disagree with the evidence,
         * so that a distribution over query variables that are also evidence
         * gives probability 1 to their observed values once normalized.
         */
        public static void removeInconsistentAssignments(ProbabilityTable table, AssignmentProposition[] evidence)
        {
            if (evidence.Length == 0)
            {
                return;
            }
            int idx = 0;
            table.iterateOverTable((possibleWorld, probability) =>
            {
                foreach (AssignmentProposition ap in evidence)
                {
                    if (!ap.holds(possibleWorld))
                    {
                        table.setValue(idx, 0);
                    }
                }
                idx++;
            });
        }

        /**
         * The index of an assignment in a vector that enumerates the
         * assignments to the variables X with the first variable varying
         * slowest. For example for Q::{true, false}, R::{'A', 'B', 'C'} and
         * T::{true, false}, the assignment {Q=true, R='C', T=false} has index
         * 5.
         *
         * @param X
         *            the variables of the vector.
         * @param x
         *            an assignment to (at least) the variables X.
         * @return the index of the assignment in the vector.
         */
        public static int indexOf(RandomVariable[] X, Dictionary<RandomVariable, object> x)
        {
            int idx = 0;
            foreach (RandomVariable rv in X)
            {
                FiniteDomain fd = (FiniteDomain)rv.getDomain();
                idx = idx * fd.size() + fd.getOffset(x.GetValueOrDefault(rv));
            }
            return idx;
        }
    }
}
