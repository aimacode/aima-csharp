using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.nlp.data.grammars;
using aima.core.nlp.hits;
using aima.core.nlp.parsing;
using aima.core.nlp.text;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class NaturalLanguageTest
    {
        // flatland.txt of aima-data
        private static readonly string FLATLAND = AimaData.readText("EN-text", "flatland.txt");

        private static List<string> Words(string s)
        {
            return s.Split(' ').ToList();
        }

        [Fact]
        public void RulesAndLexicon()
        {
            List<List<string>> rules = Grammar.parseRules("B C | D E");
            Assert.Equal(2, rules.Count);
            Assert.Equal(new List<string> { "B", "C" }, rules[0]);
            Assert.Equal(new List<string> { "D", "E" }, rules[1]);
            Assert.Equal(new List<string> { "the", "a", "an" }, Grammar.parseLexicon("the | a | an"));

            List<(List<string> rhs, double p)> probRules = ProbGrammar.parseProbRules("B C [0.3] | D E [0.7]");
            Assert.Equal(new List<string> { "B", "C" }, probRules[0].rhs);
            Assert.Equal(0.3, probRules[0].p);
            Assert.Equal(0.7, probRules[1].p);
            Assert.Equal(new List<(string, double)> { ("the", 0.5), ("a", 0.25), ("an", 0.25) },
                ProbGrammar.parseProbLexicon("the [0.5] | a [0.25] | an [0.25]"));
        }

        [Fact]
        public void Grammars()
        {
            Grammar g = new Grammar("Simplegram", new[] { ("A", "B C | D E"), ("B", "E | a | b c") },
                new[] { ("Article", "the | a | an"), ("Pronoun", "i | you | he") });
            Assert.Equal(2, g.rewritesFor("A").Count);
            Assert.True(g.isa("the", "Article"));
            Assert.False(g.isa("the", "Pronoun"));
            Assert.Equal(5, GrammarExamples.E_Chomsky().cnfRules().Count);
            Assert.Throws<InvalidOperationException>(() => g.cnfRules());

            Grammar simple = new Grammar("Simplegram", new[] { ("S", "Article | More | Pronoun"), ("More", "Article Pronoun | Pronoun Pronoun") },
                new[] { ("Article", "the | a | an"), ("Pronoun", "i | you | he") });
            Random random = new Random(0);
            for (int i = 0; i < 10; i++)
            {
                foreach (string token in simple.generateRandom(random).Split(' '))
                {
                    Assert.True(simple.isa(token, "Article") || simple.isa(token, "Pronoun"));
                }
            }
        }

        [Fact]
        public void ProbabilisticGrammars()
        {
            ProbGrammar g = new ProbGrammar("Simplegram",
                new[] { ("S", "Verb [0.5] | More [0.3] | Pronoun [0.1] | nobody is here [0.1]"), ("More", "Pronoun Verb [0.7] | Pronoun Pronoun [0.3]") },
                new[] { ("Verb", "am [0.5] | are [0.25] | is [0.25]"), ("Pronoun", "i [0.4] | you [0.3] | he [0.3]") });
            Random random = new Random(0);
            for (int i = 0; i < 10; i++)
            {
                (string sentence, double p) = g.generateRandom(random);
                Assert.True(sentence.Length > 0);
                Assert.InRange(p, 0.0, 1.0);
            }
            Assert.True(g.isa("am", "Verb"));
            Assert.Equal(5, GrammarExamples.E_Prob_Chomsky().cnfRules().Count);
            Assert.Equal(("S", "NP", "VP", 1.0), GrammarExamples.E_Prob_Chomsky().cnfRules()[0]);

            // the same CYK parse as the hand-written CNF grammar
            Dictionary<(string, int, int), Tree> T = new CYK().cykParse(Words("the robot is good"),
                GrammarExamples.E_Prob_Chomsky().toProbCNFGrammar(), out Dictionary<(string, int, int), double> P);
            Assert.Equal(0.12 * 0.125, P.GetValueOrDefault(("S", 1, 4)), 12);
            Assert.Equal("(S (NP (Article the) (Noun robot)) (VP (Verb is) (Adjective good)))",
                T.GetValueOrDefault(("S", 1, 4)).ToString());
        }

        [Fact]
        public void InsideProbability()
        {
            // a sentence with one parse tree: the inside probability is that
            // of CYK-PARSE
            ProbGrammar chomsky = GrammarExamples.E_Prob_Chomsky();
            new CYK().cykParse(Words("the robot is good"), chomsky.toProbCNFGrammar(),
                out Dictionary<(string, int, int), double> P);
            Assert.Equal(P[("S", 1, 4)], new CYK().insideProbability(Words("the robot is good"), chomsky), 12);
            Assert.Equal(1 * (0.6 * 0.5 * 0.4) * (0.5 * 0.5 * 0.5),
                new CYK().insideProbability(Words("the robot is good"), chomsky), 12);
            // a grammar that is not in CNF is converted first: "he is" has the
            // only parse S -> NP VP, NP -> Pronoun, VP -> Verb
            ProbGrammar eProb = GrammarExamples.E_Prob();
            Assert.Equal(0.6 * (0.2 * 0.3) * (0.3 * 0.5), new CYK().insideProbability(Words("he is"), eProb), 12);
            // the PP attaches to the VP or to the NP: the probability is the
            // sum of the two trees
            double he = 0.2 * 0.3, is_ = 0.3 * 0.5, theRobot = 0.15 * 0.5 * 0.4;
            double pp = 1 * 0.3 * (0.15 * 0.5 * 0.2);
            double vpAttachment = 0.15 * (0.2 * is_ * theRobot) * pp;
            double npAttachment = 0.2 * is_ * (0.15 * theRobot * pp);
            Assert.Equal(0.6 * he * (vpAttachment + npAttachment),
                new CYK().insideProbability(Words("he is the robot in the fence"), eProb), 12);
            // a sentence the grammar does not generate
            Assert.Equal(0.0, new CYK().insideProbability(Words("is he"), eProb));
        }

        [Fact]
        public void ChartParsing()
        {
            Chart chart = new Chart(GrammarExamples.E0());
            List<Chart.Edge> parses = chart.parses("the stench is in 2 2");
            Assert.Single(parses);
            Assert.Equal(0, parses[0].start);
            Assert.Equal(6, parses[0].end);
            Assert.Equal("S", parses[0].lhs);
            Assert.Empty(chart.parses("the stench is is in"));
            Assert.Single(new Chart(GrammarExamples.E_()).parses("the man saw a woman"));
            Assert.Single(new Chart(GrammarExamples.E_NP_()).parses("happy hairy man", "NP"));
        }

        [Fact]
        public void ParsingAsSearch()
        {
            TextParsing parsing = new TextParsing(GrammarExamples.E0());
            Assert.True(parsing.astarSearchParsing(Words("the wumpus is smelly")));
            Assert.True(parsing.beamSearchParsing(Words("the wumpus is smelly")));
            Assert.False(parsing.astarSearchParsing(Words("the is wupus smelly")));
            Assert.False(parsing.beamSearchParsing(Words("the is wupus smelly")));
        }

        private const string TEST_HTML = @"Keyword String 1: A man is a male human.
            Keyword String 2: Like most other male mammals, a man inherits an
            X from his mom and a Y from his dad.
            Links:
            href=""https://google.com.au""
            < href=""/wiki/TestThing"" > href=""/wiki/TestBoy""
            href=""/wiki/TestLiving"" href=""/wiki/TestMan"" >";
        private const string TEST_HTML2 = "a mom and a dad";

        private static HITS Pages(int others = 0)
        {
            List<Page> pages = new List<Page>
            {
                new Page("A", new List<string> { "B", "C", "E" }, new List<string> { "D" }, 1, 6),
                new Page("B", new List<string> { "E" }, new List<string> { "A", "C", "D" }, 2, 5),
                new Page("C", new List<string> { "B", "E" }, new List<string> { "A", "D" }, 3, 4),
                new Page("D", new List<string> { "A", "B", "C", "E" }, new List<string>(), 4, 3),
                new Page("E", new List<string>(), new List<string> { "A", "B", "C", "D", "F" }, 5, 2),
                new Page("F", new List<string> { "E" }, new List<string>(), 6, 1)
            };
            Dictionary<string, string> content = new Dictionary<string, string>
            {
                { "A", TEST_HTML }, { "B", TEST_HTML2 }, { "C", TEST_HTML }, { "D", TEST_HTML2 }, { "E", TEST_HTML }, { "F", TEST_HTML2 }
            };
            // other indexed pages, not linked to the first ones
            for (int i = 0; i < others; i++)
            {
                pages.Add(new Page("X" + i, new List<string>(), new List<string>()));
                content["X" + i] = "";
            }
            return new HITS(pages, content);
        }

        [Fact]
        public void HITSHelpers()
        {
            HITS hits = Pages();
            Dictionary<string, Page> index = hits.getPagesIndex();
            Assert.Equal(new List<string> { "B", "C", "E" }, hits.determineInlinks(index.GetValueOrDefault("A")));
            Assert.Empty(hits.determineInlinks(index.GetValueOrDefault("E")));
            Assert.Equal(new List<string> { "E" }, hits.determineInlinks(index.GetValueOrDefault("F")));

            List<string> outlinks = hits.findOutlinks(index.GetValueOrDefault("A"), HITS.onlyWikipediaUrls);
            Assert.Contains("https://en.wikipedia.org/wiki/TestThing", outlinks);
            Assert.DoesNotContain("https://google.com.au", outlinks);

            Dictionary<string, Page> expanded = hits.expandPages(new Dictionary<string, Page> { { "F", index.GetValueOrDefault("F") } });
            Assert.Equal(new[] { "E", "F" }, expanded.Keys.OrderBy(k => k, StringComparer.Ordinal));
            expanded = hits.expandPages(new Dictionary<string, Page> { { "A", index.GetValueOrDefault("A") }, { "E", index.GetValueOrDefault("E") } });
            Assert.Equal(6, expanded.Count);

            Assert.Equal(new[] { "A", "C", "E" }, hits.relevantPages("his dad").Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Equal(6, hits.relevantPages("mom and dad").Count);
            Assert.Empty(hits.relevantPages("philosophy"));

            Assert.Equal(new List<string> { "B", "C", "E" }, hits.getInLinks(index.GetValueOrDefault("A")));
            Assert.Equal(new List<string> { "D" }, hits.getOutLinks(index.GetValueOrDefault("A")));
        }

        [Fact]
        public void NormalizeAndConvergence()
        {
            HITS hits = Pages();
            List<Page> pages = new[] { "A", "B", "C", "D", "E", "F" }.Select(a => hits.getPagesIndex().GetValueOrDefault(a)).ToList();
            HITS.normalize(pages);
            for (int i = 0; i < 6; i++)
            {
                Assert.Equal((i + 1) / Math.Sqrt(91), pages[i].hub, 12);
                Assert.Equal((6 - i) / Math.Sqrt(91), pages[i].authority, 12);
            }

            HITS.ConvergenceDetector convergence = new HITS.ConvergenceDetector(hits);
            Assert.False(convergence.detect());
            Assert.True(convergence.detect());
            foreach (Page p in pages)
            {
                p.hub += 0.0003;
                p.authority += 0.0004;
            }
            Assert.True(convergence.detect());
            foreach (Page p in pages)
            {
                p.hub += 3000000;
                p.authority += 3000000;
            }
            Assert.False(convergence.detect());
        }

        [Fact]
        public void HITSFindsTheHubAndTheAuthority()
        {
            HITS hits = Pages();
            List<Page> pages = hits.run("inherit");
            Assert.Equal(6, pages.Count);
            Page bestAuthority = pages.OrderByDescending(p => p.authority).First();
            Page bestHub = pages.OrderByDescending(p => p.hub).First();
            Assert.Equal("D", bestAuthority.getAddress());
            Assert.Equal("E", bestHub.getAddress());
        }

        [Fact]
        public void HITSConvergesOnTheQueryPages()
        {
            // convergence is measured on the pages of the query: many other
            // indexed pages, whose scores never change, must not stop the
            // iterations early
            List<Page> expected = Pages().run("inherit");
            List<Page> pages = Pages(1000).run("inherit");
            Assert.Equal(expected.Count, pages.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.Equal(expected[i].getAddress(), pages[i].getAddress());
                Assert.Equal(expected[i].authority, pages[i].authority, 12);
                Assert.Equal(expected[i].hub, pages[i].hub, 12);
            }
        }

        [Fact]
        public void WordAndNgramModels()
        {
            string corpus = "it is easy to read the words of a text without spaces but it is not easy to write words without spaces";
            UnigramWordModel P1 = new UnigramWordModel(TextUtils.words(corpus));
            Assert.Equal(2.0 / 22, P1.probability("it"), 12);
            Assert.Equal(new List<(string, double)> { ("it", 2), ("is", 2), ("easy", 2) }, P1.top(3));
            Assert.Equal(5, P1.samples(5, new Random(0)).Split(' ').Length);

            NgramWordModel P2 = new NgramWordModel(2, TextUtils.words(corpus));
            Assert.Equal(2.0 / 21, P2.probability(new NGram("it", "is")), 12);
            Assert.Equal(2, P2.getCondProb("without").count("spaces"));
            Assert.Null(P2.getCondProb("went"));
            Assert.Equal(10, P2.samples(10, new Random(0)).Split(' ').Length);

            NgramWordModel P3 = new NgramWordModel(3, TextUtils.words("test trigram text here"));
            Assert.Equal(2, P3.getValues().Count);
            Assert.Contains(new NGram("test", "trigram", "text"), P3.getValues());
            Assert.Contains(new NGram("trigram", "text", "here"), P3.getValues());
        }

        [Fact]
        public void CharacterModels()
        {
            UnigramCharModel P1 = new UnigramCharModel(TextUtils.words("test unigram"));
            Assert.Equal(10, P1.getValues().Count);
            Assert.Equal(2, P1.count('t'));

            NgramCharModel unigrams = new NgramCharModel(1, TextUtils.words("alpha beta"));
            Assert.Equal("alpha beta".Distinct().Count(), unigrams.getValues().Count);

            NgramCharModel P2 = new NgramCharModel(2, TextUtils.words("bigram bigram"));
            Assert.Equal(6, P2.getValues().Count);
            foreach (string bigram in new[] { " b", "bi", "ig", "gr", "ra", "am" })
            {
                Assert.Equal(2, P2.count(new NGram(bigram[0].ToString(), bigram[1].ToString())));
            }

            NgramCharModel P3 = new NgramCharModel(3, TextUtils.words("trigram trigram trigram"));
            Assert.Equal(6, P3.getValues().Count);
            Assert.Equal(3, P3.count(new NGram(" ", "t", "r")));
            Assert.Equal(3, P3.count(new NGram("r", "a", "m")));
        }

        [Fact]
        public void ViterbiWordSegmentation()
        {
            string corpus = "it is easy to read the words of a text without spaces but it is not easy to write words without spaces";
            UnigramWordModel P = new UnigramWordModel(TextUtils.words(corpus));
            List<string> s = ViterbiSegmentation.segment("itiseasytoreadwordswithoutspaces", P, out double p);
            Assert.Equal(new List<string> { "it", "is", "easy", "to", "read", "words", "without", "spaces" }, s);
            Assert.Equal(2.3325369010486675, p * 1e9, 12);
        }

        [Fact]
        public void TextUtilities()
        {
            Assert.Equal(new List<string> { "egad", "edgar", "cried" }, TextUtils.words("``EGAD!'' Edgar cried."));
            Assert.Equal("egad edgar cried", TextUtils.canonicalize("``EGAD!'' Edgar cried."));
            Assert.Equal(new List<string> { "th", "hi", "is" }, TextUtils.bigrams("this"));
            List<List<string>> pairs = TextUtils.bigrams(new List<string> { "this", "is", "a", "test" });
            Assert.Equal(3, pairs.Count);
            Assert.Equal(new List<string> { "is", "a" }, pairs[1]);
            Assert.Equal("oranges  apples  lemons  ",
                ShiftDecoder.translate("orange apple lemon ", c => c == ' ' ? "s " + c : c.ToString()));
        }

        [Fact]
        public void ShiftCiphers()
        {
            Assert.Equal("bcd a", ShiftDecoder.shiftEncode("abc z", 1));
            Assert.Equal("Kyzj zj r jvtivk dvjjrxv.", ShiftDecoder.shiftEncode("This is a secret message.", 17));
            Assert.Equal("Uryyb, jbeyq!", ShiftDecoder.rot13("Hello, world!"));
            Assert.Equal("Hello, world!", ShiftDecoder.rot13(ShiftDecoder.rot13("Hello, world!")));
            Assert.Equal("This is a secret message.", new ShiftDecoder(FLATLAND).decode("Kyzj zj r jvtivk dvjjrxv."));
            Assert.Equal("Hello, world!", new ShiftDecoder(FLATLAND).decode(ShiftDecoder.rot13("Hello, world!")));
        }

        [Fact]
        public void PermutationCiphers()
        {
            var pd = new aima.core.nlp.text.PermutationDecoder(TextUtils.canonicalize(FLATLAND));
            string decoded = pd.decode("aba");
            // a permutation maps the two a's to the same letter, and b to another
            Assert.Equal(3, decoded.Length);
            Assert.Equal(decoded[0], decoded[2]);
            Assert.NotEqual(decoded[0], decoded[1]);
            // one of the decodings aima-python accepts for flatland.txt
            Assert.Contains(decoded, new[] { "ded", "did", "ece", "ele", "eme", "ere", "eve", "eye", "iti", "mom", "ses", "tat", "tit" });
            // a word of the training text is more probable than a non-word
            Assert.Equal("aba", new aima.core.nlp.text.PermutationDecoder("aba aba cdc").decode("xyx"));
            Assert.True(pd.score(new Dictionary<char, char> { ['a'] = 'e', ['b'] = 'y' })
                < pd.score(new Dictionary<char, char> { ['a'] = 'q', ['b'] = 'z' }));
        }

        [Fact]
        public void PermutationDecoderScoreOfLongTexts()
        {
            // the probability of a long text underflows to 0, its log does not
            var pd = new aima.core.nlp.text.PermutationDecoder("aba aba cdc");
            string ciphertext = string.Join(" ", Enumerable.Repeat("xyx", 100));
            Assert.Equal(string.Join(" ", Enumerable.Repeat("aba", 100)), pd.decode(ciphertext));
            Assert.True(pd.score(new Dictionary<char, char> { ['x'] = 'a', ['y'] = 'b' })
                < pd.score(new Dictionary<char, char> { ['x'] = 'c', ['y'] = 'd' }));
        }

        [Fact]
        public void InformationRetrieval()
        {
            IRSystem ir = new IRSystem("how do i the a of");
            ir.indexDocument("rm - remove files or directories\nrm removes each specified file. By default, it does not remove directories.\nUse rm -r to remove a directory and its contents.", "rm.txt");
            ir.indexDocument("cp - copy files and directories\nCopy a file to a destination file, or copy files to a directory.", "cp.txt");
            ir.indexDocument("ls - list directory contents\nList information about the files of a directory, the current directory by default.", "ls.txt");
            Assert.Equal(new List<int> { 27, 18, 17 }, ir.getDocuments().Select(d => d.nwords).ToList());
            Assert.Equal("cp - copy files and directories", ir.getDocuments()[1].title);

            List<(double score, int docid)> results = ir.query("how do I remove a file");
            Assert.Single(results);
            Assert.Equal(0, results[0].docid);
            Assert.Equal(0.6240437930295284, results[0].score, 12);
            results = ir.query("copy file");
            Assert.Single(results);
            Assert.Equal(0.8439321267549135, results[0].score, 12);
            results = ir.query("directory");
            Assert.Equal(new List<int> { 2, 1, 0 }, results.Select(r => r.docid).ToList());
            Assert.Equal(0.4796249331362629, results[0].score, 12);
            Assert.Equal(0.23540891336663824, results[1].score, 12);
            Assert.Equal(0.20801459767650946, results[2].score, 12);
            Assert.Empty(ir.query("zebra"));
            Assert.Equal(2, ir.query("directory", 2).Count);
        }

        // Edge cases

        [Fact]
        public void SegmentationOfTheEmptyText()
        {
            UnigramWordModel P = new UnigramWordModel(Words("a b"));
            Assert.Empty(ViterbiSegmentation.segment("", P, out double p));
            Assert.Equal(1.0, p);
            // a text of a single known word is that word
            Assert.Equal(new List<string> { "a" }, ViterbiSegmentation.segment("a", P, out p));
            Assert.Equal(0.5, p, 12);
        }

        [Fact]
        public void NgramModelOfFewerWordsThanN()
        {
            NgramWordModel P3 = new NgramWordModel(3, Words("only two"));
            Assert.Empty(P3.getValues());
            Assert.Equal(0, P3.getTotal(), 12);
            Assert.Equal(0, P3.probability(new NGram("only", "two", "words")), 12);
            Assert.Null(P3.getCondProb("only", "two"));
        }

        [Fact]
        public void ShiftsByZeroAndByTheWholeAlphabet()
        {
            Assert.Equal("Hello, world!", ShiftDecoder.shiftEncode("Hello, world!", 0));
            Assert.Equal("Hello, world!", ShiftDecoder.shiftEncode("Hello, world!", 26));
            Assert.Equal("", ShiftDecoder.shiftEncode("", 3));
        }

        [Fact]
        public void EmptyQueriesAndSentences()
        {
            IRSystem ir = new IRSystem("the a of");
            ir.indexDocument("cp - copy files\nCopy a file.", "cp.txt");
            Assert.Empty(ir.query("the a of"));
            Assert.Empty(ir.query(""));
            Assert.Empty(new Chart(GrammarExamples.E0()).parses(""));
        }

        // Chomsky normal form (Exercise 23.10)
        [Fact]
        public void ConversionToChomskyNormalForm()
        {
            ProbGrammar cnf = ChomskyNormalForm.toCNF(GrammarExamples.E_Prob());
            foreach (string lhs in cnf.getNonterminals())
            {
                Assert.All(cnf.rewritesFor(lhs), r => Assert.Equal(2, r.rhs.Count));
                // the probabilities of the rules and words of each symbol still sum to 1
                Assert.Equal(1.0, cnf.rewritesFor(lhs).Sum(r => r.p) + cnf.wordsOf(lhs).Sum(w => w.p), 9);
            }
            Assert.DoesNotContain(cnf.getNonterminals(), lhs => cnf.rewritesFor(lhs).Any(r => r.rhs.Contains("S")));
            // NP -> Pronoun [0.2], Pronoun -> you [0.4]: NP -> you [0.08]
            Assert.Equal(0.08, cnf.wordsOf("NP").Single(w => w.word == "you").p, 12);
            // a sentence keeps its probability: S -> NP VP [0.6], NP -> you, VP -> is [0.3 * 0.5]
            new CYK().cykParse(new List<string> { "you", "is" }, cnf.toProbCNFGrammar(),
                out Dictionary<(string, int, int), double> P);
            Assert.Equal(0.6 * 0.08 * 0.15, P[("S", 1, 2)], 12);
            // a word inside a longer right-hand side gets a symbol of its own
            Grammar g = ChomskyNormalForm.toCNF(new Grammar("G", new[] { ("S", "NP likes NP") },
                new[] { ("NP", "John | Mary") }));
            Assert.Equal(new List<string> { "likes" }, g.wordsOf("W_likes"));
            Assert.Equal(new List<string> { "NP", "W_likes_NP" }, Assert.Single(g.rewritesFor("S")));
            Assert.Equal(new List<string> { "W_likes", "NP" }, Assert.Single(g.rewritesFor("W_likes_NP")));
            Assert.NotEmpty(new Chart(g).parses("John likes Mary"));
            Assert.Empty(new Chart(g).parses("John Mary"));
            // a cycle of unit rules has no finite probabilistic equivalent
            Assert.Throws<ArgumentException>(() => ChomskyNormalForm.toCNF(new ProbGrammar("loop",
                new[] { ("S", "A [1]"), ("A", "B [0.5] | x [0.5]"), ("B", "A [1]") }, new[] { ("A", "x [1]") })));
        }

        [Fact]
        public void HITSWithoutPagesAndOfASinglePage()
        {
            // no page contains the query: HITS returns no pages, and ends
            Assert.Empty(Pages().run("philosophy"));
            // a page without links has no hub nor authority, and the scores
            // of 0 stay 0 instead of becoming 0 / 0
            HITS solo = new HITS(new List<Page> { new Page("solo", new List<string>(), new List<string>()) },
                new Dictionary<string, string> { { "solo", "a lonely page" } });
            Page page = Assert.Single(solo.run("lonely"));
            Assert.Equal(0.0, page.hub);
            Assert.Equal(0.0, page.authority);
        }

        [Fact]
        public void SegmentationOfLettersTheModelDoesNotKnow()
        {
            // no word of the model fits: every split has probability 0, and
            // the last one tried, a letter at a time, is kept
            UnigramWordModel P = new UnigramWordModel(Words("a b"));
            Assert.Equal(new List<string> { "x", "y", "z" }, ViterbiSegmentation.segment("xyz", P, out double p));
            Assert.Equal(0.0, p);
            Assert.Equal(new List<string> { "a", "x" }, ViterbiSegmentation.segment("ax", P, out p));
            Assert.Equal(0.0, p);
        }

        [Fact]
        public void NgramModelsOfNoWordsAndOfOneLetter()
        {
            NgramWordModel words = new NgramWordModel(2, new List<string>());
            Assert.Empty(words.getValues());
            Assert.Equal(0, words.getTotal(), 12);
            NgramCharModel none = new NgramCharModel(2, new List<string>());
            Assert.Empty(none.getValues());
            Assert.Equal(0, none.probability(new NGram("a", "b")), 12);
            // a single one-letter word: the bigram of the space before it
            NgramCharModel one = new NgramCharModel(2, new List<string> { "a" });
            Assert.Single(one.getValues());
            Assert.Equal(1, one.count(new NGram(" ", "a")));
            Assert.Equal(1.0, one.probability(new NGram(" ", "a")), 12);
            // a bigram never seen has probability 0
            Assert.Equal(0, one.probability(new NGram("z", "z")), 12);
        }

        private static Grammar GoGrammar()
        {
            return new Grammar("Go", new[] { ("S", "Verb") }, new[] { ("Verb", "go | stop") });
        }

        [Fact]
        public void ParsingASingleWordAndAWordNotInTheLexicon()
        {
            Assert.Single(new Chart(GoGrammar()).parses("go"));
            Assert.Empty(new Chart(GoGrammar()).parses("zorp"));
            Assert.Empty(new Chart(GrammarExamples.E0()).parses("the zorp is smelly"));
            TextParsing parsing = new TextParsing(GoGrammar());
            Assert.True(parsing.astarSearchParsing(Words("go")));
            Assert.True(parsing.beamSearchParsing(Words("go")));
            Assert.False(parsing.astarSearchParsing(Words("zorp")));
            // no words cannot be reduced to a sentence
            Assert.False(parsing.astarSearchParsing(new List<string>()));
            Assert.False(parsing.beamSearchParsing(new List<string>()));
        }

        [Fact]
        public void QueryForNoDocuments()
        {
            IRSystem ir = new IRSystem("the a of");
            ir.indexDocument("cp - copy files\nCopy a file.", "cp.txt");
            Assert.Single(ir.query("copy"));
            Assert.Empty(ir.query("copy", 0));
        }

        [Fact]
        public void PermutationDecoderOfNothingAndOfASingleLetter()
        {
            var pd = new aima.core.nlp.text.PermutationDecoder("aba aba cdc");
            Assert.Equal("", pd.decode(""));
            string one = pd.decode("x");
            Assert.Single(one);
            Assert.True(char.IsLetter(one[0]));
        }

        [Fact]
        public void GrammarsOfNoRulesAndOfUnknownSymbols()
        {
            Grammar empty = new Grammar("Empty", new (string, string)[0], new (string, string)[0]);
            Assert.Empty(empty.getNonterminals());
            Assert.Empty(empty.cnfRules());
            // with no rule, S is a word of its own
            Assert.Equal("S", empty.generateRandom(new Random(0)));
            Grammar g = GoGrammar();
            Assert.Empty(g.rewritesFor("Noun"));
            Assert.Empty(g.categoriesOf("zorp"));
            Assert.False(g.isa("zorp", "Verb"));
            Assert.Empty(g.wordsOf("Noun"));
            ProbGrammar pg = new ProbGrammar("Go", new[] { ("S", "Verb [1.0]") }, new[] { ("Verb", "go [1.0]") });
            Assert.Empty(pg.rewritesFor("Noun"));
            Assert.Empty(pg.wordsOf("Noun"));
            Assert.False(pg.isa("zorp", "Verb"));
            Assert.Equal(("Noun", 1.0), pg.generateRandom(new Random(0), "Noun"));
        }

        [Fact]
        public void ProbabilisticGrammarWithProbabilitiesZeroAndOne()
        {
            // a rule of probability 0 is never chosen, and the sentence made
            // of the rules of probability 1 is certain
            ProbGrammar g = new ProbGrammar("Certain", new[] { ("S", "Verb [1.0] | Pronoun [0.0]") },
                new[] { ("Verb", "go [1.0]"), ("Pronoun", "i [1.0]") });
            Random random = new Random(0);
            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(("go", 1.0), g.generateRandom(random));
            }
        }
    }
}
