using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.hmm.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 14.6
     * (3rd Edition: Figure 15.6, page 580).<br>
     * <br>
     *
     * <pre>
     * function FIXED-LAG-SMOOTHING(e<sub>t</sub>, hmm, d) returns a distribution over <b>X</b><sub>t-d</sub>
     *   inputs: e<sub>t</sub>, the current evidence for time step t
     *           hmm, a hidden Markov model with S * S transition matrix <b>T</b>
     *           d, the length of the lag for smoothing
     *   persistent: t, the current time, initially 1
     *               <b>f</b>, the forward message <b>P</b>(X<sub>t</sub> | e<sub>1:t</sub>), initially hmm.PRIOR
     *               <b>B</b>, the d-step backward transformation matrix, initially the identity matrix
     *               e<sub>t-d:t</sub>, double-ended list of evidence from t-d to t, initially empty
     *   local variables: <b>O</b><sub>t-d</sub>, <b>O</b><sub>t</sub>, diagonal matrices containing the sensor model information
     *
     *   add e<sub>t</sub> to the end of e<sub>t-d:t</sub>
     *   <b>O</b><sub>t</sub> &lt;- diagonal matrix containing <b>P</b>(e<sub>t</sub> | X<sub>t</sub>)
     *   if t &gt; d then
     *       <b>f</b> &lt;- FORWARD(<b>f</b>, e<sub>t-d</sub>)
     *       remove e<sub>t-d-1</sub> from the beginning of e<sub>t-d:t</sub>
     *       <b>O</b><sub>t-d</sub> &lt;- diagonal matrix containing <b>P</b>(e<sub>t-d</sub> | X<sub>t-d</sub>)
     *       <b>B</b> &lt;- <b>O</b><sup>-1</sup><sub>t-d</sub><b>T</b><sup>-1</sup><b>BTO</b><sub>t</sub>
     *   else <b>B</b> &lt;- <b>BTO</b><sub>t</sub>
     *   t &lt;- t + 1
     *   if t &gt; d + 1 then return NORMALIZE(<b>f</b> * <b>B1</b>) else return null
     * </pre>
     *
     * Figure 14.6 An algorithm for smoothing with a fixed time lag of d steps,
     * implemented as an online algorithm that outputs the new smoothed
     * estimate given the observation for a new time step. Notice that the
     * final output NORMALIZE(<b>f</b> * <b>B1</b>) is just &alpha;<b>f</b> *
     * <b>b</b>, by Equation (14.14).<br>
     * <br>
     * <b>Note:</b> the 3rd edition had FORWARD(<b>f</b>, e<sub>t</sub>) and
     * returned when t &gt; d after the increment, which the 4th edition
     * corrects as above. The list holds e<sub>t-d</sub>,...,e<sub>t</sub>, so
     * e<sub>t-d-1</sub> is removed only when it exists, i.e. from t = d + 2
     * on.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class FixedLagSmoothing
    {
        // persistent: t, the current time, initially 1
        private int t = 1;
        // f, the forward message P(X_t | e_1:t), initially hmm.PRIOR
        private Matrix f = null;
        // B, the d-step backward transformation matrix, initially the
        // identity matrix
        private Matrix B = null;
        // e_t-d:t, double-ended list of evidence from t-d to t, initially empty
        private readonly LinkedList<Matrix> e_tmd_to_t = new LinkedList<Matrix>();
        // a hidden Markov model with S * S transition matrix T
        private readonly HiddenMarkovModel hmm;
        // d, the length of the lag for smoothing
        private readonly int d;
        private Matrix unitMessage = null;

        /**
         * @param hmm
         *            a hidden Markov model with S * S transition matrix
         *            <b>T</b>
         * @param d
         *            the length of the lag for smoothing
         */
        public FixedLagSmoothing(HiddenMarkovModel hmm, int d)
        {
            this.hmm = hmm;
            this.d = d;
            initPersistent();
        }

        // function FIXED-LAG-SMOOTHING(e_t, hmm, d) returns a distribution
        // over X_t-d
        /**
         * The FIXED-LAG-SMOOTHING algorithm.
         *
         * @param et
         *            the current evidence for time step t
         * @return a distribution over <b>X</b><sub>t-d</sub>, null for the
         *         first d steps.
         */
        public CategoricalDistribution fixedLagSmoothing(List<AssignmentProposition> et)
        {
            // local variables: O_t-d, O_t, diagonal matrices containing the
            // sensor model information
            Matrix O_tmd, O_t;

            // add e_t to the end of e_t-d:t
            e_tmd_to_t.AddLast(hmm.getEvidence(et));
            // O_t <- diagonal matrix containing P(e_t | X_t)
            O_t = e_tmd_to_t.Last.Value;
            // if t > d then
            if (t > d)
            {
                // remove e_t-d-1 from the beginning of e_t-d:t
                if (e_tmd_to_t.Count > d + 1)
                {
                    e_tmd_to_t.RemoveFirst();
                }
                // O_t-d <- diagonal matrix containing P(e_t-d | X_t-d)
                O_tmd = e_tmd_to_t.First.Value;
                // f <- FORWARD(f, e_t-d)
                f = forward(f, O_tmd);
                // B <- O_t-d^-1 T^-1 B T O_t
                B = O_tmd.inverse().times(hmm.getTransitionModel().inverse()).times(B).times(hmm.getTransitionModel()).times(O_t);
            }
            else
            {
                // else B <- B T O_t
                B = B.times(hmm.getTransitionModel()).times(O_t);
            }
            // t <- t + 1
            t = t + 1;
            // if t > d + 1 then return NORMALIZE(f * B1) else return null
            if (t > d + 1)
            {
                return hmm.convert(hmm.normalize(f.arrayTimes(B.times(unitMessage))));
            }
            return null;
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

        private void initPersistent()
        {
            // t, the current time, initially 1
            t = 1;
            // f, the forward message P(X_t | e_1:t), initially hmm.PRIOR
            f = hmm.getPrior();
            // B, the d-step backward transformation matrix, initially the
            // identity matrix
            B = Matrix.identity(f.getRowDimension(), f.getRowDimension());
            // e_t-d:t, double-ended list of evidence from t-d to t,
            // initially empty
            e_tmd_to_t.Clear();
            unitMessage = hmm.createUnitMessage();
        }
    }
}
