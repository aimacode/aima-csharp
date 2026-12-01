using System.Text;
using aima.core.learning.framework;
using aima.core.util;

namespace aima.core.learning.inductive
{
    /**
     * A decision tree: each internal node tests an attribute, and each of its
     * branches is labelled with a value of the attribute. The leaves are
     * {@link ConstantDecisionTree}s.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class DecisionTree
    {
        private readonly String attributeName;

        // each node modelled as a map of attribute value to decision tree, the
        // values kept in the order the branches are added
        private readonly List<String> attributeValues = new List<String>();
        private readonly Dictionary<String, DecisionTree> nodes = new Dictionary<String, DecisionTree>();

        protected DecisionTree()
        {

        }

        public DecisionTree(String attributeName)
        {
            this.attributeName = attributeName;
        }

        public virtual void addLeaf(String attributeValue, String decision)
        {
            addNode(attributeValue, new ConstantDecisionTree(decision));
        }

        public virtual void addNode(String attributeValue, DecisionTree tree)
        {
            if (!nodes.ContainsKey(attributeValue))
            {
                attributeValues.Add(attributeValue);
            }
            nodes[attributeValue] = tree;
        }

        public virtual String predict(Example e)
        {
            String attrValue = e.getAttributeValueAsString(attributeName);
            if (nodes.TryGetValue(attrValue, out DecisionTree tree))
            {
                return tree.predict(e);
            }
            throw new InvalidOperationException("no node exists for attribute value " + attrValue);
        }

        /**
         * @return the subtree of the branch labelled with the value, or null.
         */
        public DecisionTree getNode(String attributeValue)
        {
            return nodes.GetValueOrDefault(attributeValue);
        }

        public static DecisionTree getStumpFor(DataSet ds, String attributeName, String attributeValue,
                String returnValueIfMatched, List<String> unmatchedValues, String returnValueIfUnmatched)
        {
            DecisionTree dt = new DecisionTree(attributeName);
            dt.addLeaf(attributeValue, returnValueIfMatched);
            foreach (String unmatchedValue in unmatchedValues)
            {
                dt.addLeaf(unmatchedValue, returnValueIfUnmatched);
            }
            return dt;
        }

        /**
         * @return a stump for each value of each attribute, which returns the
         *         first value if the attribute has that value and the second
         *         one otherwise.
         */
        public static List<DecisionTree> getStumpsFor(DataSet ds, String returnValueIfMatched,
                String returnValueIfUnmatched)
        {
            List<DecisionTree> trees = new List<DecisionTree>();
            foreach (String attribute in ds.getNonTargetAttributes())
            {
                foreach (String value in ds.getPossibleAttributeValues(attribute))
                {
                    List<String> unmatchedValues = Util.removeFrom(ds.getPossibleAttributeValues(attribute), value);
                    trees.Add(getStumpFor(ds, attribute, value, returnValueIfMatched, unmatchedValues,
                            returnValueIfUnmatched));
                }
            }
            return trees;
        }

        /**
         * @return Returns the attributeName.
         */
        public String getAttributeName()
        {
            return attributeName;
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
            DecisionTree other = (DecisionTree)o;
            if (attributeName != other.attributeName || nodes.Count != other.nodes.Count)
            {
                return false;
            }
            foreach (KeyValuePair<String, DecisionTree> node in nodes)
            {
                if (!other.nodes.TryGetValue(node.Key, out DecisionTree subtree) || !node.Value.Equals(subtree))
                {
                    return false;
                }
            }
            return true;
        }

        public override int GetHashCode()
        {
            // a sum over the branches, so that it does not depend on their order
            int hashCode = attributeName.GetHashCode();
            foreach (KeyValuePair<String, DecisionTree> node in nodes)
            {
                hashCode = unchecked(hashCode + 31 * node.Key.GetHashCode() + node.Value.GetHashCode());
            }
            return hashCode;
        }

        public override String ToString()
        {
            return ToString(1, new StringBuilder());
        }

        public virtual String ToString(int depth, StringBuilder buf)
        {
            if (attributeName != null)
            {
                buf.Append(Util.ntimes("\t", depth));
                buf.Append(Util.ntimes("***", 1));
                buf.Append(attributeName + " \n");
                foreach (String attributeValue in attributeValues)
                {
                    buf.Append(Util.ntimes("\t", depth + 1));
                    buf.Append("+" + attributeValue);
                    buf.Append("\n");
                    buf.Append(nodes[attributeValue].ToString(depth + 1, new StringBuilder()));
                }
            }
            return buf.ToString();
        }
    }
}
