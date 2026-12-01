using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp.impl
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.2.2
     * (3rd Edition: page 657).<br>
     * <br>
     * For small state spaces, policy evaluation using exact solution methods
     * is often the most efficient approach. For large state spaces,
     * O(n<sup>3</sup>) time might be prohibitive. Fortunately, it is not
     * necessary to do exact policy evaluation. Instead, we can perform some
     * number of simplified value iteration steps (simplified because the
     * policy is fixed) to give a reasonably good approximation of utilities.
     * The simplified Bellman update for this process is:
     *
     * <pre>
     * U<sub>i+1</sub>(s) &lt;- R(s) + &gamma;&Sigma;<sub>s'</sub>P(s'|s,&pi;<sub>i</sub>(s))U<sub>i</sub>(s')
     * </pre>
     *
     * and this is repeated k times to produce the next utility estimate. The
     * resulting algorithm is called <b>modified policy iteration</b>.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class ModifiedPolicyEvaluation<S, A> : PolicyEvaluation<S, A>
    {
        // # iterations to use to produce the next utility estimate
        private readonly int k;
        // discount gamma to be used
        private readonly double gamma;

        /**
         * @param k
         *            number iterations to use to produce the next utility
         *            estimate
         * @param gamma
         *            discount &gamma; to be used
         */
        public ModifiedPolicyEvaluation(int k, double gamma)
        {
            if (gamma > 1.0 || gamma <= 0.0)
            {
                throw new ArgumentException("Gamma must be > 0 and <= 1.0");
            }
            this.k = k;
            this.gamma = gamma;
        }

        // START-PolicyEvaluation

        public Dictionary<S, double> evaluate(Dictionary<S, A> pi_i, Dictionary<S, double> U, MarkovDecisionProcess<S, A> mdp)
        {
            Dictionary<S, double> U_i = new Dictionary<S, double>(U);
            Dictionary<S, double> U_ip1 = new Dictionary<S, double>(U);
            // repeat k times to produce the next utility estimate
            for (int i = 0; i < k; i++)
            {
                // U_i+1(s) <- R(s) + gamma sum_s' P(s'|s,pi_i(s)) U_i(s')
                foreach (S s in mdp.states())
                {
                    double aSum = 0;
                    A ap_i;
                    // handle terminal states (i.e. no actions)
                    if (pi_i.TryGetValue(s, out ap_i))
                    {
                        foreach (S sDelta in mdp.states())
                        {
                            aSum += mdp.transitionProbability(sDelta, s, ap_i) * U_i.GetValueOrDefault(sDelta);
                        }
                    }
                    U_ip1[s] = mdp.reward(s) + gamma * aSum;
                }
                foreach (S s in mdp.states())
                {
                    U_i[s] = U_ip1.GetValueOrDefault(s);
                }
            }
            return U_ip1;
        }

        // END-PolicyEvaluation
    }
}
