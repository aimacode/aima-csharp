using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.numeric
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.6
     * (3rd Edition: Section 18.6).<br>
     * <br>
     * Linear regression h<sub>w</sub>(x) = w &middot; x, with the dummy input
     * x<sub>0</sub> = 1, learned by batch gradient descent on the squared
     * loss: at each epoch every weight moves by &alpha;
     * &Sigma;<sub>j</sub> (y<sub>j</sub> - h<sub>w</sub>(x<sub>j</sub>))
     * x<sub>j,i</sub> / N. The weights start at random
     * values in [-0.5, 0.5].
     *
     * @author Donato Meoli
     */
    public class LinearRegression
    {
        protected readonly double learningRate;
        protected readonly int epochs;
        protected readonly Random random;
        protected double[] w;

        public LinearRegression(double learningRate = 0.01, int epochs = 100, Random random = null)
        {
            this.learningRate = learningRate;
            this.epochs = epochs;
            this.random = random ?? new Random(0);
        }

        /**
         * Learns the weights from the inputs and their targets.
         */
        public virtual void train(List<double[]> X, List<double> y)
        {
            int n = X[0].Length + 1;
            w = new double[n];
            for (int i = 0; i < n; i++)
            {
                w[i] = random.NextDouble() - 0.5;
            }
            for (int epoch = 0; epoch < epochs; epoch++)
            {
                double[] gradient = new double[n];
                for (int j = 0; j < X.Count; j++)
                {
                    double[] x = withDummy(X[j]);
                    double h = hypothesis(x);
                    double factor = update(y[j], h);
                    for (int i = 0; i < n; i++)
                    {
                        gradient[i] += factor * x[i];
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    w[i] += learningRate * gradient[i] / X.Count;
                }
            }
        }

        /**
         * Learns the weights from a data set whose targets are numbers.
         */
        public void train(NumericDataSet ds)
        {
            List<double[]> X = new List<double[]>();
            List<double> y = new List<double>();
            for (int j = 0; j < ds.size(); j++)
            {
                X.Add(ds.getInput(j));
                y.Add(ds.getTargetValue(j));
            }
            train(X, y);
        }

        public virtual double predict(double[] x)
        {
            return hypothesis(withDummy(x));
        }

        public double[] getWeights()
        {
            return (double[])w.Clone();
        }

        // the factor of x in the update of the weights, the error
        protected virtual double update(double y, double h)
        {
            return y - h;
        }

        protected virtual double hypothesis(double[] x)
        {
            double sum = 0;
            for (int i = 0; i < w.Length; i++)
            {
                sum += w[i] * x[i];
            }
            return sum;
        }

        protected static double[] withDummy(double[] x)
        {
            double[] withOne = new double[x.Length + 1];
            withOne[0] = 1;
            Array.Copy(x, 0, withOne, 1, x.Length);
            return withOne;
        }

        public override string ToString()
        {
            return GetType().Name + "(" + (w == null ? "" : string.Join(", ", w)) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.6.5
     * (3rd Edition: Section 18.6.4).<br>
     * <br>
     * Logistic regression h<sub>w</sub>(x) = 1 / (1 + e<sup>-w &middot;
     * x</sup>), learned by batch gradient descent with the update
     * w<sub>i</sub> &larr; w<sub>i</sub> + &alpha; (y - h<sub>w</sub>(x))
     * h<sub>w</sub>(x) (1 - h<sub>w</sub>(x)) x<sub>i</sub>.
     *
     * @author Donato Meoli
     */
    public class LogisticRegression : LinearRegression
    {
        public LogisticRegression(double learningRate = 0.01, int epochs = 100, Random random = null)
            : base(learningRate, epochs, random)
        {

        }

        protected override double update(double y, double h)
        {
            return (y - h) * h * (1 - h);
        }

        protected override double hypothesis(double[] x)
        {
            return 1 / (1 + Math.Exp(-base.hypothesis(x)));
        }
    }
}
