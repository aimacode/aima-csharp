using System.Collections;
using aima.core.util;

namespace aima.core.learning.framework
{
    /**
     * A set of examples, with the specification of their attributes.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DataSet : IEnumerable<Example>
    {
        public List<Example> examples;

        public DataSetSpecification specification;

        public DataSet(DataSetSpecification spec)
        {
            examples = new List<Example>();
            this.specification = spec;
        }

        public void add(Example e)
        {
            examples.Add(e);
        }

        public int size()
        {
            return examples.Count;
        }

        public Example getExample(int number)
        {
            return examples[number];
        }

        /**
         * @return a new data set without the examples equal to e; this data
         *         set is not changed.
         */
        public DataSet removeExample(Example e)
        {
            DataSet ds = emptyDataSet();
            foreach (Example eg in examples)
            {
                if (!e.Equals(eg))
                {
                    ds.add(eg);
                }
            }
            return ds;
        }

        /**
         * @return the entropy, in bits, of the target attribute over the
         *         examples.
         */
        public double getInformationFor()
        {
            String attributeName = specification.getTarget();
            List<String> values = new List<String>();
            Dictionary<String, int> counts = new Dictionary<String, int>();
            foreach (Example e in examples)
            {
                String val = e.getAttributeValueAsString(attributeName);
                if (counts.TryGetValue(val, out int count))
                {
                    counts[val] = count + 1;
                }
                else
                {
                    counts[val] = 1;
                    values.Add(val);
                }
            }
            double[] data = new double[values.Count];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = counts[values[i]];
            }
            return Util.information(Util.normalize(data));
        }

        /**
         * @return the examples split by their value of the attribute, the
         *         values in the order of their first occurrence.
         */
        public Dictionary<String, DataSet> splitByAttribute(String attributeName)
        {
            Dictionary<String, DataSet> results = new Dictionary<String, DataSet>();
            foreach (Example e in examples)
            {
                String val = e.getAttributeValueAsString(attributeName);
                if (!results.TryGetValue(val, out DataSet ds))
                {
                    ds = emptyDataSet();
                    results[val] = ds;
                }
                ds.add(e);
            }
            return results;
        }

        /**
         * @return the information gain of the attribute, the entropy of the
         *         target minus the expected entropy that remains after the
         *         test on the attribute.
         */
        public double calculateGainFor(String parameterName)
        {
            double totalSize = examples.Count;
            double remainder = 0.0;
            foreach (DataSet subset in splitByAttribute(parameterName).Values)
            {
                remainder += (subset.size() / totalSize) * subset.getInformationFor();
            }
            return getInformationFor() - remainder;
        }

        public override bool Equals(Object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            return examples.SequenceEqual(((DataSet)o).examples);
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            foreach (Example e in examples)
            {
                hashCode = unchecked(37 * hashCode + e.GetHashCode());
            }
            return hashCode;
        }

        public override String ToString()
        {
            return "[" + String.Join(", ", examples) + "]";
        }

        public IEnumerator<Example> GetEnumerator()
        {
            return examples.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public DataSet copy()
        {
            DataSet ds = emptyDataSet();
            foreach (Example e in examples)
            {
                ds.add(e);
            }
            return ds;
        }

        public List<String> getAttributeNames()
        {
            return specification.getAttributeNames();
        }

        public String getTargetAttributeName()
        {
            return specification.getTarget();
        }

        public DataSet emptyDataSet()
        {
            return new DataSet(specification);
        }

        /**
         * @param specification
         *            The specification to set. USE SPARINGLY for testing etc ..
         *            makes no semantic sense
         */
        public void setSpecification(DataSetSpecification specification)
        {
            this.specification = specification;
        }

        public List<String> getPossibleAttributeValues(String attributeName)
        {
            return specification.getPossibleAttributeValues(attributeName);
        }

        public DataSet matchingDataSet(String attributeName, String attributeValue)
        {
            DataSet ds = emptyDataSet();
            foreach (Example e in examples)
            {
                if (e.getAttributeValueAsString(attributeName).Equals(attributeValue))
                {
                    ds.add(e);
                }
            }
            return ds;
        }

        public List<String> getNonTargetAttributes()
        {
            return Util.removeFrom(getAttributeNames(), getTargetAttributeName());
        }
    }
}
