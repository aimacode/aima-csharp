using System.Text;

namespace aima.core.nlp.parsing
{
    /**
     * A parse tree: a root label, such as S or NP, and a list of leaves, each
     * either a word (a string) or a subtree.
     *
     * @author Donato Meoli
     */
    public class Tree
    {
        private readonly String root;
        private readonly List<Object> leaves;

        /**
         * @param root
         *            the label of the root.
         * @param leaves
         *            the leaves, strings (words) or trees.
         */
        public Tree(String root, params Object[] leaves)
        {
            foreach (Object leaf in leaves)
            {
                if (!(leaf is String) && !(leaf is Tree))
                {
                    throw new ArgumentException("a leaf is a word or a tree: " + leaf);
                }
            }
            this.root = root;
            this.leaves = new List<Object>(leaves);
        }

        public String getRoot()
        {
            return root;
        }

        public List<Object> getLeaves()
        {
            return new List<Object>(leaves);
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
            Tree other = (Tree)o;
            return root == other.root && leaves.SequenceEqual(other.leaves);
        }

        public override int GetHashCode()
        {
            int hashCode = root.GetHashCode();
            foreach (Object leaf in leaves)
            {
                hashCode = unchecked(31 * hashCode + leaf.GetHashCode());
            }
            return hashCode;
        }

        /**
         * @return the tree in the bracketed notation of the Penn Treebank,
         *         e.g., (S (NP I) (VP saw (NP it))).
         */
        public override String ToString()
        {
            StringBuilder buf = new StringBuilder("(").Append(root);
            foreach (Object leaf in leaves)
            {
                buf.Append(' ').Append(leaf);
            }
            return buf.Append(')').ToString();
        }
    }
}
