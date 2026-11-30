using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.numeric
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.5
     * (3rd Edition: Section 18.9).<br>
     * <br>
     * The kernels of support vector machines: the linear one x &middot; z, the
     * polynomial (x &middot; z + coef)<sup>degree</sup> and the Gaussian
     * radial basis function e<sup>-&gamma; |x -
     * z|<sup>2</sup></sup>.
     *
     * @author Donato Meoli
     */
    public static class Kernels
    {
        public static double linear(double[] x, double[] z)
        {
            double s = 0;
            for (int i = 0; i < x.Length; i++)
            {
                s += x[i] * z[i];
            }
            return s;
        }

        public static Func<double[], double[], double> polynomial(int degree = 2, double coef = 1)
        {
            return (x, z) => Math.Pow(linear(x, z) + coef, degree);
        }

        public static Func<double[], double[], double> rbf(double gamma = 1)
        {
            return (x, z) =>
            {
                double s = 0;
                for (int i = 0; i < x.Length; i++)
                {
                    s += (x[i] - z[i]) * (x[i] - z[i]);
                }
                return Math.Exp(-gamma * s);
            };
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.5
     * (3rd Edition: Section 18.9).<br>
     * <br>
     * The quadratic program of the dual of support vector machines, min
     * &frac12; &alpha;<sup>T</sup> Q &alpha; + p<sup>T</sup> &alpha; s.t.
     * y<sup>T</sup> &alpha; = 0 and 0 &le; &alpha; &le; C with y in {+1,
     * -1}, solved by sequential minimal optimization (SMO): at each step the
     * pair of variables that most violates the optimality conditions is
     * optimized analytically, with the gradient kept up to date, as in LIBSVM;
     * aima-python solves it with the QP solver of cvxopt instead.
     *
     * @author Donato Meoli
     */
    public static class SMO
    {
        /**
         * @param rho
         *            on return, the offset of the decision function, which is
         *            &Sigma; coefficients K - rho.
         * @return the optimal &alpha;.
         */
        public static double[] solve(Func<int, int, double> Q, double[] p, double[] y, double C, out double rho,
            double eps = 1e-3, int maxIterations = 100000)
        {
            int n = p.Length;
            double[] a = new double[n];
            double[] G = (double[])p.Clone();
            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                double gMax = double.NegativeInfinity;
                int i = -1;
                double gMax2 = double.NegativeInfinity;
                int j = -1;
                for (int t = 0; t < n; t++)
                {
                    if (y[t] > 0)
                    {
                        if (a[t] < C && -G[t] >= gMax)
                        {
                            gMax = -G[t];
                            i = t;
                        }
                        if (a[t] > 0 && G[t] >= gMax2)
                        {
                            gMax2 = G[t];
                            j = t;
                        }
                    }
                    else
                    {
                        if (a[t] > 0 && G[t] >= gMax)
                        {
                            gMax = G[t];
                            i = t;
                        }
                        if (a[t] < C && -G[t] >= gMax2)
                        {
                            gMax2 = -G[t];
                            j = t;
                        }
                    }
                }
                if (i < 0 || j < 0 || gMax + gMax2 < eps)
                {
                    break;
                }
                double oldI = a[i];
                double oldJ = a[j];
                if (y[i] != y[j])
                {
                    double quad = positive(Q(i, i) + Q(j, j) + 2 * Q(i, j));
                    double delta = (-G[i] - G[j]) / quad;
                    double diff = a[i] - a[j];
                    a[i] += delta;
                    a[j] += delta;
                    if (diff > 0)
                    {
                        if (a[j] < 0)
                        {
                            a[j] = 0;
                            a[i] = diff;
                        }
                        if (a[i] > C)
                        {
                            a[i] = C;
                            a[j] = C - diff;
                        }
                    }
                    else
                    {
                        if (a[i] < 0)
                        {
                            a[i] = 0;
                            a[j] = -diff;
                        }
                        if (a[j] > C)
                        {
                            a[j] = C;
                            a[i] = C + diff;
                        }
                    }
                }
                else
                {
                    double quad = positive(Q(i, i) + Q(j, j) - 2 * Q(i, j));
                    double delta = (G[i] - G[j]) / quad;
                    double sum = a[i] + a[j];
                    a[i] -= delta;
                    a[j] += delta;
                    if (sum > C)
                    {
                        if (a[i] > C)
                        {
                            a[i] = C;
                            a[j] = sum - C;
                        }
                        if (a[j] > C)
                        {
                            a[j] = C;
                            a[i] = sum - C;
                        }
                    }
                    else
                    {
                        if (a[j] < 0)
                        {
                            a[j] = 0;
                            a[i] = sum;
                        }
                        if (a[i] < 0)
                        {
                            a[i] = 0;
                            a[j] = sum;
                        }
                    }
                }
                double di = a[i] - oldI;
                double dj = a[j] - oldJ;
                for (int k = 0; k < n; k++)
                {
                    G[k] += Q(i, k) * di + Q(j, k) * dj;
                }
            }
            // the offset from the free variables, or the middle of the bounds
            double ub = double.PositiveInfinity;
            double lb = double.NegativeInfinity;
            int free = 0;
            double sumFree = 0;
            for (int t = 0; t < n; t++)
            {
                double yG = y[t] * G[t];
                if (a[t] >= C)
                {
                    if (y[t] < 0)
                    {
                        ub = Math.Min(ub, yG);
                    }
                    else
                    {
                        lb = Math.Max(lb, yG);
                    }
                }
                else if (a[t] <= 0)
                {
                    if (y[t] > 0)
                    {
                        ub = Math.Min(ub, yG);
                    }
                    else
                    {
                        lb = Math.Max(lb, yG);
                    }
                }
                else
                {
                    free++;
                    sumFree += yG;
                }
            }
            rho = free > 0 ? sumFree / free : (ub + lb) / 2;
            return a;
        }

        private static double positive(double quad)
        {
            return quad > 0 ? quad : 1e-12;
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.5
     * (3rd Edition: Section 18.9).<br>
     * <br>
     * A support vector classifier with soft margin C, trained in the dual
     * form: maximize &Sigma; &alpha;<sub>j</sub> - &frac12;
     * &Sigma;<sub>j,k</sub> &alpha;<sub>j</sub> &alpha;<sub>k</sub>
     * y<sub>j</sub> y<sub>k</sub> K(x<sub>j</sub>, x<sub>k</sub>) with
     * &Sigma; &alpha;<sub>j</sub> y<sub>j</sub> = 0 and 0 &le;
     * &alpha;<sub>j</sub> &le; C; the score of x is
     * &Sigma; &alpha;<sub>j</sub> y<sub>j</sub> K(x<sub>j</sub>, x) + b,
     * and the class its sign. The labels are +1 and -1.
     *
     * @author Donato Meoli
     */
    public class SVC
    {
        private readonly Func<double[], double[], double> kernel;
        private readonly double C;
        private List<double[]> supportVectors = new List<double[]>();
        private List<double> coefficients = new List<double>();
        private double b;

        public SVC(Func<double[], double[], double> kernel = null, double C = 1.0)
        {
            this.kernel = kernel ?? new Func<double[], double[], double>(Kernels.linear);
            this.C = C;
        }

        public SVC fit(List<double[]> X, List<double> y)
        {
            int m = X.Count;
            double[,] K = gram(X, kernel);
            double[] alphas = SMO.solve((i, j) => y[i] * y[j] * K[i, j], Enumerable.Repeat(-1.0, m).ToArray(),
                y.ToArray(), C, out double rho);
            supportVectors = new List<double[]>();
            coefficients = new List<double>();
            for (int j = 0; j < m; j++)
            {
                if (alphas[j] > 1e-8)
                {
                    supportVectors.Add(X[j]);
                    coefficients.Add(alphas[j] * y[j]);
                }
            }
            b = -rho;
            return this;
        }

        public double predictScore(double[] x)
        {
            double s = b;
            for (int j = 0; j < supportVectors.Count; j++)
            {
                s += coefficients[j] * kernel(supportVectors[j], x);
            }
            return s;
        }

        public double predict(double[] x)
        {
            return Math.Sign(predictScore(x));
        }

        public List<double[]> getSupportVectors()
        {
            return new List<double[]>(supportVectors);
        }

        public double getIntercept()
        {
            return b;
        }

        public SVC copy()
        {
            return new SVC(kernel, C);
        }

        public static double[,] gram(List<double[]> X, Func<double[], double[], double> kernel)
        {
            double[,] K = new double[X.Count, X.Count];
            for (int i = 0; i < X.Count; i++)
            {
                for (int j = 0; j <= i; j++)
                {
                    K[i, j] = K[j, i] = kernel(X[i], X[j]);
                }
            }
            return K;
        }

        public override string ToString()
        {
            return "SVC(C = " + C + ", " + supportVectors.Count + " support vectors)";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.5.
     * <br>
     * <br>
     * Support vector regression with the &epsilon;-insensitive loss: the
     * flattest function within &epsilon; of the targets, with the deviations
     * beyond penalized by C, from the dual in the variables &alpha; and
     * &alpha;*; the prediction is &Sigma; (&alpha;<sub>j</sub> -
     * &alpha;*<sub>j</sub>) K(x<sub>j</sub>, x) + b.
     *
     * @author Donato Meoli
     */
    public class SVR
    {
        private readonly Func<double[], double[], double> kernel;
        private readonly double C;
        private readonly double epsilon;
        private List<double[]> supportVectors = new List<double[]>();
        private List<double> coefficients = new List<double>();
        private double b;

        public SVR(Func<double[], double[], double> kernel = null, double C = 1.0, double epsilon = 0.1)
        {
            this.kernel = kernel ?? new Func<double[], double[], double>(Kernels.linear);
            this.C = C;
            this.epsilon = epsilon;
        }

        public SVR fit(List<double[]> X, List<double> y)
        {
            int m = X.Count;
            double[,] K = SVC.gram(X, kernel);
            double[] signs = new double[2 * m];
            double[] p = new double[2 * m];
            for (int j = 0; j < m; j++)
            {
                signs[j] = 1;
                signs[j + m] = -1;
                p[j] = epsilon - y[j];
                p[j + m] = epsilon + y[j];
            }
            double[] alphas = SMO.solve((i, j) => signs[i] * signs[j] * K[i % m, j % m], p, signs, C, out double rho);
            supportVectors = new List<double[]>();
            coefficients = new List<double>();
            for (int j = 0; j < m; j++)
            {
                double coef = alphas[j] - alphas[j + m];
                if (Math.Abs(coef) > 1e-8)
                {
                    supportVectors.Add(X[j]);
                    coefficients.Add(coef);
                }
            }
            b = -rho;
            return this;
        }

        public double predict(double[] x)
        {
            double s = b;
            for (int j = 0; j < supportVectors.Count; j++)
            {
                s += coefficients[j] * kernel(supportVectors[j], x);
            }
            return s;
        }

        public double getIntercept()
        {
            return b;
        }

        public override string ToString()
        {
            return "SVR(C = " + C + ", epsilon = " + epsilon + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.5
     * (3rd Edition: Section 18.9).<br>
     * <br>
     * Turns the binary support vector classifier into a classifier of many
     * classes, one-vs-rest (a classifier for each class against the others,
     * the class of largest score winning) or one-vs-one (a classifier for
     * each pair of classes, the class with most votes winning).
     *
     * @author Donato Meoli
     */
    public class MultiClassLearner : NumericLearner
    {
        private readonly SVC prototype;
        private readonly bool oneVsRest;
        private List<string> classes;
        private readonly List<SVC> classifiers = new List<SVC>();

        public MultiClassLearner(SVC prototype, bool oneVsRest = true)
        {
            this.prototype = prototype;
            this.oneVsRest = oneVsRest;
        }

        public void train(NumericDataSet ds)
        {
            classes = ds.getClasses();
            classifiers.Clear();
            List<double[]> X = Enumerable.Range(0, ds.size()).Select(j => ds.getInput(j)).ToList();
            if (oneVsRest)
            {
                foreach (string c in classes)
                {
                    List<double> y = Enumerable.Range(0, ds.size()).Select(j => ds.getTarget(j) == c ? 1.0 : -1.0).ToList();
                    classifiers.Add(prototype.copy().fit(X, y));
                }
            }
            else
            {
                for (int i = 0; i < classes.Count; i++)
                {
                    for (int k = i + 1; k < classes.Count; k++)
                    {
                        List<int> idx = Enumerable.Range(0, ds.size())
                            .Where(j => ds.getTarget(j) == classes[i] || ds.getTarget(j) == classes[k]).ToList();
                        List<double> y = idx.Select(j => ds.getTarget(j) == classes[k] ? 1.0 : -1.0).ToList();
                        classifiers.Add(prototype.copy().fit(idx.Select(j => X[j]).ToList(), y));
                    }
                }
            }
        }

        public string predict(double[] x)
        {
            double[] score = new double[classes.Count];
            if (oneVsRest)
            {
                for (int c = 0; c < classes.Count; c++)
                {
                    score[c] = classifiers[c].predictScore(x);
                }
            }
            else
            {
                int id = 0;
                for (int i = 0; i < classes.Count; i++)
                {
                    for (int k = i + 1; k < classes.Count; k++)
                    {
                        double r = classifiers[id++].predictScore(x);
                        if (r < 0)
                        {
                            score[i]++;
                        }
                        else if (r > 0)
                        {
                            score[k]++;
                        }
                    }
                }
            }
            int best = 0;
            for (int c = 1; c < classes.Count; c++)
            {
                if (score[c] > score[best])
                {
                    best = c;
                }
            }
            return classes[best];
        }

        public override string ToString()
        {
            return "MultiClassLearner(" + (oneVsRest ? "ovr" : "ovo") + ")";
        }
    }
}
