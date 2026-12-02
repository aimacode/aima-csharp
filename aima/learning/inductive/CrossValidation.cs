using aima.core.learning.framework;

namespace aima.core.learning.inductive
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 19.8 (3rd
     * Edition: Figure 18.8, page 710, CROSS-VALIDATION-WRAPPER).<br>
     * <br>
     *
     * <pre>
     * function MODEL-SELECTION(Learner, examples, k) returns a (hypothesis, error rate) pair
     *   err &lt;- an array, indexed by size, storing validation-set error rates
     *   training_set, test_set &lt;- a partition of examples into two sets
     *   for size = 1 to &infin; do
     *     err[size] &lt;- CROSS-VALIDATION(Learner, size, training_set, k)
     *     if err is starting to increase significantly then
     *       best_size &lt;- the value of size with minimum err[size]
     *       h &lt;- Learner(best_size, training_set)
     *       return h, ERROR-RATE(h, test_set)
     *
     * function CROSS-VALIDATION(Learner, size, examples, k) returns error rate
     *   N &lt;- the number of examples
     *   errs &lt;- 0
     *   for i = 1 to k do
     *     validation_set &lt;- examples[(i - 1) &times; N/k:i &times; N/k]
     *     training_set &lt;- examples - validation_set
     *     h &lt;- Learner(size, training_set)
     *     errs &lt;- errs + ERROR-RATE(h, validation_set)
     *   return errs / k   // average error rate on validation sets, across k-fold cross-validation
     * </pre>
     *
     * Figure 19.8 An algorithm to select the model that has the lowest
     * validation error. It builds models of increasing complexity, and
     * choosing the one with best empirical error rate, err, on the validation
     * data set. Learner(size, examples) returns a hypothesis whose complexity
     * is set by the parameter size, and which is trained on examples. In
     * CROSS-VALIDATION, each iteration of the for loop selects a different
     * slice of the examples as the validation set, and keeps the other
     * examples as the training set. It then returns the average validation set
     * error over all the folds. Once we have determined which value of the
     * size parameter is best, MODEL-SELECTION returns the model (i.e.,
     * learner/hypothesis) of that size, trained on all the training examples,
     * along with its error rate on the held-out test examples.<br>
     * <br>
     * Note: the partition holds out the last N/k examples as the test set (so
     * the examples should be shuffled beforehand), and err "is starting to
     * increase significantly" when err[size] exceeds the minimum of the
     * previous error rates by more than a given increase; sizes stop anyway at
     * a given maximum.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public class CrossValidation
    {
        private readonly double increase;
        private readonly int maxSize;

        /**
         * @param increase
         *            the increase of err over its minimum that stops the
         *            search over the sizes.
         * @param maxSize
         *            the largest size tried.
         */
        public CrossValidation(double increase, int maxSize)
        {
            this.increase = increase;
            this.maxSize = maxSize;
        }

        // function MODEL-SELECTION(Learner, examples, k) returns a (hypothesis,
        // error rate) pair
        public Tuple<ParameterizedLearner, double> modelSelection(ParameterizedLearner learner, DataSet examples, int k)
        {
            // err, an array, indexed by size, storing validation-set error
            // rates
            List<double> err = new List<double>();
            // training_set, test_set <- a partition of examples into two sets
            int N = examples.size();
            DataSet trainingSet = slice(examples, 0, N - N / k);
            DataSet testSet = slice(examples, N - N / k, N);
            // for size = 1 to infinity do
            for (int size = 1; size <= maxSize; size++)
            {
                // err[size] <- CROSS-VALIDATION(Learner, size, training_set, k)
                double errSize = crossValidation(learner, size, trainingSet, k);
                // if err is starting to increase significantly then
                bool increasing = err.Count > 0 && errSize > err.Min() + increase;
                err.Add(errSize);
                if (increasing)
                {
                    break;
                }
            }
            // best_size <- the value of size with minimum err[size]
            int bestSize = err.IndexOf(err.Min()) + 1;
            // h <- Learner(best_size, training_set)
            learner.train(bestSize, trainingSet);
            // return h, ERROR-RATE(h, test_set)
            return Tuple.Create(learner, errorRate(learner, testSet));
        }

        // function CROSS-VALIDATION(Learner, size, examples, k) returns error
        // rate
        public double crossValidation(ParameterizedLearner learner, int size, DataSet examples, int k)
        {
            // N <- the number of examples
            int N = examples.size();
            // errs <- 0
            double errs = 0.0;
            // for i = 1 to k do
            for (int i = 1; i <= k; i++)
            {
                // validation_set <- examples[(i - 1) x N/k : i x N/k]
                int from = (i - 1) * N / k, to = i * N / k;
                DataSet validationSet = slice(examples, from, to);
                // training_set <- examples - validation_set
                DataSet trainingSet = slice(examples, 0, from);
                trainingSet.examples.AddRange(slice(examples, to, N).examples);
                // h <- Learner(size, training_set)
                learner.train(size, trainingSet);
                // errs <- errs + ERROR-RATE(h, validation_set)
                errs += errorRate(learner, validationSet);
            }
            // return errs / k
            return errs / k;
        }

        /**
         * ERROR-RATE(h, examples): the fraction of the examples whose target
         * value h does not predict.
         */
        public static double errorRate(Learner h, DataSet examples)
        {
            int[] results = h.test(examples);
            return (double)results[1] / examples.size();
        }

        // the examples from index from (included) to index to (excluded)
        private static DataSet slice(DataSet examples, int from, int to)
        {
            DataSet ds = examples.emptyDataSet();
            ds.examples.AddRange(examples.examples.GetRange(from, to - from));
            return ds;
        }
    }
}
