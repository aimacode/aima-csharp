namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 22.4 (3rd
     * Edition: Figure 21.4, page 837).<br>
     * <br>
     *
     * <pre>
     * function PASSIVE-TD-AGENT(percept) returns an action
     *   inputs: percept, a percept indicating the current state s' and reward signal r'
     *   persistent: &pi;, a fixed policy
     *               U, a table of utilities, initially empty
     *               N<sub>s</sub>, a table of frequencies for states, initially zero
     *               s, a, r, the previous state, action, and reward, initially null
     *
     *   if s' is new then U[s'] &lt;- r'
     *   if s is not null then
     *        increment N<sub>s</sub>[s]
     *        U[s] &lt;- U[s] + &alpha;(N<sub>s</sub>[s])(r + &gamma;U[s'] - U[s])
     *   if s'.TERMINAL? then s,a,r &lt;- null else s,a,r &lt;- s',&pi;[s'],r'
     *   return a
     * </pre>
     *
     * Figure 22.4 A passive reinforcement learning agent that learns utility
     * estimates using temporal differences. The step-size function &alpha;(n)
     * is chosen to ensure convergence.<br>
     * <br>
     * Note: this is the pseudocode of the 3rd edition, with the reward of the
     * state s' in the percept. The 4th edition (PASSIVE-TD-LEARNER) starts
     * the utility of a new state from 0 and uses the reward r of the
     * transition from s to s'. A state with no action in &pi; is terminal.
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
    public class PassiveTDAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        // persistent: pi, a fixed policy
        private readonly Dictionary<S, A> pi;
        // U, a table of utilities, initially empty
        private Dictionary<S, double> U = new Dictionary<S, double>();
        // N_s, a table of frequencies for states, initially zero
        private readonly Dictionary<S, int> Ns = new Dictionary<S, int>();
        // s, a, r, the previous state, action, and reward, initially null
        private S s;
        private A? a;
        private double? r;

        private readonly double fixedAlpha;
        private readonly double gamma;

        /**
         * @param fixedPolicy
         *            &pi; a fixed policy, without actions in the terminal
         *            states.
         * @param alpha
         *            a fixed learning rate.
         * @param gamma
         *            discount to be used.
         */
        public PassiveTDAgent(Dictionary<S, A> fixedPolicy, double alpha, double gamma)
        {
            this.pi = new Dictionary<S, A>(fixedPolicy);
            this.fixedAlpha = alpha;
            this.gamma = gamma;
        }

        // function PASSIVE-TD-AGENT(percept) returns an action
        public override A? act(PerceptStateReward<S> percept)
        {
            S sDelta = percept.state();
            double rDelta = percept.reward();
            // if s' is new then U[s'] <- r'
            if (!U.ContainsKey(sDelta))
            {
                U[sDelta] = rDelta;
            }
            // if s is not null then
            if (r.HasValue)
            {
                // increment N_s[s]
                Ns[s] = Ns.GetValueOrDefault(s) + 1;
                // U[s] <- U[s] + alpha(N_s[s])(r + gamma U[s'] - U[s])
                double U_s = U[s];
                U[s] = U_s + alpha(Ns[s]) * (r.Value + gamma * U[sDelta] - U_s);
            }
            // if s'.TERMINAL? then s,a,r <- null else s,a,r <- s',pi[s'],r'
            if (pi.TryGetValue(sDelta, out A action))
            {
                s = sDelta;
                a = action;
                r = rDelta;
            }
            else
            {
                s = default(S);
                a = null;
                r = null;
            }
            // return a
            return a;
        }

        public override Dictionary<S, double> getUtility()
        {
            return new Dictionary<S, double>(U);
        }

        public override void reset()
        {
            U = new Dictionary<S, double>();
            Ns.Clear();
            s = default(S);
            a = null;
            r = null;
        }

        // PROTECTED METHODS

        /**
         * AIMA3e pg. 836 'if we change &alpha; from a fixed parameter to a
         * function that decreases as the number of times a state has been
         * visited increases, then U<sup>&pi;</sup>(s) itself will converge to
         * the correct value.'<br>
         * <br>
         * <b>Note:</b> override this method to obtain the desired behavior.
         *
         * @param n
         *            the number of times the current state has been visited.
         * @return the learning rate; by default the fixed parameter alpha.
         */
        protected virtual double alpha(int n)
        {
            return fixedAlpha;
        }
    }
}
