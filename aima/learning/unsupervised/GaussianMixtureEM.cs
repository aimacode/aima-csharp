using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.util;

namespace aima.core.learning.unsupervised
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.3.1
     * (3rd Edition: Section 20.3.1).<br>
     * <br>
     * Unsupervised clustering with the expectation-maximization algorithm,
     * fitting a mixture of k Gaussians to a set of points. Each iteration
     * computes, in the E-step, the responsibilities p<sub>ij</sub> = P(C = i
     * | x<sub>j</sub>) &prop; P(x<sub>j</sub> | C = i) P(C = i), and in the
     * M-step the weight, mean and covariance of each component as the
     * statistics of the data weighted by them; it stops when
     * the log likelihood of the data improves by less than epsilon. The
     * components start with equal weights, the covariance of the whole data
     * and the means at k data points chosen far apart (the first at random,
     * each next one the point farthest from those chosen); a small multiple of
     * the identity is added to the covariances to avoid the degenerate
     * maximum of zero variance.
     *
     * @author Donato Meoli
     */
    public class GaussianMixtureEM
    {
        private readonly int k;
        private readonly double epsilon;
        private readonly int maxIterations;
        private readonly Random random;

        private double[] weights;
        private double[][] means;
        private Matrix[] covariances;
        private double[][] responsibilities;
        private double logLikelihood;

        public GaussianMixtureEM(int k, double epsilon = 1e-4, int maxIterations = 100, Random random = null)
        {
            this.k = k;
            this.epsilon = epsilon;
            this.maxIterations = maxIterations;
            this.random = random ?? new Random(0);
        }

        public void fit(List<double[]> X)
        {
            int n = X.Count;
            int d = X[0].Length;
            weights = Enumerable.Repeat(1.0 / k, k).ToArray();
            means = initialMeans(X);
            // regularized as the covariances of the M-step, so that a feature
            // constant in the data does not make it singular
            Matrix all = covariance(X, Enumerable.Repeat(1.0, n).ToArray(), mean(X), n - 1)
                .plus(Matrix.identity(d, d).times(1e-6));
            covariances = Enumerable.Range(0, k).Select(i => all.copy()).ToArray();
            responsibilities = new double[n][];
            double previous = double.NegativeInfinity;
            if (maxIterations <= 0)
            {
                // no iteration: the responsibilities of the initial parameters
                expectation(X);
            }
            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                expectation(X);
                // M-step
                for (int i = 0; i < k; i++)
                {
                    double[] r = responsibilities.Select(row => row[i]).ToArray();
                    double count = r.Sum();
                    weights[i] = count / n;
                    double[] m = new double[d];
                    for (int j = 0; j < n; j++)
                    {
                        for (int f = 0; f < d; f++)
                        {
                            m[f] += r[j] * X[j][f];
                        }
                    }
                    means[i] = m.Select(v => v / count).ToArray();
                    covariances[i] = covariance(X, r, means[i], count).plus(Matrix.identity(d, d).times(1e-6));
                }
                if (Math.Abs(logLikelihood - previous) < epsilon)
                {
                    break;
                }
                previous = logLikelihood;
            }
        }

        // E-step: the responsibilities and the log likelihood of the data
        private void expectation(List<double[]> X)
        {
            logLikelihood = 0;
            for (int j = 0; j < X.Count; j++)
            {
                responsibilities[j] = new double[k];
                double sum = 0;
                for (int i = 0; i < k; i++)
                {
                    responsibilities[j][i] = weights[i] * density(X[j], means[i], covariances[i]);
                    sum += responsibilities[j][i];
                }
                for (int i = 0; i < k; i++)
                {
                    responsibilities[j][i] /= sum;
                }
                logLikelihood += Math.Log(sum);
            }
        }

        public double[] getWeights()
        {
            checkFitted();
            return (double[])weights.Clone();
        }

        public double[][] getMeans()
        {
            checkFitted();
            return means.Select(m => (double[])m.Clone()).ToArray();
        }

        public Matrix[] getCovariances()
        {
            checkFitted();
            return covariances.Select(c => c.copy()).ToArray();
        }

        /**
         * @return for each point, P(C = i | x) for each component i, at the
         *         last E-step (with no iteration, those of the initial
         *         parameters).
         */
        public double[][] getResponsibilities()
        {
            checkFitted();
            return responsibilities.Select(r => (double[])r.Clone()).ToArray();
        }

        // the parameters exist only once fit has run
        private void checkFitted()
        {
            if (responsibilities == null)
            {
                throw new InvalidOperationException("call fit first");
            }
        }

        /**
         * @return the log likelihood of the data at the last E-step.
         */
        public double getLogLikelihood()
        {
            return logLikelihood;
        }

        /**
         * @return the density of N(mean, cov) at x.
         */
        public static double density(double[] x, double[] mean, Matrix cov)
        {
            int d = x.Length;
            Matrix diff = new Matrix(x.Select((v, f) => new double[] { v - mean[f] }).ToArray());
            double q = diff.transpose().times(cov.inverse()).times(diff).get(0, 0);
            return Math.Exp(-0.5 * q) / Math.Sqrt(Math.Pow(2 * Math.PI, d) * cov.det());
        }

        private double[][] initialMeans(List<double[]> X)
        {
            List<double[]> chosen = new List<double[]> { X[random.Next(X.Count)] };
            while (chosen.Count < k)
            {
                double[] farthest = X.OrderByDescending(x => chosen.Min(c => squaredDistance(x, c))).First();
                chosen.Add(farthest);
            }
            return chosen.Select(c => (double[])c.Clone()).ToArray();
        }

        private static double squaredDistance(double[] a, double[] b)
        {
            double s = 0;
            for (int i = 0; i < a.Length; i++)
            {
                s += (a[i] - b[i]) * (a[i] - b[i]);
            }
            return s;
        }

        private static double[] mean(List<double[]> X)
        {
            int d = X[0].Length;
            return Enumerable.Range(0, d).Select(f => X.Average(x => x[f])).ToArray();
        }

        // the sum of the outer products of the deviations of the points from
        // m, weighted by r and divided by the divisor (n - 1 with all the
        // weights 1 for the sample covariance)
        private static Matrix covariance(List<double[]> X, double[] r, double[] m, double divisor)
        {
            int d = X[0].Length;
            Matrix c = new Matrix(d, d);
            for (int a = 0; a < d; a++)
            {
                for (int b = 0; b < d; b++)
                {
                    double s = 0;
                    for (int j = 0; j < X.Count; j++)
                    {
                        s += r[j] * (X[j][a] - m[a]) * (X[j][b] - m[b]);
                    }
                    c.set(a, b, s / divisor);
                }
            }
            return c;
        }

        public override string ToString()
        {
            return "GaussianMixtureEM(k = " + k + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.3.2
     * (3rd Edition: Section 20.3.2).<br>
     * <br>
     * Expectation-maximization for a Bayesian network with a hidden variable:
     * a naive Bayes model whose k-valued class is not observed, as the bags
     * of candy of the book, whose binary features (flavor, wrapper, hole) are
     * independent given the bag. The E-step computes P(class = i |
     * x<sub>j</sub>) &prop; P(class = i) &Pi;<sub>f</sub> P(x<sub>jf</sub> |
     * class = i), the M-step the priors and the probabilities
     * &theta;<sub>if</sub> = P(x<sub>f</sub> = 1 | class = i) as expected
     * counts. The probabilities start at random values in
     * [0.25, 0.75], as a symmetric start is a fixed point of EM.
     *
     * @author Donato Meoli
     */
    public class NaiveBayesEM
    {
        private readonly int k;
        private readonly double epsilon;
        private readonly int maxIterations;
        private readonly Random random;

        private double[] weights;
        private double[][] theta;
        private double[][] responsibilities;

        public NaiveBayesEM(int k, double epsilon = 1e-4, int maxIterations = 100, Random random = null)
        {
            this.k = k;
            this.epsilon = epsilon;
            this.maxIterations = maxIterations;
            this.random = random ?? new Random(0);
        }

        public void fit(List<bool[]> X)
        {
            int d = X[0].Length;
            double[][] start = new double[k][];
            for (int i = 0; i < k; i++)
            {
                start[i] = new double[d];
                for (int f = 0; f < d; f++)
                {
                    start[i][f] = 0.25 + 0.5 * random.NextDouble();
                }
            }
            fit(X, Enumerable.Repeat(1.0 / k, k).ToArray(), start);
        }

        /**
         * EM from the specified priors of the classes and probabilities
         * P(feature f = 1 | class i), one row for each class.
         */
        public void fit(List<bool[]> X, double[] startWeights, double[][] startProbabilities)
        {
            int n = X.Count;
            int d = X[0].Length;
            weights = (double[])startWeights.Clone();
            theta = startProbabilities.Select(t => (double[])t.Clone()).ToArray();
            responsibilities = new double[n][];
            double previous = double.NegativeInfinity;
            if (maxIterations <= 0)
            {
                // no iteration: the responsibilities of the initial parameters
                expectation(X);
            }
            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                double logLikelihood = expectation(X);
                for (int i = 0; i < k; i++)
                {
                    double count = 0;
                    double[] ones = new double[d];
                    for (int j = 0; j < n; j++)
                    {
                        count += responsibilities[j][i];
                        for (int f = 0; f < d; f++)
                        {
                            if (X[j][f])
                            {
                                ones[f] += responsibilities[j][i];
                            }
                        }
                    }
                    weights[i] = count / n;
                    for (int f = 0; f < d; f++)
                    {
                        // inside (0, 1), to avoid 0/0 in the next E-step
                        theta[i][f] = Math.Min(1 - 1e-9, Math.Max(1e-9, ones[f] / count));
                    }
                }
                if (Math.Abs(logLikelihood - previous) < epsilon)
                {
                    break;
                }
                previous = logLikelihood;
            }
        }

        public double[] getWeights()
        {
            checkFitted();
            return (double[])weights.Clone();
        }

        /**
         * @return the matrix of P(feature f = 1 | class i), one row for each
         *         class.
         */
        public double[][] getProbabilities()
        {
            checkFitted();
            return theta.Select(t => (double[])t.Clone()).ToArray();
        }

        /**
         * @return for each example, P(C = i | x) for each class i, at the
         *         last E-step (with no iteration, those of the initial
         *         parameters).
         */
        public double[][] getResponsibilities()
        {
            checkFitted();
            return responsibilities.Select(r => (double[])r.Clone()).ToArray();
        }

        // the parameters exist only once fit has run
        private void checkFitted()
        {
            if (responsibilities == null)
            {
                throw new InvalidOperationException("call fit first");
            }
        }

        // E-step: the responsibilities, and the log likelihood of the data
        private double expectation(List<bool[]> X)
        {
            int d = X[0].Length;
            double logLikelihood = 0;
            for (int j = 0; j < X.Count; j++)
            {
                responsibilities[j] = new double[k];
                double sum = 0;
                for (int i = 0; i < k; i++)
                {
                    double p = weights[i];
                    for (int f = 0; f < d; f++)
                    {
                        p *= X[j][f] ? theta[i][f] : 1 - theta[i][f];
                    }
                    responsibilities[j][i] = p;
                    sum += p;
                }
                for (int i = 0; i < k; i++)
                {
                    responsibilities[j][i] /= sum;
                }
                logLikelihood += Math.Log(sum);
            }
            return logLikelihood;
        }

        public override string ToString()
        {
            return "NaiveBayesEM(k = " + k + ")";
        }
    }
}
