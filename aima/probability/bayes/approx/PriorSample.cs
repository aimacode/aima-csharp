using System;
using System.Collections.Generic;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.bayes.approx
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.16
     * (3rd Edition: Figure 14.13, page 531).<br>
     * <br>
     *
     * <pre>
     * function PRIOR-SAMPLE(bn) returns an event sampled from the prior specified by bn
     *   inputs: bn, a Bayesian network specifying joint distribution <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
     *
     *   x &lt;- an event with n elements
     *   for each variable X<sub>i</sub> in X<sub>1</sub>,...,X<sub>n</sub> do
     *       x[i] &lt;- a random sample from <b>P</b>(X<sub>i</sub> | parents(X<sub>i</sub>))
     *   return x
     * </pre>
     *
     * Figure 13.16 A sampling algorithm that generates events from a Bayesian
     * network. Each variable is sampled according to the conditional
     * distribution given the values already sampled for the variable's
     * parents.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class PriorSample
    {
        private readonly Randomizer randomizer;

        public PriorSample() : this(new CSharpRandomizer(new Random()))
        {

        }

        public PriorSample(Randomizer r)
        {
            this.randomizer = r;
        }

        // function PRIOR-SAMPLE(bn) returns an event sampled from the prior
        // specified by bn
        /**
         * The PRIOR-SAMPLE algorithm.
         *
         * @param bn
         *            a Bayesian network specifying joint distribution
         *            <b>P</b>(X<sub>1</sub>,...,X<sub>n</sub>)
         * @return an event sampled from the prior specified by bn
         */
        public Dictionary<RandomVariable, object> priorSample(BayesianNetwork bn)
        {
            // x <- an event with n elements
            Dictionary<RandomVariable, object> x = new Dictionary<RandomVariable, object>();
            // for each variable X_i in X_1,...,X_n do
            foreach (RandomVariable Xi in bn.getVariablesInTopologicalOrder())
            {
                // x[i] <- a random sample from P(X_i | parents(X_i))
                x[Xi] = ProbUtil.randomSample(bn.getNode(Xi), x, randomizer);
            }
            // return x
            return x;
        }
    }
}
