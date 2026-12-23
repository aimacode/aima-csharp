using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.learners;
using aima.core.probability.util;
using Xunit;
using static aima.test.Joint;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 20 (learning
     * probabilistic models).
     *
     * @author Donato Meoli
     */
    public class Exercises4e20Test
    {
        private static bool near(double x, double y, double tol = 1e-9)
        {
            return Math.Abs(x - y) <= tol;
        }

        // P(Y = values[0] | x) of the naive Bayes model counted on examples (features
        // first, class last), as NaiveBayesLearner counts it
        private static double naiveBayesPosterior(List<int[]> examples, int[] x, double smoothing = 0)
        {
            int[] values = { 1, -1 };
            var prior = new CountingProbDist<int>(null, smoothing);
            var dists = new Dictionary<(int, int), CountingProbDist<int>>();
            foreach (int v in values)
            {
                prior.smoothFor(v);
                for (int i = 0; i < x.Length; i++)
                {
                    dists[(v, i)] = new CountingProbDist<int>(null, smoothing);
                    foreach (int f in values)
                    {
                        dists[(v, i)].smoothFor(f);
                    }
                }
            }
            foreach (int[] e in examples)
            {
                int y = e[e.Length - 1];
                prior.add(y);
                for (int i = 0; i < e.Length - 1; i++)
                {
                    dists[(y, i)].add(e[i]);
                }
            }
            var score = values.ToDictionary(v => v,
                v => prior.probability(v) * Enumerable.Range(0, x.Length).Aggregate(1.0, (p, i) => p * dists[(v, i)].probability(x[i])));
            return score[values[0]] / score.Values.Sum();
        }

        // a data set of examples with features and class in {1, -1}, the class last
        private static DataSet dataSet(List<int[]> examples)
        {
            int n = examples[0].Length - 1;
            var spec = new DataSetSpecification();
            for (int i = 0; i < n; i++)
            {
                spec.defineStringAttribute("x" + i, new[] { "1", "-1" });
            }
            spec.defineStringAttribute("y", new[] { "1", "-1" });
            var ds = new DataSet(spec);
            foreach (int[] e in examples)
            {
                ds.add(DataSetFactory.exampleFromString(string.Join(",", e), spec, ","));
            }
            return ds;
        }

        // 4e20-Learning-Probabilistic-Models/ex_1
        // 4e/20/MISC.A
        [Fact]
        public void Ch4e20Ex01DoublingTheFeatures()
        {
            Random rng = new Random(1);
            const int K = 2;
            Func<int[]> example = () =>
            {
                int y = rng.NextDouble() < 0.7 ? 1 : -1;
                return Enumerable.Range(0, K).Select(i => rng.NextDouble() < 0.65 ? y : -y).Append(y).ToArray();
            };
            Func<int[], int[]> doubled = e => e.Take(K).Concat(e.Take(K)).Append(e[e.Length - 1]).ToArray();
            Func<List<int[]>, List<int[]>, bool, int> accuracy = (learn, check, both) =>
            {
                if (both)
                {
                    learn = learn.Select(doubled).ToList();
                    check = check.Select(doubled).ToList();
                }
                var h = new NaiveBayesLearner();
                h.train(dataSet(learn));
                return dataSet(check).examples.Count(x => h.predict(x) == x.targetValue());
            };
            var verdicts = new Dictionary<string, bool> { { "i", false }, { "ii", false }, { "iv", false }, { "v", false }, { "vi", true } };
            for (int trial = 0; trial < 200; trial++)
            {
                List<int[]> train = Enumerable.Range(0, 12).Select(i => example()).ToList();
                List<int[]> test = Enumerable.Range(0, 30).Select(i => example()).ToList();
                int original = accuracy(train, test, false), twice = accuracy(train, test, true);
                verdicts["i"] |= original > twice;
                verdicts["ii"] |= twice > original;
                foreach (int[] e in train)
                {
                    double p = naiveBayesPosterior(train, e.Take(K).ToArray(), 1);
                    double q = naiveBayesPosterior(train.Select(doubled).ToList(), e.Take(K).Concat(e.Take(K)).ToArray(), 1);
                    verdicts["iv"] |= Math.Abs(p - 0.5) > Math.Abs(q - 0.5) + 1e-9;
                    verdicts["v"] |= Math.Abs(q - 0.5) > Math.Abs(p - 0.5) + 1e-9;
                    verdicts["vi"] &= near(p, q);
                }
            }
            // (i), (v) true and (vi) false, as in the authors' answer; (iii) is false since (i)
            // is true. But (ii) and (iv) are true as well, while the authors' answer says false:
            // doubling the features doubles their log-likelihood ratio and not the log prior
            // odds, so when the prior and the features disagree the doubled features can turn a
            // wrong prediction of the prior into a right one, and the posterior of the original
            // features, nearer to the prior, can be the more extreme
            Assert.Equal(new Dictionary<string, bool> { { "i", true }, { "ii", true }, { "iv", true }, { "v", true }, { "vi", false } },
                verdicts);
        }

        // 4e20-Learning-Probabilistic-Models/ex_2
        // 4e/20/MISC.F
        [Fact]
        public void Ch4e20Ex02MaximumLikelihoodIsTheFrequency()
        {
            int[] F1 = { 0, 0, 1, 0, 1, 1, 1, 1 };
            int[] Y = { 0, 0, 0, 1, 1, 0, 0, 1 };
            // the estimate of CountingProbDist on the examples with Y = 0 is their frequency
            var dist = new CountingProbDist<int>(F1.Where((f, i) => Y[i] == 0));
            Assert.True(near(dist.probability(1), F1.Where((f, i) => f == 1 && Y[i] == 0).Count() / (double)Y.Count(y => y == 0)));
            Assert.True(near(dist.probability(0) + dist.probability(1), 1));
        }

        // 4e20-Learning-Probabilistic-Models/ex_3
        // 4e/20/NBSP
        [Fact]
        public void Ch4e20Ex03NaiveBayesForSpam()
        {
            int hours = 24, words = 2, senders = 3;
            var examples = new[] { new object[] { 3, "yes", "S", "spam" }, new object[] { 14, "no", "K", "ham" }, new object[] { 15, "no", "K", "ham" } };
            // (a) the free parameters: 1 for the class, (24 - 1) * 2, (2 - 1) * 2 and (3 - 1) * 2
            Assert.Equal(53, 1 + (hours - 1) * 2 + (words - 1) * 2 + (senders - 1) * 2);
            // (b) the maximum-likelihood estimates, as in the authors' answer
            var prior = new CountingProbDist<object>(examples.Select(e => e[3]));
            Assert.True(near(prior.probability("spam"), 1.0 / 3));
            Func<string, int, CountingProbDist<object>> given = (c, i) =>
                new CountingProbDist<object>(examples.Where(e => e[3].Equals(c)).Select(e => e[i]));
            Assert.True(near(given("spam", 0).probability(3), 1) && near(given("ham", 0).probability(14), 1.0 / 2));
            Assert.True(near(given("ham", 0).probability(15), 1.0 / 2) && near(given("spam", 1).probability("yes"), 1));
            Assert.True(near(given("spam", 2).probability("S"), 1) && near(given("ham", 2).probability("K"), 1));
            // (c) both classes give (H = 3, W = no, E = U) the likelihood 0
            object[] x = { 3, "no", "U" };
            Assert.All(new[] { "spam", "ham" }, c => Assert.Equal(0,
                prior.probability(c) * Enumerable.Range(0, 3).Aggregate(1.0, (p, i) => p * given(c, i).probability(x[i]))));
        }

        private static readonly string[][] STOP = Enumerable.Repeat(new[] { "g", "r", "w" }, 3)
            .Concat(Enumerable.Repeat(new[] { "r", "g", "w" }, 3)).Append(new[] { "r", "r", "b" }).ToArray();

        // 4e20-Learning-Probabilistic-Models/ex_4
        // 4e/20/STOP
        [Fact]
        public void Ch4e20Ex04TheBrokenTrafficLights()
        {
            Func<Func<string[], bool>, Func<string[], bool>, double> frequency = (ev, given) =>
            {
                List<string[]> chosen = STOP.Where(given).ToList();
                return chosen.Count(ev) / (double)chosen.Count;
            };
            double pw = frequency(d => d[2] == "w", d => true);
            var s1 = new[] { "w", "b" }.ToDictionary(w => w, w => frequency(d => d[0] == "r", d => d[2] == w));
            var s2 = new[] { "w", "b" }.ToDictionary(w => w, w => frequency(d => d[1] == "r", d => d[2] == w));
            // (a) the counts are those of the naive Bayes learner
            var spec = new DataSetSpecification();
            spec.defineStringAttribute("S1", new[] { "g", "r" });
            spec.defineStringAttribute("S2", new[] { "g", "r" });
            spec.defineStringAttribute("W", new[] { "w", "b" });
            var ds = new DataSet(spec);
            foreach (string[] d in STOP)
            {
                ds.add(DataSetFactory.exampleFromString(string.Join(",", d), spec, ","));
            }
            var h = new NaiveBayesLearner();
            h.train(ds);
            Assert.Equal("w", h.predict(DataSetFactory.exampleFromString("g,r,w", spec, ",")));
            // (b) the posterior of the naive Bayes net, by enumeration, is Bayes' rule on the counts
            var net = new Net(Net.B("W", "", pw), Net.B("S1", "W", s1["w"], s1["b"]), Net.B("S2", "W", s2["w"], s2["b"]));
            double broken = net.ask("W", F, E("S1", T, "S2", T));
            double bayes = (1 - pw) * s1["b"] * s2["b"] / ((1 - pw) * s1["b"] * s2["b"] + pw * s1["w"] * s2["w"]);
            Assert.True(near(broken, bayes));
            // (c) the full model gives the frequency among the days with both lights red, which
            // differs from the naive Bayes posterior: the lights are not independent given W
            double full = frequency(d => d[2] == "b", d => d[0] == "r" && d[1] == "r");
            Assert.False(near(full, broken));
        }

        // 4e20-Learning-Probabilistic-Models/ex_6
        // 4e/20/BOWS
        [Fact]
        public void Ch4e20Ex06BagsOfWords()
        {
            var spam = new Dictionary<string, double>
            {
                { "note", 1.0 / 6 }, { "to", 1.0 / 8 }, { "self", 1.0 / 4 }, { "become", 1.0 / 4 }, { "perfect", 1.0 / 8 }
            };
            var ham = new Dictionary<string, double>
            {
                { "note", 1.0 / 8 }, { "to", 1.0 / 3 }, { "self", 1.0 / 4 }, { "become", 1.0 / 12 }, { "perfect", 1.0 / 12 }
            };
            Func<double, string[], string> label = (prior, email) =>
                prior * email.Aggregate(1.0, (p, w) => p * spam[w]) > (1 - prior) * email.Aggregate(1.0, (p, w) => p * ham[w])
                    ? "spam" : "ham";
            // (a) the threshold, by bisection, is where the two scores are equal
            double low = 0, high = 1;
            for (int i = 0; i < 60; i++)
            {
                double middle = (low + high) / 2;
                if (label(middle, new[] { "perfect", "note" }) == "spam")
                {
                    high = middle;
                }
                else
                {
                    low = middle;
                }
            }
            Assert.True(near(high * spam["perfect"] * spam["note"], (1 - high) * ham["perfect"] * ham["note"], 1e-12));
            // (b) the word estimates of CountingProbDist are the word frequencies in each class
            var training = new[]
            {
                ("dear sir i write to you in hope of recovering my gold watch", "spam"), ("hey lunch at 12", "ham"),
                ("fine watch it tomorrow night", "ham")
            };
            Func<string, List<string>> tokensOf = c => training.Where(t => t.Item2 == c).SelectMany(t => t.Item1.Split(' ')).ToList();
            var words = new[] { "spam", "ham" }.ToDictionary(c => c, c => new CountingProbDist<string>(tokensOf(c)));
            foreach (string c in new[] { "spam", "ham" })
            {
                List<string> tokens = tokensOf(c);
                Assert.All(tokens.Distinct(), w => Assert.True(near(words[c].probability(w), tokens.Count(t => t == w) / (double)tokens.Count)));
            }
            Assert.Equal(0, words["ham"].probability("gauntlet"));
            var classes = new CountingProbDist<string>(training.Select(t => t.Item2));
            Assert.True(near(classes.probability("ham") + classes.probability("spam"), 1));
        }

        private static Net hierarchical(double p1, double p2, double q0, double q1, double r)
        {
            return new Net(Net.B("Z", "", r), Net.B("Y1", "Z", q1, q0), Net.B("Y2", "Z", q1, q0), Net.B("X11", "Y1", p1, 1 - p1),
                Net.B("X21", "Y1", p2, 1 - p2), Net.B("X12", "Y2", p1, 1 - p1), Net.B("X22", "Y2", p2, 1 - p2));
        }

        // 4e20-Learning-Probabilistic-Models/ex_8
        // 4e/20/HNBM
        [Fact]
        public void Ch4e20Ex08AHierarchicalNaiveBayesModel()
        {
            var rows = new Dictionary<string, int[]>
            {
                { "X11", new[] { 0, 1, 1, 0, 1, 0, 1, 1, 1, 0 } }, { "X21", new[] { 0, 0, 0, 1, 1, 1, 0, 1, 0, 0 } },
                { "X12", new[] { 0, 0, 0, 0, 0, 0, 1, 0, 0, 0 } }, { "X22", new[] { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 } },
                { "Y1", new[] { 0, 0, 0, 0, 1, 1, 1, 1, 1, 0 } }, { "Y2", new[] { 0, 0, 0, 1, 1, 1, 1, 1, 0, 0 } },
                { "Z", new[] { 0, 0, 0, 0, 1, 1, 1, 1, 0, 0 } }
            };
            List<Dictionary<string, int>> samples = Enumerable.Range(0, 10).Select(k => rows.ToDictionary(kv => kv.Key, kv => kv.Value[k])).ToList();
            Func<double[], double> likelihood = theta =>
            {
                Net net = hierarchical(theta[0], theta[1], theta[2], theta[3], theta[4]);
                return samples.Sum(s => rows.Keys.Sum(v => Math.Log(Math.Max(net.p(v, s[v] == 1,
                    s.ToDictionary(kv => kv.Key, kv => (object)(kv.Value == 1))), 1e-300))));
            };
            // (a) the counts maximize the likelihood: no move on a grid around them does better
            int n = samples.Count;
            double p1 = (samples.Count(s => s["X11"] == s["Y1"]) + samples.Count(s => s["X12"] == s["Y2"])) / (2.0 * n);
            double p2 = (samples.Count(s => s["X21"] == s["Y1"]) + samples.Count(s => s["X22"] == s["Y2"])) / (2.0 * n);
            double r = samples.Count(s => s["Z"] == 1) / (double)n;
            double q0 = samples.Where(s => s["Z"] == 0).Sum(s => s["Y1"] + s["Y2"]) / (2.0 * samples.Count(s => s["Z"] == 0));
            double q1 = samples.Where(s => s["Z"] == 1).Sum(s => s["Y1"] + s["Y2"]) / (2.0 * samples.Count(s => s["Z"] == 1));
            double[] best = { p1, p2, q0, q1, r };
            double top = likelihood(best);
            for (int i = 0; i < 5; i++)
            {
                foreach (double step in new[] { -0.02, 0.02 })
                {
                    double[] moved = (double[])best.Clone();
                    moved[i] = Math.Min(Math.Max(moved[i] + step, 1e-6), 1 - 1e-6);
                    Assert.True(likelihood(moved) <= top + 1e-9);
                }
            }
            // (b) the posterior of Y2 depends on p1 and p2 through the evidence on X^2
            var e = E("X12", T, "X22", T, "Y1", T);
            var posteriors = new HashSet<double>(new[] { (0.6, 0.8), (0.6, 0.9), (0.7, 0.7) }
                .Select(ab => Math.Round(hierarchical(ab.Item1, ab.Item2, 0.3, 0.9, 0.4).ask("Y2", T, e), 9)));
            Assert.Equal(3, posteriors.Count);
        }

        // 4e20-Learning-Probabilistic-Models/ex_11
        // 4e/20/NBLP
        [Fact]
        public void Ch4e20Ex11TwoNaiveBayesModels()
        {
            Random rng = new Random(11);
            for (int trial = 0; trial < 20; trial++)
            {
                // the counts n[(x1, x2, y)]
                var n = new Dictionary<(int, int, int), int>();
                foreach (int x1 in new[] { 0, 1 })
                {
                    foreach (int x2 in new[] { 0, 1 })
                    {
                        foreach (int y in new[] { 0, 1 })
                        {
                            n[(x1, x2, y)] = rng.Next(10);
                        }
                    }
                }
                Func<double, double, double, double> logLikelihood = (lam, a1, a2) => n.Sum(kv =>
                {
                    (int x1, int x2, int y) = kv.Key;
                    double py = y == 0 ? lam : 1 - lam;
                    return kv.Value * (Math.Log(py) + Math.Log(x1 == y ? a1 : 1 - a1) + Math.Log(x2 == y ? a2 : 1 - a2));
                });
                // the counting estimates of M2, where each feature has its own parameter
                int total = n.Values.Sum();
                double lambda = n.Where(kv => kv.Key.Item3 == 0).Sum(kv => kv.Value) / (double)total;
                double p1 = n.Where(kv => kv.Key.Item1 == kv.Key.Item3).Sum(kv => kv.Value) / (double)total;
                double p2 = n.Where(kv => kv.Key.Item2 == kv.Key.Item3).Sum(kv => kv.Value) / (double)total;
                if (!(0 < lambda && lambda < 1 && 0 < p1 && p1 < 1 && 0 < p2 && p2 < 1))
                {
                    continue;
                }
                double top = logLikelihood(lambda, p1, p2);
                foreach (double q in Enumerable.Range(1, 199).Select(k => k / 200.0))
                {
                    // they maximize the likelihood of M2, one parameter at a time
                    Assert.True(logLikelihood(q, p1, p2) <= top + 1e-9);
                    Assert.True(logLikelihood(lambda, q, p2) <= top + 1e-9);
                    Assert.True(logLikelihood(lambda, p1, q) <= top + 1e-9);
                    // (c) and its likelihood is at least that of M1, the case p1 = p2, at every p
                    Assert.True(logLikelihood(lambda, q, q) <= top + 1e-9);
                }
            }
            // (b) the class of largest joint probability is the sign of the log odds of naive Bayes
            Func<double, double, int, int, int> classify = (lam, a, x1, x2) =>
            {
                Func<int, double> joint = y => (y == 0 ? lam : 1 - lam) * (x1 == y ? a : 1 - a) * (x2 == y ? a : 1 - a);
                return joint(1) > joint(0) ? 1 : 0;
            };
            // log P(Y = 0 | x1, x2) - log P(Y = 1 | x1, x2)
            Func<double, double, int, int, double> logOdds = (lam, a, x1, x2) =>
                Math.Log(lam / (1 - lam)) + (x1 == 0 ? 1 : -1) * Math.Log(a / (1 - a)) + (x2 == 0 ? 1 : -1) * Math.Log(a / (1 - a));
            foreach ((double lam, double a) in new[] { (3.0 / 4, 5.0 / 8), (3.0 / 5, 3.0 / 7) })
            {
                foreach (int x1 in new[] { 0, 1 })
                {
                    foreach (int x2 in new[] { 0, 1 })
                    {
                        Assert.Equal(logOdds(lam, a, x1, x2) >= 0 ? 0 : 1, classify(lam, a, x1, x2));
                    }
                }
            }
        }
    }
}
