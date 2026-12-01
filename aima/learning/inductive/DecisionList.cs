using System.Text;
using aima.core.learning.framework;

namespace aima.core.learning.inductive
{
    /**
     * A decision list: a sequence of tests, each with an outcome. An example
     * gets the outcome of the first test it matches, or the default outcome
     * if it matches none.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DecisionList
    {
        private readonly String positive, negative;

        private readonly List<DLTest> tests = new List<DLTest>();

        private readonly List<String> testOutcomes = new List<String>();

        public DecisionList(String positive, String negative)
        {
            this.positive = positive;
            this.negative = negative;
        }

        public String predict(Example example)
        {
            for (int i = 0; i < tests.Count; i++)
            {
                if (tests[i].matches(example))
                {
                    return testOutcomes[i];
                }
            }
            return negative;
        }

        public void add(DLTest test, String outcome)
        {
            tests.Add(test);
            testOutcomes.Add(outcome);
        }

        public List<DLTest> getTests()
        {
            return new List<DLTest>(tests);
        }

        public String getOutcome(int i)
        {
            return testOutcomes[i];
        }

        /**
         * @return a new decision list with the tests of this list followed by
         *         those of the other list, whose default outcome it takes.
         */
        public DecisionList mergeWith(DecisionList dlist2)
        {
            DecisionList merged = new DecisionList(positive, dlist2.negative);
            for (int i = 0; i < tests.Count; i++)
            {
                merged.add(tests[i], testOutcomes[i]);
            }
            for (int i = 0; i < dlist2.tests.Count; i++)
            {
                merged.add(dlist2.tests[i], dlist2.testOutcomes[i]);
            }
            return merged;
        }

        public override String ToString()
        {
            StringBuilder buf = new StringBuilder();
            for (int i = 0; i < tests.Count; i++)
            {
                buf.Append(tests[i].ToString() + " => " + testOutcomes[i] + " ELSE \n");
            }
            buf.Append("END");
            return buf.ToString();
        }
    }
}
