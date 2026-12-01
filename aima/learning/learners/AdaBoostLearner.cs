using aima.core.learning.framework;
using aima.core.util;

namespace aima.core.learning.learners
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 19.25
     * (3rd Edition: Figure 18.34, page 751).<br>
     * <br>
     *
     * <pre>
     * function ADABOOST(examples, L, K) returns a hypothesis
     *   inputs: examples, set of N labeled examples (x<sub>1</sub>, y<sub>1</sub>), ..., (x<sub>N</sub>, y<sub>N</sub>)
     *           L, a learning algorithm
     *           K, the number of hypotheses in the ensemble
     *   local variables: w, a vector of N example weights, initially all 1/N
     *                    h, a vector of K hypotheses
     *                    z, a vector of K hypothesis weights
     *
     *   &epsilon; &lt;- a small positive number, used to avoid division by zero
     *   for k = 1 to K do
     *     h[k] &lt;- L(examples, w)
     *     error &lt;- 0
     *     for j = 1 to N do   // Compute the total error for h[k]
     *       if h[k](x<sub>j</sub>) &ne; y<sub>j</sub> then error &lt;- error + w[j]
     *     if error &gt; 1/2 then break from loop
     *     error &lt;- min(error, 1 - &epsilon;)
     *     for j = 1 to N do   // Give more weight to the examples h[k] got wrong
     *       if h[k](x<sub>j</sub>) = y<sub>j</sub> then w[j] &lt;- w[j] &middot; error/(1 - error)
     *     w &lt;- NORMALIZE(w)
     *     z[k] &lt;- &frac12; log((1 - error)/error)   // Give more weight to accurate h[k]
     *   return Function(x) : &sum; z<sub>i</sub> h<sub>i</sub>(x)
     * </pre>
     *
     * Figure 19.25 The ADABOOST variant of the boosting method for ensemble
     * learning. The algorithm generates hypotheses by successively reweighting
     * the training examples. The function WEIGHTED-MAJORITY generates a
     * hypothesis that returns the output value with the highest vote from the
     * hypotheses in h, with votes weighted by z. For regression problems, or
     * for binary classification with two classes -1 and 1, this is &sum;<sub>k</sub>
     * h[k]z[k].<br>
     * <br>
     * Note: the error is also kept at least &epsilon;, so that z[k] is finite
     * when h[k] makes no error; ties of the weighted majority go to the first
     * target value in the specification.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class AdaBoostLearner : Learner
    {
        // epsilon <- a small positive number, used to avoid division by zero
        private const double EPSILON = 1e-10;

        private readonly Func<WeightedLearner> learningAlgorithm;
        private readonly int K;

        // h, a vector of K hypotheses
        private readonly List<Learner> h = new List<Learner>();
        // z, a vector of K hypothesis weights
        private readonly List<double> z = new List<double>();

        private List<String> targetValues;

        /**
         * @param learningAlgorithm
         *            L, which makes a new weighted learner for each hypothesis.
         * @param K
         *            the number of hypotheses in the ensemble.
         */
        public AdaBoostLearner(Func<WeightedLearner> learningAlgorithm, int K)
        {
            this.learningAlgorithm = learningAlgorithm;
            this.K = K;
        }

        // function ADABOOST(examples, L, K) returns a hypothesis
        public void train(DataSet examples)
        {
            int N = examples.size();
            if (N == 0)
            {
                throw new ArgumentException("cannot initialize Ensemble learning with Empty Dataset");
            }
            h.Clear();
            z.Clear();
            targetValues = examples.getPossibleAttributeValues(examples.getTargetAttributeName());
            // w, a vector of N example weights, initially all 1/N
            double[] w = new double[N];
            Array.Fill(w, 1.0 / N);
            // for k = 1 to K do
            for (int k = 0; k < K; k++)
            {
                // h[k] <- L(examples, w)
                WeightedLearner hk = learningAlgorithm();
                hk.train(examples, w);
                // error <- 0
                double error = 0.0;
                // for j = 1 to N do
                bool[] correct = new bool[N];
                for (int j = 0; j < N; j++)
                {
                    Example e = examples.getExample(j);
                    correct[j] = hk.predict(e).Equals(e.targetValue());
                    // if h[k](x_j) != y_j then error <- error + w[j]
                    if (!correct[j])
                    {
                        error += w[j];
                    }
                }
                // if error > 1/2 then break from loop
                if (error > 0.5)
                {
                    break;
                }
                // error <- min(error, 1 - epsilon)
                error = Math.Max(EPSILON, Math.Min(error, 1 - EPSILON));
                // for j = 1 to N do
                for (int j = 0; j < N; j++)
                {
                    // if h[k](x_j) = y_j then w[j] <- w[j] * error/(1 - error)
                    if (correct[j])
                    {
                        w[j] = w[j] * error / (1 - error);
                    }
                }
                // w <- NORMALIZE(w)
                w = Util.normalize(w);
                // z[k] <- 1/2 log((1 - error)/error)
                h.Add(hk);
                z.Add(0.5 * Math.Log((1 - error) / error));
            }
        }

        // WEIGHTED-MAJORITY(h, z)
        public String predict(Example e)
        {
            return weightedMajority(h, z, targetValues, e);
        }

        /**
         * WEIGHTED-MAJORITY(h, z): the value with the highest vote from the
         * hypotheses in h, with votes weighted by z (weighted_majority of
         * aima-python).
         *
         * @param values
         *            the possible values, in the order in which ties are
         *            broken (the first one wins).
         */
        public static String weightedMajority(IList<Learner> h, IList<double> z, IEnumerable<String> values, Example e)
        {
            List<String> predictions = h.Select(hk => hk.predict(e)).ToList();
            String best = null;
            double bestVote = double.NegativeInfinity;
            foreach (String value in values)
            {
                double vote = 0.0;
                for (int k = 0; k < predictions.Count; k++)
                {
                    if (predictions[k].Equals(value))
                    {
                        vote += z[k];
                    }
                }
                if (vote > bestVote)
                {
                    best = value;
                    bestVote = vote;
                }
            }
            return best;
        }

        public int[] test(DataSet ds)
        {
            int[] results = new int[] { 0, 0 };
            foreach (Example e in ds.examples)
            {
                if (e.targetValue().Equals(predict(e)))
                {
                    results[0] = results[0] + 1;
                }
                else
                {
                    results[1] = results[1] + 1;
                }
            }
            return results;
        }

        /**
         * @return the hypotheses of the ensemble.
         */
        public List<Learner> getHypotheses()
        {
            return new List<Learner>(h);
        }

        /**
         * @return the weights of the hypotheses of the ensemble.
         */
        public List<double> getHypothesisWeights()
        {
            return new List<double>(z);
        }
    }
}
