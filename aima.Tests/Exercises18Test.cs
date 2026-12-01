using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.deep;
using aima.core.learning.framework;
using aima.core.learning.inductive;
using aima.core.learning.learners;
using aima.core.learning.neural;
using aima.core.learning.numeric;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 18 (3rd edition), Learning from
     * Examples.
     *
     * @author Donato Meoli
     */
    public class Exercises18Test
    {
        // a data set of binary attributes a1, ..., an and target y, one row
        // for each example, the target last
        private static DataSet BinaryDataSet(int[][] rows)
        {
            DataSetSpecification spec = new DataSetSpecification();
            for (int i = 1; i < rows[0].Length; i++)
            {
                spec.defineStringAttribute("a" + i, new[] { "0", "1" });
            }
            spec.defineStringAttribute("y", new[] { "0", "1" });
            DataSet ds = new DataSet(spec);
            foreach (int[] row in rows)
            {
                ds.add(DataSetFactory.exampleFromString(string.Join(",", row), spec, ","));
            }
            return ds;
        }

        private static NumericDataSet NumericBinaryDataSet(int[][] rows)
        {
            NumericDataSet ds = new NumericDataSet();
            foreach (int[] row in rows)
            {
                ds.add(row.Take(row.Length - 1).Select(v => (double)v).ToArray(), row[row.Length - 1].ToString());
            }
            return ds;
        }

        // the number of leaves and the depth of a decision tree over binary
        // attributes
        private static int Leaves(DecisionTree tree)
        {
            if (tree is ConstantDecisionTree)
            {
                return 1;
            }
            return new[] { "0", "1" }.Select(v => tree.getNode(v)).Where(t => t != null).Sum(t => Leaves(t));
        }

        private static int Depth(DecisionTree tree)
        {
            if (tree is ConstantDecisionTree)
            {
                return 0;
            }
            return 1 + new[] { "0", "1" }.Select(v => tree.getNode(v)).Where(t => t != null).Max(t => Depth(t));
        }

        // 18-Learning-From-Examples/ex_8
        [Fact]
        public void Ch18Ex8DecisionTreeSplitsOnTheAttributeOfLargestGain()
        {
            DataSet ds = BinaryDataSet(new[]
            {
                new[] { 1, 0, 0, 0 }, new[] { 1, 0, 1, 0 }, new[] { 0, 1, 0, 0 }, new[] { 1, 1, 1, 1 }, new[] { 1, 1, 0, 1 }
            });
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            Assert.Equal(new[] { 5, 0 }, learner.test(ds));
            string best = ds.getNonTargetAttributes().OrderByDescending(a => ds.calculateGainFor(a)).First();
            // the gain of the root is strictly the largest
            Assert.All(ds.getNonTargetAttributes().Where(a => a != best),
                a => Assert.True(ds.calculateGainFor(a) < ds.calculateGainFor(best)));
            Assert.Equal(best, learner.getDecisionTree().getAttributeName());
            Assert.Equal("a2", best);
        }

        // 18-Learning-From-Examples/ex_10
        [Fact]
        public void Ch18Ex10DecisionTreeOfThreeInputXor()
        {
            List<int[]> rows = new List<int[]>();
            for (int i = 0; i < 8; i++)
            {
                int a = i >> 2 & 1, b = i >> 1 & 1, c = i & 1;
                rows.Add(new[] { a, b, c, a ^ b ^ c });
            }
            DataSet ds = BinaryDataSet(rows.ToArray());
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            Assert.Equal(new[] { 8, 0 }, learner.test(ds));
            Assert.Equal(3, Depth(learner.getDecisionTree()));
            Assert.Equal(8, Leaves(learner.getDecisionTree()));
        }

        // 18-Learning-From-Examples/ex_14
        [Fact]
        public void Ch18Ex14LeaveOneOutOfTheMajorityLearnerAlwaysErrs()
        {
            DataSetSpecification spec = new DataSetSpecification();
            spec.defineStringAttribute("x", new[] { "a" });
            spec.defineStringAttribute("y", new[] { "Yes", "No" });
            DataSet ds = new DataSet(spec);
            for (int i = 0; i < 200; i++)
            {
                ds.add(DataSetFactory.exampleFromString(i < 100 ? "a,Yes" : "a,No", spec, ","));
            }
            for (int i = 0; i < ds.size(); i++)
            {
                DataSet training = ds.emptyDataSet();
                DataSet validation = ds.emptyDataSet();
                for (int j = 0; j < ds.size(); j++)
                {
                    (j == i ? validation : training).add(ds.getExample(j));
                }
                MajorityLearner learner = new MajorityLearner();
                learner.train(training);
                // the left-out class is the minority of the training set
                Assert.Equal(1.0, CrossValidation.errorRate(learner, validation));
            }
        }

        // 18-Learning-From-Examples/ex_16
        [Fact]
        public void Ch18Ex16DecisionListConsistentWithTheExamples()
        {
            DataSet ds = BinaryDataSet(new[]
            {
                new[] { 1, 0, 0, 0, 1 }, new[] { 1, 0, 1, 1, 1 }, new[] { 0, 1, 0, 0, 1 }, new[] { 0, 1, 1, 0, 0 },
                new[] { 1, 1, 0, 1, 1 }, new[] { 0, 1, 0, 1, 0 }, new[] { 0, 0, 1, 1, 1 }, new[] { 0, 0, 1, 0, 0 }
            });
            // tests of one attribute are not enough
            DecisionListLearner single = new DecisionListLearner("1", "0", new DLTestFactory());
            single.train(ds);
            Assert.Null(single.getDecisionList());

            DecisionListLearner learner = new DecisionListLearner("1", "0", new DLTestFactory(), 2);
            learner.train(ds);
            Assert.NotNull(learner.getDecisionList());
            Assert.Equal(new[] { 8, 0 }, learner.test(ds));
            // the first test is the smallest one, A1 = 1, matching 3 positive examples
            DLTest first = new DLTest();
            first.add("a1", "1");
            Assert.Equal(first, learner.getDecisionList().getTests()[0]);
            Assert.Equal("1", learner.getDecisionList().getOutcome(0));
        }

        // 18-Learning-From-Examples/ex_21
        [Fact]
        public void Ch18Ex21PerceptronSeparatesACircleAfterMappingTheInputs()
        {
            // the points of a grid inside and outside the circle of centre
            // (1, 0.5) and radius 1, away from its border
            NumericDataSet ds = new NumericDataSet();
            for (int i = -6; i <= 8; i++)
            {
                for (int j = -6; j <= 7; j++)
                {
                    double x1 = i / 3.0, x2 = j / 3.0;
                    double r = Math.Sqrt((x1 - 1) * (x1 - 1) + (x2 - 0.5) * (x2 - 0.5));
                    if (Math.Abs(r - 1) > 0.3)
                    {
                        ds.add(new[] { x1, x2, x1 * x1, x2 * x2 }, r < 1 ? "in" : "out");
                    }
                }
            }
            PerceptronLearner perceptron = new PerceptronLearner(0.5, 300, new Random(1));
            perceptron.train(ds);
            Assert.Equal(0.0, ds.errorRatio(perceptron));
        }

        // 18-Learning-From-Examples/ex_22
        [Fact]
        public void Ch18Ex22SupportVectorMachineForXor()
        {
            List<double[]> inputs = new List<double[]>
            {
                new[] { -1.0, -1 }, new[] { -1.0, 1 }, new[] { 1.0, -1 }, new[] { 1.0, 1 }
            };
            List<double> y = inputs.Select(x => -x[0] * x[1]).ToList();
            // the space of x1 and x1 x2
            List<double[]> X = inputs.Select(x => new[] { x[0], x[0] * x[1] }).ToList();
            SVC svc = new SVC(Kernels.linear, 1000).fit(X, y);
            for (int j = 0; j < 4; j++)
            {
                Assert.Equal(y[j], svc.predict(X[j]));
            }
            // the weights of the linear separator, from its scores
            double b = svc.predictScore(new[] { 0.0, 0 });
            double[] w = { svc.predictScore(new[] { 1.0, 0 }) - b, svc.predictScore(new[] { 0.0, 1 }) - b };
            double norm = Math.Sqrt(w[0] * w[0] + w[1] * w[1]);
            // the support points are at distance 1 / |w| from the separator,
            // which is the margin, 1 as the points lie on x1 x2 = 1 and -1
            Assert.NotEmpty(svc.getSupportVectors());
            foreach (double[] sv in svc.getSupportVectors())
            {
                Assert.InRange(Math.Abs(svc.predictScore(sv)) / norm, 1.0 / norm - 0.01, 1.0 / norm + 0.01);
            }
            Assert.InRange(1.0 / norm, 0.99, 1.01);
        }

        // a hard threshold unit
        private class Threshold : Activation
        {
            public override double function(double x)
            {
                return x > 0 ? 1 : 0;
            }

            public override double derivative(double value)
            {
                return 0;
            }
        }

        private static readonly double[][] XOR_INPUTS = { new[] { 0.0, 0 }, new[] { 0.0, 1 }, new[] { 1.0, 0 }, new[] { 1.0, 1 } };
        private static readonly double[] XOR_OUTPUTS = { 0, 1, 1, 0 };

        // 18-Learning-From-Examples/ex_24
        [Fact]
        public void Ch18Ex24NeuralNetworkForXor()
        {
            // by hand: the hidden units compute OR and AND, the output OR and not AND
            DenseLayer hidden = new DenseLayer(2, 2, new Threshold());
            double[][] wh = hidden.getWeights();
            wh[0][0] = 1; wh[0][1] = 1; wh[0][2] = -0.5;
            wh[1][0] = 1; wh[1][1] = 1; wh[1][2] = -1.5;
            DenseLayer output = new DenseLayer(2, 1, new Threshold());
            double[][] wo = output.getWeights();
            wo[0][0] = 1; wo[0][1] = -1; wo[0][2] = -0.5;
            DenseNetwork byHand = new DenseNetwork(new[] { hidden, output });
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(XOR_OUTPUTS[i], byHand.forward(XOR_INPUTS[i])[0]);
            }

            // by back-propagation, with sigmoid units
            DenseNetwork learned = new DenseNetwork(new[]
            {
                new DenseLayer(2, 4, new Tanh(), new Random(1)), new DenseLayer(4, 1, new Sigmoid(), new Random(2))
            });
            new Adam(0.05, 2000, 4, random: new Random(3)).train(learned, XOR_INPUTS.ToList(),
                XOR_OUTPUTS.Select(o => new[] { o }).ToList());
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(XOR_OUTPUTS[i], Math.Round(learned.forward(XOR_INPUTS[i])[0]));
            }
        }

        // 18-Learning-From-Examples/ex_25
        [Fact]
        public void Ch18Ex25PerceptronNeverLearnsParity()
        {
            List<int[]> rows = new List<int[]>();
            for (int i = 0; i < 16; i++)
            {
                int[] x = { i >> 3 & 1, i >> 2 & 1, i >> 1 & 1, i & 1 };
                rows.Add(x.Concat(new[] { x.Sum() % 2 }).ToArray());
            }
            // the hard-threshold perceptron rule, all the weights (bias
            // last) starting at 0.1
            double[] w = Enumerable.Repeat(0.1, 5).ToArray();
            Func<int[], int> h = x => w[4] + Enumerable.Range(0, 4).Sum(i => w[i] * x[i]) >= 0 ? 1 : 0;
            for (int epoch = 0; epoch < 100; epoch++)
            {
                foreach (int[] row in rows)
                {
                    int error = row[4] - h(row);
                    for (int i = 0; i < 4; i++)
                    {
                        w[i] += 0.1 * error * row[i];
                    }
                    w[4] += 0.1 * error;
                    Assert.True(rows.Count(r => h(r) == r[4]) < 16);
                }
            }

            PerceptronLearner perceptron = new PerceptronLearner(0.5, 200, new Random(1));
            NumericDataSet parity = NumericBinaryDataSet(rows.ToArray());
            perceptron.train(parity);
            Assert.True(parity.errorRatio(perceptron) > 0);
        }

        // 18-Learning-From-Examples/ex_27
        [Fact]
        public void Ch18Ex27PerceptronAndDecisionTreeOnLinearlySeparableData()
        {
            int[][] columns =
            {
                new[] { 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 0, 0, 0, 1, 1, 0, 0, 1, 1, 0, 1, 0, 1, 1 },
                new[] { 1, 1, 1, 0, 1, 0, 0, 1, 1, 0, 0, 0, 1, 1 },
                new[] { 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 1, 1, 0, 1 },
                new[] { 0, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 0, 1, 0 },
                new[] { 0, 0, 0, 1, 0, 1, 0, 1, 1, 0, 1, 1, 1, 0 },
                new[] { 1, 1, 1, 1, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0 }
            };
            int[][] rows = Enumerable.Range(0, 14).Select(j => columns.Select(c => c[j]).ToArray()).ToArray();
            DataSet ds = BinaryDataSet(rows);
            DecisionTreeLearner tree = new DecisionTreeLearner();
            tree.train(ds);
            Assert.Equal(new[] { 14, 0 }, tree.test(ds));

            // a linear separator exists: w . x + b has the sign of the target
            // with margin 1 on every example
            double[] separator = { 4, 0, 2, -3, -5, 2 };
            foreach (int[] row in rows)
            {
                double s = Enumerable.Range(0, 6).Sum(i => separator[i] * row[i]);
                Assert.True((2 * row[6] - 1) * s >= 1);
            }
            // so the perceptron learns to classify all of them
            NumericDataSet numeric = NumericBinaryDataSet(rows);
            PerceptronLearner perceptron = new PerceptronLearner(0.5, 500, new Random(1));
            perceptron.train(numeric);
            Assert.Equal(0.0, numeric.errorRatio(perceptron));
        }

        // 18-Learning-From-Examples/ex_23
        [Fact]
        public void Ch18Ex23MajorityVoteOfIndependentHypotheses()
        {
            Random random = new Random(1);
            foreach ((int K, double epsilon) in new[] { (5, 0.1), (5, 0.2), (11, 0.1), (21, 0.3) })
            {
                // the probability that more than K / 2 hypotheses err
                double tail = 0;
                for (int k = 0; k <= K; k++)
                {
                    double binomial = 1;
                    for (int i = 0; i < k; i++)
                    {
                        binomial = binomial * (K - i) / (i + 1);
                    }
                    if (2 * k > K)
                    {
                        tail += binomial * Math.Pow(epsilon, k) * Math.Pow(1 - epsilon, K - k);
                    }
                }
                int trials = 20000, wrong = 0;
                for (int t = 0; t < trials; t++)
                {
                    // the right answer is "R", each hypothesis says "W" with
                    // probability epsilon, and K is odd so there are no ties
                    List<string> votes = Enumerable.Range(0, K).Select(i => random.NextDouble() < epsilon ? "W" : "R").ToList();
                    string winner = EnsembleLearner.vote(votes);
                    Assert.Equal(votes.Count(v => v == "W") * 2 > K ? "W" : "R", winner);
                    if (winner == "W")
                    {
                        wrong++;
                    }
                }
                Assert.InRange((double)wrong / trials, tail - 0.01, tail + 0.01);
            }
        }

        // 18-Learning-From-Examples/ex_29
        [Fact]
        public void Ch18Ex29LinearNetworkIsASingleLayer()
        {
            DenseLayer first = new DenseLayer(3, 4, new Linear(), new Random(1));
            DenseLayer second = new DenseLayer(4, 2, new Linear(), new Random(2));
            DenseNetwork net = new DenseNetwork(new[] { first, second });
            double[][] w1 = first.getWeights(), w2 = second.getWeights();
            // the single affine layer W2 W1 x + W2 b1 + b2
            double[,] W = new double[2, 3];
            double[] b = new double[2];
            for (int k = 0; k < 2; k++)
            {
                b[k] = w2[k][4];
                for (int j = 0; j < 4; j++)
                {
                    b[k] += w2[k][j] * w1[j][3];
                    for (int i = 0; i < 3; i++)
                    {
                        W[k, i] += w2[k][j] * w1[j][i];
                    }
                }
            }
            Random random = new Random(3);
            for (int n = 0; n < 10; n++)
            {
                double[] x = { random.NextDouble() * 4 - 2, random.NextDouble() * 4 - 2, random.NextDouble() * 4 - 2 };
                double[] output = net.forward(x);
                for (int k = 0; k < 2; k++)
                {
                    Assert.Equal(b[k] + W[k, 0] * x[0] + W[k, 1] * x[1] + W[k, 2] * x[2], output[k], 9);
                }
            }
        }

        // 18-Learning-From-Examples/ex_30
        [Fact]
        public void Ch18Ex30ForwardPassOfALayeredNetwork()
        {
            DenseLayer hidden = new DenseLayer(2, 3, new Sigmoid());
            DenseLayer output = new DenseLayer(3, 2, new Sigmoid());
            double[][] wh = { new[] { 0.1, -0.2, 0.3 }, new[] { 0.4, 0.5, -0.6 }, new[] { -0.7, 0.8, 0.9 } };
            double[][] wo = { new[] { 1.0, -1.0, 0.5, 0.2 }, new[] { -0.5, 0.25, 1.5, -0.1 } };
            for (int j = 0; j < 3; j++)
            {
                Array.Copy(wh[j], hidden.getWeights()[j], 3);
            }
            for (int j = 0; j < 2; j++)
            {
                Array.Copy(wo[j], output.getWeights()[j], 4);
            }
            DenseNetwork net = new DenseNetwork(new[] { hidden, output });
            double[] x = { 0.7, -1.3 };
            Func<double, double> g = v => 1 / (1 + Math.Exp(-v));
            double[] a = wh.Select(row => g(row[0] * x[0] + row[1] * x[1] + row[2])).ToArray();
            double[] expected = wo.Select(row => g(row[0] * a[0] + row[1] * a[1] + row[2] * a[2] + row[3])).ToArray();
            double[] actual = net.forward(x);
            Assert.Equal(2, actual.Length);
            for (int k = 0; k < 2; k++)
            {
                Assert.Equal(expected[k], actual[k], 12);
            }
            // the layers keep their inputs and outputs for back-propagation
            Assert.Equal(x, hidden.getInputs());
            for (int j = 0; j < 3; j++)
            {
                Assert.Equal(a[j], output.getInputs()[j], 12);
            }
        }

        // 18-Learning-From-Examples/ex_31
        [Fact]
        public void Ch18Ex31OneRepeatedExampleWithMixedLabels()
        {
            NumericDataSet ds = new NumericDataSet();
            for (int i = 0; i < 100; i++)
            {
                ds.add(new[] { 1.0 }, i < 80 ? "1" : "0");
            }
            PerceptronLearner learner = new PerceptronLearner(0.05, 200, new Random(1));
            learner.train(ds);
            // the squared error is least when the output is the mean label, 0.8
            double output = learner.outputs(new[] { 1.0 })[ds.getClasses().IndexOf("1")];
            Assert.InRange(output, 0.75, 0.85);
        }

        // a network of one hidden layer of size units on the restaurant
        // examples, encoded one-hot
        private class RestaurantNetworkLearner : ParameterizedLearner
        {
            public int size;
            private DataSet spec;
            private NeuralNetworkLearner network;

            private double[] Encode(Example e)
            {
                List<double> x = new List<double>();
                foreach (string a in spec.getNonTargetAttributes())
                {
                    foreach (string v in spec.getPossibleAttributeValues(a))
                    {
                        x.Add(e.getAttributeValueAsString(a) == v ? 1 : 0);
                    }
                }
                return x.ToArray();
            }

            public void train(DataSet ds)
            {
                train(4, ds);
            }

            public void train(int size, DataSet ds)
            {
                this.size = size;
                spec = ds;
                NumericDataSet numeric = new NumericDataSet();
                foreach (Example e in ds.examples)
                {
                    numeric.add(Encode(e), e.targetValue());
                }
                network = new NeuralNetworkLearner(new[] { size }, 0.3, 100, new Sigmoid(), new Random(1));
                network.train(numeric);
            }

            public string predict(Example e)
            {
                return network.predict(Encode(e));
            }

            public int[] test(DataSet ds)
            {
                int right = ds.examples.Count(e => predict(e) == e.targetValue());
                return new[] { right, ds.size() - right };
            }
        }

        // 18-Learning-From-Examples/ex_32
        [Fact]
        public void Ch18Ex32CrossValidationOfTheNumberOfHiddenUnits()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            RestaurantNetworkLearner learner = new RestaurantNetworkLearner();
            // no early stop: every size up to 6 is tried
            CrossValidation validation = new CrossValidation(1.0, 6);
            // the training set of MODEL-SELECTION, 8 of the 12 examples with k = 3
            DataSet training = ds.emptyDataSet();
            training.examples.AddRange(ds.examples.Take(8));
            List<double> err = Enumerable.Range(1, 6).Select(size => validation.crossValidation(learner, size, training, 3)).ToList();
            Assert.All(err, e => Assert.InRange(e, 0.0, 1.0));
            Tuple<ParameterizedLearner, double> result = validation.modelSelection(learner, ds, 3);
            Assert.Equal(err.IndexOf(err.Min()) + 1, learner.size);
            Assert.InRange(result.Item2, 0.0, 1.0);
        }

        // 18-Learning-From-Examples/ex_33
        [Fact]
        public void Ch18Ex33PerceptronShattersThreePointsButNotXor()
        {
            double[][] points = { new[] { 0.0, 0 }, new[] { 1.0, 0 }, new[] { 0.0, 1 } };
            for (int labels = 0; labels < 8; labels++)
            {
                NumericDataSet ds = new NumericDataSet();
                for (int i = 0; i < 3; i++)
                {
                    ds.add(points[i], (labels >> i & 1).ToString());
                }
                PerceptronLearner perceptron = new PerceptronLearner(0.5, 500, new Random(1));
                perceptron.train(ds);
                Assert.Equal(0.0, ds.errorRatio(perceptron));
            }
            NumericDataSet xor = new NumericDataSet();
            for (int i = 0; i < 4; i++)
            {
                xor.add(XOR_INPUTS[i], XOR_OUTPUTS[i].ToString());
            }
            PerceptronLearner p = new PerceptronLearner(0.5, 500, new Random(1));
            p.train(xor);
            Assert.True(xor.errorRatio(p) > 0);
        }

        // the number of tests (internal nodes) of a decision tree over binary
        // attributes
        private static int Forks(DecisionTree tree)
        {
            if (tree is ConstantDecisionTree)
            {
                return 0;
            }
            return 1 + new[] { "0", "1" }.Select(v => tree.getNode(v)).Where(t => t != null).Sum(t => Forks(t));
        }

        // the fewest tests of a decision tree consistent with the examples
        // (the target last), by exhaustive search over the attributes
        private static int MinimalForks(List<int[]> examples, List<int> attributes)
        {
            int target = examples[0].Length - 1;
            if (examples.All(e => e[target] == examples[0][target]))
            {
                return 0;
            }
            int best = int.MaxValue;
            foreach (int a in attributes)
            {
                List<int[]> zero = examples.Where(e => e[a] == 0).ToList();
                List<int[]> one = examples.Where(e => e[a] == 1).ToList();
                if (zero.Count == 0 || one.Count == 0)
                {
                    continue;
                }
                List<int> rest = attributes.Where(b => b != a).ToList();
                int left = MinimalForks(zero, rest), right = MinimalForks(one, rest);
                if (left != int.MaxValue && right != int.MaxValue)
                {
                    best = Math.Min(best, 1 + left + right);
                }
            }
            return best;
        }

        // 18-Learning-From-Examples/ex_9
        [Fact]
        public void Ch18Ex9TheGreedyTreeCanBeLargerThanTheSmallestConsistentTree()
        {
            int[][] rows =
            {
                new[] { 0, 1, 0, 0, 1 }, new[] { 1, 1, 0, 0, 1 }, new[] { 1, 1, 1, 0, 0 }, new[] { 1, 1, 0, 1, 0 }
            };
            DataSet ds = BinaryDataSet(rows);
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            Assert.Equal(new[] { 4, 0 }, learner.test(ds));
            // A3 and then A4 suffice, but the three attributes with the
            // largest gain at the root tie and the first, A1, is taken
            Assert.Equal(2, MinimalForks(rows.ToList(), new List<int> { 0, 1, 2, 3 }));
            Assert.True(Forks(learner.getDecisionTree()) > 2, Forks(learner.getDecisionTree()) + " tests");
        }

        // a decision tree over integer attributes, the target last: a leaf
        // when attribute is -1
        private class IntTree
        {
            public int attribute = -1;
            public int leaf;
            public readonly Dictionary<int, IntTree> branches = new Dictionary<int, IntTree>();

            public int Predict(int[] e)
            {
                return attribute < 0 ? leaf : branches[e[attribute]].Predict(e);
            }

            public int Depth()
            {
                return attribute < 0 ? 0 : 1 + branches.Values.Max(t => t.Depth());
            }
        }

        private static double Entropy(IEnumerable<int[]> examples)
        {
            List<int[]> exs = examples.ToList();
            return exs.GroupBy(e => e[e.Length - 1]).Select(g => (double)g.Count() / exs.Count)
                .Sum(p => -p * Math.Log(p, 2));
        }

        private static double Gain(List<int[]> examples, int attribute)
        {
            return Entropy(examples) - examples.GroupBy(e => e[attribute])
                .Sum(g => (double)g.Count() / examples.Count * Entropy(g));
        }

        private static IntTree Majority(List<int[]> examples)
        {
            int target = examples[0].Length - 1;
            return new IntTree
            {
                leaf = examples.GroupBy(e => e[target]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key
            };
        }

        // the chi-squared deviation of the split of the examples on the
        // attribute from the class proportions
        private static double Deviation(List<int[]> examples, int attribute)
        {
            int target = examples[0].Length - 1;
            List<int> classes = examples.Select(e => e[target]).Distinct().ToList();
            double d = 0;
            foreach (IGrouping<int, int[]> part in examples.GroupBy(e => e[attribute]))
            {
                foreach (int c in classes)
                {
                    double expected = examples.Count(e => e[target] == c) * (double)part.Count() / examples.Count;
                    double observed = part.Count(e => e[target] == c);
                    d += (observed - expected) * (observed - expected) / expected;
                }
            }
            return d;
        }

        // decision-tree learning with chi-squared pruning at the 5% level (1
        // degree of freedom), either refusing an insignificant split (top
        // down) or growing the full tree and then cutting the insignificant
        // splits whose children are all leaves (bottom up)
        private static IntTree Chi2Tree(List<int[]> examples, List<int> attributes, bool topDown)
        {
            const double critical = 3.841;
            int target = examples[0].Length - 1;
            if (examples.All(e => e[target] == examples[0][target]) || attributes.Count == 0)
            {
                return Majority(examples);
            }
            int a = attributes.OrderByDescending(x => Gain(examples, x)).First();
            if (topDown && Deviation(examples, a) < critical)
            {
                return Majority(examples);
            }
            IntTree fork = new IntTree { attribute = a };
            foreach (IGrouping<int, int[]> part in examples.GroupBy(e => e[a]))
            {
                fork.branches[part.Key] = Chi2Tree(part.ToList(), attributes.Where(b => b != a).ToList(), topDown);
            }
            if (!topDown && fork.branches.Values.All(t => t.attribute < 0) && Deviation(examples, a) < critical)
            {
                return Majority(examples);
            }
            return fork;
        }

        // 18-Learning-From-Examples/ex_11
        [Fact]
        public void Ch18Ex11ChiSquaredPruningOfXor()
        {
            List<int[]> examples = new List<int[]>();
            for (int k = 0; k < 10; k++)
            {
                for (int i = 0; i < 4; i++)
                {
                    int a = i >> 1, b = i & 1;
                    examples.Add(new[] { a, b, a ^ b });
                }
            }
            // no attribute alone tells anything about XOR
            Assert.Equal(0, Gain(examples, 0), 12);
            Assert.Equal(0, Gain(examples, 1), 12);
            List<int> attributes = new List<int> { 0, 1 };
            // pruning while growing stops at the root
            Assert.Equal(-1, Chi2Tree(examples, attributes, true).attribute);
            // pruning after growing keeps the significant splits below
            IntTree bottomUp = Chi2Tree(examples, attributes, false);
            Assert.Equal(2, bottomUp.Depth());
            Assert.All(examples, e => Assert.Equal(e[2], bottomUp.Predict(e)));
        }

        // the class weights of an example whose missing attributes are
        // absent: at a test on a missing attribute every branch is followed,
        // weighted by the frequency of its value among the training examples
        // that reach the node
        private static Dictionary<string, double> ClassifyWithMissing(DecisionTree tree,
            Dictionary<string, string> example, List<Example> reaching, DataSet ds)
        {
            if (tree is ConstantDecisionTree leaf)
            {
                return new Dictionary<string, double> { [leaf.getValue()] = 1.0 };
            }
            string attribute = tree.getAttributeName();
            if (example.TryGetValue(attribute, out string value))
            {
                return ClassifyWithMissing(tree.getNode(value), example,
                    reaching.Where(e => e.getAttributeValueAsString(attribute) == value).ToList(), ds);
            }
            Dictionary<string, double> weights = new Dictionary<string, double>();
            foreach (string v in ds.getPossibleAttributeValues(attribute))
            {
                List<Example> sub = reaching.Where(e => e.getAttributeValueAsString(attribute) == v).ToList();
                if (sub.Count > 0)
                {
                    foreach (KeyValuePair<string, double> w in ClassifyWithMissing(tree.getNode(v), example, sub, ds))
                    {
                        weights[w.Key] = weights.GetValueOrDefault(w.Key) + w.Value * sub.Count / reaching.Count;
                    }
                }
            }
            return weights;
        }

        // 18-Learning-From-Examples/ex_12
        [Fact]
        public void Ch18Ex12ClassifyingExamplesWithMissingValues()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            DecisionTree tree = learner.getDecisionTree();
            List<string> inputs = ds.getNonTargetAttributes();
            Random random = new Random(12);
            foreach (Example e in ds.examples)
            {
                Dictionary<string, string> full = inputs.ToDictionary(a => a, a => e.getAttributeValueAsString(a));
                Dictionary<string, double> weights = ClassifyWithMissing(tree, full, ds.examples, ds);
                // with every value known, all the weight on the prediction
                Assert.Single(weights);
                Assert.Equal(1.0, weights[learner.predict(e)]);
                // three values missing: the weights still sum to 1
                Dictionary<string, string> damaged = new Dictionary<string, string>(full);
                foreach (string a in inputs.OrderBy(a => random.Next()).Take(3).ToList())
                {
                    damaged.Remove(a);
                }
                weights = ClassifyWithMissing(tree, damaged, ds.examples, ds);
                Assert.Equal(1.0, weights.Values.Sum(), 9);
                Assert.All(weights.Keys, c => Assert.Contains(c, new[] { "Yes", "No" }));
            }
            // an example with nothing known gets the class frequencies of the
            // training examples, which reach the leaves that predict them
            Dictionary<string, double> blind = ClassifyWithMissing(tree, new Dictionary<string, string>(), ds.examples, ds);
            Assert.Equal(0.5, blind["Yes"], 9);
            Assert.Equal(0.5, blind["No"], 9);
        }

        private static double IntrinsicInformation(List<int[]> examples, int attribute)
        {
            return examples.GroupBy(e => e[attribute]).Select(g => (double)g.Count() / examples.Count)
                .Sum(p => -p * Math.Log(p, 2));
        }

        // 18-Learning-From-Examples/ex_13
        [Fact]
        public void Ch18Ex13GainRatioDoesNotSplitOnAUniqueIdentifier()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            List<string> attributes = ds.getAttributeNames();
            // attribute 0 is a unique identifier, the others the restaurant
            // values as their indices, the target last
            List<int[]> examples = ds.examples.Select((e, i) => new[] { i }.Concat(attributes.Select(a =>
                ds.getPossibleAttributeValues(a).IndexOf(e.getAttributeValueAsString(a)))).ToArray()).ToList();
            List<int> inputs = Enumerable.Range(0, attributes.Count).ToList();
            int byGain = inputs.OrderByDescending(a => Gain(examples, a)).First();
            int byRatio = inputs.OrderByDescending(a => Gain(examples, a) / IntrinsicInformation(examples, a)).First();
            // the identifier splits the examples into pure singletons
            Assert.Equal(0, byGain);
            Assert.Equal(1.0, Gain(examples, 0), 12);
            Assert.NotEqual(0, byRatio);
            Assert.Equal(attributes.IndexOf("patrons") + 1, byRatio);
        }
    }
}
