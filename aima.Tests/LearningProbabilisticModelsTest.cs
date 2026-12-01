using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.learners;
using aima.core.learning.numeric;
using aima.core.learning.unsupervised;
using aima.core.probability.example;
using aima.core.probability.hmm;
using aima.core.probability.hmm.learning;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class LearningProbabilisticModelsTest
    {
        [Fact]
        public void CountingProbDist()
        {
            CountingProbDist<char> d = new CountingProbDist<char>("aab".ToList());
            Assert.Equal(2.0 / 3, d.probability('a'), 12);
            Assert.Equal(0, d.probability('z'), 12);
            Assert.Equal(new List<(char, double)> { ('a', 2), ('b', 1) }, d.top(2));
            // with add-one smoothing an unseen value counts once
            // (the first observation of a value adds the default count too)
            CountingProbDist<string> smoothed = new CountingProbDist<string>(new[] { "x", "x" }, 1);
            Assert.Equal(1.0 / 4, smoothed.probability("y"), 12);
            Assert.Equal(3.0 / 4, smoothed.probability("x"), 12);
            Assert.Equal(4, smoothed.getTotal(), 12);
            Random r = new Random(0);
            for (int i = 0; i < 10; i++)
            {
                Assert.Contains(d.sample(r), new[] { 'a', 'b', 'z' });
            }
            Assert.Equal(new CountingProbDist<char>("ab".ToList()), new CountingProbDist<char>("ba".ToList()));
        }

        [Fact]
        public void NaiveBayesOnTheRestaurantExamples()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(ds);
            // the predictions of aima-python, wrong on x4 and x12
            string[] expected = { "Yes", "No", "Yes", "No", "No", "Yes", "No", "Yes", "No", "No", "No", "No" };
            Assert.Equal(expected, ds.examples.Select(e => nb.predict(e)).ToArray());
            Assert.Equal(new[] { 10, 2 }, nb.test(ds));
            // P(Yes) prod P(x_i | Yes) for x1, with add-one smoothing
            Assert.Equal(0.00018084490740740742, nb.classProbability("Yes", ds.getExample(0)), 15);
        }

        [Fact]
        public void GaussianNaiveBayesOnIris()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            GaussianNaiveBayesLearner nb = new GaussianNaiveBayesLearner();
            nb.train(iris);
            Assert.Equal(5.006, nb.getMean("setosa", 0), 3);
            Assert.Equal(5.936, nb.getMean("versicolor", 0), 3);
            Assert.Equal(6.588, nb.getMean("virginica", 0), 3);
            Assert.Equal(0.352, nb.getDeviation("setosa", 0), 3);
            Assert.Equal(0.516, nb.getDeviation("versicolor", 0), 3);
            Assert.Equal(0.636, nb.getDeviation("virginica", 0), 3);
            Assert.Equal("setosa", nb.predict(new[] { 5, 3, 1, 0.1 }));
            Assert.Equal("versicolor", nb.predict(new[] { 6, 5, 3, 1.5 }));
            Assert.Equal("virginica", nb.predict(new[] { 7, 3, 6.5, 2 }));
            Assert.Equal(0.04, iris.errorRatio(nb), 9);
        }

        [Fact]
        public void SimpleNaiveBayes()
        {
            CountingProbDist<char> Dist(string s)
            {
                return new CountingProbDist<char>(s.ToList());
            }
            SimpleNaiveBayes<char> nb = new SimpleNaiveBayes<char>(new List<(string, double, CountingProbDist<char>)>
            {
                ("First", 0.5, Dist(new string('a', 50) + new string('b', 30) + new string('c', 15))),
                ("Second", 0.3, Dist(new string('a', 30) + new string('b', 45) + new string('c', 20))),
                ("Third", 0.2, Dist(new string('a', 20) + new string('b', 20) + new string('c', 35)))
            });
            Assert.Equal("First", nb.predict("aab"));
            Assert.Equal("Second", nb.predict("bb"));
            Assert.Equal("Third", nb.predict("ccbcc"));
        }

        private static double Gaussian(Random r)
        {
            // Box-Muller
            double u1 = 1.0 - r.NextDouble();
            double u2 = r.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }

        [Fact]
        public void GaussianMixtureEMSeparatesTwoBlobs()
        {
            Random r = new Random(42);
            List<double[]> data = new List<double[]>();
            for (int i = 0; i < 100; i++)
            {
                data.Add(new[] { Gaussian(r), Gaussian(r) });
            }
            for (int i = 0; i < 100; i++)
            {
                data.Add(new[] { 10 + Gaussian(r), 10 + Gaussian(r) });
            }
            GaussianMixtureEM em = new GaussianMixtureEM(2, random: new Random(7));
            em.fit(data);
            double[][] means = em.getMeans().OrderBy(m => m[0]).ToArray();
            Assert.InRange(means[0][0], -0.5, 0.5);
            Assert.InRange(means[0][1], -0.5, 0.5);
            Assert.InRange(means[1][0], 9.5, 10.5);
            Assert.InRange(means[1][1], 9.5, 10.5);
            Assert.Equal(1, em.getWeights().Sum(), 9);
            Assert.All(em.getWeights(), w => Assert.InRange(w, 0.4, 0.6));
            double[][] resp = em.getResponsibilities();
            int Label(double[] p) => p[0] > p[1] ? 0 : 1;
            Assert.NotEqual(Label(resp[0]), Label(resp[199]));
            Assert.Single(resp.Take(100).Select(Label).Distinct());
            Assert.Single(resp.Skip(100).Select(Label).Distinct());
            Assert.Equal(2, em.getCovariances()[0].getRowDimension());
        }

        [Fact]
        public void NaiveBayesEMRecoversTheBagsOfCandy()
        {
            // bag 1 has each feature with probability 0.8, bag 2 with 0.3
            Random r = new Random(42);
            List<bool[]> candies = new List<bool[]>();
            foreach (double p in new[] { 0.8, 0.3 })
            {
                for (int i = 0; i < 1000; i++)
                {
                    candies.Add(new[] { r.NextDouble() < p, r.NextDouble() < p, r.NextDouble() < p });
                }
            }
            NaiveBayesEM em = new NaiveBayesEM(2, random: new Random(7));
            em.fit(candies);
            double[][] components = em.getProbabilities().OrderBy(t => t.Sum()).ToArray();
            Assert.All(components[0], t => Assert.InRange(t, 0.2, 0.4));
            Assert.All(components[1], t => Assert.InRange(t, 0.7, 0.9));
            Assert.Equal(1, em.getWeights().Sum(), 9);
            Assert.All(em.getWeights(), w => Assert.InRange(w, 0.4, 0.6));
        }

        [Fact]
        public void BaumWelchNeverDecreasesTheLikelihood()
        {
            HiddenMarkovModel umbrella = HMMExampleFactory.getUmbrellaWorldModel();
            bool[] values = { true, true, false, true, true, false, false, false, true, false, true, true };
            List<List<AssignmentProposition>> ev = values.Select(v => new List<AssignmentProposition>
            {
                new AssignmentProposition(ExampleRV.UMBRELLA_t_RV, v)
            }).ToList();

            double[] ll = new[] { 1, 2, 5, 10, 20 }
                .Select(k => BaumWelch.logLikelihood(BaumWelch.learn(umbrella, ev, k), ev)).ToArray();
            for (int i = 1; i < ll.Length; i++)
            {
                Assert.True(ll[i] >= ll[i - 1] - 1e-9);
            }
            Assert.True(ll[ll.Length - 1] >= BaumWelch.logLikelihood(umbrella, ev) - 1e-9);

            HiddenMarkovModel learned = BaumWelch.learn(umbrella, ev, 20);
            Matrix T = learned.getTransitionModel();
            for (int i = 0; i < 2; i++)
            {
                Assert.Equal(1, T.get(i, 0) + T.get(i, 1), 9);
                Assert.Equal(1, learned.getSensorModel().GetValueOrDefault(true).get(i, i)
                    + learned.getSensorModel().GetValueOrDefault(false).get(i, i), 9);
            }
            Assert.Equal(1, learned.getPrior().get(0, 0) + learned.getPrior().get(1, 0), 9);
        }

        // Edge cases

        [Fact]
        public void EmptyCountingProbDist()
        {
            CountingProbDist<string> d = new CountingProbDist<string>();
            Assert.Equal(0, d.getTotal(), 12);
            Assert.Empty(d.top(3));
            // asking for a value registers it with count 0
            Assert.Equal(0, d.probability("a"), 12);
            // a single observation has probability 1
            d.add("a");
            Assert.Equal(1, d.probability("a"), 12);
        }

        [Fact]
        public void NaiveBayesOfASingleExample()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DataSet one = ds.emptyDataSet();
            one.add(ds.getExample(1));
            NaiveBayesLearner nb = new NaiveBayesLearner();
            nb.train(one);
            // x2 is a negative example: with add-one smoothing P(No) = 2/3
            Assert.Equal("No", nb.predict(ds.getExample(1)));
            Assert.Equal(new[] { 1, 0 }, nb.test(one));
        }

        [Fact]
        public void EMWithASingleComponent()
        {
            // one component: its weight is 1 and its parameters are the
            // maximum likelihood estimates, the frequencies and the mean
            List<bool[]> X = new List<bool[]>
            {
                new[] { true, false }, new[] { true, true }, new[] { false, false }, new[] { true, false }
            };
            NaiveBayesEM nb = new NaiveBayesEM(1, random: new Random(1));
            nb.fit(X);
            Assert.Equal(1, nb.getWeights()[0], 9);
            Assert.Equal(0.75, nb.getProbabilities()[0][0], 9);
            Assert.Equal(0.25, nb.getProbabilities()[0][1], 9);

            List<double[]> points = new List<double[]> { new[] { 0.0, 1 }, new[] { 2.0, 3 }, new[] { 4.0, 2 } };
            GaussianMixtureEM gm = new GaussianMixtureEM(1, random: new Random(1));
            gm.fit(points);
            Assert.Equal(1, gm.getWeights()[0], 9);
            Assert.Equal(2, gm.getMeans()[0][0], 9);
            Assert.Equal(2, gm.getMeans()[0][1], 9);
        }
    }
}
