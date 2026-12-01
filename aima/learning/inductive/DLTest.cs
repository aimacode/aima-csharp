using System.Text;
using aima.core.learning.framework;

namespace aima.core.learning.inductive
{
    /**
     * A test of a decision list: a conjunction of attribute = value literals.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DLTest
    {
        // the attribute = value literals, in the order they are added
        private readonly List<KeyValuePair<String, String>> attrValues = new List<KeyValuePair<String, String>>();

        public void add(String nta, String ntaValue)
        {
            attrValues.RemoveAll(av => av.Key == nta);
            attrValues.Add(new KeyValuePair<String, String>(nta, ntaValue));
        }

        public bool matches(Example e)
        {
            foreach (KeyValuePair<String, String> av in attrValues)
            {
                if (!av.Value.Equals(e.getAttributeValueAsString(av.Key)))
                {
                    return false;
                }
            }
            return true;
        }

        public DataSet matchedExamples(DataSet ds)
        {
            DataSet matched = ds.emptyDataSet();
            foreach (Example e in ds.examples)
            {
                if (matches(e))
                {
                    matched.add(e);
                }
            }
            return matched;
        }

        public DataSet unmatchedExamples(DataSet ds)
        {
            DataSet unmatched = ds.emptyDataSet();
            foreach (Example e in ds.examples)
            {
                if (!matches(e))
                {
                    unmatched.add(e);
                }
            }
            return unmatched;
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
            List<KeyValuePair<String, String>> other = ((DLTest)o).attrValues;
            return attrValues.Count == other.Count && attrValues.All(other.Contains);
        }

        public override int GetHashCode()
        {
            int hashCode = 0;
            foreach (KeyValuePair<String, String> av in attrValues)
            {
                hashCode = unchecked(hashCode + (av.Key.GetHashCode() ^ av.Value.GetHashCode()));
            }
            return hashCode;
        }

        public override String ToString()
        {
            StringBuilder buf = new StringBuilder();
            buf.Append("IF  ");
            foreach (KeyValuePair<String, String> av in attrValues)
            {
                buf.Append(av.Key + " = ");
                buf.Append(av.Value + " ");
            }
            buf.Append(" DECISION ");
            return buf.ToString();
        }
    }
}
