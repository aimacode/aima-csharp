using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.full
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.3
     * (3rd Edition: Section 13.3).<br>
     * <br>
     * A full joint probability distribution over a set of random variables,
     * with inference by enumeration over its entries: the distribution of a
     * query variable X given the evidence e is <b>P</b>(X | e) = &alpha;
     * &Sigma;<sub>y</sub> <b>P</b>(X, e, y), where y ranges over the values
     * of the hidden variables (Equation 12.9). It also checks whether some
     * variables are independent (Section 12.4), i.e., whether the
     * distribution of each of them is not changed by the values of the
     * others. It is the ENUMERATE-JOINT-ASK of aima-python.
     *
     * @author Donato Meoli
     */
    public class FullJointDistribution
    {
        private readonly ProbabilityTable joint;

        /**
         * @param values
         *            the probabilities of the possible worlds, in the order of a
         *            probability table over the variables (the first variable
         *            varying slowest).
         * @param vars
         *            the variables of the distribution.
         */
        public FullJointDistribution(double[] values, params RandomVariable[] vars)
        {
            joint = new ProbabilityTable(values, vars);
        }

        public IList<RandomVariable> getVariables()
        {
            return joint.getFor();
        }

        /**
         * @return the probability of the possible world with the values given,
         *         one for each variable in the order of the distribution.
         */
        public double getValue(params object[] values)
        {
            return joint.getValue(values);
        }

        /**
         * ENUMERATE-JOINT: the sum of the entries of the distribution
         * consistent with the evidence, i.e., the probability P(e).
         */
        public double enumerateJoint(params AssignmentProposition[] e)
        {
            double sum = 0;
            joint.iterateOverTable((possibleWorld, probability) =>
            {
                sum += probability;
            }, e);
            return sum;
        }

        /**
         * @return P(query | evidence), the ratio of P(query, evidence) to
         *         P(evidence), or 0 if the evidence has probability 0.
         */
        public double probabilityOf(AssignmentProposition[] query, AssignmentProposition[] evidence)
        {
            double pe = enumerateJoint(evidence);
            if (pe == 0)
            {
                return 0;
            }
            return enumerateJoint(query.Concat(evidence).ToArray()) / pe;
        }

        /**
         * ENUMERATE-JOINT-ASK: the distribution of the query variable given
         * the evidence, obtained by summing out the hidden variables and
         * normalizing. When the query variable is also observed, the events
         * X = x_i with x_i different from the observed value contradict the
         * evidence and have probability 0, so all the probability goes to the
         * observed value (equation 12.9).
         */
        public CategoricalDistribution enumerateJointAsk(RandomVariable X, params AssignmentProposition[] e)
        {
            ProbabilityTable Q = new ProbabilityTable(X);
            IList<object> values = ((FiniteDomain)X.getDomain()).getPossibleValues();
            AssignmentProposition observed = e.FirstOrDefault(ap => ap.getTermVariable().Equals(X));
            for (int i = 0; i < values.Count; i++)
            {
                if (observed != null)
                {
                    Q.getValues()[i] = observed.getValue().Equals(values[i]) ? enumerateJoint(e) : 0;
                    continue;
                }
                List<AssignmentProposition> extended = new List<AssignmentProposition>(e);
                extended.Add(new AssignmentProposition(X, values[i]));
                Q.getValues()[i] = enumerateJoint(extended.ToArray());
            }
            return Q.normalize();
        }

        /**
         * @return true if the variables are independent: for each of them, its
         *         distribution given any event of positive probability over the
         *         others equals its prior distribution.
         */
        public bool isIndependent(params RandomVariable[] vars)
        {
            foreach (RandomVariable X in vars)
            {
                double[] prior = enumerateJointAsk(X).getValues();
                List<RandomVariable> others = vars.Where(v => !v.Equals(X)).ToList();
                foreach (AssignmentProposition[] e in possibleEvents(others))
                {
                    if (enumerateJoint(e) == 0)
                    {
                        continue;
                    }
                    double[] conditional = enumerateJointAsk(X, e).getValues();
                    for (int i = 0; i < prior.Length; i++)
                    {
                        if (Math.Abs(prior[i] - conditional[i]) > ProbUtil.DEFAULT_ROUNDING_THRESHOLD)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        /**
         * @return all the assignments of values to the variables.
         */
        private static List<AssignmentProposition[]> possibleEvents(List<RandomVariable> vars)
        {
            List<AssignmentProposition[]> events = new List<AssignmentProposition[]> { new AssignmentProposition[0] };
            foreach (RandomVariable v in vars)
            {
                List<AssignmentProposition[]> extended = new List<AssignmentProposition[]>();
                foreach (AssignmentProposition[] e in events)
                {
                    foreach (object value in ((FiniteDomain)v.getDomain()).getPossibleValues())
                    {
                        extended.Add(e.Append(new AssignmentProposition(v, value)).ToArray());
                    }
                }
                events = extended;
            }
            return events;
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            FullJointDistribution other = (FullJointDistribution)o;
            return joint.getFor().SequenceEqual(other.joint.getFor())
                && joint.getValues().SequenceEqual(other.joint.getValues());
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            foreach (RandomVariable rv in joint.getFor())
            {
                hashCode = unchecked(37 * hashCode + rv.GetHashCode());
            }
            foreach (double v in joint.getValues())
            {
                hashCode = unchecked(37 * hashCode + v.GetHashCode());
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "P(" + string.Join(", ", joint.getFor()) + ") = " + joint;
        }
    }
}
