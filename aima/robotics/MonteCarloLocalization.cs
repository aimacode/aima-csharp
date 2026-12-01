using aima.core.robotics.datatypes;
using aima.core.util;

namespace aima.core.robotics
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 26.6 (3rd
     * Edition: Figure 25.9, page 982).<br>
     * <br>
     *
     * <pre>
     * function MONTE-CARLO-LOCALIZATION(a, z, N, P(X'|X, v, &omega;), P(z|z*), map)
     *   returns a set of samples, S, for the next time step
     *   inputs: a, robot velocities v and &omega;
     *           z, a vector of M range scan data points
     *           P(X'|X, v, &omega;), motion model
     *           P(z|z*), a range sensor noise model
     *           map, a 2D map of the environment
     *   persistent: S, a vector of N samples
     *   local variables: W, a vector of N weights
     *                    S', a temporary vector of N samples
     *
     *   if S is empty then
     *     for i = 1 to N do   // initialization phase
     *       S[i] &lt;- sample from P(X<sub>0</sub>)
     *   for i = 1 to N do   // update cycle
     *     S'[i] &lt;- sample from P(X'|X = S[i], v, &omega;)
     *     W[i] &lt;- 1
     *     for j = 1 to M do
     *       z* &lt;- RAYCAST(j, X = S'[i], map)
     *       W[i] &lt;- W[i] &middot; P(z<sub>j</sub>|z*)
     *   S &lt;- WEIGHTED-SAMPLE-WITH-REPLACEMENT(N, S', W)
     *   return S
     * </pre>
     *
     * Figure 26.6 A Monte Carlo localization algorithm using a range-scan
     * sensor model with independent noise.<br>
     * <br>
     * The initialization phase is the method {@link #generateCloud(int)}, which
     * draws the N samples from the map; the update cycle is the method
     * {@link #localize(List, M, R[])}, for the given samples, move and range
     * readings. The move a samples the motion model with
     * {@link IMclMove#generateNoise()}, and the range readings weigh a ray cast
     * with {@link IMclRangeReading#calculateWeight(R)}, the range sensor noise
     * model. A sample outside the map or in an obstacle weighs 0.
     * WEIGHTED-SAMPLE-WITH-REPLACEMENT ignores the samples whose weight is not
     * above a cutoff (0 by default) and, when no sample is above it, draws a
     * new cloud, as the robot is lost.
     *
     * @param <P>
     *            a pose.
     * @param <V>
     *            the vector of an angle between two rays in the environment.
     * @param <M>
     *            a movement (or sequence of movements) of the robot.
     * @param <R>
     *            a range measurement.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public class MonteCarloLocalization<P, V, M, R>
            where P : IMclPose<P, V, M>
            where V : IMclVector
            where M : IMclMove<M>
            where R : IMclRangeReading<R, V>
    {
        private readonly IMclMap<P, V, M, R> map;
        private readonly Random random;
        private double weightCutOff;

        /**
         * @param map
         *            the map of the environment.
         * @param random
         *            the generator used for the re-sampling.
         */
        public MonteCarloLocalization(IMclMap<P, V, M, R> map, Random random)
        {
            this.map = map;
            this.random = random;
        }

        /**
         * Sets the minimum weight of the samples.
         *
         * @param cutOff
         *            the weight that a sample must exceed to be re-sampled;
         *            zero when in doubt.
         */
        public void setWeightCutOff(double cutOff)
        {
            this.weightCutOff = cutOff;
        }

        /**
         * The initialization phase: for i = 1 to N do S[i] &lt;- sample from
         * P(X<sub>0</sub>).
         *
         * @param N
         *            the number of samples.
         * @return N random valid poses of the map.
         */
        public List<P> generateCloud(int N)
        {
            List<P> samples = new List<P>();
            for (int i = 0; i < N; i++)
            {
                samples.Add(map.randomPose());
            }
            return samples;
        }

        /**
         * The update cycle of MONTE-CARLO-LOCALIZATION.
         *
         * @param samples
         *            the samples S.
         * @param move
         *            the move a of the robot.
         * @param rangeReadings
         *            the range scan z taken after the move.
         * @return the new samples, or null if samples is null.
         */
        public List<P> localize(List<P> samples, M move, R[] rangeReadings)
        {
            if (samples == null)
            {
                return null;
            }
            // S'[i] <- sample from P(X'|X = S[i], v, w)
            List<P> newSamples = applyMove(samples, move);
            // W[i] <- prod_j P(z_j|z*)
            double[] w = weightSamples(newSamples, rangeReadings);
            // S <- WEIGHTED-SAMPLE-WITH-REPLACEMENT(N, S', W)
            return weightedSampleWithReplacement(newSamples, w);
        }

        // PROTECTED METHODS

        /**
         * @return the samples moved according to the motion model.
         */
        protected List<P> applyMove(List<P> samples, M move)
        {
            List<P> newSamples = new List<P>();
            foreach (P sample in samples)
            {
                newSamples.Add(sample.applyMovement(move.generateNoise()));
            }
            return newSamples;
        }

        /**
         * @return the weights W of the samples for the range scan.
         */
        protected double[] weightSamples(List<P> samples, R[] rangeReadings)
        {
            double[] w = new double[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                P sample = samples[i];
                if (map.isPoseValid(sample))
                {
                    // W[i] <- 1
                    w[i] = 1.0;
                    // for j = 1 to M do
                    foreach (R z in rangeReadings)
                    {
                        // z* <- RAYCAST(j, X = S'[i], map)
                        R zStar = map.rayCast(sample.addAngle(z.getAngle()));
                        // W[i] <- W[i] . P(z_j|z*)
                        w[i] = w[i] * z.calculateWeight(zStar);
                    }
                }
                else
                {
                    w[i] = 0.0;
                }
            }
            return w;
        }

        /**
         * WEIGHTED-SAMPLE-WITH-REPLACEMENT, extended by the cutoff.
         *
         * @return N samples drawn with replacement, each with probability
         *         proportional to its weight.
         */
        protected List<P> weightedSampleWithReplacement(List<P> samples, double[] w)
        {
            double[] cutW = new double[w.Length];
            bool anyAbove = false;
            for (int i = 0; i < w.Length; i++)
            {
                if (w[i] > weightCutOff)
                {
                    cutW[i] = w[i];
                    anyAbove = true;
                }
            }
            if (!anyAbove)
            {
                // all the samples are below the cutoff: we are lost
                return generateCloud(samples.Count);
            }
            double[] normalizedW = Util.normalize(cutW);
            double[] cumulative = new double[normalizedW.Length];
            double total = 0.0;
            for (int i = 0; i < normalizedW.Length; i++)
            {
                total += normalizedW[i];
                cumulative[i] = total;
            }
            List<P> newSamples = new List<P>();
            for (int i = 0; i < samples.Count; i++)
            {
                double r = random.NextDouble();
                int selected = 0;
                while (selected < cumulative.Length - 1 && cumulative[selected] <= r)
                {
                    selected++;
                }
                newSamples.Add(samples[selected].clone());
            }
            return newSamples;
        }
    }
}
