using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.inductive;
using aima.core.learning.learners;
using aima.core.learning.neural;
using aima.core.learning.numeric;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class LearningFromExamplesTest
    {
        private static readonly (double[] x, string y)[] IRIS_TESTS =
        {
            (new[] { 5.0, 3.1, 0.9, 0.1 }, "setosa"),
            (new[] { 5.1, 3.5, 1.0, 0.0 }, "setosa"),
            (new[] { 4.9, 3.3, 1.1, 0.1 }, "setosa"),
            (new[] { 6.0, 3.0, 4.0, 1.1 }, "versicolor"),
            (new[] { 6.1, 2.2, 3.5, 1.0 }, "versicolor"),
            (new[] { 5.9, 2.5, 3.3, 1.1 }, "versicolor"),
            (new[] { 7.5, 4.1, 6.2, 2.3 }, "virginica"),
            (new[] { 7.3, 4.0, 6.1, 2.4 }, "virginica"),
            (new[] { 7.0, 3.3, 6.1, 2.5 }, "virginica")
        };

        private static double Grade(NumericLearner learner)
        {
            return IRIS_TESTS.Count(t => learner.predict(t.x) == t.y) / (double)IRIS_TESTS.Length;
        }

        [Fact]
        public void IrisDataSet()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            Assert.Equal(150, iris.size());
            Assert.Equal(4, iris.inputSize());
            Assert.Equal(new[] { 5.1, 3.5, 1.4, 0.2 }, iris.getInput(0));
            Assert.Equal("setosa", iris.getTarget(0));
            Assert.Equal(new List<string> { "setosa", "versicolor", "virginica" }, iris.getClasses());
            Assert.Equal(iris, NumericDataSet.getIrisDataSet());
            Assert.Equal(iris.GetHashCode(), NumericDataSet.getIrisDataSet().GetHashCode());
            Assert.Equal(2, iris.subset(new[] { 0, 149 }).size());
        }

        [Fact]
        public void KNearestNeighbors()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            KNearestNeighborsLearner knn = new KNearestNeighborsLearner(3);
            knn.train(iris);
            Assert.Equal("setosa", knn.predict(new[] { 5, 3, 1, 0.1 }));
            Assert.Equal("virginica", knn.predict(new[] { 7.5, 4, 6, 2 }));
            Assert.Equal(1.0, Grade(knn));
            Assert.True(iris.errorRatio(knn) < 0.1);
            Assert.Throws<ArgumentException>(() => new KNearestNeighborsLearner(0));
        }

        [Fact]
        public void LinearRegressionByGradientDescent()
        {
            List<double[]> X = Enumerable.Range(0, 11).Select(i => new[] { i / 10.0 }).ToList();
            List<double> y = X.Select(x => 2 * x[0] + 1).ToList();
            LinearRegression h = new LinearRegression(0.5, 2000, new Random(1));
            h.train(X, y);
            Assert.Equal(1, h.getWeights()[0], 6);
            Assert.Equal(2, h.getWeights()[1], 6);
            Assert.Equal(2, h.predict(new[] { 0.5 }), 6);

            // on iris, with the classes as numbers, it gives a number
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            List<string> classes = iris.getClasses();
            NumericDataSet numbered = new NumericDataSet();
            for (int i = 0; i < iris.size(); i++)
            {
                numbered.add(iris.getInput(i), classes.IndexOf(iris.getTarget(i)).ToString());
            }
            LinearRegression linear = new LinearRegression();
            linear.train(numbered);
            Assert.False(double.IsNaN(linear.predict(iris.getInput(0))));
        }

        [Fact]
        public void LogisticRegressionSeparatesTheClasses()
        {
            List<double[]> X = new[] { -2, -1.5, -1, -0.5, 0.5, 1, 1.5, 2 }.Select(v => new[] { v }).ToList();
            List<double> y = new List<double> { 0, 0, 0, 0, 1, 1, 1, 1 };
            LogisticRegression h = new LogisticRegression(1, 1000, new Random(1));
            h.train(X, y);
            Assert.True(h.predict(new[] { -1.0 }) < 0.05);
            Assert.True(h.predict(new[] { 1.0 }) > 0.95);
            Assert.InRange(h.predict(new[] { 0.0 }), 0.45, 0.55);
        }

        [Fact]
        public void NeuralNetworkByBackPropagation()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            NeuralNetworkLearner nn = new NeuralNetworkLearner(new[] { 5 }, 0.15, 75, new Sigmoid(), new Random(1));
            nn.train(iris);
            Assert.True(Grade(nn) >= 1.0 / 3);
            Assert.True(iris.errorRatio(nn) < 0.21);
            Assert.Equal(3, nn.outputs(iris.getInput(0)).Length);
        }

        [Fact]
        public void Perceptron()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            PerceptronLearner perceptron = new PerceptronLearner(0.1, 100, new Random(1));
            perceptron.train(iris);
            Assert.True(Grade(perceptron) > 0.5);
            Assert.True(iris.errorRatio(perceptron) < 0.4);
        }

        [Fact]
        public void Activations()
        {
            Assert.Equal(0.5, new Sigmoid().function(0), 12);
            Assert.Equal(0.25, new Sigmoid().derivative(0.5), 12);
            Assert.Equal(0, new ReLU().function(-3), 12);
            Assert.Equal(1, new ReLU().derivative(2), 12);
            Assert.Equal(0, new Tanh().derivative(1), 12);
            Assert.Equal(-0.02, new LeakyReLU(0.01).function(-2), 12);
            Assert.Equal(0.01 * Math.Exp(-1), new ELU(0.01).derivative(new ELU(0.01).function(-1)), 12);
            Assert.Equal(new Sigmoid().function(1.5), new SoftPlus().derivative(new SoftPlus().function(1.5)), 12);
            Assert.Equal(new ELU(0.1), new ELU(0.1));
            Assert.NotEqual(new ELU(0.1), new ELU(0.2));
        }

        [Fact]
        public void WeightedModeAndReplicate()
        {
            Assert.Equal('b', EnsembleLearner.weightedMode("abbaa".ToList(), new List<double> { 1, 2, 3, 1, 2 }));
            Assert.Equal(new List<char> { 'A', 'B', 'B', 'C' },
                ReplicatedWeightedLearner.weightedReplicate("ABC".ToList(), new List<double> { 1, 2, 1 }, 4, new Random(0)));
            List<char> sample = ReplicatedWeightedLearner.weightedReplicate("ABC".ToList(),
                new List<double> { 1, 1, 1 }, 4, new Random(0));
            Assert.Equal(4, sample.Count);
            Assert.Equal(3, sample.Distinct().Count());
        }

        [Fact]
        public void EnsembleAndAdaBoostOfReplicatedTrees()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            EnsembleLearner ensemble = new EnsembleLearner(new Learner[]
            {
                new DecisionTreeLearner(), new DecisionTreeLearner(), new MajorityLearner()
            });
            ensemble.train(ds);
            Assert.Equal(new[] { 12, 0 }, ensemble.test(ds));

            int k = 0;
            AdaBoostLearner ada = new AdaBoostLearner(
                () => new ReplicatedWeightedLearner(new DecisionTreeLearner(), new Random(k++)), 5);
            ada.train(ds);
            Assert.Equal(new[] { 12, 0 }, ada.test(ds));
        }

        [Fact]
        public void RandomForest()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            RandomForestLearner forest = new RandomForestLearner(5, 0.7, new Random(3));
            forest.train(ds);
            Assert.Equal(5, forest.getTrees().Count);
            foreach (Example e in ds.examples)
            {
                Assert.Contains(forest.predict(e), new[] { "Yes", "No" });
            }
            int[] results = forest.test(ds);
            Assert.Equal(12, results[0] + results[1]);
            Assert.True(results[0] >= 4);
        }

        [Fact]
        public void SupportVectorMachines()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            MultiClassLearner ovr = new MultiClassLearner(new SVC());
            ovr.train(iris);
            Assert.Equal(1.0, Grade(ovr));
            Assert.True(iris.errorRatio(ovr) < 0.1);
            MultiClassLearner ovo = new MultiClassLearner(new SVC(), false);
            ovo.train(iris);
            Assert.Equal(1.0, Grade(ovo));

            // xor with the Gaussian kernel
            List<double[]> X = new List<double[]> { new[] { 0.0, 0 }, new[] { 1.0, 1 }, new[] { 0.0, 1 }, new[] { 1.0, 0 } };
            List<double> y = new List<double> { -1, -1, 1, 1 };
            SVC xor = new SVC(Kernels.rbf(1), 10).fit(X, y);
            for (int j = 0; j < 4; j++)
            {
                Assert.Equal(y[j], xor.predict(X[j]));
            }
            Assert.Equal(4, xor.getSupportVectors().Count);
        }

        [Fact]
        public void SupportVectorRegression()
        {
            // the flattest line within 0.1 of y = 2x + 1 on [0, 1]
            List<double[]> X = Enumerable.Range(0, 11).Select(i => new[] { i / 10.0 }).ToList();
            List<double> y = X.Select(x => 2 * x[0] + 1).ToList();
            SVR svr = new SVR(Kernels.linear, 10, 0.1).fit(X, y);
            Assert.Equal(1.1, svr.predict(new[] { 0.0 }), 6);
            Assert.Equal(2.9, svr.predict(new[] { 1.0 }), 6);
            Assert.Equal(9, Kernels.polynomial(2, 1)(new[] { 1.0, 1 }, new[] { 1.0, 1 }), 12);
            Assert.Equal(Math.Exp(-2), Kernels.rbf(1)(new[] { 0.0, 0 }, new[] { 1.0, 1 }), 12);
        }

        // WEIGHTED-MAJORITY (Figure 19.25)

        private class ConstantLearner : Learner
        {
            private readonly String value;

            public ConstantLearner(String value)
            {
                this.value = value;
            }

            public void train(DataSet ds)
            {

            }

            public String predict(Example e)
            {
                return value;
            }

            public int[] test(DataSet ds)
            {
                int right = ds.examples.Count(e => e.targetValue() == value);
                return new[] { right, ds.size() - right };
            }
        }

        [Fact]
        public void WeightedMajorityVote()
        {
            var h = new List<Learner> { new ConstantLearner("Yes"), new ConstantLearner("No"), new ConstantLearner("No") };
            Example e = DataSetFactory.getRestaurantDataSet().getExample(0);
            var values = new List<String> { "Yes", "No" };
            Assert.Equal("Yes", AdaBoostLearner.weightedMajority(h, new List<double> { 3, 1, 1 }, values, e));
            Assert.Equal("No", AdaBoostLearner.weightedMajority(h, new List<double> { 1, 1, 1 }, values, e));
            Assert.Equal("No", AdaBoostLearner.weightedMajority(h, new List<double> { 1.9, 1, 1 }, values, e));
            // a tie goes to the first value
            Assert.Equal("Yes", AdaBoostLearner.weightedMajority(h, new List<double> { 2, 1, 1 }, values, e));
            Assert.Equal("No", AdaBoostLearner.weightedMajority(h, new List<double> { 2, 1, 1 }, new List<String> { "No", "Yes" }, e));
        }

        // The learning curve (Figure 19.7)

        [Fact]
        public void LearningCurveOfADecisionTree()
        {
            // the parity of x, with an irrelevant attribute
            DataSetSpecification spec = new DataSetSpecification();
            spec.defineStringAttribute("x", new[] { "0", "1", "2", "3" });
            spec.defineStringAttribute("noise", new[] { "p", "q" });
            spec.defineStringAttribute("parity", new[] { "even", "odd" });
            DataSet ds = new DataSet(spec);
            for (int i = 0; i < 40; i++)
            {
                ds.add(DataSetFactory.exampleFromString((i % 4) + "," + (i % 3 == 0 ? "p" : "q") + ","
                    + (i % 2 == 0 ? "even" : "odd"), spec, ","));
            }
            List<Tuple<int, double>> curve = LearningCurve.learningCurve(() => new DecisionTreeLearner(), ds,
                new[] { 1, 5, 20 }, 20, new Random(1));
            Assert.Equal(new[] { 1, 5, 20 }, curve.Select(p => p.Item1));
            // trained on one example, the tree predicts its class, which 19 of the
            // other 39 examples have
            Assert.Equal(19.0 / 39, curve[0].Item2, 9);
            // trained on 20, it has almost surely seen every value of x
            Assert.InRange(curve[2].Item2, 0.95, 1.0);
            Assert.True(curve[1].Item2 > curve[0].Item2);
            Assert.Equal(40, ds.size());
            Assert.Throws<ArgumentException>(() => LearningCurve.learningCurve(() => new DecisionTreeLearner(), ds,
                new[] { 40 }, 1, new Random(1)));
        }

        // Edge cases

        [Fact]
        public void KNearestNeighborsTiesAndLargeK()
        {
            NumericDataSet ds = new NumericDataSet();
            ds.add(new[] { 0.0 }, "a");
            ds.add(new[] { 1.0 }, "a");
            ds.add(new[] { 3.0 }, "b");
            KNearestNeighborsLearner one = new KNearestNeighborsLearner(1);
            one.train(ds);
            // with k = 1 every training example is classified as itself
            Assert.Equal(0.0, ds.errorRatio(one));
            // a tie of votes goes to the nearest neighbor
            KNearestNeighborsLearner two = new KNearestNeighborsLearner(2);
            two.train(ds);
            Assert.Equal("b", two.predict(new[] { 2.4 }));
            // with k larger than the data set, the majority of all the examples
            KNearestNeighborsLearner all = new KNearestNeighborsLearner(10);
            all.train(ds);
            Assert.Equal("a", all.predict(new[] { 3.0 }));
        }

        [Fact]
        public void LinearRegressionOfASingleExample()
        {
            LinearRegression h = new LinearRegression(0.1, 2000, new Random(1));
            h.train(new List<double[]> { new[] { 2.0 } }, new List<double> { 3.0 });
            Assert.Equal(3.0, h.predict(new[] { 2.0 }), 6);
        }

        [Fact]
        public void PerceptronOfASingleClass()
        {
            NumericDataSet ds = new NumericDataSet();
            ds.add(new[] { 0.0, 1 }, "only");
            ds.add(new[] { 1.0, 0 }, "only");
            PerceptronLearner perceptron = new PerceptronLearner(0.1, 10, new Random(1));
            perceptron.train(ds);
            Assert.Single(perceptron.outputs(new[] { 5.0, 5 }));
            Assert.Equal("only", perceptron.predict(new[] { -3.0, 7 }));
        }

        [Fact]
        public void WeightedReplicateEdgeCases()
        {
            Assert.Empty(ReplicatedWeightedLearner.weightedReplicate("AB".ToList(), new List<double> { 1, 1 }, 0, new Random(0)));
            // an element of weight 0 is never chosen
            Assert.Equal(new List<char> { 'B', 'B', 'B' },
                ReplicatedWeightedLearner.weightedReplicate("AB".ToList(), new List<double> { 0, 1 }, 3, new Random(0)));
            // a single learner is the ensemble
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            EnsembleLearner ensemble = new EnsembleLearner(new Learner[] { new MajorityLearner() });
            ensemble.train(ds);
            Assert.Equal(new[] { 6, 6 }, ensemble.test(ds));
            Assert.Equal("Yes", EnsembleLearner.vote(new List<string> { "Yes" }));
        }

        [Fact]
        public void RegressionsAfterZeroEpochsKeepTheirInitialWeights()
        {
            // the weights are drawn uniformly in [-0.5, 0.5) and never updated
            Random draw = new Random(5);
            double[] initial = { draw.NextDouble() - 0.5, draw.NextDouble() - 0.5 };
            List<double[]> X = new List<double[]> { new[] { 1.0 }, new[] { 2.0 } };
            List<double> y = new List<double> { 0, 1 };
            LinearRegression linear = new LinearRegression(0.5, 0, new Random(5));
            linear.train(X, y);
            Assert.Equal(initial, linear.getWeights());
            LogisticRegression logistic = new LogisticRegression(0.5, 0, new Random(5));
            logistic.train(X, y);
            Assert.Equal(initial, logistic.getWeights());
            Assert.Equal(1 / (1 + Math.Exp(-(initial[0] + initial[1]))), logistic.predict(new[] { 1.0 }), 12);
        }

        [Fact]
        public void LogisticRegressionOfASingleExample()
        {
            LogisticRegression h = new LogisticRegression(1, 2000, new Random(1));
            h.train(new List<double[]> { new[] { 1.0 } }, new List<double> { 1.0 });
            Assert.True(h.predict(new[] { 1.0 }) > 0.9);
        }

        private static NumericDataSet firstIris(int n)
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            NumericDataSet ds = new NumericDataSet();
            for (int i = 0; i < n; i++)
            {
                ds.add(iris.getInput(i), iris.getTarget(i));
            }
            return ds;
        }

        [Fact]
        public void NumericLearnersOnASingleExample()
        {
            // a single setosa: every classifier can only predict it
            NumericDataSet one = firstIris(1);
            foreach (NumericLearner learner in new NumericLearner[]
            {
                new KNearestNeighborsLearner(1), new KNearestNeighborsLearner(3),
                new PerceptronLearner(0.1, 10, new Random(1)),
                new NeuralNetworkLearner(new[] { 3 }, 0.1, 10, new Sigmoid(), new Random(1))
            })
            {
                learner.train(one);
                Assert.Equal("setosa", learner.predict(new[] { 7.5, 4.1, 6.2, 2.3 }));
                Assert.Equal(0.0, one.errorRatio(learner));
            }
        }

        [Fact]
        public void NeuralNetworksAfterZeroEpochs()
        {
            // only the weights are drawn: the outputs are those of the
            // network as initialized, one per class, in (0, 1)
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            NeuralNetworkLearner nn = new NeuralNetworkLearner(new[] { 5 }, 0.15, 0, new Sigmoid(), new Random(1));
            nn.train(iris);
            double[] outputs = nn.outputs(iris.getInput(0));
            Assert.Equal(3, outputs.Length);
            Assert.All(outputs, o => Assert.InRange(o, 0.0, 1.0));
            PerceptronLearner perceptron = new PerceptronLearner(0.1, 0, new Random(1));
            perceptron.train(iris);
            Assert.Contains(perceptron.predict(iris.getInput(0)), iris.getClasses());
            // and the same seed draws the same network
            NeuralNetworkLearner again = new NeuralNetworkLearner(new[] { 5 }, 0.15, 0, new Sigmoid(), new Random(1));
            again.train(iris);
            Assert.Equal(outputs, again.outputs(iris.getInput(0)));
        }

        [Fact]
        public void SupportVectorMachineOfTwoPoints()
        {
            // the maximum-margin separator of (0, 0) and (2, 2) is the line
            // x1 + x2 = 2, and both points are support vectors
            List<double[]> X = new List<double[]> { new[] { 0.0, 0 }, new[] { 2.0, 2 } };
            List<double> y = new List<double> { -1, 1 };
            SVC svc = new SVC().fit(X, y);
            Assert.Equal(2, svc.getSupportVectors().Count);
            Assert.Equal(-1.0, svc.predict(new[] { 0.9, 0.9 }));
            Assert.Equal(1.0, svc.predict(new[] { 1.1, 1.1 }));
            Assert.Equal(-1.0, svc.predict(new[] { 2.0, -0.2 }));
            Assert.Equal(1.0, svc.predict(new[] { 2.0, 0.2 }));
        }

        [Fact]
        public void SupportVectorRegressionOfOneExampleAndOfATargetInTheTube()
        {
            SVR one = new SVR(Kernels.linear, 10, 0.1).fit(new List<double[]> { new[] { 1.0 } }, new List<double> { 3.0 });
            Assert.InRange(one.predict(new[] { 1.0 }), 2.9 - 1e-6, 3.1 + 1e-6);
            // a constant target: a flat regressor stays within 0.1 of it
            List<double[]> X = Enumerable.Range(0, 5).Select(i => new[] { (double)i }).ToList();
            List<double> y = Enumerable.Repeat(0.05, 5).ToList();
            SVR flat = new SVR(Kernels.linear, 10, 0.1).fit(X, y);
            foreach (double[] x in X)
            {
                Assert.InRange(flat.predict(x), 0.05 - 0.1 - 1e-6, 0.05 + 0.1 + 1e-6);
            }
            Assert.Equal(flat.predict(X[0]), flat.predict(X[4]), 6);
        }

        [Fact]
        public void EnsembleTiesGoToTheFirstValue()
        {
            Assert.Equal("Yes", EnsembleLearner.vote(new List<string> { "Yes", "No" }));
            Assert.Equal("No", EnsembleLearner.vote(new List<string> { "No", "Yes", "Yes", "No" }));
            Assert.Equal('a', EnsembleLearner.weightedMode("ab".ToList(), new List<double> { 1, 1 }));
            Assert.Equal('b', EnsembleLearner.weightedMode("bab".ToList(), new List<double> { 1, 2, 1 }));
        }

        [Fact]
        public void ARandomForestOfOneTreeAndOfOneExample()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            RandomForestLearner single = new RandomForestLearner(1, 0.7, new Random(4));
            single.train(ds);
            Assert.Single(single.getTrees());
            foreach (Example e in ds.examples)
            {
                Assert.Equal(single.getTrees()[0].predict(e), single.predict(e));
            }
            // trained on one example, every tree predicts its class
            DataSet one = ds.emptyDataSet();
            one.add(ds.getExample(0));
            RandomForestLearner forest = new RandomForestLearner(3, 0.7, new Random(5));
            forest.train(one);
            string target = ds.getExample(0).targetValue();
            Assert.All(ds.examples, e => Assert.Equal(target, forest.predict(e)));
        }

        [Fact]
        public void WeightedMajorityAndReplicateOfASingleElement()
        {
            Example e = DataSetFactory.getRestaurantDataSet().getExample(0);
            var values = new List<String> { "Yes", "No" };
            Assert.Equal("No", AdaBoostLearner.weightedMajority(new List<Learner> { new ConstantLearner("No") },
                new List<double> { 0.3 }, values, e));
            Assert.Equal(new List<char> { 'A', 'A', 'A' },
                ReplicatedWeightedLearner.weightedReplicate("A".ToList(), new List<double> { 5 }, 3, new Random(0)));
        }

        // a weighted learner that memorizes the examples: no error at all
        private class Memorizer : WeightedLearner
        {
            private readonly Dictionary<String, String> seen = new Dictionary<String, String>();

            public void train(DataSet ds)
            {
                train(ds, null);
            }

            public void train(DataSet ds, double[] w)
            {
                foreach (Example e in ds.examples)
                {
                    seen[e.ToString()] = e.targetValue();
                }
            }

            public String predict(Example e)
            {
                return seen.GetValueOrDefault(e.ToString(), "Unknown");
            }

            public int[] test(DataSet ds)
            {
                int right = ds.examples.Count(e => predict(e) == e.targetValue());
                return new[] { right, ds.size() - right };
            }
        }

        [Fact]
        public void AdaBoostOfHypothesesWithoutErrors()
        {
            // an error of 0 is raised to a small epsilon, so the weights stay
            // finite and, as Figure 19.25 does not stop early, all the K
            // hypotheses are learned
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            int made = 0;
            AdaBoostLearner ada = new AdaBoostLearner(() =>
            {
                made++;
                return new Memorizer();
            }, 4);
            ada.train(ds);
            Assert.Equal(4, made);
            Assert.Equal(new[] { 12, 0 }, ada.test(ds));
        }
    }
}
