namespace aima.core.nlp.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 23.5 (3rd
     * Edition: Figure 23.5, page 894).<br>
     * <br>
     *
     * <pre>
     * function CYK-PARSE(words, grammar) returns a table of parse trees
     *   inputs: words, a list of words
     *           grammar, a structure with LEXICALRULES and GRAMMARRULES
     *   T &lt;- a table   // T[X, i, k] is most probable X tree spanning words<sub>i:k</sub>
     *   P &lt;- a table, initially all 0   // P[X, i, k] is probability of tree T[X, i, k]
     *   // Insert lexical categories for each word.
     *   for i = 1 to LEN(words) do
     *     for each (X, p) in grammar.LEXICALRULES(words<sub>i</sub>) do
     *       P[X, i, i] &lt;- p
     *       T[X, i, i] &lt;- TREE(X, words<sub>i</sub>)
     *   // Construct X<sub>i:k</sub> from Y<sub>i:j</sub> + Z<sub>j+1:k</sub>, shortest spans first.
     *   for each (i, j, k) in SUBSPANS(LEN(words)) do
     *     for each (X, Y, Z, p) in grammar.GRAMMARRULES do
     *       PYZ &lt;- P[Y, i, j] &times; P[Z, j + 1, k] &times; p
     *       if PYZ &gt; P[X, i, k] do
     *         P[X, i, k] &lt;- PYZ
     *         T[X, i, k] &lt;- TREE(X, T[Y, i, j], T[Z, j + 1, k])
     *   return T
     *
     * function SUBSPANS(N) yields (i, j, k) tuples
     *   for length = 2 to N do
     *     for i = 1 to N + 1 - length do
     *       k &lt;- i + length - 1
     *       for j = i to k - 1 do
     *         yield (i, j, k)
     * </pre>
     *
     * Figure 23.5 The CYK algorithm for parsing. Given a sequence of words, it
     * finds the most probable parse tree for the sequence and its
     * subsequences. The table P[X, i, k] gives the probability of the most
     * probable tree of category X spanning words<sub>i:k</sub>. The output
     * table T[X, i, k] contains the most probable tree of category X spanning
     * positions i to k inclusive. The function SUBSPANS returns all tuples (i,
     * j, k) covering a span of words<sub>i:k</sub>, with i &le; j &lt; k,
     * listing the tuples by increasing length of the i : k span, so that when
     * we go to combine two shorter spans into a longer one, the shorter spans
     * are already in the table. LEXICALRULES(word) returns a collection of (X,
     * p) pairs, one for each rule of the form X &rarr; word [p], and
     * GRAMMARRULES gives (X, Y, Z, p) tuples, one for each grammar rule of the
     * form X &rarr; Y Z [p].<br>
     * <br>
     * Note: the positions of the words are counted from 1, as in the
     * pseudocode, and the 3rd edition returns only the table P, here given by
     * {@link #cykParse(List, ProbCNFGrammar, out Dictionary)}.
     *
     * @author Donato Meoli
     * @author Jonathon Belotti (thundergolfer)
     */
    public class CYK
    {
        // function CYK-PARSE(words, grammar) returns a table of parse trees
        public Dictionary<(String, int, int), Tree> cykParse(List<String> words, ProbCNFGrammar grammar)
        {
            return cykParse(words, grammar, out Dictionary<(String, int, int), double> P);
        }

        /**
         * CYK-PARSE, which also returns the table P of the probabilities of
         * the trees.
         */
        public Dictionary<(String, int, int), Tree> cykParse(List<String> words, ProbCNFGrammar grammar,
                out Dictionary<(String, int, int), double> P)
        {
            // T <- a table
            Dictionary<(String, int, int), Tree> T = new Dictionary<(String, int, int), Tree>();
            // P <- a table, initially all 0
            P = new Dictionary<(String, int, int), double>();
            // Insert lexical categories for each word.
            // for i = 1 to LEN(words) do
            for (int i = 1; i <= words.Count; i++)
            {
                // for each (X, p) in grammar.LEXICALRULES(words_i) do
                foreach (Tuple<String, double> rule in grammar.getLexicalRules(words[i - 1]))
                {
                    // P[X, i, i] <- p
                    P[(rule.Item1, i, i)] = rule.Item2;
                    // T[X, i, i] <- TREE(X, words_i)
                    T[(rule.Item1, i, i)] = new Tree(rule.Item1, words[i - 1]);
                }
            }
            // Construct X_i:k from Y_i:j + Z_j+1:k, shortest spans first.
            // for each (i, j, k) in SUBSPANS(LEN(words)) do
            foreach ((int i, int j, int k) in subspans(words.Count))
            {
                // for each (X, Y, Z, p) in grammar.GRAMMARRULES do
                foreach (Tuple<String, String, String, double> rule in grammar.getGrammarRules())
                {
                    String X = rule.Item1, Y = rule.Item2, Z = rule.Item3;
                    // PYZ <- P[Y, i, j] x P[Z, j + 1, k] x p
                    double PYZ = P.GetValueOrDefault((Y, i, j)) * P.GetValueOrDefault((Z, j + 1, k)) * rule.Item4;
                    // if PYZ > P[X, i, k] do
                    if (PYZ > P.GetValueOrDefault((X, i, k)))
                    {
                        // P[X, i, k] <- PYZ
                        P[(X, i, k)] = PYZ;
                        // T[X, i, k] <- TREE(X, T[Y, i, j], T[Z, j + 1, k])
                        T[(X, i, k)] = new Tree(X, T[(Y, i, j)], T[(Z, j + 1, k)]);
                    }
                }
            }
            // return T
            return T;
        }

        /**
         * The inside algorithm (Section 23.3): the probability P(words) that
         * the grammar assigns to the sentence, summed over all its parse trees
         * with root S, by the dynamic program of CYK-PARSE with a sum in place
         * of the max, so that P[X, i, k] is the probability that X derives the
         * words i to k. A grammar that is not in Chomsky normal form is first
         * converted with ChomskyNormalForm.toCNF, which keeps the probability
         * of every sentence.
         */
        public double insideProbability(List<String> words, ProbGrammar grammar, String S = "S")
        {
            HashSet<String> symbols = new HashSet<String>(grammar.getNonterminals().Concat(grammar.getLexicalCategories()));
            bool cnf = grammar.getNonterminals().All(X => grammar.rewritesFor(X)
                .All(r => r.rhs.Count == 2 && r.rhs.All(symbols.Contains)));
            return insideProbability(words, (cnf ? grammar : ChomskyNormalForm.toCNF(grammar, S)).toProbCNFGrammar(), S);
        }

        /**
         * The inside algorithm on a grammar in Chomsky normal form.
         */
        public double insideProbability(List<String> words, ProbCNFGrammar grammar, String S = "S")
        {
            Dictionary<(String, int, int), double> P = new Dictionary<(String, int, int), double>();
            for (int i = 1; i <= words.Count; i++)
            {
                foreach (Tuple<String, double> rule in grammar.getLexicalRules(words[i - 1]))
                {
                    P[(rule.Item1, i, i)] = P.GetValueOrDefault((rule.Item1, i, i)) + rule.Item2;
                }
            }
            foreach ((int i, int j, int k) in subspans(words.Count))
            {
                foreach (Tuple<String, String, String, double> rule in grammar.getGrammarRules())
                {
                    double PYZ = P.GetValueOrDefault((rule.Item2, i, j)) * P.GetValueOrDefault((rule.Item3, j + 1, k))
                        * rule.Item4;
                    if (PYZ > 0)
                    {
                        P[(rule.Item1, i, k)] = P.GetValueOrDefault((rule.Item1, i, k)) + PYZ;
                    }
                }
            }
            return P.GetValueOrDefault((S, 1, words.Count));
        }

        // function SUBSPANS(N) yields (i, j, k) tuples
        public static IEnumerable<(int, int, int)> subspans(int N)
        {
            // for length = 2 to N do
            for (int length = 2; length <= N; length++)
            {
                // for i = 1 to N + 1 - length do
                for (int i = 1; i <= N + 1 - length; i++)
                {
                    // k <- i + length - 1
                    int k = i + length - 1;
                    // for j = i to k - 1 do
                    for (int j = i; j <= k - 1; j++)
                    {
                        // yield (i, j, k)
                        yield return (i, j, k);
                    }
                }
            }
        }
    }
}
