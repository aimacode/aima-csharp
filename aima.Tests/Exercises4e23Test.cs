using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 23 (natural language
     * processing).
     *
     * @author Donato Meoli
     */
    public class Exercises4e23Test
    {
        private static bool close(double x, double y, double tol = 1e-12)
        {
            return Math.Abs(x - y) <= tol;
        }

        // 4e23-Natural-Language-Processing/ex_1
        // 4e/23/LPCS
        [Fact]
        public void Ch4e23Ex01LaplaceSmoothingOfTheUnigrams()
        {
            string[] corpus = "the cat sat on the mat and the dog sat on the log".Split(' ');
            var vocabulary = new HashSet<string>(corpus) { "bird", "tree" };
            int N = corpus.Length, d = vocabulary.Count;
            foreach (int alpha in new[] { 0, 1, 2, 5 })
            {
                var dist = new CountingProbDist<string>(null, alpha);
                foreach (string w in vocabulary)
                {
                    dist.smoothFor(w);
                }
                foreach (string w in corpus)
                {
                    dist.add(w);
                }
                // CountingProbDist with default alpha gives (x_w + alpha) / (N + alpha d)
                foreach (string w in vocabulary)
                {
                    Assert.True(close(dist.probability(w), (corpus.Count(x => x == w) + alpha) / (double)(N + alpha * d)));
                }
            }
            // a larger alpha moves every estimate towards the uniform 1 / d
            foreach (string w in vocabulary)
            {
                List<double> gaps = new[] { 0, 1, 2, 5, 100 }
                    .Select(a => Math.Abs((corpus.Count(x => x == w) + a) / (double)(N + a * d) - 1.0 / d)).ToList();
                Assert.True(Enumerable.Range(0, gaps.Count - 1).All(i => gaps[i] >= gaps[i + 1]));
            }
        }
    }
}
