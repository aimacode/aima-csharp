using aima.core.learning.framework;
using aima.core.learning.inductive;
using aima.core.util;

namespace aima.core.learning.learners
{
    /**
     * A weak learner for ADABOOST: it learns the decision stump, a decision
     * tree with a single test attribute = value, that has the least weighted
     * error on the examples. Each branch of the stump predicts the plurality
     * value, weighted, of the examples it receives.
     *
     * @author Donato Meoli
     */
    public class DecisionStumpLearner : WeightedLearner
    {
        // errors within this tolerance are equal, so that the choice does not
        // depend on the rounding of the sums
        private const double ERROR_TOLERANCE = 1e-12;

        private DecisionTree stump;

        /**
         * Learns the stump with all the examples of the same weight.
         */
        public void train(DataSet ds)
        {
            double[] w = new double[ds.size()];
            Array.Fill(w, 1.0 / ds.size());
            train(ds, w);
        }

        /**
         * Learns the stump with the least weighted error, the first one in the
         * order of the attributes and of their values among those of equal
         * error.
         */
        public void train(DataSet ds, double[] w)
        {
            DecisionTree best = null;
            double bestError = double.PositiveInfinity;
            foreach (String attribute in ds.getNonTargetAttributes())
            {
                foreach (String value in ds.getPossibleAttributeValues(attribute))
                {
                    List<String> unmatchedValues = Util.removeFrom(ds.getPossibleAttributeValues(attribute), value);
                    String matchedOutcome = pluralityValue(ds, w, e => e.getAttributeValueAsString(attribute) == value);
                    String unmatchedOutcome = pluralityValue(ds, w, e => e.getAttributeValueAsString(attribute) != value);
                    DecisionTree candidate = DecisionTree.getStumpFor(ds, attribute, value, matchedOutcome,
                            unmatchedValues, unmatchedOutcome);
                    double error = 0.0;
                    for (int j = 0; j < ds.size(); j++)
                    {
                        if (!candidate.predict(ds.getExample(j)).Equals(ds.getExample(j).targetValue()))
                        {
                            error += w[j];
                        }
                    }
                    if (error < bestError - ERROR_TOLERANCE)
                    {
                        best = candidate;
                        bestError = error;
                    }
                }
            }
            stump = best;
        }

        public String predict(Example e)
        {
            return stump.predict(e);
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

        public DecisionTree getStump()
        {
            return stump;
        }

        // the weighted plurality value of the examples that satisfy the
        // condition
        private static String pluralityValue(DataSet ds, double[] w, Func<Example, bool> condition)
        {
            double[] selected = new double[ds.size()];
            for (int j = 0; j < ds.size(); j++)
            {
                selected[j] = condition(ds.getExample(j)) ? w[j] : 0.0;
            }
            return MajorityLearner.pluralityValue(ds, selected);
        }
    }
}
