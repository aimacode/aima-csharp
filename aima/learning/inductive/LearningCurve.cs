using aima.core.learning.framework;

namespace aima.core.learning.inductive
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.3.3,
     * Figure 19.7.<br>
     * <br>
     * A learning curve: the accuracy of a learner on a test set as a function
     * of the size of its training set. For each size, the examples are randomly
     * split into a training set of that size and a test set with the remaining
     * examples, a new hypothesis is learned from the training set and its
     * accuracy is measured on the test set; the result is averaged over a
     * number of trials (learning_curve of aima-python).
     *
     * @author Donato Meoli
     */
    public static class LearningCurve
    {
        /**
         * @param learner
         *            returns a new learner for each trial.
         * @param examples
         *            the examples, which are not changed.
         * @param sizes
         *            the sizes of the training sets, each smaller than the
         *            number of examples.
         * @param trials
         *            the number of random splits for each size.
         * @return the pairs (size, mean accuracy on the test sets), in the order
         *         of the sizes.
         */
        public static List<Tuple<int, double>> learningCurve(Func<Learner> learner, DataSet examples,
            IEnumerable<int> sizes, int trials, Random random)
        {
            List<Tuple<int, double>> curve = new List<Tuple<int, double>>();
            foreach (int size in sizes)
            {
                if (size < 1 || size >= examples.size())
                {
                    throw new ArgumentException("The size of the training set must be in [1, " + (examples.size() - 1) + "].");
                }
                double total = 0.0;
                for (int t = 0; t < trials; t++)
                {
                    List<Example> shuffled = new List<Example>(examples.examples);
                    for (int i = shuffled.Count - 1; i > 0; i--)
                    {
                        int j = random.Next(i + 1);
                        Example tmp = shuffled[i];
                        shuffled[i] = shuffled[j];
                        shuffled[j] = tmp;
                    }
                    DataSet trainingSet = examples.emptyDataSet();
                    trainingSet.examples.AddRange(shuffled.GetRange(0, size));
                    DataSet testSet = examples.emptyDataSet();
                    testSet.examples.AddRange(shuffled.GetRange(size, shuffled.Count - size));
                    Learner h = learner();
                    h.train(trainingSet);
                    total += 1.0 - CrossValidation.errorRate(h, testSet);
                }
                curve.Add(Tuple.Create(size, total / trials));
            }
            return curve;
        }
    }
}
