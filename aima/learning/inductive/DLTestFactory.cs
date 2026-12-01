using aima.core.learning.framework;

namespace aima.core.learning.inductive
{
    /**
     * Generates the candidate tests of DECISION-LIST-LEARNING.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DLTestFactory
    {
        /**
         * @return a test attribute<sub>1</sub> = value<sub>1</sub> &and; ...
         *         &and; attribute<sub>i</sub> = value<sub>i</sub> for each
         *         set of i distinct attributes and each combination of their
         *         values, attributes and values in the order of the
         *         specification.
         */
        public virtual List<DLTest> createDLTestsWithAttributeCount(DataSet ds, int i)
        {
            if (i < 1)
            {
                throw new ArgumentException("DLTests need at least 1 attribute, not " + i);
            }
            List<DLTest> tests = new List<DLTest>();
            addTests(ds, ds.getNonTargetAttributes(), 0, i, new List<KeyValuePair<String, String>>(), tests);
            return tests;
        }

        // adds the tests that extend the chosen pairs with attributes from
        // the index from on
        private static void addTests(DataSet ds, List<String> attributes, int from, int i,
            List<KeyValuePair<String, String>> chosen, List<DLTest> tests)
        {
            if (chosen.Count == i)
            {
                DLTest test = new DLTest();
                foreach (KeyValuePair<String, String> av in chosen)
                {
                    test.add(av.Key, av.Value);
                }
                tests.Add(test);
                return;
            }
            for (int a = from; a < attributes.Count; a++)
            {
                foreach (String value in ds.getPossibleAttributeValues(attributes[a]))
                {
                    chosen.Add(new KeyValuePair<String, String>(attributes[a], value));
                    addTests(ds, attributes, a + 1, i, chosen, tests);
                    chosen.RemoveAt(chosen.Count - 1);
                }
            }
        }
    }
}
