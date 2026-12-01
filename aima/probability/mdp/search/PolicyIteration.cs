using System;
using System.Collections.Generic;
using aima.core.probability.mdp.impl;

namespace aima.core.probability.mdp.search
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 17.9
     * (3rd Edition: Figure 17.7, page 657).<br>
     * <br>
     *
     * <pre>
     * function POLICY-ITERATION(mdp) returns a policy
     *   inputs: mdp, an MDP with states S, actions A(s), transition model P(s' | s, a)
     *   local variables: U, a vector of utilities for states in S, initially zero
     *                    &pi;, a policy vector indexed by state, initially random
     *
     *   repeat
     *       U &lt;- POLICY-EVALUATION(&pi;, U, mdp)
     *       unchanged? &lt;- true
     *       for each state s in S do
     *           a* &lt;- argmax<sub>a &isin; A(s)</sub> Q-VALUE(mdp, s, a, U)
     *           if Q-VALUE(mdp, s, a*, U) &gt; Q-VALUE(mdp, s, &pi;[s], U) then
     *               &pi;[s] &lt;- a*; unchanged? &lt;- false
     *   until unchanged?
     *   return &pi;
     * </pre>
     *
     * Figure 17.9 The policy iteration algorithm for calculating an optimal
     * policy.<br>
     * <br>
     * <b>Note:</b> with rewards R(s) of the states, comparing the Q-values of
     * two actions in s is comparing their &Sigma;<sub>s'</sub>P(s' | s, a)
     * U[s'].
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
    public class PolicyIteration<S, A>
    {
        private readonly PolicyEvaluation<S, A> policyEvaluation;
        private readonly Random random;

        /**
         * @param policyEvaluation
         *            the policy evaluation function to use.
         */
        public PolicyIteration(PolicyEvaluation<S, A> policyEvaluation) : this(policyEvaluation, new Random())
        {

        }

        /**
         * @param policyEvaluation
         *            the policy evaluation function to use.
         * @param random
         *            the source of the initial random policy.
         */
        public PolicyIteration(PolicyEvaluation<S, A> policyEvaluation, Random random)
        {
            this.policyEvaluation = policyEvaluation;
            this.random = random;
        }

        // function POLICY-ITERATION(mdp) returns a policy
        /**
         * The policy iteration algorithm for calculating an optimal policy.
         *
         * @param mdp
         *            an MDP with states S, actions A(s), transition model
         *            P(s'|s,a)
         * @return an optimal policy
         */
        public Policy<S, A> policyIteration(MarkovDecisionProcess<S, A> mdp)
        {
            // pi, a policy vector indexed by state, initially random
            return policyIteration(mdp, initialPolicyVector(mdp, random));
        }

        /**
         * Policy iteration from a given initial policy.
         *
         * @param mdp
         *            an MDP with states S, actions A(s), transition model
         *            P(s'|s,a)
         * @param initialPolicy
         *            the initial policy vector, with an action for each
         *            nonterminal state (it is not modified)
         * @return an optimal policy
         */
        public Policy<S, A> policyIteration(MarkovDecisionProcess<S, A> mdp, Dictionary<S, A> initialPolicy)
        {
            // local variables: U, a vector of utilities for states in S,
            // initially zero
            Dictionary<S, double> U = new Dictionary<S, double>();
            foreach (S s in mdp.states())
            {
                U[s] = 0.0;
            }
            Dictionary<S, A> pi = new Dictionary<S, A>(initialPolicy);
            bool unchanged;
            // repeat
            do
            {
                // U <- POLICY-EVALUATION(pi, U, mdp)
                U = policyEvaluation.evaluate(pi, U, mdp);
                // unchanged? <- true
                unchanged = true;
                // for each state s in S do
                foreach (S s in mdp.states())
                {
                    A piS;
                    if (!pi.TryGetValue(s, out piS))
                    {
                        // a terminal state, with no actions
                        continue;
                    }
                    // a* <- argmax_a Q-VALUE(mdp, s, a, U)
                    double aMax = double.NegativeInfinity, piVal = 0;
                    A aArgmax = piS;
                    foreach (A a in mdp.actions(s))
                    {
                        double aSum = 0;
                        foreach (S sDelta in mdp.states())
                        {
                            aSum += mdp.transitionProbability(sDelta, s, a) * U.GetValueOrDefault(sDelta);
                        }
                        if (aSum > aMax)
                        {
                            aMax = aSum;
                            aArgmax = a;
                        }
                        if (a.Equals(piS))
                        {
                            piVal = aSum;
                        }
                    }
                    // if Q-VALUE(mdp, s, a*, U) > Q-VALUE(mdp, s, pi[s], U) then
                    if (aMax > piVal)
                    {
                        // pi[s] <- a*; unchanged? <- false
                        pi[s] = aArgmax;
                        unchanged = false;
                    }
                }
                // until unchanged?
            } while (!unchanged);

            // return pi
            return new LookupPolicy<S, A>(pi);
        }

        /**
         * @return a policy vector indexed by state, initially random (the
         *         terminal states, with no actions, have no entry).
         */
        public static Dictionary<S, A> initialPolicyVector(MarkovDecisionProcess<S, A> mdp, Random random)
        {
            Dictionary<S, A> pi = new Dictionary<S, A>();
            foreach (S s in mdp.states())
            {
                List<A> actions = new List<A>(mdp.actions(s));
                if (actions.Count > 0)
                {
                    pi[s] = actions[random.Next(actions.Count)];
                }
            }
            return pi;
        }
    }
}
