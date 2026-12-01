namespace aima.core.learning.framework
{
    /**
     * The specification of a data set: the names of its attributes, in order,
     * the possible values of each, and the target attribute, the one the
     * learners predict. Only attributes with a finite set of string values
     * are represented, as those of the restaurant problem.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DataSetSpecification
    {
        private readonly List<String> attributeNames = new List<String>();
        private readonly Dictionary<String, List<String>> possibleValues = new Dictionary<String, List<String>>();
        private String targetAttribute;

        /**
         * Checks that a list of raw values has one value for each attribute,
         * and that each value is one of the possible values of its attribute.
         */
        public bool isValid(List<String> uncheckedAttributes)
        {
            if (attributeNames.Count != uncheckedAttributes.Count)
            {
                throw new ArgumentException("size mismatch specsize = " + attributeNames.Count
                        + " attributes size = " + uncheckedAttributes.Count);
            }
            for (int i = 0; i < attributeNames.Count; i++)
            {
                if (!possibleValues[attributeNames[i]].Contains(uncheckedAttributes[i]))
                {
                    return false;
                }
            }
            return true;
        }

        /**
         * @return the name of the target attribute.
         */
        public String getTarget()
        {
            return targetAttribute;
        }

        /**
         * @param target
         *            the name of the target attribute.
         */
        public void setTarget(String target)
        {
            this.targetAttribute = target;
        }

        public List<String> getPossibleAttributeValues(String attributeName)
        {
            if (possibleValues.TryGetValue(attributeName, out List<String> values))
            {
                return values;
            }
            throw new ArgumentException("No such attribute " + attributeName);
        }

        public List<String> getAttributeNames()
        {
            return new List<String>(attributeNames);
        }

        /**
         * Defines an attribute with its possible values. The target attribute
         * defaults to the last attribute defined.
         */
        public void defineStringAttribute(String name, String[] attributeValues)
        {
            attributeNames.Add(name);
            possibleValues[name] = new List<String>(attributeValues);
            setTarget(name);
        }
    }
}
