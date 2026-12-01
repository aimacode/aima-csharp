using aima.core.learning.framework;

namespace aima.core.learning.learners
{
    /**
     * A learner that predicts for every example the most common target value
     * of the training set.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class MajorityLearner : Learner
    {
        private String result;

        public void train(DataSet ds)
        {
            result = pluralityValue(ds);
        }

        public String predict(Example e)
        {
            return result;
        }

        public int[] test(DataSet ds)
        {
            int[] results = new int[] { 0, 0 };
            foreach (Example e in ds.examples)
            {
                if (e.targetValue().Equals(result))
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
         * PLURALITY-VALUE: the most common target value among the examples.
         * Ties are broken by the order of the target values in the
         * specification, rather than randomly as in the book, so that the
         * learners are deterministic.
         */
        public static String pluralityValue(DataSet ds)
        {
            double[] w = new double[ds.size()];
            Array.Fill(w, 1.0);
            return pluralityValue(ds, w);
        }

        /**
         * @return the target value with the largest total weight w[j] of the
         *         examples j that have it, ties broken as above.
         */
        public static String pluralityValue(DataSet ds, double[] w)
        {
            String best = null;
            double bestWeight = double.NegativeInfinity;
            foreach (String value in ds.getPossibleAttributeValues(ds.getTargetAttributeName()))
            {
                double weight = 0.0;
                for (int j = 0; j < ds.size(); j++)
                {
                    if (ds.getExample(j).targetValue().Equals(value))
                    {
                        weight += w[j];
                    }
                }
                if (weight > bestWeight)
                {
                    best = value;
                    bestWeight = weight;
                }
            }
            return best;
        }
    }
}
