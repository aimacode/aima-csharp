using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp.search
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 17.6
     * (3rd Edition: Figure 17.4, page 653).<br>
     * <br>
     *
     * <pre>
     * function VALUE-ITERATION(mdp, &epsilon;) returns a utility function
     *   inputs: mdp, an MDP with states S, actions A(s), transition model P(s' | s, a),
     *             rewards R(s, a, s'), discount &gamma;
     *           &epsilon;, the maximum error allowed in the utility of any state
     *   local variables: U, U', vectors of utilities for states in S, initially zero
     *                    &delta;, the maximum relative change in the utility of any state
     *
     *   repeat
     *       U &lt;- U'; &delta; &lt;- 0
     *       for each state s in S do
     *           U'[s] &lt;- max<sub>a &isin; A(s)</sub> Q-VALUE(mdp, s, a, U)
     *           if |U'[s] - U[s]| &gt; &delta; then &delta; &lt;- |U'[s] - U[s]|
     *   until &delta; &le; &epsilon;(1 - &gamma;)/&gamma;
     *   return U
     * </pre>
     *
     * Figure 17.6 The value iteration algorithm for calculating utilities of
     * states. The termination condition is from Equation (17.8) of the 3rd
     * edition:
     *
     * <pre>
     * if ||U<sub>i+1</sub> - U<sub>i</sub>|| &lt; &epsilon;(1 - &gamma;)/&gamma; then ||U<sub>i+1</sub> - U|| &lt; &epsilon;
     * </pre>
     *
     * <b>Note:</b> with rewards R(s) of the states, as in the 3rd edition,
     * Q-VALUE(mdp, s, a, U) = R(s) + &gamma; &Sigma;<sub>s'</sub>P(s' | s, a)
     * U[s'], and U'[s] = R(s) in a terminal state, which has no actions.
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
    public class ValueIteration<S, A>
    {
        // discount gamma to be used
        private readonly double gamma;

        /**
         * @param gamma
         *            discount &gamma; to be used.
         */
        public ValueIteration(double gamma)
        {
            if (gamma > 1.0 || gamma <= 0.0)
            {
                throw new ArgumentException("Gamma must be > 0 and <= 1.0");
            }
            this.gamma = gamma;
        }

        // function VALUE-ITERATION(mdp, epsilon) returns a utility function
        /**
         * The value iteration algorithm for calculating the utility of states.
         *
         * @param mdp
         *            an MDP with states S, actions A(s), transition model P(s'
         *            | s, a), rewards R(s)
         * @param epsilon
         *            the maximum error allowed in the utility of any state
         * @return a vector of utilities for states in S
         */
        public Dictionary<S, double> valueIteration(MarkovDecisionProcess<S, A> mdp, double epsilon)
        {
            // local variables: U, U', vectors of utilities for states in S,
            // initially zero
            Dictionary<S, double> U = new Dictionary<S, double>();
            Dictionary<S, double> Udelta = new Dictionary<S, double>();
            foreach (S s in mdp.states())
            {
                U[s] = 0.0;
                Udelta[s] = 0.0;
            }
            // delta, the maximum change in the utility of any state in an
            // iteration
            double delta;
            // epsilon(1 - gamma)/gamma, calculated once
            double minDelta = epsilon * (1 - gamma) / gamma;

            // repeat
            do
            {
                // U <- U'; delta <- 0
                foreach (S s in mdp.states())
                {
                    U[s] = Udelta.GetValueOrDefault(s);
                }
                delta = 0;
                // for each state s in S do
                foreach (S s in mdp.states())
                {
                    // U'[s] <- max_a Q-VALUE(mdp, s, a, U)
                    Udelta[s] = mdp.reward(s) + gamma * maxExpectedUtility(mdp, s, U);
                    // if |U'[s] - U[s]| > delta then delta <- |U'[s] - U[s]|
                    double aDiff = Math.Abs(Udelta.GetValueOrDefault(s) - U.GetValueOrDefault(s));
                    if (aDiff > delta)
                    {
                        delta = aDiff;
                    }
                }
                // until delta <= epsilon(1 - gamma)/gamma
            } while (delta > minDelta);

            // return U
            return U;
        }

        /**
         * The first k steps of value iteration, as the list V<sub>0</sub>,
         * ..., V<sub>k</sub> of the utility estimates. Each step is the
         * Bellman update of the 4th edition (Figure 17.6), with the reward on
         * the transitions: V<sub>i+1</sub>(s) = max<sub>a</sub>
         * &Sigma;<sub>s'</sub> P(s' | s, a) [R(s, a, s') + &gamma;
         * V<sub>i</sub>(s')].
         *
         * @param mdp
         *            an MDP with states S, actions A(s), transition model P(s'
         *            | s, a) and rewards R(s).
         * @param k
         *            the number of steps.
         * @param reward
         *            the reward R(s, a, s') of a transition; if null, it is the
         *            reward R(s) of the state that is left, and then the update
         *            is that of valueIteration, so that V<sub>k</sub> tends to
         *            its result. A terminal state, where no action applies, has
         *            value R(s) with the default reward and 0 with a given one,
         *            the reward of reaching it being on the transitions into it.
         * @param U0
         *            the estimate V<sub>0</sub>, or null for 0 in every state.
         * @return the list of the k + 1 estimates.
         */
        public List<Dictionary<S, double>> valueIterationSequence(MarkovDecisionProcess<S, A> mdp, int k,
            Func<S, A, S, double> reward = null, Dictionary<S, double> U0 = null)
        {
            List<Dictionary<S, double>> V = new List<Dictionary<S, double>>();
            V.Add(U0 != null ? new Dictionary<S, double>(U0) : mdp.states().ToDictionary(s => s, s => 0.0));
            for (int i = 0; i < k; i++)
            {
                Dictionary<S, double> U = V[V.Count - 1];
                Dictionary<S, double> U1 = new Dictionary<S, double>();
                foreach (S s in mdp.states())
                {
                    ISet<A> actions = mdp.actions(s);
                    if (actions.Count == 0)
                    {
                        U1[s] = reward == null ? mdp.reward(s) : 0;
                    }
                    else if (reward == null)
                    {
                        U1[s] = mdp.reward(s) + gamma * maxExpectedUtility(mdp, s, U);
                    }
                    else
                    {
                        double aMax = double.NegativeInfinity;
                        foreach (A a in actions)
                        {
                            double aSum = 0;
                            foreach (S sDelta in mdp.states())
                            {
                                double p = mdp.transitionProbability(sDelta, s, a);
                                if (p > 0)
                                {
                                    aSum += p * (reward(s, a, sDelta) + gamma * U.GetValueOrDefault(sDelta));
                                }
                            }
                            aMax = Math.Max(aMax, aSum);
                        }
                        U1[s] = aMax;
                    }
                }
                V.Add(U1);
            }
            return V;
        }

        // max over A(s) of sum_s' P(s' | s, a) U[s'], 0 if there is no action
        private static double maxExpectedUtility(MarkovDecisionProcess<S, A> mdp, S s, Dictionary<S, double> U)
        {
            ISet<A> actions = mdp.actions(s);
            if (actions.Count == 0)
            {
                return 0;
            }
            double aMax = double.NegativeInfinity;
            foreach (A a in actions)
            {
                double aSum = 0;
                foreach (S sDelta in mdp.states())
                {
                    aSum += mdp.transitionProbability(sDelta, s, a) * U.GetValueOrDefault(sDelta);
                }
                if (aSum > aMax)
                {
                    aMax = aSum;
                }
            }
            return aMax;
        }
    }
}
