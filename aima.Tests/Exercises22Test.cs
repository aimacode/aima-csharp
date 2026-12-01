using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.nlp.text;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 22 (3rd edition), Natural Language
     * Processing.
     *
     * @author Donato Meoli
     */
    public class Exercises22Test
    {
        private static readonly List<string> FLATLAND = TextUtils.words(AimaData.readText("EN-text", "flatland.txt"));

        // 22-Natural-Language-Processing/ex_1
        [Fact]
        public void Ch22Ex1NgramModelsOfACorpus()
        {
            List<string> words = FLATLAND;
            HashSet<string> vocabulary = new HashSet<string>(words);
            UnigramWordModel P1 = new UnigramWordModel(words);
            NgramWordModel P2 = new NgramWordModel(2, words);
            NgramWordModel P3 = new NgramWordModel(3, words);
            // one count for each n-gram of the text
            Assert.Equal(words.Count, P1.getTotal(), 9);
            Assert.Equal(words.Count - 1, P2.getTotal(), 9);
            Assert.Equal(words.Count - 2, P3.getTotal(), 9);

            // the generated texts use only the words of the corpus
            Random random = new Random(1);
            foreach (string text in new[] { P1.samples(100, random), P2.samples(100, random), P3.samples(100, random) })
            {
                Assert.All(text.Split(' '), w => Assert.True(vocabulary.Contains(w), w));
            }
            Assert.Equal(100, P1.samples(100, random).Split(' ').Length);

            // the perplexity of the training text, from the third word on
            double log1 = 0, log2 = 0, log3 = 0;
            for (int i = 2; i < words.Count; i++)
            {
                log1 += Math.Log(P1.probability(words[i]));
                log2 += Math.Log(P2.getCondProb(words[i - 1]).probability(words[i]));
                log3 += Math.Log(P3.getCondProb(words[i - 2], words[i - 1]).probability(words[i]));
            }
            int N = words.Count - 2;
            double perplexity1 = Math.Exp(-log1 / N), perplexity2 = Math.Exp(-log2 / N), perplexity3 = Math.Exp(-log3 / N);
            Assert.True(perplexity1 > perplexity2, perplexity1 + " <= " + perplexity2);
            Assert.True(perplexity2 > perplexity3, perplexity2 + " <= " + perplexity3);
            Assert.True(perplexity3 >= 1);
        }

        // 22-Natural-Language-Processing/ex_2
        [Fact]
        public void Ch22Ex2SegmentationOfAnUrl()
        {
            // the word frequencies of flatland.txt, with every word of the
            // word list seen at least once
            List<string> corpus = new List<string>(FLATLAND);
            corpus.AddRange(TextUtils.words(AimaData.readText("EN-text", "wordlist.txt")));
            UnigramWordModel P = new UnigramWordModel(corpus);
            HashSet<string> vocabulary = new HashSet<string>(corpus);
            string url = "thelongestlistofthelongeststuffatthelongestdomainnameatlonglast";
            List<string> segmentation = ViterbiSegmentation.segment(url, P, out double p);
            Assert.Equal(url, string.Concat(segmentation));
            Assert.All(segmentation, w => Assert.True(vocabulary.Contains(w), w));
            Assert.True(p > 0);
            Assert.Equal(new List<string>
            {
                "the", "longest", "list", "of", "the", "longest", "stuff", "at", "the", "longest", "domain", "name", "at",
                "long", "last"
            }, segmentation);
        }
    }
}
