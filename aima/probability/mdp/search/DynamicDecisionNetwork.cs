using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp.search
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.5
     * (3rd Edition: Section 17.4.3).<br>
     * <br>
     * An online agent for a POMDP that decides with a dynamic decision
     * network: the network is projected a few steps into the future and
     * solved by expectimax search over the belief states, with decision nodes
     * for the actions and chance nodes for the possible observations; along
     * each branch the belief is updated by filtering (Equation 17.17 of the
     * 3rd edition)<br>
     * b'(s') = &alpha; P(o | s') &Sigma;<sub>s</sub> P(s' | s, a) b(s).<br>
     * The action chosen is the one that maximizes the expected discounted
     * reward over the horizon.
     *
     * @author Donato Meoli
     */
    public class DynamicDecisionNetwork<S, A>
    {
        private readonly POMDP<S, A> pomdp;

        public DynamicDecisionNetwork(POMDP<S, A> pomdp)
        {
            this.pomdp = pomdp;
        }

        /**
         * POMDP filtering: the belief state after doing the action of index
         * a and perceiving the observation of index o (the column of the
         * sensor model). If the observation is impossible, the predicted
         * belief is returned.
         */
        public double[] updateBelief(double[] belief, int a, int o)
        {
            double[,] sensor = pomdp.getSensorModel(a);
            double[] predicted = predict(belief, a);
            int n = belief.Length;
            double[] updated = new double[n];
            double total = 0;
            for (int sp = 0; sp < n; sp++)
            {
                updated[sp] = sensor[sp, o] * predicted[sp];
                total += updated[sp];
            }
            if (total == 0)
            {
                return predicted;
            }
            for (int sp = 0; sp < n; sp++)
            {
                updated[sp] /= total;
            }
            return updated;
        }

        /**
         * @return the action that maximizes the expected discounted reward of
         *         the next depth steps from the belief state (the first one
         *         in case of ties).
         */
        public A lookahead(double[] belief, int depth)
        {
            if (depth < 1)
            {
                throw new ArgumentException("The depth of the look-ahead must be at least 1.");
            }
            int best = 0;
            double bestValue = qValue(belief, 0, depth);
            for (int a = 1; a < pomdp.actions().Count; a++)
            {
                double value = qValue(belief, a, depth);
                if (value > bestValue)
                {
                    best = a;
                    bestValue = value;
                }
            }
            return pomdp.actions()[best];
        }

        /**
         * @return the expected discounted reward of the best actions of the
         *         next depth steps from the belief state.
         */
        public double utility(double[] belief, int depth)
        {
            if (depth == 0)
            {
                return 0;
            }
            double best = double.NegativeInfinity;
            for (int a = 0; a < pomdp.actions().Count; a++)
            {
                best = Math.Max(best, qValue(belief, a, depth));
            }
            return best;
        }

        /**
         * @return the expected reward of the action of index a in the belief
         *         state, plus the discounted expectation, over the
         *         observations, of the utility of the next belief state.
         */
        public double qValue(double[] belief, int a, int depth)
        {
            int n = belief.Length;
            double[] reward = pomdp.getReward(a);
            double immediate = 0;
            for (int s = 0; s < n; s++)
            {
                immediate += belief[s] * reward[s];
            }
            double[,] sensor = pomdp.getSensorModel(a);
            double[] predicted = predict(belief, a);
            double future = 0;
            for (int o = 0; o < sensor.GetLength(1); o++)
            {
                double po = 0;
                for (int sp = 0; sp < n; sp++)
                {
                    po += predicted[sp] * sensor[sp, o];
                }
                if (po > 0)
                {
                    future += po * utility(updateBelief(belief, a, o), depth - 1);
                }
            }
            return immediate + pomdp.getDiscount() * future;
        }

        // b_pred(s') = sum_s b(s) P(s' | s, a)
        private double[] predict(double[] belief, int a)
        {
            double[,] transition = pomdp.getTransitionModel(a);
            int n = belief.Length;
            double[] predicted = new double[n];
            for (int sp = 0; sp < n; sp++)
            {
                for (int s = 0; s < n; s++)
                {
                    predicted[sp] += belief[s] * transition[s, sp];
                }
            }
            return predicted;
        }
    }
}
