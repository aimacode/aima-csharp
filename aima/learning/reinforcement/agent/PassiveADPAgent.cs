namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 22.2 (3rd
     * Edition: Figure 21.2, page 834).<br>
     * <br>
     *
     * <pre>
     * function PASSIVE-ADP-AGENT(percept) returns an action
     *   inputs: percept, a percept indicating the current state s' and reward signal r'
     *   persistent: &pi;, a fixed policy
     *               mdp, an MDP with model P, rewards R, discount &gamma;
     *               U, a table of utilities, initially empty
     *               N<sub>sa</sub>, a table of frequencies for state-action pairs, initially zero
     *               N<sub>s'|sa</sub>, a table of outcome frequencies given state-action pairs, initially zero
     *               s, a, the previous state and action, initially null
     *
     *   if s' is new then U[s'] &lt;- r'; R[s'] &lt;- r'
     *   if s is not null then
     *        increment N<sub>sa</sub>[s,a] and N<sub>s'|sa</sub>[s',s,a]
     *        for each t such that N<sub>s'|sa</sub>[t,s,a] is nonzero do
     *            P(t|s,a) &lt;- N<sub>s'|sa</sub>[t,s,a] / N<sub>sa</sub>[s,a]
     *   U &lt;- POLICY-EVALUATION(&pi;, U, mdp)
     *   if s'.TERMINAL? then s,a &lt;- null else s,a &lt;- s',&pi;[s']
     *   return a
     * </pre>
     *
     * Figure 22.2 A passive reinforcement learning agent based on adaptive
     * dynamic programming. The agent chooses a value for &gamma; and then
     * incrementally computes the P and R values of the MDP. The
     * POLICY-EVALUATION function solves the fixed-policy Bellman equations.<br>
     * <br>
     * Note: this is the pseudocode of the 3rd edition, with the reward R(s) of
     * a state, as in the 4 x 3 world of Figure 17.1. The 4th edition
     * (PASSIVE-ADP-LEARNER) attaches the reward to the transitions,
     * R[s, a, s'] &lt;- r, and starts the utility of a new state from 0.
     * POLICY-EVALUATION is the simplified Bellman update of modified policy
     * iteration, U(s) &lt;- R(s) + &gamma; &Sigma;<sub>s'</sub> P(s'|s, &pi;(s)) U(s'),
     * repeated k times over the states seen so far. A state with no action
     * in &pi; is terminal.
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
    public class PassiveADPAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        // persistent: pi, a fixed policy
        private readonly Dictionary<S, A> pi;
        // mdp, an MDP with model P, rewards R, discount gamma
        private readonly Dictionary<(S, A), Dictionary<S, double>> P = new Dictionary<(S, A), Dictionary<S, double>>();
        private readonly Dictionary<S, double> R = new Dictionary<S, double>();
        private readonly double gamma;
        // the number of iterations of POLICY-EVALUATION
        private readonly int k;
        // U, a table of utilities, initially empty
        private Dictionary<S, double> U = new Dictionary<S, double>();
        // N_sa, a table of frequencies for state-action pairs, initially zero
        private readonly Dictionary<(S, A), int> Nsa = new Dictionary<(S, A), int>();
        // N_s'|sa, a table of outcome frequencies given state-action pairs,
        // initially zero
        private readonly Dictionary<(S, A), Dictionary<S, int>> NsDelta_sa = new Dictionary<(S, A), Dictionary<S, int>>();
        // s, a, the previous state and action, initially null
        private S s;
        private A? a;
        private bool hasPrevious;

        /**
         * @param fixedPolicy
         *            &pi; a fixed policy, without actions in the terminal
         *            states.
         * @param gamma
         *            the discount &gamma;.
         * @param k
         *            the number of iterations of the Bellman update in
         *            POLICY-EVALUATION.
         */
        public PassiveADPAgent(Dictionary<S, A> fixedPolicy, double gamma, int k)
        {
            this.pi = new Dictionary<S, A>(fixedPolicy);
            this.gamma = gamma;
            this.k = k;
        }

        // function PASSIVE-ADP-AGENT(percept) returns an action
        public override A? act(PerceptStateReward<S> percept)
        {
            S sDelta = percept.state();
            double rDelta = percept.reward();
            // if s' is new then U[s'] <- r'; R[s'] <- r'
            if (!U.ContainsKey(sDelta))
            {
                U[sDelta] = rDelta;
                R[sDelta] = rDelta;
            }
            // if s is not null then
            if (hasPrevious)
            {
                // increment N_sa[s,a] and N_s'|sa[s',s,a]
                (S, A) sa = (s, a.Value);
                Nsa[sa] = Nsa.GetValueOrDefault(sa) + 1;
                if (!NsDelta_sa.TryGetValue(sa, out Dictionary<S, int> outcomes))
                {
                    outcomes = new Dictionary<S, int>();
                    NsDelta_sa[sa] = outcomes;
                }
                outcomes[sDelta] = outcomes.GetValueOrDefault(sDelta) + 1;
                // for each t such that N_s'|sa[t,s,a] is nonzero do
                // P(t|s,a) <- N_s'|sa[t,s,a] / N_sa[s,a]
                Dictionary<S, double> probabilities = new Dictionary<S, double>();
                foreach (KeyValuePair<S, int> t in outcomes)
                {
                    probabilities[t.Key] = (double)t.Value / Nsa[sa];
                }
                P[sa] = probabilities;
            }
            // U <- POLICY-EVALUATION(pi, U, mdp)
            U = policyEvaluation();
            // if s'.TERMINAL? then s,a <- null else s,a <- s',pi[s']
            if (pi.TryGetValue(sDelta, out A action))
            {
                s = sDelta;
                a = action;
                hasPrevious = true;
            }
            else
            {
                s = default(S);
                a = null;
                hasPrevious = false;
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
            P.Clear();
            R.Clear();
            U = new Dictionary<S, double>();
            Nsa.Clear();
            NsDelta_sa.Clear();
            s = default(S);
            a = null;
            hasPrevious = false;
        }

        /**
         * @return the probability P(s'|s, a) of the learned model.
         */
        public double transitionProbability(S sDelta, S s, A a)
        {
            if (P.TryGetValue((s, a), out Dictionary<S, double> probabilities))
            {
                return probabilities.GetValueOrDefault(sDelta);
            }
            return 0.0;
        }

        // PRIVATE METHODS

        // POLICY-EVALUATION(pi, U, mdp): k simplified Bellman updates
        // U_{i+1}(s) <- R(s) + gamma sum_{s'} P(s'|s,pi(s)) U_i(s')
        private Dictionary<S, double> policyEvaluation()
        {
            Dictionary<S, double> Ui = new Dictionary<S, double>(U);
            for (int i = 0; i < k; i++)
            {
                Dictionary<S, double> Uip1 = new Dictionary<S, double>();
                foreach (KeyValuePair<S, double> state in Ui)
                {
                    double sum = 0.0;
                    if (pi.TryGetValue(state.Key, out A action)
                            && P.TryGetValue((state.Key, action), out Dictionary<S, double> probabilities))
                    {
                        foreach (KeyValuePair<S, double> t in probabilities)
                        {
                            sum += t.Value * Ui[t.Key];
                        }
                    }
                    Uip1[state.Key] = R[state.Key] + gamma * sum;
                }
                Ui = Uip1;
            }
            return Ui;
        }
    }
}
