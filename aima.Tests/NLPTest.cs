using System.Collections.Generic;
using System.Linq;
using aima.core.nlp.data.grammars;
using aima.core.nlp.parsing;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class NLPTest
    {
        private static List<string> words(string sentence)
        {
            return sentence.Split(' ').ToList();
        }

        // CYK-PARSE (Figure 23.5)

        [Fact]
        public void Subspans()
        {
            Assert.Equal(new List<(int, int, int)> { (1, 1, 2), (2, 2, 3), (1, 1, 3), (1, 2, 3) },
                    CYK.subspans(3).ToList());
            Assert.Empty(CYK.subspans(1));
        }

        [Fact]
        public void CYKParseOfTheExampleGrammar()
        {
            CYK cyk = new CYK();
            Dictionary<(string, int, int), Tree> T = cyk.cykParse(words("the robot is good"),
                    ProbCNFGrammarExamples.buildExampleGrammar(), out Dictionary<(string, int, int), double> P);
            Assert.Equal(0.5, P[("Article", 1, 1)], 12);
            Assert.Equal(0.5 * 0.4 * 0.6, P[("NP", 1, 2)], 12);
            Assert.Equal(0.5 * 0.5 * 0.5, P[("VP", 3, 4)], 12);
            Assert.Equal(0.12 * 0.125, P[("S", 1, 4)], 12);
            Assert.Equal("(S (NP (Article the) (Noun robot)) (VP (Verb is) (Adjective good)))", T[("S", 1, 4)].ToString());
            Assert.Equal(new Tree("NP", new Tree("Article", "the"), new Tree("Noun", "robot")), T[("NP", 1, 2)]);
            // no S spans the first three words
            Assert.False(T.ContainsKey(("S", 1, 3)));
            Assert.False(P.ContainsKey(("S", 1, 3)));
        }

        [Fact]
        public void CYKParseOfTheTrivialGrammar()
        {
            CYK cyk = new CYK();
            ProbCNFGrammar grammar = ProbCNFGrammarExamples.buildTrivialGrammar();
            Dictionary<(string, int, int), Tree> T = cyk.cykParse(words("the man liked a woman"), grammar,
                    out Dictionary<(string, int, int), double> P);
            Assert.True(P[("S", 1, 5)] > 0);
            Assert.Equal(0.05 * 0.3 * 0.05, P[("S", 1, 5)], 12);
            Assert.Equal("(S (NP (ARTICLE the) (NOUN man)) (VP (VERB liked) (NP (ARTICLE a) (NOUN woman))))",
                    T[("S", 1, 5)].ToString());

            // "saw" is a noun and a verb: the verb makes the sentence
            T = cyk.cykParse(words("the man saw a table"), grammar, out P);
            Assert.Equal(0.2, P[("NOUN", 3, 3)], 12);
            Assert.Equal(0.3, P[("VERB", 3, 3)], 12);
            Assert.Equal("(VP (VERB saw) (NP (ARTICLE a) (NOUN table)))", T[("VP", 3, 5)].ToString());

            // not a sentence
            T = cyk.cykParse(words("the man a woman"), grammar, out P);
            Assert.False(T.ContainsKey(("S", 1, 4)));
            // an unknown word has no lexical category
            T = cyk.cykParse(words("the wumpus liked a woman"), grammar);
            Assert.False(T.ContainsKey(("S", 1, 5)));
            Assert.True(T.ContainsKey(("VP", 3, 5)));
        }

        // SENTENCE-TREE (Figure 23.8)

        [Fact]
        public void SentenceTree()
        {
            Tree tree = Treebank.sentenceTree();
            Assert.Equal("S", tree.getRoot());
            Assert.Equal("Her eyes were glazed as if she did n't hear or even see him .",
                    string.Join(" ", Treebank.treeWords(tree)));
            SortedDictionary<string, List<string>> traces = Treebank.treeTraces(tree);
            Assert.Equal(new List<string> { "1", "2" }, traces.Keys.ToList());
            Assert.Equal(new List<string> { "him" }, traces["1"]);
            Assert.Equal(new List<string> { "Her", "eyes" }, traces["2"]);
            // the bracketed notation reads back as the same tree
            Assert.Equal(tree, Treebank.parseTreebank(tree.ToString()));
            Assert.Equal(tree.GetHashCode(), Treebank.parseTreebank(tree.ToString()).GetHashCode());

            Tree t = Treebank.parseTreebank("(S (NP I) (VP saw (NP it)))");
            Assert.Equal(new List<string> { "I", "saw", "it" }, Treebank.treeWords(t));
            Assert.Empty(Treebank.treeTraces(t));
            Assert.Equal(new Tree("S", new Tree("NP", "I"), new Tree("VP", "saw", new Tree("NP", "it"))), t);
            Assert.NotEqual(tree, t);
        }

        // Edge cases

        [Fact]
        public void CYKParseOfNoWordsAndOfOneWord()
        {
            CYK cyk = new CYK();
            ProbCNFGrammar grammar = ProbCNFGrammarExamples.buildExampleGrammar();
            Assert.Empty(cyk.cykParse(new List<string>(), grammar, out Dictionary<(string, int, int), double> P));
            Assert.Empty(P);
            // a single word has only its lexical categories, and no sentence
            Dictionary<(string, int, int), Tree> T = cyk.cykParse(words("robot"), grammar, out P);
            Assert.All(T.Keys, k => Assert.Equal((1, 1), (k.Item2, k.Item3)));
            Assert.False(T.ContainsKey(("S", 1, 1)));
            // an unknown word has no category at all
            Assert.Empty(cyk.cykParse(words("wumpus"), grammar));
        }

        [Fact]
        public void TreebankOfASingleWordAndOfNothing()
        {
            Tree leaf = Treebank.parseTreebank("(NP it)");
            Assert.Equal("NP", leaf.getRoot());
            Assert.Equal(new List<string> { "it" }, Treebank.treeWords(leaf));
            Assert.Empty(Treebank.treeTraces(leaf));
            // no text is no tree
            Assert.Throws<System.ArgumentException>(() => Treebank.parseTreebank(""));
            Assert.Throws<System.ArgumentException>(() => Treebank.parseTreebank("(S"));
        }
    }
}
