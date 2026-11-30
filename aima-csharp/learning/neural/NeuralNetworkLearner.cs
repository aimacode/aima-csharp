using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.numeric;

namespace aima.core.learning.neural
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.1
     * (3rd Edition: Figure 18.24).<br>
     * <br>
     * <pre>
     * function BACK-PROP-LEARNING(examples, network) returns a neural network
     *   inputs: examples, a set of examples, each with input vector x and output vector y
     *           network, a multilayer network with L layers, weights w<sub>i,j</sub>, activation function g
     *   local variables: &Delta;, a vector of errors, indexed by network node
     *
     *   repeat
     *      for each weight w<sub>i,j</sub> in network do
     *          w<sub>i,j</sub> &larr; a small random number
     *      for each example (x, y) in examples do
     *          /* Propagate the inputs forward to compute the outputs &#42;/
     *          for each node i in the input layer do
     *              a<sub>i</sub> &larr; x<sub>i</sub>
     *          for l = 2 to L do
     *              for each node j in layer l do
     *                  in<sub>j</sub> &larr; &Sigma;<sub>i</sub> w<sub>i,j</sub> a<sub>i</sub>
     *                  a<sub>j</sub> &larr; g(in<sub>j</sub>)
     *          /* Propagate deltas backward from output layer to input layer &#42;/
     *          for each node j in the output layer do
     *              &Delta;[j] &larr; g'(in<sub>j</sub>) &times; (y<sub>j</sub> - a<sub>j</sub>)
     *          for l = L - 1 to 1 do
     *              for each node i in layer l do
     *                  &Delta;[i] &larr; g'(in<sub>i</sub>) &Sigma;<sub>j</sub> w<sub>i,j</sub> &Delta;[j]
     *          /* Update every weight in network using deltas &#42;/
     *          for each weight w<sub>i,j</sub> in network do
     *              w<sub>i,j</sub> &larr; w<sub>i,j</sub> + &alpha; &times; a<sub>i</sub> &times; &Delta;[j]
     *   until some stopping criterion is satisfied
     *   return network
     * </pre>
     * The back-propagation algorithm for learning in multilayer networks
     * (Figure 18.24 of the 3rd edition), with one output unit for each class
     * (the target is the one-hot vector of the class) and a dummy input
     * a<sub>0</sub> = 1 in each layer for the bias. The weights start at
     * random values in [-0.5, 0.5] and the stopping criterion is a number of
     * epochs, each a pass over the examples in random order. The class
     * predicted is that of the output unit of largest activation.
     *
     * @author Donato Meoli
     */
    public class NeuralNetworkLearner : NumericLearner
    {
        private readonly int[] hiddenLayerSizes;
        private readonly double learningRate;
        private readonly int epochs;
        private readonly Activation activation;
        private readonly Random random;
        // weights[l][j][i]: from unit i of layer l (i = last for the bias) to
        // unit j of layer l + 1
        private double[][][] weights;
        private List<string> classes;

        public NeuralNetworkLearner(int[] hiddenLayerSizes, double learningRate = 0.01, int epochs = 100,
            Activation activation = null, Random random = null)
        {
            this.hiddenLayerSizes = hiddenLayerSizes;
            this.learningRate = learningRate;
            this.epochs = epochs;
            this.activation = activation ?? new Sigmoid();
            this.random = random ?? new Random(0);
        }

        public void train(NumericDataSet ds)
        {
            classes = ds.getClasses();
            List<int> sizes = new List<int> { ds.inputSize() };
            sizes.AddRange(hiddenLayerSizes);
            sizes.Add(classes.Count);
            weights = new double[sizes.Count - 1][][];
            for (int l = 0; l < weights.Length; l++)
            {
                weights[l] = new double[sizes[l + 1]][];
                for (int j = 0; j < sizes[l + 1]; j++)
                {
                    weights[l][j] = new double[sizes[l] + 1];
                    for (int i = 0; i <= sizes[l]; i++)
                    {
                        weights[l][j][i] = random.NextDouble() - 0.5;
                    }
                }
            }
            int[] order = Enumerable.Range(0, ds.size()).ToArray();
            for (int epoch = 0; epoch < epochs; epoch++)
            {
                shuffle(order);
                foreach (int e in order)
                {
                    double[] y = new double[classes.Count];
                    y[classes.IndexOf(ds.getTarget(e))] = 1;
                    backPropagate(ds.getInput(e), y);
                }
            }
        }

        public string predict(double[] x)
        {
            double[] output = forward(x).Last();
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
         * @return the activations of the output units for the input.
         */
        public double[] outputs(double[] x)
        {
            return forward(x).Last();
        }

        // one update of the weights for the example (x, y)
        private void backPropagate(double[] x, double[] y)
        {
            List<double[]> a = forward(x);
            double[][] delta = new double[weights.Length][];
            double[] output = a[a.Count - 1];
            delta[weights.Length - 1] = new double[output.Length];
            for (int j = 0; j < output.Length; j++)
            {
                delta[weights.Length - 1][j] = activation.derivative(output[j]) * (y[j] - output[j]);
            }
            for (int l = weights.Length - 2; l >= 0; l--)
            {
                double[] h = a[l + 1];
                delta[l] = new double[h.Length];
                for (int i = 0; i < h.Length; i++)
                {
                    double sum = 0;
                    for (int j = 0; j < weights[l + 1].Length; j++)
                    {
                        sum += weights[l + 1][j][i] * delta[l + 1][j];
                    }
                    delta[l][i] = activation.derivative(h[i]) * sum;
                }
            }
            for (int l = 0; l < weights.Length; l++)
            {
                for (int j = 0; j < weights[l].Length; j++)
                {
                    for (int i = 0; i < a[l].Length; i++)
                    {
                        weights[l][j][i] += learningRate * a[l][i] * delta[l][j];
                    }
                    weights[l][j][a[l].Length] += learningRate * delta[l][j];
                }
            }
        }

        // the activations of every layer, from the inputs to the outputs
        private List<double[]> forward(double[] x)
        {
            List<double[]> a = new List<double[]> { x };
            foreach (double[][] layer in weights)
            {
                double[] input = a[a.Count - 1];
                double[] output = new double[layer.Length];
                for (int j = 0; j < layer.Length; j++)
                {
                    double sum = layer[j][input.Length];
                    for (int i = 0; i < input.Length; i++)
                    {
                        sum += layer[j][i] * input[i];
                    }
                    output[j] = activation.function(sum);
                }
                a.Add(output);
            }
            return a;
        }

        private void shuffle(int[] order)
        {
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int t = order[i];
                order[i] = order[j];
                order[j] = t;
            }
        }

        public override string ToString()
        {
            return GetType().Name + "(" + string.Join(", ", hiddenLayerSizes) + "; " + activation + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.6.3
     * (3rd Edition: Section 18.7.2).<br>
     * <br>
     * A perceptron network, i.e., a network with no hidden layers: one
     * sigmoid unit for each class, connected to the inputs, trained with the
     * gradient update of back-propagation.
     *
     * @author Donato Meoli
     */
    public class PerceptronLearner : NeuralNetworkLearner
    {
        public PerceptronLearner(double learningRate = 0.01, int epochs = 100, Random random = null)
            : base(new int[0], learningRate, epochs, new Sigmoid(), random)
        {

        }
    }
}
