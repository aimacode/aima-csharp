using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.4
     * (3rd Edition: page 658).<br>
     * <br>
     * A POMDP has the same elements as an MDP, the transition model P(s' | s,
     * a), actions A(s), and reward function, but, like the partially
     * observable search problems, it also has a sensor model P(e | s).<br>
     * <br>
     * Here the states and the percepts are numbered, and for each action a
     * there are a transition matrix T<sub>a</sub>[s, s'] = P(s' | s, a), a
     * sensor matrix E<sub>a</sub>[s', o] = P(o | s') of the percepts after the
     * action, and a reward vector R<sub>a</sub>[s] of doing a in s, as in
     * aima-python and aima-julia; any number of states and percepts can be
     * used.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     */
    public class POMDP<S, A>
    {
        private readonly List<S> _states;
        private readonly List<A> _actions;
        private readonly List<double[,]> transitions;
        private readonly List<double[,]> evidences;
        private readonly List<double[]> rewards;
        private readonly double gamma;

        /**
         * @param actions
         *            the actions.
         * @param transitions
         *            the transition matrix T[s, s'] of each action, in the
         *            order of the actions.
         * @param evidences
         *            the sensor matrix E[s', o] of each action.
         * @param rewards
         *            the reward vector R[s] of each action.
         * @param states
         *            the states, in the order of the rows of the matrices.
         * @param gamma
         *            the discount factor, in (0, 1].
         */
        public POMDP(IList<A> actions, IList<double[,]> transitions, IList<double[,]> evidences, IList<double[]> rewards,
            IList<S> states, double gamma)
        {
            if (!(0 < gamma && gamma <= 1))
            {
                throw new ArgumentException("The gamma of a POMDP must be in (0, 1], it was given " + gamma + ".");
            }
            int n = states.Count;
            if (transitions.Count != actions.Count || evidences.Count != actions.Count || rewards.Count != actions.Count)
            {
                throw new ArgumentException("A POMDP needs a transition matrix, a sensor matrix and a reward vector for each action.");
            }
            for (int i = 0; i < actions.Count; i++)
            {
                if (transitions[i].GetLength(0) != n || transitions[i].GetLength(1) != n
                    || evidences[i].GetLength(0) != n || rewards[i].Length != n)
                {
                    throw new ArgumentException("The matrices of action " + actions[i] + " do not match the " + n + " states.");
                }
            }
            this._actions = new List<A>(actions);
            this.transitions = new List<double[,]>(transitions);
            this.evidences = new List<double[,]>(evidences);
            this.rewards = new List<double[]>(rewards);
            this._states = new List<S>(states);
            this.gamma = gamma;
        }

        public IList<S> states()
        {
            return _states.AsReadOnly();
        }

        public IList<A> actions()
        {
            return _actions.AsReadOnly();
        }

        /**
         * @return T<sub>a</sub>[s, s'] = P(s' | s, a) of the i-th action.
         */
        public double[,] getTransitionModel(int i)
        {
            return transitions[i];
        }

        /**
         * @return E<sub>a</sub>[s', o] = P(o | s') of the i-th action.
         */
        public double[,] getSensorModel(int i)
        {
            return evidences[i];
        }

        /**
         * @return R<sub>a</sub>[s] of the i-th action.
         */
        public double[] getReward(int i)
        {
            return rewards[i];
        }

        /**
         * The belief update of a POMDP: b'(s') = &alpha; P(e | s') &Sigma;<sub>s</sub>
         * P(s' | s, a) b(s).
         *
         * @param b
         *            the belief state, a distribution over the states.
         * @param action
         *            the index of the action done.
         * @param percept
         *            the index of the percept received.
         * @return the new belief state, or null if the percept is
         *         impossible after the action in b.
         */
        public double[] updateBelief(double[] b, int action, int percept)
        {
            int n = _states.Count;
            double[,] T = transitions[action], E = evidences[action];
            double[] updated = new double[n];
            double total = 0;
            for (int s1 = 0; s1 < n; s1++)
            {
                double predicted = 0;
                for (int s = 0; s < n; s++)
                {
                    predicted += T[s, s1] * b[s];
                }
                updated[s1] = E[s1, percept] * predicted;
                total += updated[s1];
            }
            if (total == 0)
            {
                return null;
            }
            for (int s1 = 0; s1 < n; s1++)
            {
                updated[s1] /= total;
            }
            return updated;
        }

        /**
         * @return the discount on future rewards, &gamma;.
         */
        public double getDiscount()
        {
            return gamma;
        }
    }
}
