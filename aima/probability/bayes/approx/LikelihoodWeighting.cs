using System;
using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.bayes.approx
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.18
     * (3rd Edition: Figure 14.15, page 534).<br>
     * <br>
     *
     * <pre>
     * function LIKELIHOOD-WEIGHTING(X, e, bn, N) returns an estimate of <b>P</b>(X|e)
     *   inputs: X, the query variable
     *           e, observed values for variables E
     *           bn, a Bayesian network specifying joint distribution <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
     *           N, the total number of samples to be generated
     *   local variables: W, a vector of weighted counts for each value of X, initially zero
     *
     *   for j = 1 to N do
     *       <b>x</b>, w &lt;- WEIGHTED-SAMPLE(bn, e)
     *       W[j] &lt;- W[j] + w where x<sub>j</sub> is the value of X in <b>x</b>
     *   return NORMALIZE(W)
     *
     * function WEIGHTED-SAMPLE(bn, e) returns an event and a weight
     *   w &lt;- 1; <b>x</b> &lt;- an event with n elements, with values fixed from e
     *   for i = 1 to n do
     *       if X<sub>i</sub> is an evidence variable with value x<sub>ij</sub> in e
     *           then w &lt;- w * P(X<sub>i</sub> = x<sub>ij</sub> | parents(X<sub>i</sub>))
     *           else <b>x</b>[i] &lt;- a random sample from <b>P</b>(X<sub>i</sub> | parents(X<sub>i</sub>))
     *   return <b>x</b>, w
     * </pre>
     *
     * Figure 13.18 The likelihood-weighting algorithm for inference in Bayesian
     * networks. In WEIGHTED-SAMPLE, each nonevidence variable is sampled
     * according to the conditional distribution given the values already
     * sampled for the variable's parents, while a weight is accumulated based
     * on the likelihood for each evidence variable.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class LikelihoodWeighting : BayesSampleInference
    {
        private readonly Randomizer randomizer;

        public LikelihoodWeighting() : this(new CSharpRandomizer(new Random()))
        {

        }

        public LikelihoodWeighting(Randomizer r)
        {
            this.randomizer = r;
        }

        // function LIKELIHOOD-WEIGHTING(X, e, bn, N) returns an estimate of
        // P(X|e)
        /**
         * The LIKELIHOOD-WEIGHTING algorithm.
         *
         * @param X
         *            the query variables
         * @param e
         *            observed values for variables E
         * @param bn
         *            a Bayesian network specifying joint distribution
         *            <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
         * @param N
         *            the total number of samples to be generated
         * @return an estimate of <b>P</b>(X|e)
         */
        public CategoricalDistribution likelihoodWeighting(RandomVariable[] X, AssignmentProposition[] e, BayesianNetwork bn, int N)
        {
            // local variables: W, a vector of weighted counts for each value of
            // X, initially zero
            double[] W = new double[ProbUtil.expectedSizeOfCategoricalDistribution(X)];
            // for j = 1 to N do
            for (int j = 0; j < N; j++)
            {
                // x, w <- WEIGHTED-SAMPLE(bn, e)
                Pair<Dictionary<RandomVariable, object>, double> x_w = weightedSample(bn, e);
                // W[j] <- W[j] + w where x_j is the value of X in x
                W[ProbUtil.indexOf(X, x_w.getFirst())] += x_w.getSecond();
            }
            // return NORMALIZE(W)
            return new ProbabilityTable(W, X).normalize();
        }

        // function WEIGHTED-SAMPLE(bn, e) returns an event and a weight
        /**
         * The WEIGHTED-SAMPLE function.
         *
         * @param e
         *            observed values for variables E
         * @param bn
         *            a Bayesian network specifying joint distribution
         *            <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
         * @return <b>x</b>, w: an event with its weight.
         */
        public Pair<Dictionary<RandomVariable, object>, double> weightedSample(BayesianNetwork bn, AssignmentProposition[] e)
        {
            // w <- 1;
            double w = 1.0;
            // x <- an event with n elements, with values fixed from e
            Dictionary<RandomVariable, object> x = new Dictionary<RandomVariable, object>();
            foreach (AssignmentProposition ap in e)
            {
                x[ap.getTermVariable()] = ap.getValue();
            }
            // for i = 1 to n do
            foreach (RandomVariable Xi in bn.getVariablesInTopologicalOrder())
            {
                // if X_i is an evidence variable with value x_ij in e
                if (x.ContainsKey(Xi))
                {
                    // then w <- w * P(X_i = x_ij | parents(X_i))
                    w *= bn.getNode(Xi).getCPD().getValue(ProbUtil.getEventValuesForXiGivenParents(bn.getNode(Xi), x));
                }
                else
                {
                    // else x[i] <- a random sample from P(X_i | parents(X_i))
                    x[Xi] = ProbUtil.randomSample(bn.getNode(Xi), x, randomizer);
                }
            }
            // return x, w
            return new Pair<Dictionary<RandomVariable, object>, double>(x, w);
        }

        // START-BayesSampleInference

        public CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn, int N)
        {
            return likelihoodWeighting(X, observedEvidence, bn, N);
        }

        // END-BayesSampleInference
    }
}
