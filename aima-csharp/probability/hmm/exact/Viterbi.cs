using System.Collections.Generic;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.hmm.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 14.2.3
     * (3rd Edition: Section 15.2.3).<br>
     * <br>
     * The Viterbi algorithm, which finds the most likely sequence of states
     * given a sequence of observations. The message m<sub>1:t</sub> holds, for
     * each state, the probability of the most likely path that ends in it,
     * and is propagated as (Equation 15.11 of the 3rd edition)<br>
     * m<sub>1:t+1</sub> = <b>P</b>(e<sub>t+1</sub> | X<sub>t+1</sub>)
     * max<sub>x<sub>t</sub></sub> (<b>P</b>(X<sub>t+1</sub> | x<sub>t</sub>)
     * m<sub>1:t</sub>(x<sub>t</sub>)),<br>
     * starting from m<sub>1:1</sub> = FORWARD(<b>P</b>(X<sub>0</sub>),
     * e<sub>1</sub>); the path is then read backwards from the most likely
     * final state, through the maximizing predecessor of each state.
     *
     * @author Donato Meoli
     */
    public class Viterbi
    {
        private readonly HiddenMarkovModel hmm;

        public Viterbi(HiddenMarkovModel hmm)
        {
            this.hmm = hmm;
        }

        /**
         * @param ev
         *            the observations e<sub>1</sub>, ..., e<sub>t</sub>.
         * @param probabilities
         *            on return, for each step, the probability of the most
         *            likely path up to it, ending in the state of the path.
         * @return the most likely sequence of values of the state variable.
         */
        public List<object> mostLikelySequence(List<List<AssignmentProposition>> ev, out double[] probabilities)
        {
            int t = ev.Count;
            Matrix T = hmm.getTransitionModel();
            int n = T.getRowDimension();
            double[][] m = new double[t][];
            int[][] predecessor = new int[t][];
            probabilities = new double[t];
            List<object> path = new List<object>();
            if (t == 0)
            {
                return path;
            }
            m[0] = new HMMForwardBackward(hmm).forward(hmm.getPrior(), hmm.getEvidence(ev[0])).getRowPackedCopy();
            for (int k = 1; k < t; k++)
            {
                Matrix O = hmm.getEvidence(ev[k]);
                m[k] = new double[n];
                predecessor[k] = new int[n];
                for (int j = 0; j < n; j++)
                {
                    int best = 0;
                    for (int i = 1; i < n; i++)
                    {
                        if (T.get(i, j) * m[k - 1][i] > T.get(best, j) * m[k - 1][best])
                        {
                            best = i;
                        }
                    }
                    predecessor[k][j] = best;
                    m[k][j] = O.get(j, j) * T.get(best, j) * m[k - 1][best];
                }
            }
            int state = 0;
            for (int j = 1; j < n; j++)
            {
                if (m[t - 1][j] > m[t - 1][state])
                {
                    state = j;
                }
            }
            FiniteDomain domain = (FiniteDomain)hmm.getStateVariable().getDomain();
            object[] states = new object[t];
            for (int k = t - 1; k >= 0; k--)
            {
                probabilities[k] = m[k][state];
                states[k] = domain.getValueAt(state);
                if (k > 0)
                {
                    state = predecessor[k][state];
                }
            }
            path.AddRange(states);
            return path;
        }
    }
}
