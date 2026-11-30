namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 22.3.1.
     * <br>
     * <br>
     * An exploratory ADP agent: an active version of the
     * {@link PassiveADPAgent}, which learns the transition model P(s'|s, a) and
     * the rewards from the frequencies of the outcomes, and chooses its actions
     * itself. To explore, it keeps optimistic estimates U<sup>+</sup> of the
     * utilities, updated by
     *
     * <pre>
     * U<sup>+</sup>(s) &lt;- R(s) + &gamma; max<sub>a</sub> f(&sum;<sub>s'</sub> P(s'|s, a) U<sup>+</sup>(s'), N(s, a))
     * </pre>
     *
     * where N(s, a) is the number of times action a has been tried in state s
     * and the exploration function f(u, n) is R<sup>+</sup> (an optimistic
     * estimate of the best possible reward) if n &lt; N<sub>e</sub> and u
     * otherwise; it then takes the action that maximizes
     * f(&sum;<sub>s'</sub> P(s'|s, a) U<sup>+</sup>(s'), N(s, a)). Each action
     * is thus tried at least N<sub>e</sub> times in each state the agent
     * reaches, after which U<sup>+</sup> becomes the utility of the learned
     * model and the agent acts greedily. The optimistic update is done k times
     * after each percept, as the simplified value iteration of
     * {@link PassiveADPAgent}.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     */
    public class ExploratoryADPAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        private readonly Func<S, IList<A>> actionsFunction;
        private readonly double gamma;
        private readonly int Ne;
        private readonly double Rplus;
        private readonly int k;
        // the learned rewards and optimistic utilities
        private readonly Dictionary<S, double> R = new Dictionary<S, double>();
        private Dictionary<S, double> U = new Dictionary<S, double>();
        // N_sa and N_s'|sa, the frequencies of the state-action pairs and of
        // their outcomes
        private readonly Dictionary<(S, A), int> Nsa = new Dictionary<(S, A), int>();
        private readonly Dictionary<(S, A), Dictionary<S, int>> NsDelta_sa = new Dictionary<(S, A), Dictionary<S, int>>();
        // s, a, the previous state and action, initially null
        private S s;
        private A? a;

        /**
         * @param actionsFunction
         *            the legal actions of a state, none in a terminal state.
         * @param gamma
         *            the discount &gamma;.
         * @param Ne
         *            the number of times each action is tried in a state.
         * @param Rplus
         *            R<sup>+</sup>, the optimistic estimate of the best
         *            possible reward.
         * @param k
         *            the number of optimistic updates after each percept.
         */
        public ExploratoryADPAgent(Func<S, IList<A>> actionsFunction, double gamma, int Ne, double Rplus, int k)
        {
            this.actionsFunction = actionsFunction;
            this.gamma = gamma;
            this.Ne = Ne;
            this.Rplus = Rplus;
            this.k = k;
        }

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
            // if s is not null then increment N_sa[s,a] and N_s'|sa[s',s,a]
            if (a.HasValue)
            {
                (S, A) sa = (s, a.Value);
                Nsa[sa] = Nsa.GetValueOrDefault(sa) + 1;
                if (!NsDelta_sa.TryGetValue(sa, out Dictionary<S, int> outcomes))
                {
                    outcomes = new Dictionary<S, int>();
                    NsDelta_sa[sa] = outcomes;
                }
                outcomes[sDelta] = outcomes.GetValueOrDefault(sDelta) + 1;
            }
            // U+ <- the optimistic utilities of the learned model
            for (int i = 0; i < k; i++)
            {
                Dictionary<S, double> next = new Dictionary<S, double>();
                foreach (S state in U.Keys)
                {
                    IList<A> actions = actionsFunction(state);
                    double best = 0.0;
                    if (actions.Count > 0)
                    {
                        best = actions.Max(action => f(expectedUtility(state, action), Nsa.GetValueOrDefault((state, action))));
                    }
                    next[state] = R[state] + gamma * best;
                }
                U = next;
            }
            // if s' is terminal then s, a <- null else
            // s, a <- s', argmax_a' f(sum P(t|s',a') U+(t), N(s',a'))
            IList<A> moves = actionsFunction(sDelta);
            if (moves.Count == 0)
            {
                s = default(S);
                a = null;
            }
            else
            {
                A best = moves[0];
                double bestValue = double.NegativeInfinity;
                foreach (A action in moves)
                {
                    double value = f(expectedUtility(sDelta, action), Nsa.GetValueOrDefault((sDelta, action)));
                    if (value > bestValue)
                    {
                        best = action;
                        bestValue = value;
                    }
                }
                s = sDelta;
                a = best;
            }
            return a;
        }

        /**
         * The exploration function: R<sup>+</sup> if n &lt; N<sub>e</sub>, u
         * otherwise.
         */
        public double f(double u, int n)
        {
            return n < Ne ? Rplus : u;
        }

        /**
         * @return the optimistic utilities U<sup>+</sup>, which are the
         *         utilities of the learned model once every action has been
         *         tried N<sub>e</sub> times.
         */
        public override Dictionary<S, double> getUtility()
        {
            return new Dictionary<S, double>(U);
        }

        /**
         * @return the probability P(s'|s, a) of the learned model.
         */
        public double transitionProbability(S sDelta, S s, A a)
        {
            if (NsDelta_sa.TryGetValue((s, a), out Dictionary<S, int> outcomes))
            {
                return (double)outcomes.GetValueOrDefault(sDelta) / Nsa[(s, a)];
            }
            return 0.0;
        }

        public override void reset()
        {
            R.Clear();
            U = new Dictionary<S, double>();
            Nsa.Clear();
            NsDelta_sa.Clear();
            s = default(S);
            a = null;
        }

        // sum_s' P(s'|s, a) U+(s'), 0 if a has never been tried in s
        private double expectedUtility(S state, A action)
        {
            if (!NsDelta_sa.TryGetValue((state, action), out Dictionary<S, int> outcomes))
            {
                return 0.0;
            }
            double n = Nsa[(state, action)];
            double sum = 0.0;
            foreach (KeyValuePair<S, int> t in outcomes)
            {
                sum += t.Value / n * U[t.Key];
            }
            return sum;
        }
    }
}
