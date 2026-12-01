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
         * @return a test attribute = value for each value of each attribute,
         *         attributes and values in the order of the specification.
         */
        public virtual List<DLTest> createDLTestsWithAttributeCount(DataSet ds, int i)
        {
            if (i != 1)
            {
                throw new ArgumentException("For now DLTests with only 1 attribute can be created, not " + i);
            }
            List<DLTest> tests = new List<DLTest>();
            foreach (String ntAttribute in ds.getNonTargetAttributes())
            {
                foreach (String ntaValue in ds.getPossibleAttributeValues(ntAttribute))
                {
                    DLTest test = new DLTest();
                    test.add(ntAttribute, ntaValue);
                    tests.Add(test);
                }
            }
            return tests;
        }
    }
}
