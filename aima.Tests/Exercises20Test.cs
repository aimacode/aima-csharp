using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.learners;
using aima.core.learning.numeric;
using aima.core.learning.unsupervised;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 20 (3rd edition), Learning
     * Probabilistic Models.
     *
     * @author Donato Meoli
     */
    public class Exercises20Test
    {
        // 20-Learning-Probabilistic-Models/ex_6
        [Fact]
        public void Ch20Ex6LinearRegressionMatchesTheNormalEquations()
        {
            Random random = new Random(2);
            List<double[]> X = new List<double[]>();
            List<double> y = new List<double>();
            for (int j = 0; j < 50; j++)
            {
                double x = j / 49.0;
                // y = 2 + 3 x plus Gaussian noise of deviation 0.1 (Box-Muller)
                double noise = Math.Sqrt(-2 * Math.Log(1.0 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
                X.Add(new[] { x });
                y.Add(2 + 3 * x + 0.1 * noise);
            }
            // the maximum likelihood weights solve the normal equations
            int n = X.Count;
            double sx = X.Sum(x => x[0]), sy = y.Sum();
            double sxx = X.Sum(x => x[0] * x[0]), sxy = Enumerable.Range(0, n).Sum(j => X[j][0] * y[j]);
            double w1 = (n * sxy - sx * sy) / (n * sxx - sx * sx);
            double w0 = (sy - w1 * sx) / n;

            LinearRegression h = new LinearRegression(0.5, 20000, new Random(1));
            h.train(X, y);
            Assert.InRange(h.getWeights()[0], w0 - 1e-4, w0 + 1e-4);
            Assert.InRange(h.getWeights()[1], w1 - 1e-4, w1 + 1e-4);
            Assert.InRange(w1, 2.8, 3.2);
        }

        // 20-Learning-Probabilistic-Models/ex_10
        [Fact]
        public void Ch20Ex10NaiveBayesOnXor()
        {
            DataSetSpecification spec = new DataSetSpecification();
            spec.defineStringAttribute("x1", new[] { "0", "1" });
            spec.defineStringAttribute("x2", new[] { "0", "1" });
            spec.defineStringAttribute("y", new[] { "0", "1" });
            DataSet ds = new DataSet(spec);
            foreach (string row in new[] { "0,0,0", "0,1,1", "1,0,1", "1,1,0" })
            {
                ds.add(DataSetFactory.exampleFromString(row, spec, ","));
            }
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(ds);
            foreach (Example e in ds.examples)
            {
                foreach (string c in new[] { "0", "1" })
                {
                    // P(c) prod P(x_i | c), from the counts with add-one smoothing
                    int nc = ds.examples.Count(x => x.targetValue() == c);
                    double expected = (nc + 1.0) / (ds.size() + 2);
                    foreach (string a in new[] { "x1", "x2" })
                    {
                        int count = ds.examples.Count(x => x.targetValue() == c
                            && x.getAttributeValueAsString(a) == e.getAttributeValueAsString(a));
                        expected *= (count + 1.0) / (nc + 2);
                    }
                    Assert.Equal(expected, nb.classProbability(c, e), 12);
                }
                double p1 = nb.classProbability("1", e);
                Assert.Equal(0.5, p1 / (p1 + nb.classProbability("0", e)), 12);
            }
        }

        // the 1000 candies of section 20.3.2: flavor cherry, wrapper red, hole
        private static List<bool[]> Candies()
        {
            List<bool[]> candies = new List<bool[]>();
            int[] counts = { 273, 93, 104, 90, 79, 100, 94, 167 };
            for (int c = 0; c < 8; c++)
            {
                bool cherry = c < 4, red = c % 4 < 2, hole = c % 2 == 0;
                for (int i = 0; i < counts[c]; i++)
                {
                    candies.Add(new[] { cherry, red, hole });
                }
            }
            return candies;
        }

        private static double LogLikelihood(List<bool[]> X, double[] weights, double[][] theta)
        {
            double ll = 0;
            foreach (bool[] x in X)
            {
                double p = 0;
                for (int i = 0; i < weights.Length; i++)
                {
                    double q = weights[i];
                    for (int f = 0; f < x.Length; f++)
                    {
                        q *= x[f] ? theta[i][f] : 1 - theta[i][f];
                    }
                    p += q;
                }
                ll += Math.Log(p);
            }
            return ll;
        }

        // 20-Learning-Probabilistic-Models/ex_11
        [Fact]
        public void Ch20Ex11EMOnTheCandyData()
        {
            List<bool[]> X = Candies();
            Assert.Equal(1000, X.Count);
            // the starting point of the book
            double[] w0 = { 0.6, 0.4 };
            double[][] theta0 = { new[] { 0.6, 0.6, 0.6 }, new[] { 0.4, 0.4, 0.4 } };
            double previous = LogLikelihood(X, w0, theta0);
            for (int t = 1; t <= 10; t++)
            {
                NaiveBayesEM em = new NaiveBayesEM(2, 0, t);
                em.fit(X, w0, theta0);
                double ll = LogLikelihood(X, em.getWeights(), em.getProbabilities());
                Assert.True(ll >= previous - 1e-9, "iteration " + t + ": " + ll + " < " + previous);
                previous = ll;
            }

            // all the parameters equal: the two classes stay the same, with
            // the frequencies of the features
            NaiveBayesEM symmetric = new NaiveBayesEM(2, 0, 20);
            symmetric.fit(X, new[] { 0.5, 0.5 }, new[] { new[] { 0.6, 0.6, 0.6 }, new[] { 0.6, 0.6, 0.6 } });
            double[][] theta = symmetric.getProbabilities();
            for (int f = 0; f < 3; f++)
            {
                double frequency = X.Count(x => x[f]) / 1000.0;
                Assert.Equal(frequency, theta[0][f], 9);
                Assert.Equal(frequency, theta[1][f], 9);
            }
            Assert.Equal(0.5, symmetric.getWeights()[0], 9);
        }

        // the candy hypotheses h1, ..., h5: their fractions of lime candies
        // and their prior probabilities
        private static readonly double[] LIMES = { 0, 0.25, 0.5, 0.75, 1 };
        private static readonly double[] PRIORS = { 0.1, 0.2, 0.4, 0.2, 0.1 };

        // sequential Bayesian updating: the posterior over the hypotheses
        // after the candies (true for lime) and the predictive P(next = lime)
        private static double[] Posterior(IEnumerable<bool> candies, out double lime)
        {
            double[] posterior = (double[])PRIORS.Clone();
            foreach (bool candy in candies)
            {
                for (int i = 0; i < posterior.Length; i++)
                {
                    posterior[i] *= candy ? LIMES[i] : 1 - LIMES[i];
                }
                double total = posterior.Sum();
                for (int i = 0; i < posterior.Length; i++)
                {
                    posterior[i] /= total;
                }
            }
            lime = posterior.Select((p, i) => p * LIMES[i]).Sum();
            return posterior;
        }

        private static List<bool> Candies(double lime, int n, Random random)
        {
            return Enumerable.Range(0, n).Select(i => random.NextDouble() < lime).ToList();
        }

        private static int ArgMax(double[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] > values[best])
                {
                    best = i;
                }
            }
            return best;
        }

        // 20-Learning-Probabilistic-Models/ex_1
        [Fact]
        public void Ch20Ex1BayesianLearningConcentratesOnTheGeneratingHypothesis()
        {
            Random random = new Random(20);
            for (int i = 0; i < LIMES.Length; i++)
            {
                double[] posterior = Posterior(Candies(LIMES[i], 1000, random), out double lime);
                Assert.True(posterior[i] > 0.9, "h" + (i + 1) + ": " + posterior[i]);
                Assert.Equal(1.0, posterior.Sum(), 9);
                Assert.InRange(lime, LIMES[i] - 0.05, LIMES[i] + 0.05);
            }
            // before any candy the prediction is the prior mean
            Posterior(new bool[0], out double prior);
            Assert.Equal(0.5, prior, 12);
        }

        // 20-Learning-Probabilistic-Models/ex_2
        [Fact]
        public void Ch20Ex2MapAndMlPredictionsConvergeToTheBayesianOne()
        {
            Random random = new Random(21);
            for (int i = 0; i < LIMES.Length; i++)
            {
                List<bool> candies = Candies(LIMES[i], 1000, random);
                double[] posterior = Posterior(candies, out double lime);
                int map = ArgMax(posterior);
                int nl = candies.Count(c => c), nc = candies.Count - nl;
                // the log likelihood nl log q + nc log(1 - q), with 0 log 0 = 0
                double[] ll = LIMES.Select(q => (nl > 0 ? nl * Math.Log(q) : 0) + (nc > 0 ? nc * Math.Log(1 - q) : 0))
                    .ToArray();
                int ml = ArgMax(ll);
                Assert.Equal(i, map);
                Assert.Equal(i, ml);
                Assert.InRange(LIMES[map], lime - 0.05, lime + 0.05);
                Assert.InRange(LIMES[ml], lime - 0.05, lime + 0.05);
            }
            // after a single lime candy MAP still predicts h3 and ML h5
            List<bool> one = new List<bool> { true };
            double[] after = Posterior(one, out _);
            Assert.Equal(2, ArgMax(after));
            Assert.Equal(4, ArgMax(LIMES.Select(q => Math.Log(q)).ToArray()));
        }

        // naive Bayes with the examples weighted: example j counts N w[j]
        // times (as in a replication by the weights), each value once more
        // for the add-one smoothing
        private class WeightedNaiveBayes : WeightedLearner
        {
            private List<string> classes;
            private List<string> attributes;
            private Dictionary<string, double> classCounts;
            private Dictionary<(string, string, string), double> counts;
            private Dictionary<(string, string), double> totals;

            public void train(DataSet ds)
            {
                train(ds, Enumerable.Repeat(1.0 / ds.size(), ds.size()).ToArray());
            }

            public void train(DataSet ds, double[] w)
            {
                classes = ds.getPossibleAttributeValues(ds.getTargetAttributeName());
                attributes = ds.getNonTargetAttributes();
                classCounts = classes.ToDictionary(c => c, c => 1.0);
                counts = new Dictionary<(string, string, string), double>();
                totals = new Dictionary<(string, string), double>();
                foreach (string c in classes)
                {
                    foreach (string a in attributes)
                    {
                        foreach (string v in ds.getPossibleAttributeValues(a))
                        {
                            counts[(c, a, v)] = 1.0;
                        }
                        totals[(c, a)] = ds.getPossibleAttributeValues(a).Count;
                    }
                }
                for (int j = 0; j < ds.size(); j++)
                {
                    Example e = ds.getExample(j);
                    string c = e.targetValue();
                    double n = ds.size() * w[j];
                    classCounts[c] += n;
                    foreach (string a in attributes)
                    {
                        counts[(c, a, e.getAttributeValueAsString(a))] += n;
                        totals[(c, a)] += n;
                    }
                }
            }

            private double probability(string c, Example e)
            {
                double p = classCounts[c] / classCounts.Values.Sum();
                foreach (string a in attributes)
                {
                    p *= counts[(c, a, e.getAttributeValueAsString(a))] / totals[(c, a)];
                }
                return p;
            }

            public string predict(Example e)
            {
                string best = classes[0];
                foreach (string c in classes)
                {
                    if (probability(c, e) > probability(best, e))
                    {
                        best = c;
                    }
                }
                return best;
            }

            public int[] test(DataSet ds)
            {
                int right = ds.examples.Count(e => predict(e) == e.targetValue());
                return new[] { right, ds.size() - right };
            }
        }

        // 20-Learning-Probabilistic-Models/ex_5
        [Fact]
        public void Ch20Ex5BoostedNaiveBayesOnTheRestaurantData()
        {
            DataSet restaurant = DataSetFactory.getRestaurantDataSet();
            WeightedNaiveBayes single = new WeightedNaiveBayes();
            single.train(restaurant);
            AdaBoostLearner boosted = new AdaBoostLearner(() => new WeightedNaiveBayes(), 5);
            boosted.train(restaurant);
            double singleError = single.test(restaurant)[1] / (double)restaurant.size();
            double boostedError = boosted.test(restaurant)[1] / (double)restaurant.size();
            Assert.True(singleError < 0.5, "naive Bayes: " + singleError);
            Assert.True(boostedError <= singleError, boostedError + " > " + singleError);
            // with uniform weights the weighted learner is the naive Bayes
            // learner of the library, with the same add-one smoothing
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(restaurant);
            Assert.All(restaurant.examples, e => Assert.Equal(nb.predict(e), single.predict(e)));
        }
    }
}
