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
            // the closed forms of theta_1 and theta_2 above are those of the community answer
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
            // as in the community answer: pi = alpha_i = beta_i = 1/2 (maximum likelihood
            // counts), the posterior is 1/2 on every example and the learner breaks the tie
            // with the first class, 0
            List<Example> positives = ds.examples.Where(x => x.targetValue() == "1").ToList();
            List<Example> negatives = ds.examples.Where(x => x.targetValue() == "0").ToList();
            Assert.Equal(0.5, positives.Count / 4.0);
            foreach (string a in new[] { "x1", "x2" })
            {
                Assert.Equal(0.5, positives.Count(x => x.getAttributeValueAsString(a) == "1") / (double)positives.Count);
                Assert.Equal(0.5, negatives.Count(x => x.getAttributeValueAsString(a) == "1") / (double)negatives.Count);
            }
            Assert.All(ds.examples, x => Assert.Equal("0", nb.predict(x)));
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

            // as in the community answer
            // c. from the weights 0.6, 0.4 and every probability 0.3 the bags stay
            // identical, the prior stays where it started, log likelihood -2063.16
            NaiveBayesEM flat = new NaiveBayesEM(2, 0, 20);
            flat.fit(X, new[] { 0.6, 0.4 }, new[] { new[] { 0.3, 0.3, 0.3 }, new[] { 0.3, 0.3, 0.3 } });
            Assert.Equal(new[] { 0.6, 0.4 }, flat.getWeights().Select(v => Math.Round(v, 9)));
            Assert.All(flat.getProbabilities(), row => Assert.Equal(new[] { 0.56, 0.545, 0.55 }, row.Select(v => Math.Round(v, 9))));
            Assert.InRange(LogLikelihood(X, flat.getWeights(), flat.getProbabilities()), -2063.17, -2063.15);
            // b. the first iteration from the starting point of the chapter
            NaiveBayesEM once = new NaiveBayesEM(2, 0, 1);
            once.fit(X, w0, theta0);
            Assert.Equal(0.6124, once.getWeights()[0], 4);
            double[][] expected = { new[] { 0.6684, 0.6483, 0.6558 }, new[] { 0.3887, 0.3817, 0.3827 } };
            for (int i = 0; i < 2; i++)
            {
                for (int f = 0; f < 3; f++)
                {
                    Assert.Equal(expected[i][f], once.getProbabilities()[i][f], 4);
                }
            }
            Assert.Equal(new[] { 0.3077, 0.5, 0.6923, 0.8351 },
                once.getResponsibilities().Select(r => Math.Round(r[0], 4)).Distinct().OrderBy(v => v));
            NaiveBayesEM longRun = new NaiveBayesEM(2, 0, 1000);
            longRun.fit(X, w0, theta0);
            Assert.InRange(LogLikelihood(X, longRun.getWeights(), longRun.getProbabilities()), -1979.37, -1979.35);
            // a. with flavor and wrapper only, different starts reach different parameters
            // with the log likelihood of the empirical distribution, -1344.5451
            List<bool[]> X2 = X.Select(x => new[] { x[0], x[1] }).ToList();
            double empirical = X2.GroupBy(x => (x[0], x[1])).Sum(g => g.Count() * Math.Log(g.Count() / (double)X2.Count));
            Assert.Equal(-1344.5451, empirical, 4);
            var reached = new List<double[][]>();
            foreach (double[][] start in new[]
            {
                new[] { new[] { 0.7, 0.4 }, new[] { 0.2, 0.6 } }, new[] { new[] { 0.3, 0.8 }, new[] { 0.6, 0.2 } }
            })
            {
                NaiveBayesEM em = new NaiveBayesEM(2, 1e-12, 5000);
                em.fit(X2, new[] { 0.5, 0.5 }, start);
                Assert.Equal(empirical, LogLikelihood(X2, em.getWeights(), em.getProbabilities()), 6);
                reached.Add(em.getProbabilities());
            }
            Assert.True(Enumerable.Range(0, 2).SelectMany(i => Enumerable.Range(0, 2).Select(f => Math.Abs(reached[0][i][f] - reached[1][i][f])))
                .Max() > 0.01);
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
            // as in the community answer: the all-cherry data of h1 give deterministic curves
            var table = new Dictionary<int, (double[], double)>
            {
                [1] = (new[] { 0.2, 0.3, 0.4, 0.1, 0.0 }, 0.35), [2] = (new[] { 0.3077, 0.3462, 0.3077, 0.0385, 0.0 }, 0.2692),
                [3] = (new[] { 0.4211, 0.3553, 0.2105, 0.0132, 0.0 }, 0.2039), [5] = (new[] { 0.6244, 0.2963, 0.0780, 0.0012, 0.0 }, 0.1140),
                [10] = (new[] { 0.8956, 0.1009, 0.0035, 0.0, 0.0 }, 0.0270), [20] = (new[] { 0.9937, 0.0063, 0.0, 0.0, 0.0 }, 0.0016)
            };
            foreach (var entry in table)
            {
                double[] posterior = Posterior(Enumerable.Repeat(false, entry.Key), out double lime);
                for (int k = 0; k < 5; k++)
                {
                    Assert.InRange(posterior[k], entry.Value.Item1[k] - 1e-4, entry.Value.Item1[k] + 1e-4);
                }
                Assert.InRange(lime, entry.Value.Item2 - 1e-4, entry.Value.Item2 + 1e-4);
                int n = entry.Key;
                Assert.Equal(0.1 / (0.1 + 0.2 * Math.Pow(0.75, n) + 0.4 * Math.Pow(0.5, n) + 0.2 * Math.Pow(0.25, n)), posterior[0], 12);
            }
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
            // as in the community answer: on the all-cherry data h_ML = h1 from the first
            // candy, while h_MAP is h3, h2 and then h1, predicting lime with probability 0.5,
            // 0.25, 0, 0
            List<int> hMap = Enumerable.Range(1, 4).Select(n => ArgMax(Posterior(Enumerable.Repeat(false, n), out _))).ToList();
            Assert.Equal(new List<int> { 2, 1, 0, 0 }, hMap);
            Assert.Equal(new[] { 0.5, 0.25, 0, 0 }, hMap.Select(h => LIMES[h]));
            Assert.All(Enumerable.Range(1, 4), n => Assert.Equal(0, ArgMax(LIMES.Select(q => Math.Pow(1 - q, n)).ToArray())));
        }

        // the expected utility to Ann of the optimal stopping policy for a bag of n
        // candies: she sells the rest unopened, or unwraps one and goes on
        private static double CandyValue(int n)
        {
            double[] fractions = { 0, 0.25, 0.5, 0.75, 1 }, prior = { 0.1, 0.2, 0.4, 0.2, 0.1 };
            const double cA = 2, lA = 1, cB = 1, lB = 4;
            var memo = new Dictionary<(int, int), double>();
            double V(int cherries, int limes)
            {
                int left = n - cherries - limes;
                if (left == 0)
                {
                    return 0;
                }
                if (memo.TryGetValue((cherries, limes), out double known))
                {
                    return known;
                }
                double[] post = Enumerable.Range(0, 5).Select(i => prior[i] * Math.Pow(fractions[i], limes) * Math.Pow(1 - fractions[i], cherries)).ToArray();
                double total = post.Sum();
                double pLime = Enumerable.Range(0, 5).Sum(i => post[i] / total * fractions[i]);
                double sell = left * (cB + (lB - cB) * pLime);
                double unwrap = 0;
                if (pLime > 0)
                {
                    unwrap += pLime * (lA + V(cherries, limes + 1));
                }
                if (pLime < 1)
                {
                    unwrap += (1 - pLime) * (cA + V(cherries + 1, limes));
                }
                return memo[(cherries, limes)] = Math.Max(sell, unwrap);
            }
            return V(0, 0);
        }

        // 20-Learning-Probabilistic-Models/ex_3
        [Fact]
        public void Ch20Ex3SellOrUnwrapTheCandies()
        {
            foreach (int n in new[] { 10, 16 })
            {
                Assert.Equal(2.5 * n, CandyValue(n), 9); // as in the community answer: sell unopened
            }
            foreach (int n in new[] { 17, 20, 40 })
            {
                Assert.InRange(CandyValue(n) - (2.6 * n - 1.63), -0.01, 0.01); // as in the community answer: unwrap until the first lime
            }
            Assert.Equal(50.37, Math.Round(CandyValue(20), 2)); // as in the community answer
        }

        // the gamma function by the Lanczos approximation (g = 7, 9 coefficients)
        private static double Gamma(double x)
        {
            double[] c =
            {
                0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059,
                12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7
            };
            if (x < 0.5)
            {
                return Math.PI / (Math.Sin(Math.PI * x) * Gamma(1 - x));
            }
            x -= 1;
            double a = c[0], t = x + 7.5;
            for (int i = 1; i < 9; i++)
            {
                a += c[i] / (x + i);
            }
            return Math.Sqrt(2 * Math.PI) * Math.Pow(t, x + 0.5) * Math.Exp(-t) * a;
        }

        // the integral of t^p (1 - t)^q on [0, 1], by the tanh-sinh rule t = 1 / (1 +
        // exp(-pi sinh u)), which copes with the singularities at the ends for p, q > -1
        private static double BetaIntegral(double p, double q)
        {
            const double h = 1.0 / 256;
            double sum = 0;
            for (double u = -4; u <= 4 + h / 2; u += h)
            {
                double s = Math.PI * Math.Sinh(u);
                double t = 1 / (1 + Math.Exp(-s)), oneMinusT = 1 / (1 + Math.Exp(s));
                // dt / du = t (1 - t) pi cosh u
                sum += Math.Pow(t, p) * Math.Pow(oneMinusT, q) * t * oneMinusT * Math.PI * Math.Cosh(u);
            }
            return sum * h;
        }

        // 20-Learning-Probabilistic-Models/ex_8
        [Fact]
        public void Ch20Ex8TheModeOfTheBetaDistribution()
        {
            // parts (a) and (b): the integral of t^(a-1) (1-t)^(b-1) is B(a, b) =
            // Gamma(a) Gamma(b) / Gamma(a + b), and the mean is a / (a + b)
            foreach (var (a, b) in new[] { (1.0, 1.0), (2.0, 3.0), (0.5, 0.7), (4.5, 2.0), (7.0, 7.0) })
            {
                double B = BetaIntegral(a - 1, b - 1);
                Assert.InRange(B / (Gamma(a) * Gamma(b) / Gamma(a + b)) - 1, -1e-6, 1e-6);
                Assert.InRange(BetaIntegral(a, b - 1) / B / (a / (a + b)) - 1, -1e-6, 1e-6);
            }
            // part (c): the interior mode (a - 1) / (a + b - 2)
            foreach (var (a, b) in new[] { (2.0, 3.0), (4.5, 2.0), (7.0, 7.0) })
            {
                double best = 0, bestDensity = -1;
                for (int i = 0; i <= 100000; i++)
                {
                    double t = 1e-6 + (1 - 2e-6) * i / 100000;
                    double density = Math.Pow(t, a - 1) * Math.Pow(1 - t, b - 1);
                    if (density > bestDensity)
                    {
                        best = t;
                        bestDensity = density;
                    }
                }
                Assert.InRange(best - (a - 1) / (a + b - 2), -1e-4, 1e-4); // as in the community answer
            }
            // part (d): Gamma(2 eps) / Gamma(eps)^2 ~ eps / 2
            const double eps = 1e-3;
            Assert.InRange(Gamma(2 * eps) / (Gamma(eps) * Gamma(eps)) / (eps / 2), 0.99, 1.01); // as in the community answer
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
            // as in the community answer: plain naive Bayes gets 10 of 12 (it misses x4 and
            // x12) and 6 of 12 in leave-one-out; with K = 10 boosting fits all 12 training
            // examples
            Assert.Equal(new List<int> { 4, 12 }, Enumerable.Range(0, 12)
                .Where(i => nb.predict(restaurant.getExample(i)) != restaurant.getExample(i).targetValue()).Select(i => i + 1).ToList());
            int heldOut = 0;
            for (int i = 0; i < restaurant.size(); i++)
            {
                DataSet rest = restaurant.emptyDataSet();
                for (int j = 0; j < restaurant.size(); j++)
                {
                    if (j != i)
                    {
                        rest.add(restaurant.getExample(j));
                    }
                }
                NaiveBayesLearner left = new NaiveBayesLearner();
                left.train(rest);
                heldOut += left.predict(restaurant.getExample(i)) == restaurant.getExample(i).targetValue() ? 1 : 0;
            }
            Assert.Equal(6, heldOut);
            AdaBoostLearner ten = new AdaBoostLearner(() => new WeightedNaiveBayes(), 10);
            ten.train(restaurant);
            Assert.Equal(0, ten.test(restaurant)[1]);
        }
    }
}
