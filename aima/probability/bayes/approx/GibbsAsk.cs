using System;
using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.bayes.approx
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.20
     * (3rd Edition: Figure 14.16, page 537).<br>
     * <br>
     *
     * <pre>
     * function GIBBS-ASK(X, e, bn, N) returns an estimate of <b>P</b>(X|e)
     *   local variables: <b>C</b>, a vector of counts for each value of X, initially zero
     *                    <b>Z</b>, the nonevidence variables in bn
     *                    <b>x</b>, the current state of the network, initialized from e
     *
     *   initialize <b>x</b> with random values for the variables in <b>Z</b>
     *   for k = 1 to N do
     *       choose any variable Z<sub>i</sub> from <b>Z</b> according to any distribution &rho;(i)
     *       set the value of Z<sub>i</sub> in <b>x</b> by sampling from <b>P</b>(Z<sub>i</sub> | mb(Z<sub>i</sub>))
     *       <b>C</b>[j] &lt;- <b>C</b>[j] + 1 where x<sub>j</sub> is the value of X in <b>x</b>
     *   return NORMALIZE(<b>C</b>)
     * </pre>
     *
     * Figure 13.20 The Gibbs sampling algorithm for approximate inference in
     * Bayes nets; this version chooses variables at random, but cycling
     * through the variables also works.<br>
     * <br>
     * <b>Note:</b> as in the 3rd edition, this implementation cycles through
     * the variables of <b>Z</b> in topological order, and counts the state
     * once per cycle (step k samples all of <b>Z</b>), which weights rare
     * events correctly also with several query variables.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class GibbsAsk : BayesSampleInference
    {
        private readonly Randomizer randomizer;

        public GibbsAsk() : this(new CSharpRandomizer(new Random()))
        {

        }

        public GibbsAsk(Randomizer r)
        {
            this.randomizer = r;
        }

        // function GIBBS-ASK(X, e, bn, N) returns an estimate of P(X|e)
        /**
         * The GIBBS-ASK algorithm.
         *
         * @param X
         *            the query variables
         * @param e
         *            observed values for variables E
         * @param bn
         *            a Bayesian network specifying joint distribution
         *            <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
         * @param Nsamples
         *            the total number of samples to be generated
         * @return an estimate of <b>P</b>(X|e)
         */
        public CategoricalDistribution gibbsAsk(RandomVariable[] X, AssignmentProposition[] e, BayesianNetwork bn, int Nsamples)
        {
            // local variables: C, a vector of counts for each value of X,
            // initially zero
            double[] C = new double[ProbUtil.expectedSizeOfCategoricalDistribution(X)];
            // Z, the nonevidence variables in bn
            List<RandomVariable> Z = new List<RandomVariable>(bn.getVariablesInTopologicalOrder());
            foreach (AssignmentProposition ap in e)
            {
                Z.Remove(ap.getTermVariable());
            }
            // x, the current state of the network, initialized from e
            Dictionary<RandomVariable, object> x = new Dictionary<RandomVariable, object>();
            foreach (AssignmentProposition ap in e)
            {
                x[ap.getTermVariable()] = ap.getValue();
            }

            // initialize x with random values for the variables in Z
            foreach (RandomVariable Zi in Z)
            {
                x[Zi] = ProbUtil.randomSample(bn.getNode(Zi), x, randomizer);
            }

            // for k = 1 to N do
            for (int k = 0; k < Nsamples; k++)
            {
                // choose any variable Z_i from Z (here each in turn)
                foreach (RandomVariable Zi in Z)
                {
                    // set the value of Z_i in x by sampling from P(Z_i|mb(Z_i))
                    x[Zi] = ProbUtil.mbRandomSample(bn.getNode(Zi), x, randomizer);
                }
                // C[j] <- C[j] + 1 where x_j is the value of X in x
                C[ProbUtil.indexOf(X, x)] += 1.0;
            }
            // return NORMALIZE(C)
            return new ProbabilityTable(C, X).normalize();
        }

        // START-BayesSampleInference

        public CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn, int N)
        {
            return gibbsAsk(X, observedEvidence, bn, N);
        }

        // END-BayesSampleInference
    }
}
