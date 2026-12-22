using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.hmm.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 14.4
     * (3rd Edition: Figure 15.4, page 576).<br>
     * <br>
     *
     * <pre>
     * function FORWARD-BACKWARD(ev, prior) returns a vector of probability distributions
     *   inputs: ev, a vector of evidence values for steps 1,...,t
     *           prior, the prior distribution on the initial state, <b>P</b>(X<sub>0</sub>)
     *   local variables: fv, a vector of forward messages for steps 0,...,t
     *                    b, a representation of the backward message, initially all 1s
     *                    sv, a vector of smoothed estimates for steps 1,...,t
     *
     *   fv[0] &lt;- prior
     *   for i = 1 to t do
     *       fv[i] &lt;- FORWARD(fv[i-1], ev[i])
     *   for i = t down to 1 do
     *       sv[i] &lt;- NORMALIZE(fv[i] * b)
     *       b &lt;- BACKWARD(b, ev[i])
     *   return sv
     * </pre>
     *
     * Figure 14.4 The forward-backward algorithm for smoothing: computing
     * posterior probabilities of a sequence of states given a sequence of
     * observations. The FORWARD and BACKWARD operators are defined by
     * Equations (14.5) and (14.9), respectively.<br>
     * <br>
     * <b>Note:</b> an implementation of FORWARD-BACKWARD on the matrix form of
     * a hidden Markov model (Section 14.3.1 of the 4th edition).
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class HMMForwardBackward
    {
        protected HiddenMarkovModel hmm;

        public HMMForwardBackward(HiddenMarkovModel hmm)
        {
            this.hmm = hmm;
        }

        // function FORWARD-BACKWARD(ev, prior) returns a vector of probability
        // distributions
        /**
         * The FORWARD-BACKWARD algorithm.
         *
         * @param ev
         *            a vector of evidence values for steps 1,...,t
         * @param prior
         *            the prior distribution on the initial state,
         *            <b>P</b>(X<sub>0</sub>)
         * @return a vector of smoothed estimates for steps 1,...,t
         */
        public List<CategoricalDistribution> forwardBackward(List<List<AssignmentProposition>> ev, CategoricalDistribution prior)
        {
            // local variables: fv, a vector of forward messages for steps
            // 0,...,t
            List<Matrix> fv = new List<Matrix>(ev.Count + 1);
            // b, a representation of the backward message, initially all 1s
            Matrix b = hmm.createUnitMessage();
            // sv, a vector of smoothed estimates for steps 1,...,t
            List<Matrix> sv = new List<Matrix>(ev.Count);

            // fv[0] <- prior
            fv.Add(hmm.convert(prior));
            // for i = 1 to t do
            for (int i = 0; i < ev.Count; i++)
            {
                // fv[i] <- FORWARD(fv[i-1], ev[i])
                fv.Add(forward(fv[i], hmm.getEvidence(ev[i])));
            }
            // for i = t down to 1 do
            for (int i = ev.Count - 1; i >= 0; i--)
            {
                // sv[i] <- NORMALIZE(fv[i] * b)
                sv.Insert(0, hmm.normalize(fv[i + 1].arrayTimes(b)));
                // b <- BACKWARD(b, ev[i])
                b = backward(b, hmm.getEvidence(ev[i]));
            }
            // return sv
            return hmm.convert(sv);
        }

        /**
         * One step of filtering: <b>f</b><sub>1:t+1</sub> = FORWARD(
         * <b>f</b><sub>1:t</sub>, e<sub>t+1</sub>).
         */
        public CategoricalDistribution forward(CategoricalDistribution f1_t, List<AssignmentProposition> e_tp1)
        {
            return hmm.convert(forward(hmm.convert(f1_t), hmm.getEvidence(e_tp1)));
        }

        /**
         * The likelihood P(e<sub>1:t</sub>) of the evidence sequence
         * (Section 14.2.1), by the forward recursion without the
         * normalization: the message <b>l</b><sub>1:t</sub>(x<sub>t</sub>) =
         * P(x<sub>t</sub>, e<sub>1:t</sub>) follows <b>l</b><sub>1:t+1</sub>
         * = <b>O</b><sub>t+1</sub><b>T</b><sup>T</sup><b>l</b><sub>1:t</sub>,
         * starting from the prior of X<sub>0</sub>, and the likelihood is the
         * sum of the entries of the last message (1 when ev is empty).
         */
        public double likelihood(List<List<AssignmentProposition>> ev)
        {
            Matrix l = hmm.getPrior();
            foreach (List<AssignmentProposition> e in ev)
            {
                l = hmm.getEvidence(e).times(hmm.getTransitionModel().transpose().times(l));
            }
            double sum = 0;
            for (int i = 0; i < l.getRowDimension(); i++)
            {
                sum += l.get(i, 0);
            }
            return sum;
        }

        /**
         * One step of the backward message: <b>b</b><sub>k+1:t</sub> =
         * BACKWARD(<b>b</b><sub>k+2:t</sub>, e<sub>k+1</sub>).
         */
        public CategoricalDistribution backward(CategoricalDistribution b_kp2t, List<AssignmentProposition> e_kp1)
        {
            return hmm.convert(backward(hmm.convert(b_kp2t), hmm.getEvidence(e_kp1)));
        }

        /**
         * The forward equation (14.5) in matrix form (14.12):
         *
         * <pre>
         * <b>f</b><sub>1:t+1</sub> = &alpha;<b>O</b><sub>t+1</sub><b>T</b><sup>T</sup><b>f</b><sub>1:t</sub>
         * </pre>
         *
         * @param f1_t
         *            <b>f</b><sub>1:t</sub>
         * @param O_tp1
         *            <b>O</b><sub>t+1</sub>
         * @return <b>f</b><sub>1:t+1</sub>
         */
        public Matrix forward(Matrix f1_t, Matrix O_tp1)
        {
            return hmm.normalize(O_tp1.times(hmm.getTransitionModel().transpose().times(f1_t)));
        }

        /**
         * The backward equation (14.9) in matrix form (14.13):
         *
         * <pre>
         * <b>b</b><sub>k+1:t</sub> = <b>T</b><b>O</b><sub>k+1</sub><b>b</b><sub>k+2:t</sub>
         * </pre>
         *
         * @param b_kp2t
         *            <b>b</b><sub>k+2:t</sub>
         * @param O_kp1
         *            <b>O</b><sub>k+1</sub>
         * @return <b>b</b><sub>k+1:t</sub>
         */
        public Matrix backward(Matrix b_kp2t, Matrix O_kp1)
        {
            return hmm.getTransitionModel().times(O_kp1).times(b_kp2t);
        }
    }
}
