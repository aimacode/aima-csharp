using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.neural;
using aima.core.learning.numeric;

namespace aima.core.learning.deep
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.4.1.
     * <br>
     * <br>
     * A feedforward network of dense layers, with back-propagation over the
     * computation graph: for a batch of examples it returns the gradient of
     * the squared error loss with respect to every weight, summed over the
     * examples, propagating from the output layer the vector &part;L /
     * &part;out times g', and to the previous layer that vector times the
     * weights.
     *
     * @author Donato Meoli
     */
    public class DenseNetwork
    {
        private readonly List<DenseLayer> layers;

        public DenseNetwork(IEnumerable<DenseLayer> layers)
        {
            this.layers = new List<DenseLayer>(layers);
        }

        public List<DenseLayer> getLayers()
        {
            return layers;
        }

        public double[] forward(double[] x)
        {
            double[] a = x;
            foreach (DenseLayer layer in layers)
            {
                a = layer.forward(a);
            }
            return a;
        }

        /**
         * @param loss
         *            on return, the sum of the mean squared errors of the
         *            examples.
         * @return the gradients, indexed [layer][unit][input] as the weights.
         */
        public double[][][] backPropagation(List<double[]> inputs, List<double[]> targets, out double loss)
        {
            double[][][] gradients = layers.Select(l => l.getWeights().Select(w => new double[w.Length]).ToArray()).ToArray();
            loss = 0;
            for (int e = 0; e < inputs.Count; e++)
            {
                double[] output = forward(inputs[e]);
                double[] t = targets[e];
                loss += output.Select((o, i) => (o - t[i]) * (o - t[i])).Sum() / output.Length;
                double[] previous = output.Select((o, i) => o - t[i]).ToArray();
                for (int l = layers.Count - 1; l >= 0; l--)
                {
                    DenseLayer layer = layers[l];
                    double[] outs = layer.getOutputs();
                    double[] ins = layer.getInputs();
                    double[][] w = layer.getWeights();
                    double[] delta = outs.Select((o, j) => previous[j] * layer.getActivation().derivative(o)).ToArray();
                    previous = new double[ins.Length];
                    for (int j = 0; j < delta.Length; j++)
                    {
                        for (int i = 0; i < ins.Length; i++)
                        {
                            previous[i] += delta[j] * w[j][i];
                            gradients[l][j][i] += delta[j] * ins[i];
                        }
                        gradients[l][j][ins.Length] += delta[j];
                    }
                }
            }
            return gradients;
        }

        public override string ToString()
        {
            return "DenseNetwork(" + string.Join(", ", layers) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.6.2
     * and Section 21.4.<br>
     * <br>
     * An optimizer of the weights of a network: for a number of epochs, the
     * examples are shuffled and split into batches, and the weights are moved
     * against the gradient of each batch.
     *
     * @author Donato Meoli
     */
    public abstract class Optimizer
    {
        protected readonly double learningRate;
        protected readonly int epochs;
        protected readonly int batchSize;
        protected readonly Random random;

        protected Optimizer(double learningRate, int epochs, int batchSize, Random random)
        {
            this.learningRate = learningRate;
            this.epochs = epochs;
            this.batchSize = batchSize;
            this.random = random ?? new Random(0);
        }

        /**
         * @return the loss of each epoch.
         */
        public List<double> train(DenseNetwork net, List<double[]> inputs, List<double[]> targets)
        {
            reset(net);
            List<double> losses = new List<double>();
            int[] order = Enumerable.Range(0, inputs.Count).ToArray();
            for (int epoch = 0; epoch < epochs; epoch++)
            {
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    int tmp = order[i];
                    order[i] = order[j];
                    order[j] = tmp;
                }
                double total = 0;
                for (int b = 0; b < order.Length; b += batchSize)
                {
                    int[] batch = order.Skip(b).Take(batchSize).ToArray();
                    double[][][] g = net.backPropagation(batch.Select(i => inputs[i]).ToList(),
                        batch.Select(i => targets[i]).ToList(), out double loss);
                    total += loss;
                    step(net, g);
                }
                losses.Add(total);
            }
            return losses;
        }

        protected virtual void reset(DenseNetwork net)
        {

        }

        protected abstract void step(DenseNetwork net, double[][][] gradients);
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.6.2.
     * <br>
     * <br>
     * Minibatch stochastic gradient descent: w &larr; w - &alpha;
     * &nabla;<sub>w</sub> L.
     *
     * @author Donato Meoli
     */
    public class StochasticGradientDescent : Optimizer
    {
        public StochasticGradientDescent(double learningRate = 0.01, int epochs = 1000, int batchSize = 1,
            Random random = null) : base(learningRate, epochs, batchSize, random)
        {

        }

        protected override void step(DenseNetwork net, double[][][] gradients)
        {
            for (int l = 0; l < gradients.Length; l++)
            {
                double[][] w = net.getLayers()[l].getWeights();
                for (int j = 0; j < w.Length; j++)
                {
                    for (int i = 0; i < w[j].Length; i++)
                    {
                        w[j][i] -= learningRate * gradients[l][j][i];
                    }
                }
            }
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.4.
     * <br>
     * <br>
     * The Adam optimizer: it keeps the decaying averages s of the gradients
     * and r of their squares, corrects their bias, s' = s / (1 -
     * &rho;<sub>1</sub><sup>t</sup>) and r' = r / (1 -
     * &rho;<sub>2</sub><sup>t</sup>), and moves each weight by -&alpha; s' /
     * (&radic;r' + &delta;).
     *
     * @author Donato Meoli
     */
    public class Adam : Optimizer
    {
        private readonly double rho1;
        private readonly double rho2;
        private readonly double delta;
        private double[][][] s;
        private double[][][] r;
        private int t;

        public Adam(double learningRate = 0.001, int epochs = 1000, int batchSize = 1, double rho1 = 0.9,
            double rho2 = 0.999, double delta = 1e-8, Random random = null) : base(learningRate, epochs, batchSize, random)
        {
            this.rho1 = rho1;
            this.rho2 = rho2;
            this.delta = delta;
        }

        protected override void reset(DenseNetwork net)
        {
            s = net.getLayers().Select(l => l.getWeights().Select(w => new double[w.Length]).ToArray()).ToArray();
            r = net.getLayers().Select(l => l.getWeights().Select(w => new double[w.Length]).ToArray()).ToArray();
            t = 0;
        }

        protected override void step(DenseNetwork net, double[][][] gradients)
        {
            t++;
            for (int l = 0; l < gradients.Length; l++)
            {
                double[][] w = net.getLayers()[l].getWeights();
                for (int j = 0; j < w.Length; j++)
                {
                    for (int i = 0; i < w[j].Length; i++)
                    {
                        double g = gradients[l][j][i];
                        s[l][j][i] = rho1 * s[l][j][i] + (1 - rho1) * g;
                        r[l][j][i] = rho2 * r[l][j][i] + (1 - rho2) * g * g;
                        double sHat = s[l][j][i] / (1 - Math.Pow(rho1, t));
                        double rHat = r[l][j][i] / (1 - Math.Pow(rho2, t));
                        w[j][i] -= learningRate * sHat / (Math.Sqrt(rHat) + delta);
                    }
                }
            }
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.1.
     * <br>
     * <br>
     * A classifier made of dense layers (none hidden for the perceptron),
     * with one sigmoid output unit for each class, trained by an optimizer on
     * the one-hot targets; the class predicted is that of the largest output.
     *
     * @author Donato Meoli
     */
    public class DenseNetworkLearner : NumericLearner
    {
        private readonly int[] hiddenLayerSizes;
        private readonly Optimizer optimizer;
        private readonly Random random;
        private DenseNetwork net;
        private List<string> classes;
        private List<double> losses;

        public DenseNetworkLearner(int[] hiddenLayerSizes, Optimizer optimizer, Random random = null)
        {
            this.hiddenLayerSizes = hiddenLayerSizes;
            this.optimizer = optimizer;
            this.random = random ?? new Random(0);
        }

        public void train(NumericDataSet ds)
        {
            classes = ds.getClasses();
            List<DenseLayer> layers = new List<DenseLayer>();
            int inSize = ds.inputSize();
            foreach (int h in hiddenLayerSizes)
            {
                layers.Add(new DenseLayer(inSize, h, new Sigmoid(), random));
                inSize = h;
            }
            layers.Add(new DenseLayer(inSize, classes.Count, new Sigmoid(), random));
            net = new DenseNetwork(layers);
            List<double[]> inputs = Enumerable.Range(0, ds.size()).Select(j => ds.getInput(j)).ToList();
            List<double[]> targets = Enumerable.Range(0, ds.size()).Select(j =>
            {
                double[] t = new double[classes.Count];
                t[classes.IndexOf(ds.getTarget(j))] = 1;
                return t;
            }).ToList();
            losses = optimizer.train(net, inputs, targets);
        }

        public string predict(double[] x)
        {
            double[] output = net.forward(x);
            int best = 0;
            for (int j = 1; j < output.Length; j++)
            {
                if (output[j] > output[best])
                {
                    best = j;
                }
            }
            return classes[best];
        }

        /**
         * @return the loss of each epoch of the training.
         */
        public List<double> getLosses()
        {
            return new List<double>(losses);
        }

        public override string ToString()
        {
            return "DenseNetworkLearner(" + string.Join(", ", hiddenLayerSizes) + ")";
        }
    }
}
