using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.neural;

namespace aima.core.learning.deep
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.1
     * (3rd Edition: Section 18.7).<br>
     * <br>
     * A dense (fully connected) layer of a network seen as a computation
     * graph: each unit computes g(w &middot; x + b) from the outputs x of the
     * previous layer. It keeps its last inputs and outputs, which
     * back-propagation needs; the weights start at random values in [-0.5,
     * 0.5], the last weight of each unit being the bias.
     *
     * @author Donato Meoli
     */
    public class DenseLayer
    {
        private readonly double[][] weights;
        private readonly Activation activation;
        private double[] inputs;
        private double[] outputs;

        public DenseLayer(int inSize, int outSize, Activation activation = null, Random random = null)
        {
            Random r = random ?? new Random(0);
            this.activation = activation ?? new Sigmoid();
            weights = new double[outSize][];
            for (int j = 0; j < outSize; j++)
            {
                weights[j] = new double[inSize + 1];
                for (int i = 0; i <= inSize; i++)
                {
                    weights[j][i] = r.NextDouble() - 0.5;
                }
            }
        }

        public double[] forward(double[] x)
        {
            inputs = x;
            outputs = new double[weights.Length];
            for (int j = 0; j < weights.Length; j++)
            {
                double sum = weights[j][x.Length];
                for (int i = 0; i < x.Length; i++)
                {
                    sum += weights[j][i] * x[i];
                }
                outputs[j] = activation.function(sum);
            }
            return outputs;
        }

        public double[][] getWeights()
        {
            return weights;
        }

        public Activation getActivation()
        {
            return activation;
        }

        public double[] getInputs()
        {
            return inputs;
        }

        public double[] getOutputs()
        {
            return outputs;
        }

        public int inputSize()
        {
            return weights[0].Length - 1;
        }

        public int outputSize()
        {
            return weights.Length;
        }

        public override string ToString()
        {
            return "DenseLayer(" + inputSize() + " -> " + outputSize() + ", " + activation + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.2.2.
     * <br>
     * <br>
     * The softmax output layer, which turns a vector of values into a
     * probability distribution, e<sup>v<sub>k</sub></sup> /
     * &Sigma;<sub>k'</sub> e<sup>v<sub>k'</sub></sup>.
     *
     * @author Donato Meoli
     */
    public static class SoftMax
    {
        public static double[] forward(double[] v)
        {
            double max = v.Max();
            double[] e = v.Select(x => Math.Exp(x - max)).ToArray();
            double sum = e.Sum();
            return e.Select(x => x / sum).ToArray();
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.3.
     * <br>
     * <br>
     * A one-dimensional convolution layer: each channel of the input is
     * convolved with the kernel of its unit as in equation (21.8), the output
     * having the size of the input. The kernels start as Gaussian kernels with
     * standard deviation 0.1, as in aima-python.
     *
     * @author Donato Meoli
     */
    public class ConvLayer1D
    {
        private readonly double[][] kernels;

        public ConvLayer1D(int size, int kernelSize = 3)
        {
            kernels = new double[size][];
            for (int c = 0; c < size; c++)
            {
                kernels[c] = gaussianKernel(kernelSize, 0.1);
            }
        }

        public ConvLayer1D(double[][] kernels)
        {
            this.kernels = kernels;
        }

        public double[][] forward(double[][] features)
        {
            if (features.Length != kernels.Length)
            {
                throw new ArgumentException("One channel for each unit of the layer is expected.");
            }
            return features.Select((f, c) => convolve(f, kernels[c])).ToArray();
        }

        /**
         * The convolution of equation (21.8), z_i = sum_{j=1..l} k_j
         * x_{j+i-(l+1)/2} for a kernel of length l. As in the book (footnote 4
         * of chapter 21), the kernel is not flipped, i.e., this is the
         * cross-correlation of signal processing, and as in Figure 21.5 the
         * input is padded with zeros, so that z is as long as x also when k
         * is longer than x. For an even l, (l+1)/2 is rounded down: the kernel
         * covers one element more to the right of x_i than to the left, as the
         * "same" padding of the deep-learning libraries.
         *
         * @return the convolution of x with k, of the length of x.
         */
        public static double[] convolve(double[] x, double[] k)
        {
            int left = (k.Length - 1) / 2;
            double[] z = new double[x.Length];
            for (int i = 0; i < x.Length; i++)
            {
                for (int j = 0; j < k.Length; j++)
                {
                    int t = i + j - left;
                    if (t >= 0 && t < x.Length)
                    {
                        z[i] += k[j] * x[t];
                    }
                }
            }
            return z;
        }

        /**
         * @return the Gaussian with the deviation, centered in the middle of a
         *         kernel of the size.
         */
        public static double[] gaussianKernel(int size, double deviation)
        {
            double mean = (size - 1) / 2.0;
            return Enumerable.Range(0, size).Select(x =>
                1 / (Math.Sqrt(2 * Math.PI) * deviation) * Math.Exp(-0.5 * Math.Pow((x - mean) / deviation, 2))).ToArray();
        }

        public override string ToString()
        {
            return "ConvLayer1D(" + kernels.Length + " channels)";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.3.1.
     * <br>
     * <br>
     * A one-dimensional max pooling layer: each output is the maximum of a
     * window of the input channel, with stride 1.
     *
     * @author Donato Meoli
     */
    public class MaxPoolingLayer1D
    {
        private readonly int kernelSize;

        public MaxPoolingLayer1D(int kernelSize = 3)
        {
            this.kernelSize = kernelSize;
        }

        public double[][] forward(double[][] features)
        {
            return features.Select(f => Enumerable.Range(0, f.Length - kernelSize + 1)
                .Select(i => f.Skip(i).Take(kernelSize).Max()).ToArray()).ToArray();
        }

        public override string ToString()
        {
            return "MaxPoolingLayer1D(" + kernelSize + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.4.2.
     * <br>
     * <br>
     * Batch normalization: the values are standardized with their mean and
     * (sample) standard deviation, then scaled by &gamma; and shifted by
     * &beta;, &gamma; (x - &mu;) / &radic;(&epsilon; + &sigma;<sup>2</sup>) +
     * &beta;.
     *
     * @author Donato Meoli
     */
    public class BatchNormalizationLayer
    {
        private readonly double epsilon;
        private double gamma;
        private double beta;

        public BatchNormalizationLayer(double gamma = 1, double beta = 0, double epsilon = 0.001)
        {
            this.gamma = gamma;
            this.beta = beta;
            this.epsilon = epsilon;
        }

        public double[] forward(double[] inputs)
        {
            double mu = inputs.Average();
            double variance = inputs.Sum(x => (x - mu) * (x - mu)) / (inputs.Length - 1);
            return inputs.Select(x => gamma * (x - mu) / Math.Sqrt(epsilon + variance) + beta).ToArray();
        }

        public void setParameters(double gamma, double beta)
        {
            this.gamma = gamma;
            this.beta = beta;
        }

        public override string ToString()
        {
            return "BatchNormalizationLayer(" + gamma + ", " + beta + ")";
        }
    }
}
