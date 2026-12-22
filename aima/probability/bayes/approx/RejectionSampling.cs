using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.bayes.approx
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.17
     * (3rd Edition: Figure 14.14, page 533).<br>
     * <br>
     *
     * <pre>
     * function REJECTION-SAMPLING(X, e, bn, N) returns an estimate of <b>P</b>(X|e)
     *   inputs: X, the query variable
     *           e, observed values for variables E
     *           bn, a Bayesian network
     *           N, the total number of samples to be generated
     *   local variables: <b>C</b>, a vector of counts for each value of X, initially zero
     *
     *   for j = 1 to N do
     *       <b>x</b> &lt;- PRIOR-SAMPLE(bn)
     *       if <b>x</b> is consistent with e then
     *           <b>C</b>[j] &lt;- <b>C</b>[j] + 1 where x<sub>j</sub> is the value of X in <b>x</b>
     *   return NORMALIZE(<b>C</b>)
     * </pre>
     *
     * Figure 13.17 The rejection-sampling algorithm for answering queries given
     * evidence in a Bayesian network.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class RejectionSampling : BayesSampleInference
    {
        private readonly PriorSample ps;

        public RejectionSampling() : this(new PriorSample())
        {

        }

        public RejectionSampling(PriorSample ps)
        {
            this.ps = ps;
        }

        // function REJECTION-SAMPLING(X, e, bn, N) returns an estimate of P(X|e)
        /**
         * The REJECTION-SAMPLING algorithm.
         *
         * @param X
         *            the query variables
         * @param e
         *            observed values for variables E
         * @param bn
         *            a Bayesian network
         * @param Nsamples
         *            the total number of samples to be generated
         * @return an estimate of <b>P</b>(X|e)
         */
        public CategoricalDistribution rejectionSampling(RandomVariable[] X, AssignmentProposition[] e, BayesianNetwork bn, int Nsamples)
        {
            // local variables: C, a vector of counts for each value of X,
            // initially zero
            double[] C = new double[ProbUtil.expectedSizeOfCategoricalDistribution(X)];
            // for j = 1 to N do
            for (int j = 0; j < Nsamples; j++)
            {
                // x <- PRIOR-SAMPLE(bn)
                Dictionary<RandomVariable, object> x = ps.priorSample(bn);
                // if x is consistent with e then
                if (isConsistent(x, e))
                {
                    // C[j] <- C[j] + 1 where x_j is the value of X in x
                    C[ProbUtil.indexOf(X, x)] += 1.0;
                }
            }
            // return NORMALIZE(C)
            return new ProbabilityTable(C, X).normalize();
        }

        // START-BayesSampleInference

        public CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn, int N)
        {
            return rejectionSampling(X, observedEvidence, bn, N);
        }

        // END-BayesSampleInference

        /**
         * @return true if the event x is consistent with the evidence e, i.e.,
         *         it gives every variable of e its observed value.
         */
        public static bool isConsistent(Dictionary<RandomVariable, object> x, AssignmentProposition[] e)
        {
            foreach (AssignmentProposition ap in e)
            {
                if (!ap.holds(x))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
