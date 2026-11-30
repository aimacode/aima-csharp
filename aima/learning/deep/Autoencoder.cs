using aima.core.learning.neural;

namespace aima.core.learning.deep
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.7.1.
     * <br>
     * <br>
     * An autoencoder: a network of two parts, an encoder that maps an input x
     * to a representation z = f(x) of smaller size, and a decoder that maps z
     * back to an approximation of x; it is trained, without labels, to
     * reconstruct its inputs, so that z must keep what is most useful to tell
     * the inputs apart. Here the encoder is a dense layer of sigmoid units and
     * the decoder a dense layer of linear units, trained by an optimizer on the
     * squared error between the inputs and their reconstructions; with linear
     * units in both, it would learn the principal components of the data
     * (AutoencoderLearner of aima-python, which uses Keras).
     *
     * @author Donato Meoli
     */
    public class AutoencoderLearner
    {
        private readonly int encodingSize;
        private readonly Optimizer optimizer;
        private readonly Random random;
        private DenseLayer encoder;
        private DenseLayer decoder;
        private DenseNetwork net;
        private List<double> losses;

        public AutoencoderLearner(int encodingSize, Optimizer optimizer, Random random = null)
        {
            this.encodingSize = encodingSize;
            this.optimizer = optimizer;
            this.random = random ?? new Random(0);
        }

        /**
         * Trains the network to reconstruct each input.
         */
        public void train(List<double[]> inputs)
        {
            int inputSize = inputs[0].Length;
            encoder = new DenseLayer(inputSize, encodingSize, new Sigmoid(), random);
            decoder = new DenseLayer(encodingSize, inputSize, new Linear(), random);
            net = new DenseNetwork(new[] { encoder, decoder });
            losses = optimizer.train(net, inputs, inputs);
        }

        /** Returns the representation of the input. */
        public double[] encode(double[] x)
        {
            return (double[])encoder.forward(x).Clone();
        }

        /** Returns the input whose representation is z. */
        public double[] decode(double[] z)
        {
            return (double[])decoder.forward(z).Clone();
        }

        /** Returns the reconstruction of the input, decode(encode(x)). */
        public double[] predict(double[] x)
        {
            return (double[])net.forward(x).Clone();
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
            return "AutoencoderLearner(" + encodingSize + ")";
        }
    }
}
