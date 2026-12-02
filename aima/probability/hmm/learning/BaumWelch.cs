using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.hmm.impl;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.hmm.learning
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.3.3
     * (3rd Edition: Section 20.3.3).<br>
     * <br>
     * The Baum-Welch algorithm, the instance of expectation-maximization that
     * learns the parameters of a hidden Markov model (transition model,
     * sensor model and prior) from a sequence of observations, starting from
     * an initial guess. The E-step runs a scaled forward-backward pass to
     * compute the smoothed marginals &gamma;<sub>t</sub>(i) = P(X<sub>t</sub>
     * = i | e<sub>1:T</sub>) and &xi;<sub>t</sub>(i, j) = P(X<sub>t</sub> =
     * i, X<sub>t+1</sub> = j | e<sub>1:T</sub>); the M-step re-estimates each
     * parameter as a normalized expected count:<br>
     * prior<sub>i</sub> = &gamma;<sub>1</sub>(i), T<sub>ij</sub> =
     * &Sigma;<sub>t</sub> &xi;<sub>t</sub>(i, j) / &Sigma;<sub>t&lt;T</sub>
     * &gamma;<sub>t</sub>(i), P(o | i) = &Sigma;<sub>t: e<sub>t</sub> =
     * o</sub> &gamma;<sub>t</sub>(i) / &Sigma;<sub>t</sub>
     * &gamma;<sub>t</sub>(i).<br>
     * As in aima-python, the prior here is the distribution of the state of
     * the first observation.
     *
     * @author Donato Meoli
     */
    public class BaumWelch
    {
        /**
         * @param hmm
         *            the initial guess, whose sensor model gives the possible
         *            observations.
         * @param ev
         *            the observations e<sub>1</sub>, ..., e<sub>T</sub>.
         * @param iterations
         *            the number of iterations of EM.
         * @return the hidden Markov model with the learned parameters. As
         *         in aima-python, a parameter without expected counts keeps
         *         its value: without observations the model is returned
         *         unchanged, and with a single observation there is no
         *         transition to count, so that only the prior and the sensor
         *         model are learned.
         */
        public static HiddenMarkovModel learn(HiddenMarkovModel hmm, List<List<AssignmentProposition>> ev, int iterations)
        {
            int n = hmm.getTransitionModel().getRowDimension();
            int T = ev.Count;
            if (T == 0)
            {
                iterations = 0;
            }
            List<object> keys = hmm.getSensorModel().Keys.ToList();
            object[] obs = ev.Select(e => e[0].getValue()).ToArray();
            double[,] A = new double[n, n];
            double[] prior = new double[n];
            Dictionary<object, double[]> sensor = new Dictionary<object, double[]>();
            for (int i = 0; i < n; i++)
            {
                prior[i] = hmm.getPrior().get(i, 0);
                for (int j = 0; j < n; j++)
                {
                    A[i, j] = hmm.getTransitionModel().get(i, j);
                }
            }
            foreach (object key in keys)
            {
                Matrix O = hmm.getSensorModel().GetValueOrDefault(key);
                sensor[key] = Enumerable.Range(0, n).Select(i => O.get(i, i)).ToArray();
            }
            for (int iteration = 0; iteration < iterations; iteration++)
            {
                double[][] B = obs.Select(o => sensor.GetValueOrDefault(o)).ToArray();
                // E-step: scaled forward and backward messages
                double[][] alpha = new double[T][];
                double[] c = new double[T];
                alpha[0] = new double[n];
                for (int i = 0; i < n; i++)
                {
                    alpha[0][i] = prior[i] * B[0][i];
                }
                c[0] = scale(alpha[0]);
                for (int t = 1; t < T; t++)
                {
                    alpha[t] = new double[n];
                    for (int j = 0; j < n; j++)
                    {
                        double s = 0;
                        for (int i = 0; i < n; i++)
                        {
                            s += alpha[t - 1][i] * A[i, j];
                        }
                        alpha[t][j] = B[t][j] * s;
                    }
                    c[t] = scale(alpha[t]);
                }
                double[][] beta = new double[T][];
                beta[T - 1] = Enumerable.Repeat(1.0, n).ToArray();
                for (int t = T - 2; t >= 0; t--)
                {
                    beta[t] = new double[n];
                    for (int i = 0; i < n; i++)
                    {
                        double s = 0;
                        for (int j = 0; j < n; j++)
                        {
                            s += A[i, j] * B[t + 1][j] * beta[t + 1][j];
                        }
                        beta[t][i] = s / c[t + 1];
                    }
                }
                double[][] gamma = new double[T][];
                for (int t = 0; t < T; t++)
                {
                    gamma[t] = new double[n];
                    for (int i = 0; i < n; i++)
                    {
                        gamma[t][i] = alpha[t][i] * beta[t][i];
                    }
                    scale(gamma[t]);
                }
                double[,] xiSum = new double[n, n];
                for (int t = 0; t < T - 1; t++)
                {
                    double[,] xi = new double[n, n];
                    double total = 0;
                    for (int i = 0; i < n; i++)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            xi[i, j] = alpha[t][i] * A[i, j] * B[t + 1][j] * beta[t + 1][j];
                            total += xi[i, j];
                        }
                    }
                    for (int i = 0; i < n; i++)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            xiSum[i, j] += xi[i, j] / total;
                        }
                    }
                }
                // M-step: the parameters from the expected counts
                prior = (double[])gamma[0].Clone();
                for (int i = 0; i < n; i++)
                {
                    double fromI = 0;
                    double inI = 0;
                    for (int t = 0; t < T; t++)
                    {
                        if (t < T - 1)
                        {
                            fromI += gamma[t][i];
                        }
                        inI += gamma[t][i];
                    }
                    // with a single observation there is no transition to count
                    if (T > 1)
                    {
                        for (int j = 0; j < n; j++)
                        {
                            A[i, j] = xiSum[i, j] / fromI;
                        }
                    }
                    foreach (object key in keys)
                    {
                        double s = 0;
                        for (int t = 0; t < T; t++)
                        {
                            if (obs[t].Equals(key))
                            {
                                s += gamma[t][i];
                            }
                        }
                        sensor.GetValueOrDefault(key)[i] = s / inI;
                    }
                }
            }
            double[][] rows = new double[n][];
            for (int i = 0; i < n; i++)
            {
                rows[i] = new double[n];
                for (int j = 0; j < n; j++)
                {
                    rows[i][j] = A[i, j];
                }
            }
            Dictionary<object, Matrix> sensorModel = new Dictionary<object, Matrix>();
            foreach (object key in keys)
            {
                sensorModel[key] = Matrix.createDiagonalMatrix(sensor.GetValueOrDefault(key).ToList());
            }
            return new HMM(hmm.getStateVariable(), new Matrix(rows), sensorModel, HMM.columnVector(prior));
        }

        /**
         * @return the log likelihood log P(e<sub>1:T</sub>) of the
         *         observations under the model, by the scaled forward
         *         algorithm.
         */
        public static double logLikelihood(HiddenMarkovModel hmm, List<List<AssignmentProposition>> ev)
        {
            Matrix T = hmm.getTransitionModel();
            Matrix f = hmm.getPrior();
            double ll = 0;
            bool first = true;
            foreach (List<AssignmentProposition> e in ev)
            {
                Matrix O = hmm.getEvidence(e);
                // the first observation is of the prior, the next ones of the
                // predictions
                Matrix predicted = first ? f : T.transpose().times(f);
                Matrix unnormalized = O.times(predicted);
                double[] values = unnormalized.getRowPackedCopy();
                double s = scale(values);
                ll += Math.Log(s);
                f = HMM.columnVector(values);
                first = false;
            }
            return ll;
        }

        // normalizes the values in place and returns their sum
        private static double scale(double[] values)
        {
            double s = values.Sum();
            for (int i = 0; i < values.Length; i++)
            {
                values[i] /= s;
            }
            return s;
        }
    }
}
