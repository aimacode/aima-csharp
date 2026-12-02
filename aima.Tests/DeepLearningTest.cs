using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.deep;
using aima.core.learning.neural;
using aima.core.learning.numeric;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class DeepLearningTest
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
        public void NeuralNetworkWithGradientDescentAndAdam()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            DenseNetworkLearner sgd = new DenseNetworkLearner(new[] { 4 },
                new StochasticGradientDescent(0.15, 100, 10, new Random(1)), new Random(2));
            sgd.train(iris);
            Assert.True(Grade(sgd) > 0.7);
            Assert.True(iris.errorRatio(sgd) < 0.15);
            List<double> losses = sgd.getLosses();
            Assert.Equal(100, losses.Count);
            Assert.True(losses[losses.Count - 1] < losses[0]);

            DenseNetworkLearner adam = new DenseNetworkLearner(new[] { 4 },
                new Adam(0.01, 200, 10, random: new Random(1)), new Random(2));
            adam.train(iris);
            Assert.True(Grade(adam) > 0.7);
            Assert.True(iris.errorRatio(adam) < 0.15);
        }

        [Fact]
        public void Perceptron()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            DenseNetworkLearner sgd = new DenseNetworkLearner(new int[0],
                new StochasticGradientDescent(0.1, 200, 10, new Random(1)), new Random(2));
            sgd.train(iris);
            Assert.True(iris.errorRatio(sgd) < 0.2);

            DenseNetworkLearner adam = new DenseNetworkLearner(new int[0],
                new Adam(0.01, 100, 10, random: new Random(1)), new Random(2));
            adam.train(iris);
            Assert.True(iris.errorRatio(adam) < 0.2);
        }

        [Fact]
        public void BackPropagationMatchesTheNumericalGradient()
        {
            DenseNetwork net = new DenseNetwork(new[]
            {
                new DenseLayer(2, 3, new Tanh(), new Random(1)),
                new DenseLayer(3, 2, new Sigmoid(), new Random(2))
            });
            List<double[]> x = new List<double[]> { new[] { 0.3, -0.7 } };
            List<double[]> t = new List<double[]> { new[] { 1.0, 0.0 } };
            double[][][] g = net.backPropagation(x, t, out double loss);
            // the gradient is that of the half sum of the squared errors
            double HalfSquaredError()
            {
                double[] o = net.forward(x[0]);
                return 0.5 * ((o[0] - 1) * (o[0] - 1) + o[1] * o[1]);
            }
            double h = 1e-6;
            for (int l = 0; l < 2; l++)
            {
                double[][] w = net.getLayers()[l].getWeights();
                for (int j = 0; j < w.Length; j++)
                {
                    for (int i = 0; i < w[j].Length; i++)
                    {
                        double saved = w[j][i];
                        w[j][i] = saved + h;
                        double plus = HalfSquaredError();
                        w[j][i] = saved - h;
                        double minus = HalfSquaredError();
                        w[j][i] = saved;
                        Assert.Equal((plus - minus) / (2 * h), g[l][j][i], 6);
                    }
                }
            }
            Assert.True(loss > 0);
        }

        [Fact]
        public void SoftMax()
        {
            double[] p = aima.core.learning.deep.SoftMax.forward(new[] { 1.0, 2.0, 3.0 });
            Assert.Equal(1, p.Sum(), 12);
            Assert.Equal(Math.Exp(1) / (Math.Exp(1) + Math.Exp(2) + Math.Exp(3)), p[0], 12);
        }

        [Fact]
        public void ConvolutionPoolingAndNormalization()
        {
            // equation (21.8) with zero padding, on symmetric kernels
            Assert.Equal(new[] { 3.0, 6, 9, 12, 9 },
                ConvLayer1D.convolve(new[] { 1.0, 2, 3, 4, 5 }, new[] { 1.0, 1, 1 }).Select(v => Math.Round(v, 9)));
            Assert.Equal(new[] { 2.0, 4, 6 },
                ConvLayer1D.convolve(new[] { 1.0, 2, 3 }, new[] { 0.0, 2, 0 }).Select(v => Math.Round(v, 9)));
            double[] kernel = ConvLayer1D.gaussianKernel(3, 0.1);
            Assert.Equal(1 / Math.Sqrt(2 * Math.PI) / 0.1, kernel[1], 9);
            double[][] conv = new ConvLayer1D(2).forward(new[] { new[] { 1.0, 2, 3 }, new[] { 0.0, 1, 0 } });
            Assert.Equal(2, conv.Length);
            Assert.Equal(2 * kernel[1], conv[0][1], 6);

            double[][] pooled = new MaxPoolingLayer1D(2).forward(new[] { new[] { 1.0, 3, 2, 5 } });
            Assert.Equal(new[] { 3.0, 3, 5 }, pooled[0]);

            double[] normalized = new BatchNormalizationLayer(1, 0, 0).forward(new[] { 1.0, 2, 3 });
            Assert.Equal(new[] { -1.0, 0, 1 }, normalized.Select(v => Math.Round(v, 9)));
            double[] shifted = new BatchNormalizationLayer(2, 5, 0).forward(new[] { 1.0, 2, 3 });
            Assert.Equal(new[] { 3.0, 5, 7 }, shifted.Select(v => Math.Round(v, 9)));
        }

        // A simple recurrent network (section 21.6)

        [Fact]
        public void BackPropagationThroughTimeMatchesTheNumericalGradient()
        {
            var rnn = new SimpleRNN(2, 3, 2, new Random(1));
            var sequence = new List<double[]> { new[] { 0.5, -1.0 }, new[] { 1.0, 0.3 }, new[] { -0.2, 0.8 } };
            double[] target = { 1.0, 0.0 };
            double[] g = rnn.gradient(sequence, target, out double loss);
            double CrossEntropy()
            {
                double[] y = rnn.forward(sequence);
                return -(Math.Log(y[0]) + Math.Log(1 - y[1]));
            }
            Assert.True(Math.Abs(CrossEntropy() - loss) < 1e-12);
            double[] w = rnn.getParameters();
            // W_xz, W_zz, b_z, W_zy and b_y
            Assert.Equal(3 * 2 + 3 * 3 + 3 + 2 * 3 + 2, w.Length);
            double h = 1e-6;
            for (int i = 0; i < w.Length; i++)
            {
                double saved = w[i];
                w[i] = saved + h;
                double plus = CrossEntropy();
                w[i] = saved - h;
                double minus = CrossEntropy();
                w[i] = saved;
                Assert.True(Math.Abs((plus - minus) / (2 * h) - g[i]) < 1e-6, "weight " + i);
            }
        }

        [Fact]
        public void SimpleRNNLearnsTheMajorityOfASequence()
        {
            // all the sequences of 5 bits, in the class if most bits are 1: the
            // network must count the ones through time
            var sequences = new List<List<double[]>>();
            var labels = new List<bool>();
            for (int n = 0; n < 32; n++)
            {
                List<double[]> sequence = Enumerable.Range(0, 5).Select(i => new[] { (double)((n >> i) & 1) }).ToList();
                sequences.Add(sequence);
                labels.Add(sequence.Sum(x => x[0]) > 2.5);
            }
            var learner = new SimpleRNNLearner(6, 0.1, 300, new Random(1));
            learner.train(sequences, labels);
            int right = Enumerable.Range(0, sequences.Count).Count(i => learner.predict(sequences[i]) == labels[i]);
            Assert.True(right >= 29, right + " of 32");
            List<double> losses = learner.getLosses();
            Assert.Equal(300, losses.Count);
            Assert.True(losses[losses.Count - 1] < losses[0] / 5);
        }

        // An autoencoder (section 21.7.1)

        [Fact]
        public void AutoencoderReconstructsTheIrisDataFromTwoNumbers()
        {
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            // the attributes scaled to [0, 1]
            List<double[]> inputs = Enumerable.Range(0, iris.size()).Select(j => iris.getInput(j)).ToList();
            double[] min = Enumerable.Range(0, 4).Select(i => inputs.Min(x => x[i])).ToArray();
            double[] max = Enumerable.Range(0, 4).Select(i => inputs.Max(x => x[i])).ToArray();
            inputs = inputs.Select(x => x.Select((v, i) => (v - min[i]) / (max[i] - min[i])).ToArray()).ToList();
            double[] mean = Enumerable.Range(0, 4).Select(i => inputs.Average(x => x[i])).ToArray();

            var autoencoder = new AutoencoderLearner(2, new Adam(0.01, 300, 10, random: new Random(1)), new Random(2));
            autoencoder.train(inputs);
            Assert.Equal(2, autoencoder.encode(inputs[0]).Length);
            Assert.Equal(4, autoencoder.predict(inputs[0]).Length);
            // the decoder of the encoding is the reconstruction
            Assert.Equal(autoencoder.predict(inputs[7]), autoencoder.decode(autoencoder.encode(inputs[7])));
            // the squared error of the reconstructions is much smaller than that
            // of the mean, which knows nothing of each flower
            double error = inputs.Sum(x => autoencoder.predict(x).Select((v, i) => (v - x[i]) * (v - x[i])).Sum());
            double variance = inputs.Sum(x => x.Select((v, i) => (v - mean[i]) * (v - mean[i])).Sum());
            Assert.True(error < 0.2 * variance, error + " >= 0.2 * " + variance);
            List<double> losses = autoencoder.getLosses();
            Assert.True(losses[losses.Count - 1] < losses[0]);
        }

        // Edge cases

        [Fact]
        public void TrainingForZeroEpochsChangesNothing()
        {
            foreach (Optimizer optimizer in new Optimizer[]
            {
                new StochasticGradientDescent(0.1, 0, 1, new Random(1)), new Adam(0.1, 0, 1, random: new Random(1))
            })
            {
                DenseLayer layer = new DenseLayer(2, 1, new Sigmoid(), new Random(1));
                double[] before = (double[])layer.getWeights()[0].Clone();
                DenseNetwork net = new DenseNetwork(new[] { layer });
                List<double> losses = optimizer.train(net, new List<double[]> { new[] { 1.0, 0 } }, new List<double[]> { new[] { 1.0 } });
                Assert.Empty(losses);
                Assert.Equal(before, layer.getWeights()[0]);
            }
        }

        [Fact]
        public void NetworkWithoutLayersIsTheIdentity()
        {
            DenseNetwork net = new DenseNetwork(new List<DenseLayer>());
            Assert.Equal(new[] { 0.5, -2 }, net.forward(new[] { 0.5, -2 }));
            // a zero target already reached gives a zero loss
            DenseLayer layer = new DenseLayer(1, 1, new Linear(), new Random(1));
            layer.getWeights()[0][0] = 0;
            layer.getWeights()[0][1] = 0;
            new DenseNetwork(new[] { layer }).backPropagation(new List<double[]> { new[] { 3.0 } },
                new List<double[]> { new[] { 0.0 } }, out double loss);
            Assert.Equal(0, loss, 12);
        }

        [Fact]
        public void ConvolutionOfASingleElementOfAConstantAndWithALongKernel()
        {
            Assert.Equal(new[] { 6.0 }, ConvLayer1D.convolve(new[] { 2.0 }, new[] { 3.0 }));
            // the kernel of a single 1 leaves the input as it is
            Assert.Equal(new[] { 1.0, 5, 2 }, ConvLayer1D.convolve(new[] { 1.0, 5, 2 }, new[] { 1.0 }));
            // an averaging kernel keeps a constant inside, the borders see the
            // zero padding
            Assert.Equal(new[] { 8.0 / 3, 4, 4, 4, 8.0 / 3 }.Select(v => Math.Round(v, 9)),
                ConvLayer1D.convolve(new[] { 4.0, 4, 4, 4, 4 }, new[] { 1.0 / 3, 1.0 / 3, 1.0 / 3 }).Select(v => Math.Round(v, 9)));
            // a kernel longer than the input: equation (21.8) with zero padding
            // still gives one value for each input
            Assert.Equal(new[] { 3.0, 3 }, ConvLayer1D.convolve(new[] { 1.0, 2 }, new[] { 1.0, 1, 1 }));
            Assert.Equal(new[] { 26.0, 20, 14 }, ConvLayer1D.convolve(new[] { 1.0, 2, 3 }, new[] { 1.0, 2, 3, 4, 5 }));
            Assert.Equal(ConvLayer1D.gaussianKernel(3, 0.1)[1],
                Assert.Single(new ConvLayer1D(1, 3).forward(new[] { new[] { 1.0 } })[0]), 12);
        }

        [Fact]
        public void ConvolutionWithAnAsymmetricKernel()
        {
            // z_i = sum_j k_j x_{j+i-(l+1)/2} (equation 21.8): the kernel is not
            // flipped
            Assert.Equal(new[] { -2.0, -2, -2, 3 }, ConvLayer1D.convolve(new[] { 1.0, 2, 3, 4 }, new[] { 1.0, 0, -1 }));
            // an even kernel covers one element more to the right of x_i than
            // to the left
            Assert.Equal(new[] { -1.0, -1, -1, 4 }, ConvLayer1D.convolve(new[] { 1.0, 2, 3, 4 }, new[] { 1.0, -1 }));
            double[][] layer = new ConvLayer1D(new[] { new[] { 1.0, 0, -1 } }).forward(new[] { new[] { 1.0, 2, 3, 4 } });
            Assert.Equal(new[] { -2.0, -2, -2, 3 }, layer[0]);
        }

        [Fact]
        public void OptimizersOnASingleExample()
        {
            // a single example is fitted: the loss falls close to 0
            foreach (Optimizer optimizer in new Optimizer[]
            {
                new StochasticGradientDescent(1.0, 500, 1, new Random(1)), new Adam(0.1, 300, 1, random: new Random(1))
            })
            {
                DenseNetwork net = new DenseNetwork(new[] { new DenseLayer(2, 1, new Sigmoid(), new Random(1)) });
                List<double> losses = optimizer.train(net, new List<double[]> { new[] { 1.0, 0 } },
                    new List<double[]> { new[] { 1.0 } });
                Assert.True(losses[losses.Count - 1] < losses[0]);
                Assert.True(net.forward(new[] { 1.0, 0 })[0] > 0.9);
            }
            // and a dense network learner trained on one flower predicts its class
            NumericDataSet iris = NumericDataSet.getIrisDataSet();
            NumericDataSet one = new NumericDataSet();
            one.add(iris.getInput(0), iris.getTarget(0));
            DenseNetworkLearner learner = new DenseNetworkLearner(new[] { 3 },
                new StochasticGradientDescent(0.1, 20, 1, new Random(1)), new Random(2));
            learner.train(one);
            Assert.Equal("setosa", learner.predict(iris.getInput(100)));
        }

        [Fact]
        public void SimpleRNNOnAnEmptySequenceAndOnASingleStep()
        {
            var rnn = new SimpleRNN(2, 3, 2, new Random(1));
            double[] w = rnn.getParameters();
            // no input: the hidden state stays 0, and the output is sigmoid(b_y)
            double[] y = rnn.forward(new List<double[]>());
            for (int k = 0; k < 2; k++)
            {
                Assert.Equal(1 / (1 + Math.Exp(-w[w.Length - 2 + k])), y[k], 12);
            }
            // a sequence of one step: the gradient is still the numerical one
            var sequence = new List<double[]> { new[] { 0.5, -1.0 } };
            double[] target = { 0.0, 1.0 };
            double[] g = rnn.gradient(sequence, target, out double loss);
            double CrossEntropy()
            {
                double[] o = rnn.forward(sequence);
                return -(Math.Log(1 - o[0]) + Math.Log(o[1]));
            }
            Assert.True(Math.Abs(CrossEntropy() - loss) < 1e-12);
            double h = 1e-6;
            for (int i = 0; i < w.Length; i++)
            {
                double saved = w[i];
                w[i] = saved + h;
                double plus = CrossEntropy();
                w[i] = saved - h;
                double minus = CrossEntropy();
                w[i] = saved;
                Assert.True(Math.Abs((plus - minus) / (2 * h) - g[i]) < 1e-6, "weight " + i);
            }
        }

        [Fact]
        public void AutoencoderOfASingleExampleAndAfterZeroEpochs()
        {
            double[] x = { 0.2, 0.9, 0.4 };
            var single = new AutoencoderLearner(2, new Adam(0.05, 500, 1, random: new Random(1)), new Random(2));
            single.train(new List<double[]> { x });
            double error = single.predict(x).Select((v, i) => (v - x[i]) * (v - x[i])).Sum();
            Assert.True(error < 0.01, error.ToString());
            // no epochs: no loss is recorded, and the untrained network still
            // encodes and decodes
            var untrained = new AutoencoderLearner(2, new Adam(0.05, 0, 1, random: new Random(1)), new Random(2));
            untrained.train(new List<double[]> { x });
            Assert.Empty(untrained.getLosses());
            Assert.Equal(2, untrained.encode(x).Length);
            Assert.Equal(3, untrained.predict(x).Length);
        }
    }
}
