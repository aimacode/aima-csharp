namespace aima.core.learning.reinforcement.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 22.2.1
     * (3rd Edition: Section 21.2.1).<br>
     * <br>
     * A passive agent that learns the utilities of a fixed policy by direct
     * utility estimation: each trial provides, for every state it visits, a
     * sample of the reward-to-go from that state (the discounted sum of the
     * rewards from it to the end of the trial), and the utility of a state is
     * the running average of its samples. The estimates are updated at the
     * end of each trial, when the agent reaches a state with no action in the
     * policy (a terminal state).
     *
     * @author Donato Meoli
     */
    public class PassiveDUEAgent<S, A> : ReinforcementAgent<S, A> where A : struct
    {
        private readonly Dictionary<S, A> pi;
        private readonly double gamma;
        private readonly Dictionary<S, double> sums = new Dictionary<S, double>();
        private readonly Dictionary<S, int> samples = new Dictionary<S, int>();
        // the states and rewards of the current trial
        private readonly List<S> states = new List<S>();
        private readonly List<double> rewards = new List<double>();

        public PassiveDUEAgent(Dictionary<S, A> fixedPolicy, double gamma)
        {
            this.pi = new Dictionary<S, A>(fixedPolicy);
            this.gamma = gamma;
        }

        public override A? act(PerceptStateReward<S> percept)
        {
            states.Add(percept.state());
            rewards.Add(percept.reward());
            if (pi.TryGetValue(percept.state(), out A action))
            {
                return action;
            }
            endTrial();
            return null;
        }

        public override Dictionary<S, double> getUtility()
        {
            Dictionary<S, double> U = new Dictionary<S, double>();
            foreach (KeyValuePair<S, double> s in sums)
            {
                U[s.Key] = s.Value / samples.GetValueOrDefault(s.Key);
            }
            return U;
        }

        public override void reset()
        {
            sums.Clear();
            samples.Clear();
            states.Clear();
            rewards.Clear();
        }

        // the reward-to-go of each step of the trial, added to the samples of
        // its state
        private void endTrial()
        {
            double rewardToGo = 0;
            for (int i = states.Count - 1; i >= 0; i--)
            {
                rewardToGo = rewards[i] + gamma * rewardToGo;
                sums[states[i]] = sums.GetValueOrDefault(states[i]) + rewardToGo;
                samples[states[i]] = samples.GetValueOrDefault(states[i]) + 1;
            }
            states.Clear();
            rewards.Clear();
        }
    }
}
