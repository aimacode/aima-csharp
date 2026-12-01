using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.probability.programming
{
    /**
     * The random choices of the generative programs of chapter 15 (4th
     * Edition), each drawn from an explicit System.Random so that a run can
     * be repeated.
     *
     * @author Donato Meoli
     */
    public static class Distributions
    {
        /**
         * @return a sample of the uniform distribution on [low, high).
         */
        public static double uniformReal(double low, double high, Random rng)
        {
            return low + (high - low) * rng.NextDouble();
        }

        /**
         * @return true with probability p.
         */
        public static bool boolean(double p, Random rng)
        {
            return rng.NextDouble() < p;
        }

        /**
         * @return a sample of the normal distribution with the given mean and
         *         standard deviation (Box-Muller transform).
         */
        public static double normal(double mean, double stdDev, Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = rng.NextDouble();
            return mean + stdDev * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        /**
         * @return a sample of the Poisson distribution with mean lambda (by
         *         counting the arrivals of a Poisson process in a unit of time,
         *         which needs about lambda draws).
         */
        public static int poisson(double lambda, Random rng)
        {
            if (lambda <= 0)
            {
                return 0;
            }
            int k = 0;
            double t = 0;
            while (true)
            {
                t += exponential(lambda, rng);
                if (t > 1.0)
                {
                    return k;
                }
                k++;
            }
        }

        /**
         * @return a sample of the exponential distribution with the given rate.
         */
        public static double exponential(double rate, Random rng)
        {
            return -Math.Log(1.0 - rng.NextDouble()) / rate;
        }

        /**
         * @return a sample of the Laplace distribution with location mu and
         *         scale b.
         */
        public static double laplace(double mu, double b, Random rng)
        {
            double u = rng.NextDouble() - 0.5;
            return mu - b * Math.Sign(u) * Math.Log(1.0 - 2.0 * Math.Abs(u));
        }

        /**
         * The order-of-magnitude distribution OM(a, b) of Section 15.2: a
         * discrete log-normal whose values are about 10<sup>a</sup>, give or
         * take b orders of magnitude.
         */
        public static int om(double a, double b, Random rng)
        {
            return (int)Math.Round(Math.Pow(10, normal(a, b, rng)));
        }

        /**
         * @return an element of the list chosen uniformly.
         */
        public static T uniformChoice<T>(IList<T> values, Random rng)
        {
            return values[rng.Next(values.Count)];
        }

        /**
         * @return a value drawn from the categorical distribution, whose keys
         *         are visited in their sorted order so that the draw does not
         *         depend on the order of the dictionary.
         */
        public static T categorical<T>(Dictionary<T, double> probs, Random rng)
        {
            List<T> keys = probs.Keys.OrderBy(k => k).ToList();
            double total = 0;
            foreach (T k in keys)
            {
                total += probs.GetValueOrDefault(k);
            }
            double choice = rng.NextDouble() * total;
            double cumulative = 0;
            foreach (T k in keys)
            {
                cumulative += probs.GetValueOrDefault(k);
                if (choice < cumulative)
                {
                    return k;
                }
            }
            return keys[keys.Count - 1];
        }

        /**
         * @return a sample of the multivariate normal distribution with the
         *         given mean and covariance matrix (by the Cholesky
         *         factorization of the covariance).
         */
        public static double[] multivariateNormal(double[] mean, double[,] covariance, Random rng)
        {
            int n = mean.Length;
            double[,] L = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j <= i; j++)
                {
                    double sum = covariance[i, j];
                    for (int k = 0; k < j; k++)
                    {
                        sum -= L[i, k] * L[j, k];
                    }
                    if (i == j)
                    {
                        L[i, i] = Math.Sqrt(Math.Max(sum, 0.0));
                    }
                    else
                    {
                        L[i, j] = L[j, j] > 0 ? sum / L[j, j] : 0.0;
                    }
                }
            }
            double[] z = new double[n];
            for (int i = 0; i < n; i++)
            {
                z[i] = normal(0, 1, rng);
            }
            double[] x = new double[n];
            for (int i = 0; i < n; i++)
            {
                x[i] = mean[i];
                for (int k = 0; k <= i; k++)
                {
                    x[i] += L[i, k] * z[k];
                }
            }
            return x;
        }

        /**
         * @return the product of the matrix and the vector.
         */
        public static double[] times(double[,] m, double[] v)
        {
            double[] r = new double[m.GetLength(0)];
            for (int i = 0; i < r.Length; i++)
            {
                for (int j = 0; j < v.Length; j++)
                {
                    r[i] += m[i, j] * v[j];
                }
            }
            return r;
        }
    }
}
