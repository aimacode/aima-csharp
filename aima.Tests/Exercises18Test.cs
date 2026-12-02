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
            // as in the community answer: the gains at the root and at the node A2 = 1, and
            // y = A1 and A2
            Assert.Equal(new[] { 0.171, 0.420, 0.020 }, ds.getNonTargetAttributes().Select(a => Math.Round(ds.calculateGainFor(a), 3)));
            DataSet below = BinaryDataSet(new[] { new[] { 0, 1, 0, 0 }, new[] { 1, 1, 1, 1 }, new[] { 1, 1, 0, 1 } });
            Assert.Equal(new[] { 0.918, 0.252 }, new[] { "a1", "a3" }.Select(a => Math.Round(below.calculateGainFor(a), 3)));
            DecisionTree root = learner.getDecisionTree();
            Assert.Equal("0", ((ConstantDecisionTree)root.getNode("0")).getValue());
            Assert.Equal("a1", root.getNode("1").getAttributeName());
            Assert.Equal("0", ((ConstantDecisionTree)root.getNode("1").getNode("0")).getValue());
            Assert.Equal("1", ((ConstantDecisionTree)root.getNode("1").getNode("1")).getValue());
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
            // as in the community answer: 7 tests in the tree, 5 once the equal subtrees are
            // merged into a graph
            var subtrees = new List<string>();
            string Canonical(DecisionTree t)
            {
                if (t is ConstantDecisionTree leaf)
                {
                    return leaf.getValue();
                }
                string s = t.getAttributeName() + "(" + Canonical(t.getNode("0")) + "," + Canonical(t.getNode("1")) + ")";
                subtrees.Add(s);
                return s;
            }
            Canonical(learner.getDecisionTree());
            Assert.Equal(7, subtrees.Count);
            Assert.Equal(5, subtrees.Distinct().Count());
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
                // as in the community answer: on each training set of 199 examples the
                // majority is right 100 times
                Assert.Equal(99.0 / 199, CrossValidation.errorRate(learner, training), 12);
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
            // as in the community answer: the list built with the tie-breaking rules of the
            // exercise (the learner of the library takes the first consistent test, not the
            // one covering the most examples); a test is written attribute=value, from A1 = 0
            int[][] rows =
            {
                new[] { 1, 0, 0, 0, 1 }, new[] { 1, 0, 1, 1, 1 }, new[] { 0, 1, 0, 0, 1 }, new[] { 0, 1, 1, 0, 0 },
                new[] { 1, 1, 0, 1, 1 }, new[] { 0, 1, 0, 1, 0 }, new[] { 0, 0, 1, 1, 1 }, new[] { 0, 0, 1, 0, 0 }
            };
            Assert.Equal(new List<string> { "0=1 -> 1", "2=1 3=0 -> 0", "1=0 -> 1", "3=0 -> 1", "0=0 -> 0" }, ExerciseDecisionList(rows));
        }

        // the decision list of the exercise: the smallest consistent test first; among
        // those, the one covering most examples; then the lower attribute indices, and
        // values
        private static List<string> ExerciseDecisionList(int[][] examples)
        {
            int n = examples[0].Length - 1;
            var rules = new List<string>();
            List<int[]> rest = examples.ToList();
            while (rest.Count > 0)
            {
                (int covered, int[] attrs, int[] values, List<int[]> matched)? best = null;
                for (int size = 1; size <= n && best == null; size++)
                {
                    foreach (int[] attrs in Combinations(n, size))
                    {
                        for (int bits = 0; bits < 1 << size; bits++)
                        {
                            // the values in the order of itertools.product, the first attribute the slowest
                            int[] values = Enumerable.Range(0, size).Select(k => bits >> (size - 1 - k) & 1).ToArray();
                            List<int[]> matched = rest.Where(e => Enumerable.Range(0, size).All(k => e[attrs[k]] == values[k])).ToList();
                            if (matched.Count == 0 || matched.Select(e => e[n]).Distinct().Count() != 1)
                            {
                                continue;
                            }
                            if (best == null || matched.Count > best.Value.covered)
                            {
                                best = (matched.Count, attrs, values, matched);
                            }
                        }
                    }
                }
                var chosen = best.Value;
                rules.Add(string.Join(" ", chosen.attrs.Select((a, k) => a + "=" + chosen.values[k])) + " -> " + chosen.matched[0][n]);
                rest = rest.Where(e => !chosen.matched.Contains(e)).ToList();
            }
            return rules;
        }

        // the combinations of size k of 0..n-1 in lexicographic order
        private static IEnumerable<int[]> Combinations(int n, int k, int start = 0)
        {
            if (k == 0)
            {
                yield return new int[0];
                yield break;
            }
            for (int i = start; i <= n - k; i++)
            {
                foreach (int[] rest in Combinations(n, k - 1, i + 1))
                {
                    yield return new[] { i }.Concat(rest).ToArray();
                }
            }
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
            // as in the community answer: a = 1, b = -0.5, r = 1.5 give the weights
            // (a^2 + b^2 - r^2, -2a, -2b, 1, 1) of (1, x1, x2, x1^2, x2^2), and the weights of
            // the expanded ellipse, with the x1 x2 weight 0.8
            Random random = new Random(21);
            for (int k = 0; k < 200; k++)
            {
                double x1 = random.NextDouble() * 6 - 3, x2 = random.NextDouble() * 6 - 3;
                double circle = (x1 - 1) * (x1 - 1) + (x2 + 0.5) * (x2 + 0.5) - 2.25;
                Assert.Equal(circle, -1 - 2 * x1 + x2 + x1 * x1 + x2 * x2, 9);
                double ellipse = 0.5 * (x1 - 0.5) * (x1 - 0.5) + 2 * (x2 - 0.2) * (x2 - 0.2) + 0.8 * x1 * x2 - 2;
                Assert.Equal(ellipse, -1.795 - 0.5 * x1 - 0.8 * x2 + 0.5 * x1 * x1 + 2 * x2 * x2 + 0.8 * x1 * x2, 9);
            }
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
            // as in the community answer: the separator is x1 x2 = 0, and all four points lie
            // on the margin, so all four are support vectors (the dual solution of the
            // library gives weight to only two of them)
            Assert.InRange(w[0], -1e-2, 1e-2);
            Assert.InRange(w[1], -1.01, -0.99);
            Assert.InRange(b, -1e-2, 1e-2);
            Assert.All(X, x => Assert.InRange(Math.Abs(svc.predictScore(x)), 0.99, 1.01));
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
                // as in the community answer: the hidden units compute OR and AND
                int a = (int)XOR_INPUTS[i][0], b = (int)XOR_INPUTS[i][1];
                Assert.Equal(new double[] { a | b, a & b }, hidden.forward(XOR_INPUTS[i]));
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

            // as in the community answer, with the rule of rate 1 (bias first, output 1 when
            // w . x >= 0): from the second epoch on the weights come back to the same vector
            // at the end of every epoch, right on half of the examples
            double[] v = Enumerable.Repeat(0.1, 5).ToArray();
            Func<int[], int> hv = x => v[0] + Enumerable.Range(0, 4).Sum(i => v[i + 1] * x[i]) >= 0 ? 1 : 0;
            for (int epoch = 0; epoch < 500; epoch++)
            {
                foreach (int[] row in rows)
                {
                    int error = row[4] - hv(row);
                    v[0] += error;
                    for (int i = 0; i < 4; i++)
                    {
                        v[i + 1] += error * row[i];
                    }
                }
                Assert.Equal(8, rows.Count(r => hv(r) == r[4]));
                if (epoch > 0)
                {
                    Assert.Equal(new[] { 0.1, -0.9, 0.1, 0.1, 0.1 }, v.Select(x => Math.Round(x, 9)));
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

            // output 1 when w . x > 0, zero initial weights (bias first), in exact decimal
            // arithmetic: the epoch after the last one listed is error-free, 4 epochs with
            // rate 1 as in the community answer. From zero weights the rate only scales them,
            // so with rate 0.1 the epochs are the same and the weights one tenth; the 10
            // epochs of the answer with rate 0.1 come from the rounding of binary floating
            // point, where a w . x that should be 0 is about 1e-17
            (decimal[], int) Train(decimal rate)
            {
                decimal[] w = new decimal[7];
                Func<int[], int> out1 = r => w[0] + Enumerable.Range(0, 6).Sum(i => w[i + 1] * r[i]) > 0 ? 1 : 0;
                int epochs = 0;
                while (true)
                {
                    foreach (int[] row in rows)
                    {
                        int error = row[6] - out1(row);
                        w[0] += rate * error;
                        for (int i = 0; i < 6; i++)
                        {
                            w[i + 1] += rate * error * row[i];
                        }
                    }
                    epochs++;
                    if (rows.All(r => out1(r) == r[6]))
                    {
                        return (w, epochs);
                    }
                }
            }
            var (w1, epochs1) = Train(1);
            Assert.Equal(new decimal[] { 0, 2, 0, 1, -1, -2, 1 }, w1);
            Assert.Equal(3, epochs1);
            var (w01, epochs01) = Train(0.1m);
            Assert.Equal(new decimal[] { 0, 0.2m, 0, 0.1m, -0.1m, -0.2m, 0.1m }, w01);
            Assert.Equal(3, epochs01);
            // the information gains at the root, and the tree of the answer below I1 = 1
            Assert.Equal(new[] { 0.408, 0.015, 0.061, 0.015, 0.015, 0.015 }, ds.getNonTargetAttributes()
                .Select(a => Math.Round(ds.calculateGainFor(a), 3)));
            DecisionTree root = tree.getDecisionTree();
            Assert.Equal("a1", root.getAttributeName());
            Assert.Contains(root.getNode("0").getAttributeName(), new[] { "a3", "a5" });
            DecisionTree one = root.getNode("1");
            Assert.Equal("a3", one.getAttributeName());
            Assert.Equal("a6", one.getNode("0").getAttributeName());
            Assert.Equal("0", ((ConstantDecisionTree)one.getNode("0").getNode("0")).getValue());
            Assert.Equal("1", ((ConstantDecisionTree)one.getNode("0").getNode("1")).getValue());
            Assert.Equal("1", ((ConstantDecisionTree)one.getNode("1")).getValue());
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
            // as in the community answer, for even K a tie broken by a fair coin
            var table = new Dictionary<(int, double), double>
            {
                [(5, 0.1)] = 0.00856, [(5, 0.2)] = 0.05792, [(5, 0.4)] = 0.31744, [(10, 0.1)] = 0.000891, [(10, 0.2)] = 0.019581,
                [(10, 0.4)] = 0.266568, [(20, 0.1)] = 4e-06, [(20, 0.2)] = 0.001579, [(20, 0.4)] = 0.186092
            };
            foreach (var entry in table)
            {
                var (K, eps) = entry.Key;
                double exact = 0;
                for (int k = 0; k <= K; k++)
                {
                    double binomial = 1;
                    for (int i = 0; i < k; i++)
                    {
                        binomial = binomial * (K - i) / (i + 1);
                    }
                    double p = binomial * Math.Pow(eps, k) * Math.Pow(1 - eps, K - k);
                    exact += 2 * k > K ? p : 2 * k == K ? p / 2 : 0;
                }
                Assert.True(exact < eps);
                Assert.Equal(entry.Value, Math.Round(exact, 6));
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
            // as in the community answer: n = 10 inputs and outputs, h = 2 hidden units, 40
            // weights (besides the biases) against the 100 of the single layer
            DenseLayer narrow = new DenseLayer(10, 2, new Linear(), new Random(4));
            DenseLayer wide = new DenseLayer(2, 10, new Linear(), new Random(5));
            Assert.Equal(40, new[] { narrow, wide }.Sum(layer => layer.getWeights().Sum(row => row.Length - 1)));
            Assert.Equal(100, 10 * 10);
            // and the product W2 W1 of the two layers, a 10 x 10 matrix, has rank 2
            double[,] product = new double[10, 10];
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 10; j++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        product[i, j] += wide.getWeights()[i][k] * narrow.getWeights()[k][j];
                    }
                }
            }
            Assert.Equal(2, Rank(product));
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
            // as in the community answer, with the weights [1, 1], [1, -1] and [1, -1] and no
            // biases
            DenseLayer h2 = new DenseLayer(2, 2, new Sigmoid());
            DenseLayer o2 = new DenseLayer(2, 1, new Sigmoid());
            double[][] wh2 = h2.getWeights(), wo2 = o2.getWeights();
            wh2[0][0] = 1; wh2[0][1] = 1; wh2[0][2] = 0;
            wh2[1][0] = 1; wh2[1][1] = -1; wh2[1][2] = 0;
            wo2[0][0] = 1; wo2[0][1] = -1; wo2[0][2] = 0;
            DenseNetwork answer = new DenseNetwork(new[] { h2, o2 });
            Assert.Equal(0.5941, answer.forward(new[] { 1.0, 1 })[0], 4);
            Assert.Equal(0.5, answer.forward(new[] { 1.0, 0 })[0], 12);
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
            // as in the community answer: E(o) = 80 (1 - o)^2 + 20 o^2 has its minimum at o = 0.8
            double best = Enumerable.Range(0, 1001).Select(i => i / 1000.0).OrderBy(o => 80 * (1 - o) * (1 - o) + 20 * o * o).First();
            Assert.Equal(0.8, best, 12);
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
            // the errors that System.Random gives with these seeds; the book fixes no outcome
            double[] expected = { 11 / 18.0, 11 / 18.0, 11 / 18.0, 0.5, 11 / 18.0, 11 / 18.0 };
            Assert.All(expected.Zip(err), p => Assert.Equal(p.First, p.Second, 12));
            Assert.Equal(4, learner.size);
            Assert.Equal(0.25, result.Item2, 12);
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
            // as in the community answer: 4 non-coplanar points in space are always
            // separable, while the bipyramid with the apexes positive and the middle
            // triangle negative is not, as the segment of the apexes crosses the triangle
            // (a convex combination of positives equals one of negatives)
            double[][] tetrahedron = { new[] { 0.0, 0, 0 }, new[] { 1.0, 0, 0 }, new[] { 0.0, 1, 0 }, new[] { 0.0, 0, 1 } };
            for (int labels = 0; labels < 16; labels++)
            {
                NumericDataSet ds = new NumericDataSet();
                for (int i = 0; i < 4; i++)
                {
                    ds.add(tetrahedron[i], (labels >> i & 1).ToString());
                }
                PerceptronLearner perceptron = new PerceptronLearner(0.5, 2000, new Random(1));
                perceptron.train(ds);
                Assert.Equal(0.0, ds.errorRatio(perceptron));
            }
            // the same by linear separability, with the bias first
            double[][] withBias(double[][] points) => points.Select(p => new[] { 1.0 }.Concat(p).ToArray()).ToArray();
            Assert.False(LinearlySeparable(withBias(XOR_INPUTS), XOR_OUTPUTS.Select(o => (int)o).ToArray()));
            for (int labels = 0; labels < 8; labels++)
            {
                Assert.True(LinearlySeparable(withBias(points), Enumerable.Range(0, 3).Select(i => labels >> i & 1).ToArray()));
            }
            for (int labels = 0; labels < 16; labels++)
            {
                Assert.True(LinearlySeparable(withBias(tetrahedron), Enumerable.Range(0, 4).Select(i => labels >> i & 1).ToArray()));
            }
            double[][] bipyramid =
            {
                new[] { 0.0, 0, 1 }, new[] { 0.0, 0, -1 }, new[] { 1.0, 0, 0 }, new[] { -1.0, 1, 0 }, new[] { -1.0, -1, 0 }
            };
            Assert.False(LinearlySeparable(withBias(bipyramid), new[] { 1, 1, 0, 0, 0 }));
            // and a point inside the triangle of the other three, labelled differently from them
            Assert.False(LinearlySeparable(withBias(new[] { new[] { 0.0, 0 }, new[] { 3.0, 0 }, new[] { 0.0, 3 }, new[] { 1.0, 1 } }),
                new[] { 0, 0, 0, 1 }));
        }

        // whether some w has (2 y - 1) w . x >= 1 for every example, by Fourier-Motzkin
        // elimination of the weights from the inequalities -(2 y - 1) x . w <= -1
        private static bool LinearlySeparable(double[][] X, int[] y)
        {
            int d = X[0].Length;
            // each inequality a . w <= b as (a, b)
            List<(double[] a, double b)> rows = X.Select((x, i) => (x.Select(v => -(2 * y[i] - 1) * v).ToArray(), -1.0)).ToList();
            for (int k = 0; k < d; k++)
            {
                var next = rows.Where(r => Math.Abs(r.a[k]) < 1e-12).ToList();
                var positive = rows.Where(r => r.a[k] > 1e-12).ToList();
                var negative = rows.Where(r => r.a[k] < -1e-12).ToList();
                foreach (var p in positive)
                {
                    foreach (var q in negative)
                    {
                        // p / p_k + q / (-q_k) has no w_k
                        double cp = p.a[k], cq = -q.a[k];
                        next.Add((p.a.Zip(q.a, (u, v) => u / cp + v / cq).ToArray(), p.b / cp + q.b / cq));
                    }
                }
                rows = next;
            }
            // what is left reads 0 <= b
            return rows.All(r => r.b >= -1e-9);
        }

        // 18-Learning-From-Examples/ex_5
        [Fact]
        public void Ch18Ex5TheTreeOfAMultiplexerIsNotTheSmallest()
        {
            // F = A ? B : C, four copies of the truth table
            var rows = new List<int[]>();
            for (int k = 0; k < 4; k++)
            {
                for (int i = 0; i < 8; i++)
                {
                    int a = i >> 2 & 1, b = i >> 1 & 1, c = i & 1;
                    rows.Add(new[] { a, b, c, a == 1 ? b : c });
                }
            }
            DataSet ds = BinaryDataSet(rows.ToArray());
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            // as in the community answer: A has gain 0, so the root is B or C, and the tree
            // has 6 leaves against 4 for the tree rooted at A
            Assert.Equal(0, ds.calculateGainFor("a1"), 12);
            Assert.Contains(learner.getDecisionTree().getAttributeName(), new[] { "a2", "a3" });
            Assert.Equal(6, Leaves(learner.getDecisionTree()));
            Assert.Equal(new[] { 32, 0 }, learner.test(ds));
        }

        // 18-Learning-From-Examples/ex_6
        [Fact]
        public void Ch18Ex6TheBestConstantForTheAbsoluteAndTheSquaredLoss()
        {
            foreach (var (p, n) in new[] { (3, 1), (1, 4), (2, 2), (7, 3) })
            {
                double[] grid = Enumerable.Range(0, 10001).Select(i => i / 10000.0).ToArray();
                double[] absErr = grid.Select(x => p * (1 - x) + n * x).ToArray();
                double[] sqErr = grid.Select(x => p * (1 - x) * (1 - x) + n * x * x).ToArray();
                Assert.Equal(Math.Min(p, n), absErr.Min(), 9); // as in the community answer
                Assert.InRange(grid[Array.IndexOf(sqErr, sqErr.Min())] - (double)p / (p + n), -1e-4, 1e-4); // as in the community answer
                Assert.Equal((double)p * n / (p + n), sqErr.Min(), 6); // as in the community answer
            }
        }

        // 18-Learning-From-Examples/ex_15
        [Fact]
        public void Ch18Ex15ExamplesUntilAContradiction()
        {
            // the smallest m with P(contradiction among m random examples) >= 1/2, by the
            // distribution of the number of distinct inputs seen without contradiction
            Func<int, int> examplesToContradiction = n =>
            {
                double size = Math.Pow(2, n);
                var dist = new Dictionary<int, double> { [0] = 1.0 };
                int m = 0;
                while (1 - dist.Values.Sum() < 0.5)
                {
                    var next = new Dictionary<int, double>();
                    foreach (var entry in dist)
                    {
                        int k = entry.Key;
                        next[k + 1] = next.GetValueOrDefault(k + 1) + entry.Value * (size - k) / size;
                        next[k] = next.GetValueOrDefault(k) + entry.Value * k / size / 2;
                    }
                    dist = next;
                    m++;
                }
                return m;
            };
            var table = new Dictionary<int, (int, double)>
            {
                [4] = (8, 6.7), [6] = (14, 13.3), [8] = (28, 26.6), [10] = (54, 53.3), [12] = (108, 106.6), [16] = (427, 426.3),
                [20] = (1706, 1705.1)
            };
            foreach (var entry in table)
            {
                Assert.Equal(entry.Value.Item1, examplesToContradiction(entry.Key)); // as in the community answer
                Assert.Equal(entry.Value.Item2, Math.Round(Math.Sqrt(Math.Pow(2, entry.Key + 2) * Math.Log(2)), 1)); // as in the community answer
            }
        }

        // 18-Learning-From-Examples/ex_17
        [Fact]
        public void Ch18Ex17TheTreeAndTheDecisionListOfOr()
        {
            DataSet ds = BinaryDataSet(new[] { new[] { 0, 0, 0 }, new[] { 0, 1, 1 }, new[] { 1, 0, 1 }, new[] { 1, 1, 1 } });
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            Assert.Equal(3, Leaves(learner.getDecisionTree())); // as in the community answer
            // the decision list: not A and not B gives 0, otherwise 1
            Func<int[], int> firstMatch = x => x[0] == 0 && x[1] == 0 ? 0 : 1;
            Assert.All(new[] { new[] { 0, 0, 0 }, new[] { 0, 1, 1 }, new[] { 1, 0, 1 }, new[] { 1, 1, 1 } },
                e => Assert.Equal(e[2], firstMatch(e))); // as in the community answer
        }

        // the minimum of the absolute loss over the constants of a fine grid, at the median
        private static void MedianAndMean(double[] ys, double median, double l1, double sum, double mean)
        {
            double[] sorted = ys.OrderBy(y => y).ToArray();
            Assert.Equal(median, sorted[sorted.Length / 2]);
            double[] grid = Enumerable.Range(0, 120001).Select(i => i / 1000.0).ToArray();
            double[] loss = grid.Select(g => ys.Sum(y => Math.Abs(y - g))).ToArray();
            Assert.Equal(median, grid[Array.IndexOf(loss, loss.Min())], 9);
            Assert.Equal(l1, loss.Min(), 9);
            Assert.Equal(sum, ys.Sum());
            Assert.Equal(mean, Math.Round(ys.Average(), 2));
        }

        // 18-Learning-From-Examples/ex_19
        [Fact]
        public void Ch18Ex19TheMedianMinimizesTheAbsoluteLoss()
        {
            MedianAndMean(new double[] { 7, 6, 8, 4, 7, 11, 100 }, 7, 102, 143, 20.43); // as in the community answer
        }

        // 18-Learning-From-Examples/ex_20
        [Fact]
        public void Ch18Ex20TheMedianMinimizesTheAbsoluteLossAgain()
        {
            MedianAndMean(new double[] { 4, 2, 8, 4, 9, 11, 100 }, 8, 110, 138, 19.71); // as in the community answer
        }

        // 18-Learning-From-Examples/ex_26
        [Fact]
        public void Ch18Ex26ThresholdFunctionsOfNInputs()
        {
            // the Boolean functions of n inputs computed by a threshold unit, found by
            // enumerating integer weights in [-3, 3] and biases in [-7, 7], enough for n <= 3
            Func<int, int> thresholdFunctions = n =>
            {
                var functions = new HashSet<int>();
                int[] w = new int[n];
                void Enumerate(int i)
                {
                    if (i == n)
                    {
                        for (int bias = -7; bias <= 7; bias++)
                        {
                            int f = 0;
                            for (int x = 0; x < 1 << n; x++)
                            {
                                int sum = bias + Enumerable.Range(0, n).Sum(j => w[j] * (x >> j & 1));
                                f |= (sum >= 0 ? 1 : 0) << x;
                            }
                            functions.Add(f);
                        }
                        return;
                    }
                    for (int v = -3; v <= 3; v++)
                    {
                        w[i] = v;
                        Enumerate(i + 1);
                    }
                }
                Enumerate(0);
                return functions.Count;
            };
            Assert.Equal(new[] { 4, 14, 104 }, new[] { 1, 2, 3 }.Select(thresholdFunctions)); // as in the community answer
        }

        // 18-Learning-From-Examples/ex_28
        [Fact]
        public void Ch18Ex28TheGradientOfTheLogisticLogLikelihood()
        {
            Random random = new Random(28);
            Func<double[], double[], double> p = (w, x) => 1 / (1 + Math.Exp(-Enumerable.Range(0, 4).Sum(i => w[i] * x[i])));
            for (int trial = 0; trial < 20; trial++)
            {
                double[] w = Enumerable.Range(0, 4).Select(i => random.NextDouble() * 4 - 2).ToArray();
                double[] x = new[] { 1.0 }.Concat(Enumerable.Range(0, 3).Select(i => random.NextDouble() * 4 - 2)).ToArray();
                const double h = 1e-6;
                for (int i = 0; i < 4; i++)
                {
                    double[] plus = (double[])w.Clone(), minus = (double[])w.Clone();
                    plus[i] += h;
                    minus[i] -= h;
                    double dLogP = (Math.Log(p(plus, x)) - Math.Log(p(minus, x))) / (2 * h);
                    double dLog1mP = (Math.Log(1 - p(plus, x)) - Math.Log(1 - p(minus, x))) / (2 * h);
                    Assert.Equal((1 - p(w, x)) * x[i], dLogP, 5); // as in the community answer
                    Assert.Equal(-p(w, x) * x[i], dLog1mP, 5); // as in the community answer
                }
            }
        }

        // the number of tests (internal nodes) of a decision tree over binary
        // attributes
        // the rank of a matrix, by Gaussian elimination with partial pivoting
        private static int Rank(double[,] matrix)
        {
            double[,] m = (double[,])matrix.Clone();
            int rows = m.GetLength(0), cols = m.GetLength(1), rank = 0;
            for (int c = 0; c < cols && rank < rows; c++)
            {
                int pivot = Enumerable.Range(rank, rows - rank).OrderByDescending(r => Math.Abs(m[r, c])).First();
                if (Math.Abs(m[pivot, c]) < 1e-9)
                {
                    continue;
                }
                for (int j = 0; j < cols; j++)
                {
                    (m[rank, j], m[pivot, j]) = (m[pivot, j], m[rank, j]);
                }
                for (int r = rank + 1; r < rows; r++)
                {
                    double f = m[r, c] / m[rank, c];
                    for (int j = 0; j < cols; j++)
                    {
                        m[r, j] -= f * m[rank, j];
                    }
                }
                rank++;
            }
            return rank;
        }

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
            // as in the community answer: y = A1 xor A2, with A3 agreeing with y on 6 of the
            // 8 examples
            int[][] xor =
            {
                new[] { 0, 1, 1, 1 }, new[] { 0, 1, 1, 1 }, new[] { 1, 0, 1, 1 }, new[] { 1, 0, 0, 1 },
                new[] { 0, 0, 0, 0 }, new[] { 0, 0, 0, 0 }, new[] { 1, 1, 0, 0 }, new[] { 1, 1, 1, 0 }
            };
            Assert.Equal(new[] { 0, 0, 0.1887 }, Enumerable.Range(0, 3).Select(a => Math.Round(Gain(xor.ToList(), a), 4)));
            DataSet xorSet = BinaryDataSet(xor);
            DecisionTreeLearner xorLearner = new DecisionTreeLearner();
            xorLearner.train(xorSet);
            DecisionTree xorTree = xorLearner.getDecisionTree();
            Assert.Equal("a3", xorTree.getAttributeName());
            Assert.Equal("a1", xorTree.getNode("0").getAttributeName());
            Assert.Equal("a1", xorTree.getNode("1").getAttributeName());
            Assert.Equal(new[] { 8, 0 }, xorLearner.test(xorSet));
            Assert.Equal((6, 3), (Leaves(xorTree), Depth(xorTree)));
            // test A1, then A2
            Assert.Equal(3, MinimalForks(xor.ToList(), new List<int> { 0, 1, 2 }));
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
            // as in the community answer: Delta = 0 at the root, Delta = 20 at each node below it
            Assert.Equal(0, Deviation(examples, 0), 12);
            Assert.Equal(0, Deviation(examples, 1), 12);
            foreach (int a in new[] { 0, 1 })
            {
                Assert.Equal(20, Deviation(examples.Where(e => e[0] == a).ToList(), 1), 12);
            }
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
            // X1 with Patrons missing is Yes with weight 10/12: the 4/12 of the Some branch and
            // the 6/12 of the Full branch, where the tree of Figure 18.6 tests Hungry and then
            // Type, and sends a hungry customer of a French restaurant to Yes. Under Full,
            // Hungry and Type have the same gain (0.252), and the tree of the community
            // answer, which tests Type there and sends French to No, gives 4/12
            Example x1 = ds.examples[0];
            Dictionary<string, string> noPatrons = inputs.Where(a => a != "patrons").ToDictionary(a => a, a => x1.getAttributeValueAsString(a));
            Dictionary<string, double> x1Weights = ClassifyWithMissing(tree, noPatrons, ds.examples, ds);
            Assert.Equal(10.0 / 12, x1Weights["Yes"], 9);
            Assert.Equal(2.0 / 12, x1Weights["No"], 9);
            Assert.Equal("hungry", tree.getNode("Full").getAttributeName());
            // the same with the tree of Figure 18.6, built by hand
            DecisionTree friSat = new DecisionTree("fri/sat");
            friSat.addLeaf("Yes", "Yes");
            friSat.addLeaf("No", "No");
            DecisionTree type = new DecisionTree("type");
            type.addLeaf("French", "Yes");
            type.addLeaf("Italian", "No");
            type.addNode("Thai", friSat);
            type.addLeaf("Burger", "Yes");
            DecisionTree hungry = new DecisionTree("hungry");
            hungry.addLeaf("No", "No");
            hungry.addNode("Yes", type);
            DecisionTree figure = new DecisionTree("patrons");
            figure.addLeaf("None", "No");
            figure.addLeaf("Some", "Yes");
            figure.addNode("Full", hungry);
            Assert.All(ds.examples, e => Assert.Equal(e.targetValue(), figure.predict(e)));
            Dictionary<string, double> figureWeights = ClassifyWithMissing(figure, noPatrons, ds.examples, ds);
            Assert.Equal(10.0 / 12, figureWeights["Yes"], 9);
            Assert.Equal(2.0 / 12, figureWeights["No"], 9);
            // and the tree of the community answer, whose Full branch tests Type first
            DecisionTree waitEstimate = new DecisionTree("wait_estimate");
            foreach (string v in new[] { "0-10", "30-60", ">60" })
            {
                waitEstimate.addLeaf(v, "No");
            }
            waitEstimate.addLeaf("10-30", "Yes");
            DecisionTree burger = new DecisionTree("hungry");
            burger.addLeaf("Yes", "Yes");
            burger.addLeaf("No", "No");
            DecisionTree typeFirst = new DecisionTree("type");
            typeFirst.addNode("Thai", waitEstimate);
            typeFirst.addNode("Burger", burger);
            typeFirst.addLeaf("French", "No");
            typeFirst.addLeaf("Italian", "No");
            DecisionTree answer = new DecisionTree("patrons");
            answer.addLeaf("None", "No");
            answer.addLeaf("Some", "Yes");
            answer.addNode("Full", typeFirst);
            Assert.All(ds.examples, e => Assert.Equal(e.targetValue(), answer.predict(e)));
            Assert.Equal(4.0 / 12, ClassifyWithMissing(answer, noPatrons, ds.examples, ds)["Yes"], 9);
            // as in the community answer: the gain of Patrons, and with the value of X1 missing
            List<string> attributes = ds.getAttributeNames();
            List<int[]> examples = ds.examples.Select(e => attributes.Select(a =>
                ds.getPossibleAttributeValues(a).IndexOf(e.getAttributeValueAsString(a))).ToArray()).ToList();
            int patrons = attributes.IndexOf("patrons");
            Assert.Equal(0.5409, Gain(examples, patrons), 4);
            examples[0][patrons] = -1;
            Assert.Equal(0.3989, WeightedGain(examples, patrons), 4);
        }

        // the information gain where an example missing the value (-1) of the attribute
        // counts in every branch, weighted by the frequency of that value among the
        // examples that have it
        private static double WeightedGain(List<int[]> examples, int attribute)
        {
            int target = examples[0].Length - 1;
            List<int[]> known = examples.Where(e => e[attribute] >= 0).ToList();
            List<int> values = known.Select(e => e[attribute]).Distinct().OrderBy(v => v).ToList();
            List<int> classes = examples.Select(e => e[target]).Distinct().OrderBy(c => c).ToList();
            Func<IEnumerable<double>, double> information = counts =>
            {
                double total = counts.Sum();
                return counts.Where(c => c > 0).Sum(c => -c / total * Math.Log(c / total, 2));
            };
            double after = 0;
            foreach (int v in values)
            {
                double[] part = classes.Select(c => examples.Where(e => e[target] == c)
                    .Sum(e => e[attribute] >= 0 ? (e[attribute] == v ? 1.0 : 0.0) : (double)known.Count(k => k[attribute] == v) / known.Count))
                    .ToArray();
                after += part.Sum() / examples.Count * information(part);
            }
            return information(classes.Select(c => (double)examples.Count(e => e[target] == c))) - after;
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
            // as in the community answer: the ID has gain 1 but ratio 1/log2(12); Patrons wins
            // on the ratio, and the ID comes back below it, in the Full branch
            Assert.Equal(1 / Math.Log(12, 2), Gain(examples, 0) / IntrinsicInformation(examples, 0), 12);
            Assert.Equal(0.3707, Gain(examples, byRatio) / IntrinsicInformation(examples, byRatio), 4);
            int full = ds.getPossibleAttributeValues("patrons").IndexOf("Full");
            List<int[]> fullBranch = examples.Where(e => e[byRatio] == full).ToList();
            Assert.Equal(0, inputs.Where(a => a != byRatio && IntrinsicInformation(fullBranch, a) > 0)
                .OrderByDescending(a => Gain(fullBranch, a) / IntrinsicInformation(fullBranch, a)).First());
        }
    }
}
