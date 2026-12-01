namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 22.8 (3rd
     * Edition: Figure 21.8, page 844).<br>
     * <br>
     *
     * <pre>
     * function Q-LEARNING-AGENT(percept) returns an action
     *   inputs: percept, a percept indicating the current state s' and reward signal r
     *   persistent: Q, a table of action values indexed by state and action, initially zero
     *               N<sub>sa</sub>, a table of frequencies for state-action pairs, initially zero
     *               s, a, the previous state and action, initially null
     *
     *   if s is not null then
     *       increment N<sub>sa</sub>[s,a]
     *       Q[s,a] &lt;- Q[s,a] + &alpha;(N<sub>sa</sub>[s,a])(r + &gamma;max<sub>a'</sub>Q[s',a'] - Q[s,a])
     *   s,a &lt;- s',argmax<sub>a'</sub>f(Q[s',a'],N<sub>sa</sub>[s',a'])
     *   return a
     * </pre>
     *
     * Figure 22.8 An exploratory Q-learning agent. It is an active learner
     * that learns the value Q(s, a) of each action in each situation. It uses
     * the same exploration function f as the exploratory ADP agent, but avoids
     * having to learn the transition model.<br>
     * <br>
     * Note: as in the 3rd edition, r is the reward of the previous state s,
     * the one received with the previous percept, and the value of a terminal
     * state s' is its reward, Q[s', None] &lt;- r'; after a terminal state s,
     * a &lt;- null, so that the next trial does not update the Q-value of an
     * action taken in it. A state is terminal when it has no actions.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     * @author Ruediger Lunde
     */
    public class QLearningAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        // persistent: Q, a table of action values indexed by state and action,
        // initially zero
        private readonly Dictionary<(S, A), double> Q = new Dictionary<(S, A), double>();
        // Q[s, None] of the terminal states
        private readonly Dictionary<S, double> terminalQ = new Dictionary<S, double>();
        // N_sa, a table of frequencies for state-action pairs, initially zero
        private readonly Dictionary<(S, A), int> Nsa = new Dictionary<(S, A), int>();
        // s, a, r, the previous state, action, and reward, initially null
        private S s;
        private A? a;
        private double? r;

        private readonly Func<S, IList<A>> actionsFunction;
        private readonly double fixedAlpha;
        private readonly double gamma;
        private readonly int Ne;
        private readonly double Rplus;

        /**
         * @param actionsFunction
         *            a function that lists the legal actions from a state,
         *            none in a terminal state.
         * @param alpha
         *            a fixed learning rate.
         * @param gamma
         *            discount to be used.
         * @param Ne
         *            is fixed parameter for use in the method f(u, n).
         * @param Rplus
         *            R+ is an optimistic estimate of the best possible reward
         *            obtainable in any state, which is used in the method f(u,
         *            n).
         */
        public QLearningAgent(Func<S, IList<A>> actionsFunction, double alpha, double gamma, int Ne, double Rplus)
        {
            this.actionsFunction = actionsFunction;
            this.fixedAlpha = alpha;
            this.gamma = gamma;
            this.Ne = Ne;
            this.Rplus = Rplus;
        }

        // function Q-LEARNING-AGENT(percept) returns an action
        public override A? act(PerceptStateReward<S> percept)
        {
            S sPrime = percept.state();
            double rPrime = percept.reward();
            bool terminal = isTerminal(sPrime);
            // if TERMINAL?(s') then Q[s',None] <- r'
            if (terminal)
            {
                terminalQ[sPrime] = rPrime;
            }
            // if s is not null then
            if (a.HasValue)
            {
                // increment N_sa[s,a]
                (S, A) sa = (s, a.Value);
                Nsa[sa] = Nsa.GetValueOrDefault(sa) + 1;
                // Q[s,a] <- Q[s,a] + alpha(N_sa[s,a])(r + gamma max_a' Q[s',a'] - Q[s,a])
                double Q_sa = Q.GetValueOrDefault(sa);
                Q[sa] = Q_sa + alpha(Nsa[sa]) * (r.Value + gamma * maxAPrime(sPrime) - Q_sa);
            }
            // if s'.TERMINAL? then s,a,r <- null else
            // s,a,r <- s',argmax_a' f(Q[s',a'],N_sa[s',a']),r'
            if (terminal)
            {
                s = default(S);
                a = null;
                r = null;
            }
            else
            {
                s = sPrime;
                a = argmaxAPrime(sPrime);
                r = rPrime;
            }
            // return a
            return a;
        }

        public override void reset()
        {
            Q.Clear();
            terminalQ.Clear();
            Nsa.Clear();
            s = default(S);
            a = null;
            r = null;
        }

        /**
         * Q-values are directly related to utility values as follows: U(s) =
         * max<sub>a</sub>Q(s, a).
         */
        public override Dictionary<S, double> getUtility()
        {
            Dictionary<S, double> U = new Dictionary<S, double>(terminalQ);
            foreach (KeyValuePair<(S, A), double> sa in Q)
            {
                S state = sa.Key.Item1;
                if (!U.TryGetValue(state, out double u) || u < sa.Value)
                {
                    U[state] = sa.Value;
                }
            }
            return U;
        }

        /**
         * @return Q[s, a], zero if not learned yet.
         */
        public double getQ(S s, A a)
        {
            return Q.GetValueOrDefault((s, a));
        }

        // PROTECTED METHODS

        /**
         * The learning rate &alpha;(n) of a state-action pair observed n
         * times.<br>
         * <br>
         * <b>Note:</b> override this method to obtain the desired behavior.
         *
         * @return by default the fixed parameter alpha.
         */
        protected virtual double alpha(int n)
        {
            return fixedAlpha;
        }

        /**
         * AIMA3e pg. 842 'f(u, n) is called the <b>exploration function</b>.
         * It determines how greed (preferences for high values of u) is traded
         * off against curiosity (preferences for actions that have not been
         * tried often and have low n). The function f(u, n) should be
         * increasing in u and decreasing in n.'<br>
         * <br>
         * <b>Note:</b> Override this method to obtain desired behavior.
         *
         * @param u
         *            the currently estimated utility, null if not learned yet.
         * @param n
         *            the number of times this situation has been encountered.
         * @return the exploration value.
         */
        protected virtual double f(double? u, int n)
        {
            // A Simple definition of f(u, n):
            if (!u.HasValue || n < Ne)
            {
                return Rplus;
            }
            return u.Value;
        }

        // PRIVATE METHODS

        private bool isTerminal(S s)
        {
            // No actions possible in state is considered terminal.
            return actionsFunction(s).Count == 0;
        }

        private double maxAPrime(S sPrime)
        {
            if (isTerminal(sPrime))
            {
                return terminalQ[sPrime];
            }
            double max = double.NegativeInfinity;
            foreach (A aPrime in actionsFunction(sPrime))
            {
                if (Q.TryGetValue((sPrime, aPrime), out double q) && q > max)
                {
                    max = q;
                }
            }
            // Assign 0 as the mimics Q being initialized to 0 up front.
            return max == double.NegativeInfinity ? 0.0 : max;
        }

        // argmax_a' f(Q[s',a'],N_sa[s',a'])
        private A? argmaxAPrime(S sPrime)
        {
            A? best = null;
            double max = double.NegativeInfinity;
            foreach (A aPrime in actionsFunction(sPrime))
            {
                (S, A) sPrimeAPrime = (sPrime, aPrime);
                double? q = Q.TryGetValue(sPrimeAPrime, out double value) ? value : (double?)null;
                double explorationValue = f(q, Nsa.GetValueOrDefault(sPrimeAPrime));
                if (explorationValue > max)
                {
                    max = explorationValue;
                    best = aPrime;
                }
            }
            return best;
        }
    }
}
