namespace aima.core.nlp.parsing
{
    /**
     * A probabilistic context-free grammar in Chomsky Normal Form, the input
     * of CYK-PARSE: its rules are either lexical rules X &rarr; word [p] or
     * grammar rules X &rarr; Y Z [p].
     *
     * @author Donato Meoli
     * @author Jonathon Belotti (thundergolfer)
     */
    public class ProbCNFGrammar
    {
        private readonly List<String> words = new List<String>();
        private readonly Dictionary<String, List<Tuple<String, double>>> lexicalRules =
                new Dictionary<String, List<Tuple<String, double>>>();
        private readonly List<Tuple<String, String, String, double>> grammarRules =
                new List<Tuple<String, String, String, double>>();

        /**
         * Adds the lexical rule X &rarr; word [p].
         */
        public ProbCNFGrammar addLexicalRule(String X, String word, double p)
        {
            if (!lexicalRules.TryGetValue(word, out List<Tuple<String, double>> rules))
            {
                rules = new List<Tuple<String, double>>();
                lexicalRules[word] = rules;
                words.Add(word);
            }
            rules.Add(Tuple.Create(X, p));
            return this;
        }

        /**
         * Adds the grammar rule X &rarr; Y Z [p].
         */
        public ProbCNFGrammar addGrammarRule(String X, String Y, String Z, double p)
        {
            grammarRules.Add(Tuple.Create(X, Y, Z, p));
            return this;
        }

        /**
         * LEXICALRULES(word): an (X, p) pair for each rule X &rarr; word [p].
         */
        public List<Tuple<String, double>> getLexicalRules(String word)
        {
            if (lexicalRules.TryGetValue(word, out List<Tuple<String, double>> rules))
            {
                return new List<Tuple<String, double>>(rules);
            }
            return new List<Tuple<String, double>>();
        }

        /**
         * GRAMMARRULES: an (X, Y, Z, p) tuple for each rule X &rarr; Y Z [p].
         */
        public List<Tuple<String, String, String, double>> getGrammarRules()
        {
            return new List<Tuple<String, String, String, double>>(grammarRules);
        }

        /**
         * @return the words of the lexical rules, in the order they were
         *         added.
         */
        public List<String> getWords()
        {
            return new List<String>(words);
        }
    }
}
