using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.learners;
using aima.core.nlp.text;
using aima.core.probability.util;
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
            // as in the community answer, with the five novels and essays of EN-text
            UnigramWordModel five = new UnigramWordModel(new[] { "flatland", "pride", "sense", "federalist", "zola" }
                .SelectMany(name => TextUtils.words(AimaData.readText("EN-text", name + ".txt"))).ToList());
            var expected = new Dictionary<string, string>
            {
                [url] = "the longest list of the longest stuff at the longest domain name at long last",
                ["itisatruthuniversallyacknowledged"] = "it is a truth universally acknowledged",
                ["wheninthecourseofhumanevents"] = "when in the course of human events",
                ["choosespain"] = "choose spain"
            };
            foreach (var entry in expected)
            {
                Assert.Equal(entry.Value, string.Join(" ", ViterbiSegmentation.segment(entry.Key, five, out double _)));
            }
        }

        // 22-Natural-Language-Processing/ex_3
        [Fact]
        public void Ch22Ex3RankFrequencyFollowsZipfsLaw()
        {
            List<double> top = new UnigramWordModel(FLATLAND).top(200).Select(p => p.count).ToList();
            for (int i = 1; i < top.Count; i++)
            {
                Assert.True(top[i] <= top[i - 1]);
            }
            // log f = c - alpha log r by least squares
            List<double> xs = Enumerable.Range(1, top.Count).Select(r => Math.Log(r)).ToList();
            List<double> ys = top.Select(c => Math.Log(c)).ToList();
            double mx = xs.Average(), my = ys.Average();
            double alpha = -xs.Select((x, i) => (x - mx) * (ys[i] - my)).Sum() / xs.Sum(x => (x - mx) * (x - mx));
            // the squared error of the best fit with slope -a
            Func<double, double> sse = a => xs.Select((x, i) => Math.Pow(ys[i] - (my + a * mx - a * x), 2)).Sum();
            Assert.InRange(alpha, 0.5, 1.5);
            foreach (double d in new[] { -0.2, -0.05, 0.05, 0.2 })
            {
                Assert.True(sse(alpha) < sse(alpha + d), "alpha " + alpha + " + " + d);
            }
            // as in the community answer, on pride.txt: over all ranks, with log f = log a -
            // log rank, and over the ranks 10 to 1000
            List<double> counts = TextUtils.words(AimaData.readText("EN-text", "pride.txt")).GroupBy(w => w)
                .Select(g => (double)g.Count()).OrderByDescending(c => c).ToList();
            Assert.Equal("122826 6325 2425", counts.Sum() + " " + counts.Count + " " + counts.Count(c => c == 1));
            Assert.Equal(new double[] { 4330, 4162, 3609, 3585, 2228 }, counts.Take(5));
            Assert.Equal(7638, Math.Round(Math.Exp(counts.Select((c, i) => Math.Log(c) + Math.Log(i + 1)).Average())));
            List<(double f, double rank)> middle = counts.Select((c, i) => (c, (double)(i + 1))).Skip(9).Take(991).ToList();
            double aMiddle = Math.Exp(middle.Average(m => Math.Log(m.f) + Math.Log(m.rank)));
            Assert.Equal(14864, Math.Round(aMiddle));
            List<double> ratio = middle.Select(m => m.f / (aMiddle / m.rank)).ToList();
            Assert.Equal((0.79, 1.50), (Math.Round(ratio.Min(), 2), Math.Round(ratio.Max(), 2)));
            double lx = middle.Average(m => Math.Log(m.rank)), ly = middle.Average(m => Math.Log(m.f));
            double slope = middle.Sum(m => (Math.Log(m.rank) - lx) * (Math.Log(m.f) - ly)) / middle.Sum(m => Math.Pow(Math.Log(m.rank) - lx, 2));
            Assert.Equal(-1.13, Math.Round(slope, 2));
        }

        // the log probability of the words under a letter-bigram model, with
        // add-one smoothing over an alphabet of 37 symbols
        private static double LetterLogProbability(NgramCharModel model, List<string> words)
        {
            double logP = 0;
            foreach (string w in words)
            {
                string text = " " + w;
                for (int i = 1; i < text.Length; i++)
                {
                    CountingProbDist<string> next = model.getCondProb(text[i - 1].ToString());
                    double count = next == null ? 0 : next.count(text[i].ToString());
                    double total = next == null ? 0 : next.getTotal();
                    logP += Math.Log((count + 1) / (total + 37));
                }
            }
            return logP;
        }

        // 22-Natural-Language-Processing/ex_4
        [Fact]
        public void Ch22Ex4LetterBigramModelsTellTwoAuthorsApart()
        {
            List<string> zola = TextUtils.words(AimaData.readText("EN-text", "zola.txt")).Skip(500).ToList();
            List<List<string>> authors = new List<List<string>> { FLATLAND, zola };
            List<NgramCharModel> models = authors.Select(ws => new NgramCharModel(2, ws.Take(10000))).ToList();
            for (int a = 0; a < authors.Count; a++)
            {
                for (int k = 0; k < 3; k++)
                {
                    // held-out text of 500 words, after the training words
                    List<string> held = authors[a].Skip(12000 + 1000 * k).Take(500).ToList();
                    double[] scores = models.Select(m => LetterLogProbability(m, held)).ToArray();
                    Assert.True(scores[a] > scores[1 - a], "author " + a + ", text " + k);
                }
            }
        }

        // 22-Natural-Language-Processing/ex_5
        [Fact]
        public void Ch22Ex5NaiveBayesSpamFilteringBeatsTheMajorityBaseline()
        {
            string[] spam =
            {
                "win money now", "cheap money offer", "win a free prize now", "free offer click now", "cheap prize win",
                "click for free money", "limited offer win cash", "cash prize click"
            };
            string[] ham =
            {
                "meeting at noon tomorrow", "lunch with the team", "project report attached", "see you at the meeting",
                "notes from the project meeting", "the report is ready", "team lunch at noon", "call me about the report",
                "agenda for tomorrow", "draft of the project notes"
            };
            // a binary feature for each word of the messages
            List<string> vocabulary = spam.Concat(ham).SelectMany(t => TextUtils.words(t)).Distinct().OrderBy(w => w, StringComparer.Ordinal)
                .ToList();
            DataSetSpecification spec = new DataSetSpecification();
            foreach (string w in vocabulary)
            {
                spec.defineStringAttribute(w, new[] { "0", "1" });
            }
            spec.defineStringAttribute("class", new[] { "spam", "ham" });
            Func<string, string, Example> row = (text, label) => DataSetFactory.exampleFromString(string.Join(",",
                vocabulary.Select(w => TextUtils.words(text).Contains(w) ? "1" : "0").Append(label)), spec, ",");
            DataSet train = new DataSet(spec);
            DataSet test = new DataSet(spec);
            foreach (string t in spam.Take(6))
            {
                train.add(row(t, "spam"));
            }
            foreach (string t in ham.Take(8))
            {
                train.add(row(t, "ham"));
            }
            foreach (string t in spam.Skip(6).Append("free cash now"))
            {
                test.add(row(t, "spam"));
            }
            foreach (string t in ham.Skip(8).Append("report for the team meeting"))
            {
                test.add(row(t, "ham"));
            }
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(train);
            MajorityLearner majority = new MajorityLearner();
            majority.train(train);
            int nbErrors = nb.test(test)[1], baselineErrors = majority.test(test)[1];
            // the majority class, ham, misses all three spam messages
            Assert.Equal(3, baselineErrors);
            Assert.True(nbErrors < baselineErrors, nbErrors + " vs " + baselineErrors);
        }
    }
}
