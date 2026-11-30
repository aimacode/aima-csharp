using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.numeric
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.2.4
     * (3rd Edition: Section 20.2.4).<br>
     * <br>
     * The naive Bayes model with continuous attributes, each a Gaussian given
     * the class whose mean and standard deviation (the sample one) are those
     * of the training examples of the class: the class predicted is
     * argmax<sub>c</sub> P(c) &Pi;<sub>i</sub> N(x<sub>i</sub>;
     * &mu;<sub>c,i</sub>, &sigma;<sub>c,i</sub>), with P(c) the frequency of
     * the class.
     *
     * @author Donato Meoli
     */
    public class GaussianNaiveBayesLearner : NumericLearner
    {
        private List<string> classes;
        private double[] priors;
        private double[][] means;
        private double[][] deviations;

        public void train(NumericDataSet ds)
        {
            classes = ds.getClasses();
            int d = ds.inputSize();
            priors = new double[classes.Count];
            means = new double[classes.Count][];
            deviations = new double[classes.Count][];
            for (int c = 0; c < classes.Count; c++)
            {
                List<double[]> xs = Enumerable.Range(0, ds.size()).Where(j => ds.getTarget(j) == classes[c])
                    .Select(j => ds.getInput(j)).ToList();
                priors[c] = (double)xs.Count / ds.size();
                means[c] = new double[d];
                deviations[c] = new double[d];
                for (int i = 0; i < d; i++)
                {
                    double mean = xs.Average(x => x[i]);
                    double sq = xs.Sum(x => (x[i] - mean) * (x[i] - mean));
                    means[c][i] = mean;
                    deviations[c][i] = Math.Sqrt(sq / (xs.Count - 1));
                }
            }
        }

        public double getMean(string c, int attribute)
        {
            return means[classes.IndexOf(c)][attribute];
        }

        public double getDeviation(string c, int attribute)
        {
            return deviations[classes.IndexOf(c)][attribute];
        }

        public string predict(double[] x)
        {
            int best = 0;
            double bestP = double.NegativeInfinity;
            for (int c = 0; c < classes.Count; c++)
            {
                double p = priors[c];
                for (int i = 0; i < x.Length; i++)
                {
                    p *= gaussian(means[c][i], deviations[c][i], x[i]);
                }
                if (p > bestP)
                {
                    best = c;
                    bestP = p;
                }
            }
            return classes[best];
        }

        /**
         * @return the density of N(mean, deviation<sup>2</sup>) at x.
         */
        public static double gaussian(double mean, double deviation, double x)
        {
            double z = (x - mean) / deviation;
            return 1 / (Math.Sqrt(2 * Math.PI) * deviation) * Math.Exp(-0.5 * z * z);
        }

        public override string ToString()
        {
            return "GaussianNaiveBayesLearner(" + (classes == null ? "" : string.Join(", ", classes)) + ")";
        }
    }
}
