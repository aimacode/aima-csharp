namespace aima.core.learning.deep
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.6.<br>
     * <br>
     * A simple recurrent network (an Elman network) for the classification of
     * sequences: the hidden state is z<sub>t</sub> = tanh(W<sub>x,z</sub>
     * x<sub>t</sub> + W<sub>z,z</sub> z<sub>t-1</sub> + b<sub>z</sub>), with
     * z<sub>0</sub> = 0, and after the last input of the sequence the output
     * units give y = &sigma;(W<sub>z,y</sub> z<sub>T</sub> +
     * b<sub>y</sub>). The loss is the cross-entropy of the outputs, and its
     * gradient is computed by back-propagation through time, which unrolls the
     * network over the sequence and propagates the error back from the last
     * step to the first, summing the gradients of the weights shared by all the
     * steps. It is trained by stochastic gradient descent, one sequence at a
     * time (SimpleRNNLearner of aima-python, which uses Keras).
     *
     * @author Donato Meoli
     */
    public class SimpleRNN
    {
        private readonly int inputSize;
        private readonly int hiddenSize;
        private readonly int outputSize;
        // W_xz, W_zz, b_z, W_zy and b_y, one after the other
        private readonly double[] parameters;

        public SimpleRNN(int inputSize, int hiddenSize, int outputSize, Random random = null)
        {
            Random r = random ?? new Random(0);
            this.inputSize = inputSize;
            this.hiddenSize = hiddenSize;
            this.outputSize = outputSize;
            parameters = new double[hiddenSize * inputSize + hiddenSize * hiddenSize + hiddenSize
                + outputSize * hiddenSize + outputSize];
            for (int i = 0; i < parameters.Length; i++)
            {
                parameters[i] = r.NextDouble() - 0.5;
            }
        }

        /**
         * @return all the weights, which can be changed: W<sub>x,z</sub>,
         *         W<sub>z,z</sub>, b<sub>z</sub>, W<sub>z,y</sub> and
         *         b<sub>y</sub>, each matrix row by row.
         */
        public double[] getParameters()
        {
            return parameters;
        }

        /**
         * @return the outputs after the last input of the sequence.
         */
        public double[] forward(List<double[]> sequence)
        {
            List<double[]> z = hiddenStates(sequence);
            return output(z[z.Count - 1]);
        }

        /**
         * Back-propagation through time.
         *
         * @param loss
         *            on return, the cross-entropy of the outputs.
         * @return the gradient of the loss with respect to the weights, in the
         *         order of {@link #getParameters()}.
         */
        public double[] gradient(List<double[]> sequence, double[] target, out double loss)
        {
            List<double[]> z = hiddenStates(sequence);
            double[] zT = z[z.Count - 1];
            double[] y = output(zT);
            double[] g = new double[parameters.Length];
            loss = 0;
            for (int k = 0; k < outputSize; k++)
            {
                loss -= target[k] * Math.Log(y[k]) + (1 - target[k]) * Math.Log(1 - y[k]);
            }
            // the output layer: dL/da = y - t for the sigmoid and the cross-entropy
            double[] dz = new double[hiddenSize];
            for (int k = 0; k < outputSize; k++)
            {
                double d = y[k] - target[k];
                for (int j = 0; j < hiddenSize; j++)
                {
                    g[wzy(k, j)] += d * zT[j];
                    dz[j] += d * parameters[wzy(k, j)];
                }
                g[by(k)] += d;
            }
            // back through time, from the last step to the first
            for (int t = sequence.Count; t >= 1; t--)
            {
                double[] x = sequence[t - 1];
                double[] da = new double[hiddenSize];
                for (int j = 0; j < hiddenSize; j++)
                {
                    da[j] = dz[j] * (1 - z[t][j] * z[t][j]);
                }
                double[] previous = new double[hiddenSize];
                for (int j = 0; j < hiddenSize; j++)
                {
                    for (int i = 0; i < inputSize; i++)
                    {
                        g[wxz(j, i)] += da[j] * x[i];
                    }
                    for (int i = 0; i < hiddenSize; i++)
                    {
                        g[wzz(j, i)] += da[j] * z[t - 1][i];
                        previous[i] += da[j] * parameters[wzz(j, i)];
                    }
                    g[bz(j)] += da[j];
                }
                dz = previous;
            }
            return g;
        }

        // z_0, ..., z_T
        private List<double[]> hiddenStates(List<double[]> sequence)
        {
            List<double[]> z = new List<double[]> { new double[hiddenSize] };
            foreach (double[] x in sequence)
            {
                double[] previous = z[z.Count - 1];
                double[] next = new double[hiddenSize];
                for (int j = 0; j < hiddenSize; j++)
                {
                    double sum = parameters[bz(j)];
                    for (int i = 0; i < inputSize; i++)
                    {
                        sum += parameters[wxz(j, i)] * x[i];
                    }
                    for (int i = 0; i < hiddenSize; i++)
                    {
                        sum += parameters[wzz(j, i)] * previous[i];
                    }
                    next[j] = Math.Tanh(sum);
                }
                z.Add(next);
            }
            return z;
        }

        private double[] output(double[] zT)
        {
            double[] y = new double[outputSize];
            for (int k = 0; k < outputSize; k++)
            {
                double sum = parameters[by(k)];
                for (int j = 0; j < hiddenSize; j++)
                {
                    sum += parameters[wzy(k, j)] * zT[j];
                }
                y[k] = 1.0 / (1.0 + Math.Exp(-sum));
            }
            return y;
        }

        private int wxz(int j, int i)
        {
            return j * inputSize + i;
        }

        private int wzz(int j, int i)
        {
            return hiddenSize * inputSize + j * hiddenSize + i;
        }

        private int bz(int j)
        {
            return hiddenSize * inputSize + hiddenSize * hiddenSize + j;
        }

        private int wzy(int k, int j)
        {
            return hiddenSize * inputSize + hiddenSize * hiddenSize + hiddenSize + k * hiddenSize + j;
        }

        private int by(int k)
        {
            return hiddenSize * inputSize + hiddenSize * hiddenSize + hiddenSize + outputSize * hiddenSize + k;
        }

        public override string ToString()
        {
            return "SimpleRNN(" + inputSize + ", " + hiddenSize + ", " + outputSize + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.6.<br>
     * <br>
     * A binary classifier of sequences by a {@link SimpleRNN} with one output
     * unit, trained by stochastic gradient descent on the cross-entropy; a
     * sequence is in the class if the output is greater than 0.5.
     *
     * @author Donato Meoli
     */
    public class SimpleRNNLearner
    {
        private readonly int hiddenSize;
        private readonly double learningRate;
        private readonly int epochs;
        private readonly Random random;
        private SimpleRNN network;
        private readonly List<double> losses = new List<double>();

        public SimpleRNNLearner(int hiddenSize, double learningRate = 0.1, int epochs = 300, Random random = null)
        {
            this.hiddenSize = hiddenSize;
            this.learningRate = learningRate;
            this.epochs = epochs;
            this.random = random ?? new Random(0);
        }

        /**
         * @param sequences
         *            the sequences, each a list of input vectors of the same
         *            size.
         * @param labels
         *            whether each sequence is in the class.
         */
        public void train(List<List<double[]>> sequences, List<bool> labels)
        {
            network = new SimpleRNN(sequences[0][0].Length, hiddenSize, 1, random);
            double[] w = network.getParameters();
            losses.Clear();
            int[] order = Enumerable.Range(0, sequences.Count).ToArray();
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
                foreach (int e in order)
                {
                    double[] g = network.gradient(sequences[e], new[] { labels[e] ? 1.0 : 0.0 }, out double loss);
                    total += loss;
                    for (int i = 0; i < w.Length; i++)
                    {
                        w[i] -= learningRate * g[i];
                    }
                }
                losses.Add(total);
            }
        }

        public bool predict(List<double[]> sequence)
        {
            return network.forward(sequence)[0] > 0.5;
        }

        public SimpleRNN getNetwork()
        {
            return network;
        }

        /**
         * @return the total loss of each epoch.
         */
        public List<double> getLosses()
        {
            return losses;
        }
    }
}
