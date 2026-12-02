using aima.core.nlp.parsing;

namespace aima.core.nlp.data.grammars
{
    /**
     * Example probabilistic grammars in Chomsky Normal Form, for testing and
     * demonstrating CYK-PARSE.
     *
     * @author Donato Meoli
     * @author Jonathon Belotti
     */
    public class ProbCNFGrammarExamples
    {
        /**
         * A small phrase-structure grammar with the "trivial lexicon" of
         * aima-java, in which "saw" is both a noun and a verb.
         */
        public static ProbCNFGrammar buildTrivialGrammar()
        {
            ProbCNFGrammar g = new ProbCNFGrammar()
                    .addGrammarRule("S", "NP", "VP", 1.0)
                    .addGrammarRule("NP", "ARTICLE", "NOUN", 0.5)
                    .addGrammarRule("NP", "PRONOUN", "ADVERB", 0.5)
                    .addGrammarRule("VP", "VERB", "NP", 1.0);
            addLexicalRules(g, "ARTICLE", "the", 0.5, "a", 0.5);
            addLexicalRules(g, "NOUN", "man", 0.2, "woman", 0.2, "table", 0.2, "shoelace", 0.2, "saw", 0.2);
            addLexicalRules(g, "PRONOUN", "i", 0.4, "you", 0.4, "it", 0.2);
            addLexicalRules(g, "VERB", "saw", 0.3, "liked", 0.3, "feel", 0.4);
            addLexicalRules(g, "ADVERB", "happily", 0.3, "sadly", 0.2, "morosely", 0.5);
            return g;
        }

        /**
         * The grammar E_Prob_Chomsky of aima-python.
         */
        public static ProbCNFGrammar buildExampleGrammar()
        {
            ProbCNFGrammar g = new ProbCNFGrammar()
                    .addGrammarRule("S", "NP", "VP", 1.0)
                    .addGrammarRule("NP", "Article", "Noun", 0.6)
                    .addGrammarRule("NP", "Adjective", "Noun", 0.4)
                    .addGrammarRule("VP", "Verb", "NP", 0.5)
                    .addGrammarRule("VP", "Verb", "Adjective", 0.5);
            addLexicalRules(g, "Article", "the", 0.5, "a", 0.25, "an", 0.25);
            addLexicalRules(g, "Noun", "robot", 0.4, "sheep", 0.4, "fence", 0.2);
            addLexicalRules(g, "Adjective", "good", 0.5, "new", 0.2, "sad", 0.3);
            addLexicalRules(g, "Verb", "is", 0.5, "say", 0.3, "are", 0.2);
            return g;
        }

        // the lexical rules X -> word [p] of the (word, p) pairs
        private static void addLexicalRules(ProbCNFGrammar g, String X, params Object[] wordsAndProbabilities)
        {
            for (int i = 0; i < wordsAndProbabilities.Length; i += 2)
            {
                g.addLexicalRule(X, (String)wordsAndProbabilities[i], (double)wordsAndProbabilities[i + 1]);
            }
        }
    }
}
