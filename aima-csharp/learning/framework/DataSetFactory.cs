using System.Text.RegularExpressions;
using aima.core.util;

namespace aima.core.learning.framework
{
    /**
     * A factory of data sets, with the restaurant data of the book.
     *
     * @author Ravi Mohan
     */
    public class DataSetFactory
    {
        /**
         * The examples of the restaurant domain. Artificial Intelligence A
         * Modern Approach (4th Edition): Figure 19.2 (3rd Edition: Figure
         * 18.3), as in restaurant.csv of aima-data, one row for each of the
         * examples x1, ..., x12.
         */
        private static readonly String[] restaurantExamples =
        {
            "Yes No  No  Yes Some $$$ No  Yes French  0-10  Yes",
            "Yes No  No  Yes Full $   No  No  Thai    30-60 No",
            "No  Yes No  No  Some $   No  No  Burger  0-10  Yes",
            "Yes No  Yes Yes Full $   No  No  Thai    10-30 Yes",
            "Yes No  Yes No  Full $$$ No  Yes French  >60   No",
            "No  Yes No  Yes Some $$  Yes Yes Italian 0-10  Yes",
            "No  Yes No  No  None $   Yes No  Burger  0-10  No",
            "No  No  No  Yes Some $$  Yes Yes Thai    0-10  Yes",
            "No  Yes Yes No  Full $   Yes No  Burger  >60   No",
            "Yes Yes Yes Yes Full $$$ No  Yes Italian 10-30 No",
            "No  No  No  No  None $   No  No  Thai    0-10  No",
            "Yes Yes Yes Yes Full $   No  No  Burger  30-60 Yes"
        };

        /**
         * Builds an example from a row of raw values.
         *
         * @param data
         *            the values of the attributes, in the order of the
         *            specification.
         * @param dataSetSpec
         *            the specification of the data set.
         * @param separator
         *            a regular expression matching the separators of the
         *            values.
         * @return the example.
         */
        public static Example exampleFromString(String data, DataSetSpecification dataSetSpec, String separator)
        {
            List<String> attributeValues = Regex.Split(data.Trim(), separator).ToList();
            if (!dataSetSpec.isValid(attributeValues))
            {
                throw new ArgumentException("Unable to construct Example from " + data);
            }
            Dictionary<String, String> attributes = new Dictionary<String, String>();
            List<String> names = dataSetSpec.getAttributeNames();
            for (int i = 0; i < names.Count; i++)
            {
                attributes[names[i]] = attributeValues[i];
            }
            return new Example(attributes, dataSetSpec.getTarget());
        }

        /**
         * @return the 12 examples of the restaurant domain, whose target is
         *         will_wait.
         */
        public static DataSet getRestaurantDataSet()
        {
            DataSetSpecification spec = createRestaurantDataSetSpec();
            DataSet ds = new DataSet(spec);
            foreach (String row in restaurantExamples)
            {
                ds.add(exampleFromString(row, spec, "\\s+"));
            }
            return ds;
        }

        public static DataSetSpecification createRestaurantDataSetSpec()
        {
            DataSetSpecification dss = new DataSetSpecification();
            dss.defineStringAttribute("alternate", Util.yesno());
            dss.defineStringAttribute("bar", Util.yesno());
            dss.defineStringAttribute("fri/sat", Util.yesno());
            dss.defineStringAttribute("hungry", Util.yesno());
            dss.defineStringAttribute("patrons", new String[] { "None", "Some", "Full" });
            dss.defineStringAttribute("price", new String[] { "$", "$$", "$$$" });
            dss.defineStringAttribute("raining", Util.yesno());
            dss.defineStringAttribute("reservation", Util.yesno());
            dss.defineStringAttribute("type", new String[] { "French", "Italian", "Thai", "Burger" });
            dss.defineStringAttribute("wait_estimate", new String[] { "0-10", "10-30", "30-60", ">60" });
            dss.defineStringAttribute("will_wait", Util.yesno());
            // last attribute is the target attribute unless the target is
            // explicitly reset with dss.setTarget(name)
            return dss;
        }
    }
}
