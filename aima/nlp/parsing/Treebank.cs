namespace aima.core.nlp.parsing
{
    /**
     * Trees in the bracketed notation of the Penn Treebank, with the
     * annotated tree of Figure 23.8.
     *
     * @author Donato Meoli
     */
    public class Treebank
    {
        /**
         * Reads a tree in the bracketed notation of the Penn Treebank, e.g.,
         * (S (NP-2 Her eyes) (VP were ...)), into a Tree whose leaves are the
         * words and the subtrees.
         */
        public static Tree parseTreebank(String text)
        {
            String[] tokens = text.Replace("(", " ( ").Replace(")", " ) ")
                    .Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            int end;
            Tree tree = read(tokens, 0, out end);
            if (end != tokens.Length)
            {
                throw new ArgumentException("text after the end of the tree");
            }
            return tree;
        }

        /**
         * @return the words of a tree, left to right, without the traces such
         *         as *-1.
         */
        public static List<String> treeWords(Tree tree)
        {
            List<String> words = new List<String>();
            foreach (Object leaf in tree.getLeaves())
            {
                if (leaf is Tree)
                {
                    words.AddRange(treeWords((Tree)leaf));
                }
                else if (!((String)leaf).StartsWith("*"))
                {
                    words.Add((String)leaf);
                }
            }
            return words;
        }

        /**
         * @return a map from the index of every trace (the n in *-n) to the
         *         words of the constituent labelled with -n, the phrase that
         *         moved there, the indices in increasing order.
         */
        public static SortedDictionary<String, List<String>> treeTraces(Tree tree)
        {
            Dictionary<String, List<String>> labelled = new Dictionary<String, List<String>>();
            HashSet<String> traces = new HashSet<String>();
            visit(tree, labelled, traces);
            SortedDictionary<String, List<String>> result = new SortedDictionary<String, List<String>>(StringComparer.Ordinal);
            foreach (String n in traces)
            {
                if (labelled.TryGetValue(n, out List<String> words))
                {
                    result[n] = words;
                }
            }
            return result;
        }

        /**
         * Artificial Intelligence A Modern Approach (4th Edition): Figure 23.8
         * (3rd Edition: Figure 23.6, page 895).<br>
         * <br>
         *
         * <pre>
         * [ [S [NP-2 Her eyes]
         *      [VP were
         *          [VP glazed
         *              [NP *-2]
         *              [SBAR-ADV as if
         *                  [S [NP she]
         *                     [VP did n't
         *                         [VP [VP hear [NP *-1]]
         *                             or
         *                             [VP [ADVP even] see [NP *-1]]
         *                             [NP-1 him]]]]]]]]
         *   .]
         * </pre>
         *
         * Figure 23.8 Annotated tree for the sentence "Her eyes were glazed as
         * if she didn't hear or even see him." from the Penn Treebank. Note a
         * grammatical phenomenon we have not covered yet: the movement of a
         * phrase from one part of the tree to another. This tree analyzes the
         * phrase "hear or even see him" as consisting of two constituent VPs,
         * [VP hear [NP *-1]] and [VP [ADVP even] see [NP *-1]], both of which
         * have a missing object, denoted *-1, which refers to the NP labeled
         * elsewhere in the tree as [NP-1 him]. Similarly, the [NP *-2] refers
         * to the [NP-2 Her eyes].<br>
         * <br>
         * Note: the outer brackets of the figure are dropped, and the full stop
         * is the last leaf of the S.
         */
        public static Tree sentenceTree()
        {
            return parseTreebank(
                    "(S (NP-2 Her eyes)"
                    + "   (VP were"
                    + "       (VP glazed"
                    + "           (NP *-2)"
                    + "           (SBAR-ADV as if"
                    + "               (S (NP she)"
                    + "                  (VP did n't"
                    + "                      (VP (VP hear (NP *-1))"
                    + "                          or"
                    + "                          (VP (ADVP even) see (NP *-1))"
                    + "                          (NP-1 him)))))))"
                    + "   .)");
        }

        // PRIVATE

        private static Tree read(String[] tokens, int i, out int next)
        {
            if (i + 1 >= tokens.Length || tokens[i] != "(")
            {
                throw new ArgumentException("a tree starts with (");
            }
            String root = tokens[i + 1];
            List<Object> children = new List<Object>();
            i += 2;
            while (i < tokens.Length && tokens[i] != ")")
            {
                if (tokens[i] == "(")
                {
                    children.Add(read(tokens, i, out i));
                }
                else
                {
                    children.Add(tokens[i]);
                    i++;
                }
            }
            if (i >= tokens.Length)
            {
                throw new ArgumentException("a tree ends with )");
            }
            next = i + 1;
            return new Tree(root, children.ToArray());
        }

        private static void visit(Tree t, Dictionary<String, List<String>> labelled, HashSet<String> traces)
        {
            // the index n of a label such as NP-2
            int dash = t.getRoot().LastIndexOf('-');
            if (dash > 0)
            {
                String index = t.getRoot().Substring(dash + 1);
                if (index.Length > 0 && index.All(char.IsDigit))
                {
                    labelled[index] = treeWords(t);
                }
            }
            foreach (Object leaf in t.getLeaves())
            {
                if (leaf is Tree)
                {
                    visit((Tree)leaf, labelled, traces);
                }
                else if (((String)leaf).StartsWith("*-"))
                {
                    traces.Add(((String)leaf).Substring(2));
                }
            }
        }
    }
}
