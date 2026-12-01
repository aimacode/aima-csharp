using aima.core.learning.framework;
using aima.core.learning.inductive;

namespace aima.core.learning.learners
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 19.11
     * (3rd Edition: Figure 18.11, page 717).<br>
     * <br>
     *
     * <pre>
     * function DECISION-LIST-LEARNING(examples) returns a decision list, or failure
     *   if examples is empty then return the trivial decision list No
     *   t &lt;- a test that matches a nonempty subset examples<sub>t</sub> of examples
     *          such that the members of examples<sub>t</sub> are all positive or all negative
     *   if there is no such t then return failure
     *   if the examples in examples<sub>t</sub> are positive then o &lt;- Yes else o &lt;- No
     *   return a decision list with initial test t and outcome o and remaining tests given by
     *          DECISION-LIST-LEARNING(examples - examples<sub>t</sub>)
     * </pre>
     *
     * Figure 19.11 An algorithm for learning decision lists.<br>
     * <br>
     * Note: the test t is the first one, in the order of the
     * {@link DLTestFactory}, that matches a nonempty subset of examples of the
     * same target value o. If the learning fails, the learner predicts
     * {@link #FAILURE} for every example.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class DecisionListLearner : Learner
    {
        public const String FAILURE = "Failure";

        private DecisionList decisionList;

        private bool trained;

        private readonly String positive, negative;

        private readonly DLTestFactory testFactory;

        // the largest number of attributes of a test
        private readonly int maxTestSize;

        /**
         * @param maxTestSize
         *            the largest number of attributes of a test: the tests
         *            with fewer attributes are tried first.
         */
        public DecisionListLearner(String positive, String negative, DLTestFactory testFactory, int maxTestSize = 1)
        {
            this.positive = positive;
            this.negative = negative;
            this.testFactory = testFactory;
            this.maxTestSize = maxTestSize;
        }

        // START-Learner

        /**
         * Induces the decision list from the specified set of examples.
         */
        public void train(DataSet ds)
        {
            this.decisionList = decisionListLearning(ds);
            this.trained = true;
        }

        public String predict(Example e)
        {
            if (!trained)
            {
                throw new InvalidOperationException("learner has not been trained with dataset yet!");
            }
            return decisionList == null ? FAILURE : decisionList.predict(e);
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

        // END-Learner

        /**
         * Returns the decision list of this decision list learner, null if the
         * learning failed.
         */
        public DecisionList getDecisionList()
        {
            return decisionList;
        }

        // PRIVATE METHODS

        // function DECISION-LIST-LEARNING(examples) returns a decision list, or
        // failure (null)
        private DecisionList decisionListLearning(DataSet examples)
        {
            // if examples is empty then return the trivial decision list No
            if (examples.size() == 0)
            {
                return new DecisionList(positive, negative);
            }
            // t <- a test that matches a nonempty subset examples_t of examples
            // such that the members of examples_t are all positive or all
            // negative
            DLTest t = null;
            for (int size = 1; t == null && size <= maxTestSize; size++)
            {
                t = getValidTest(testFactory.createDLTestsWithAttributeCount(examples, size), examples);
            }
            // if there is no such t then return failure
            if (t == null)
            {
                return null;
            }
            // if the examples in examples_t are positive then o <- Yes else
            // o <- No
            DataSet examplesT = t.matchedExamples(examples);
            String o = examplesT.getExample(0).targetValue();
            // return a decision list with initial test t and outcome o and
            // remaining tests given by DECISION-LIST-LEARNING(examples -
            // examples_t)
            DecisionList rest = decisionListLearning(t.unmatchedExamples(examples));
            if (rest == null)
            {
                return null;
            }
            DecisionList list = new DecisionList(positive, negative);
            list.add(t, o);
            return list.mergeWith(rest);
        }

        private static DLTest getValidTest(List<DLTest> possibleTests, DataSet ds)
        {
            foreach (DLTest test in possibleTests)
            {
                DataSet matched = test.matchedExamples(ds);
                if (matched.size() != 0 && allExamplesHaveSameTargetValue(matched))
                {
                    return test;
                }
            }
            return null;
        }

        private static bool allExamplesHaveSameTargetValue(DataSet matched)
        {
            String targetValue = matched.getExample(0).targetValue();
            return matched.examples.All(e => e.targetValue().Equals(targetValue));
        }
    }
}
