namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 22.3.3
     * (3rd Edition: Section 21.3.2).<br>
     * <br>
     * SARSA (State-Action-Reward-State-Action), the on-policy version of
     * Q-learning: the update uses the Q-value of the action a' that the agent
     * actually takes in the next state, chosen with the same exploration
     * function f as Q-learning,<br>
     * Q[s,a] &larr; Q[s,a] + &alpha;(N<sub>sa</sub>[s,a])(r + &gamma;
     * Q[s',a'] - Q[s,a]),<br>
     * instead of the maximum over the actions in s'. It thus learns the value
     * of the policy it follows, exploration included. The Q-value of a
     * terminal state is its reward.
     *
     * @author Donato Meoli
     */
    public class SARSAAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        private readonly Dictionary<(S, A), double> Q = new Dictionary<(S, A), double>();
        private readonly Dictionary<S, double> terminalQ = new Dictionary<S, double>();
        private readonly Dictionary<(S, A), int> Nsa = new Dictionary<(S, A), int>();
        private S s;
        private A? a;
        private double? r;

        private readonly Func<S, IList<A>> actionsFunction;
        private readonly double fixedAlpha;
        private readonly double gamma;
        private readonly int Ne;
        private readonly double Rplus;

        public SARSAAgent(Func<S, IList<A>> actionsFunction, double alpha, double gamma, int Ne, double Rplus)
        {
            this.actionsFunction = actionsFunction;
            this.fixedAlpha = alpha;
            this.gamma = gamma;
            this.Ne = Ne;
            this.Rplus = Rplus;
        }

        public override A? act(PerceptStateReward<S> percept)
        {
            S sPrime = percept.state();
            double rPrime = percept.reward();
            bool terminal = actionsFunction(sPrime).Count == 0;
            if (terminal)
            {
                terminalQ[sPrime] = rPrime;
            }
            // the next action, by the exploration function
            A? aPrime = terminal ? null : argmaxAPrime(sPrime);
            if (a.HasValue)
            {
                (S, A) sa = (s, a.Value);
                Nsa[sa] = Nsa.GetValueOrDefault(sa) + 1;
                double next = terminal ? terminalQ.GetValueOrDefault(sPrime) : Q.GetValueOrDefault((sPrime, aPrime.Value));
                double Q_sa = Q.GetValueOrDefault(sa);
                Q[sa] = Q_sa + alpha(Nsa.GetValueOrDefault(sa)) * (r.Value + gamma * next - Q_sa);
            }
            if (terminal)
            {
                s = default(S);
                a = null;
                r = null;
            }
            else
            {
                s = sPrime;
                a = aPrime;
                r = rPrime;
            }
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

        public double getQ(S s, A a)
        {
            return Q.GetValueOrDefault((s, a));
        }

        protected virtual double alpha(int n)
        {
            return fixedAlpha;
        }

        protected virtual double f(double? u, int n)
        {
            if (!u.HasValue || n < Ne)
            {
                return Rplus;
            }
            return u.Value;
        }

        private A? argmaxAPrime(S sPrime)
        {
            A? best = null;
            double max = double.NegativeInfinity;
            foreach (A candidate in actionsFunction(sPrime))
            {
                (S, A) sa = (sPrime, candidate);
                double? q = Q.TryGetValue(sa, out double value) ? value : (double?)null;
                double explorationValue = f(q, Nsa.GetValueOrDefault(sa));
                if (explorationValue > max)
                {
                    max = explorationValue;
                    best = candidate;
                }
            }
            return best;
        }
    }
}
