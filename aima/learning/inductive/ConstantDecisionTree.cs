using System.Text;
using aima.core.learning.framework;
using aima.core.util;

namespace aima.core.learning.inductive
{
    /**
     * A leaf of a decision tree, such as "Yes" or "No".
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public class ConstantDecisionTree : DecisionTree
    {
        private readonly String value;

        public ConstantDecisionTree(String value)
        {
            this.value = value;
        }

        public String getValue()
        {
            return value;
        }

        public override void addLeaf(String attributeValue, String decision)
        {
            throw new InvalidOperationException("cannot add Leaf to ConstantDecisionTree");
        }

        public override void addNode(String attributeValue, DecisionTree tree)
        {
            throw new InvalidOperationException("cannot add Node to ConstantDecisionTree");
        }

        public override String predict(Example e)
        {
            return value;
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
            return value == ((ConstantDecisionTree)o).value;
        }

        public override int GetHashCode()
        {
            return value.GetHashCode();
        }

        public override String ToString()
        {
            return "DECISION -> " + value;
        }

        public override String ToString(int depth, StringBuilder buf)
        {
            buf.Append(Util.ntimes("\t", depth + 1));
            buf.Append("DECISION -> " + value + "\n");
            return buf.ToString();
        }
    }
}
