using System.Text;

namespace aima.core.learning.framework
{
    /**
     * An example: the values of the attributes of an object and, among them,
     * the value of the target attribute.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class Example
    {
        private readonly Dictionary<String, String> attributes;
        private readonly String targetAttribute;

        public Example(Dictionary<String, String> attributes, String targetAttribute)
        {
            this.attributes = attributes;
            this.targetAttribute = targetAttribute;
        }

        public String getAttributeValueAsString(String attributeName)
        {
            if (attributes.TryGetValue(attributeName, out String value))
            {
                return value;
            }
            throw new ArgumentException("No such attribute " + attributeName);
        }

        public String targetValue()
        {
            return getAttributeValueAsString(targetAttribute);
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
            Example other = (Example)o;
            if (attributes.Count != other.attributes.Count)
            {
                return false;
            }
            foreach (KeyValuePair<String, String> attribute in attributes)
            {
                if (!other.attributes.TryGetValue(attribute.Key, out String value) || value != attribute.Value)
                {
                    return false;
                }
            }
            return true;
        }

        public override int GetHashCode()
        {
            // a sum, so that it does not depend on the order of the attributes
            int hashCode = 0;
            foreach (KeyValuePair<String, String> attribute in attributes)
            {
                hashCode = unchecked(hashCode + (attribute.Key.GetHashCode() ^ attribute.Value.GetHashCode()));
            }
            return hashCode;
        }

        public override String ToString()
        {
            StringBuilder buf = new StringBuilder("{");
            String sep = "";
            foreach (KeyValuePair<String, String> attribute in attributes)
            {
                buf.Append(sep).Append(attribute.Key).Append('=').Append(attribute.Value);
                sep = ", ";
            }
            return buf.Append('}').ToString();
        }
    }
}
