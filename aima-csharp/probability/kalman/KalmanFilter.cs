using System;
using System.Collections.Generic;
using aima.core.util;

namespace aima.core.probability.kalman
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 14.4
     * (3rd Edition: Section 15.4).<br>
     * <br>
     * The Kalman filter of a linear Gaussian dynamical system, whose state
     * evolves and is observed as<br>
     * x<sub>t+1</sub> = F x<sub>t</sub> + noise, noise ~ N(0,
     * &Sigma;<sub>x</sub>) (transition model),<br>
     * z<sub>t</sub> = H x<sub>t</sub> + noise, noise ~ N(0,
     * &Sigma;<sub>z</sub>) (sensor model).<br>
     * As Gaussians are closed under the filtering update, the forward message
     * stays a Gaussian, i.e., a mean &mu; and a covariance &Sigma;, updated
     * with the Kalman gain K<sub>t+1</sub> = (F &Sigma;<sub>t</sub>
     * F<sup>T</sup> + &Sigma;<sub>x</sub>) H<sup>T</sup> (H (F
     * &Sigma;<sub>t</sub> F<sup>T</sup> + &Sigma;<sub>x</sub>) H<sup>T</sup>
     * + &Sigma;<sub>z</sub>)<sup>-1</sup>.
     *
     * @author Donato Meoli
     */
    public class KalmanFilter
    {
        /**
         * A Gaussian estimate of the state: a column vector of means and a
         * covariance matrix.
         */
        public class Estimate
        {
            private readonly Matrix mean;
            private readonly Matrix covariance;

            public Estimate(Matrix mean, Matrix covariance)
            {
                this.mean = mean;
                this.covariance = covariance;
            }

            public Matrix getMean()
            {
                return mean;
            }

            public Matrix getCovariance()
            {
                return covariance;
            }

            public override bool Equals(object o)
            {
                if (this == o)
                {
                    return true;
                }
                if (o == null || GetType() != o.GetType())
                {
                    return false;
                }
                Estimate other = (Estimate)o;
                return sameValues(mean, other.mean) && sameValues(covariance, other.covariance);
            }

            public override int GetHashCode()
            {
                int hashCode = 17;
                foreach (double v in mean.getRowPackedCopy())
                {
                    hashCode = unchecked(37 * hashCode + v.GetHashCode());
                }
                foreach (double v in covariance.getRowPackedCopy())
                {
                    hashCode = unchecked(37 * hashCode + v.GetHashCode());
                }
                return hashCode;
            }

            public override string ToString()
            {
                return "N(" + string.Join(", ", mean.getRowPackedCopy()) + "; "
                    + string.Join(", ", covariance.getRowPackedCopy()) + ")";
            }

            private static bool sameValues(Matrix a, Matrix b)
            {
                if (a.getRowDimension() != b.getRowDimension() || a.getColumnDimension() != b.getColumnDimension())
                {
                    return false;
                }
                double[] va = a.getRowPackedCopy();
                double[] vb = b.getRowPackedCopy();
                for (int i = 0; i < va.Length; i++)
                {
                    if (va[i] != vb[i])
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private readonly Matrix F;
        private readonly Matrix H;
        private readonly Matrix sigmaX;
        private readonly Matrix sigmaZ;

        /**
         * @param transitionModel
         *            the transition matrix F.
         * @param sensorModel
         *            the sensor matrix H.
         * @param transitionNoise
         *            the covariance &Sigma;<sub>x</sub> of the transition
         *            noise.
         * @param sensorNoise
         *            the covariance &Sigma;<sub>z</sub> of the sensor noise.
         */
        public KalmanFilter(Matrix transitionModel, Matrix sensorModel, Matrix transitionNoise, Matrix sensorNoise)
        {
            if (transitionModel.getRowDimension() != transitionModel.getColumnDimension()
                || sensorModel.getColumnDimension() != transitionModel.getRowDimension())
            {
                throw new ArgumentException("The transition and sensor matrices do not match.");
            }
            F = transitionModel;
            H = sensorModel;
            sigmaX = transitionNoise;
            sigmaZ = sensorNoise;
        }

        /**
         * The time update: the estimate projected one step forward through F.
         */
        public Estimate predict(Estimate e)
        {
            Matrix mean = F.times(e.getMean());
            Matrix cov = F.times(e.getCovariance()).times(F.transpose()).plus(sigmaX);
            return new Estimate(mean, cov);
        }

        /**
         * The measurement update: the predicted estimate conditioned on the
         * observation z (a column vector).
         */
        public Estimate update(Estimate e, Matrix z)
        {
            Matrix cov = e.getCovariance();
            Matrix K = cov.times(H.transpose()).times(H.times(cov).times(H.transpose()).plus(sigmaZ).inverse());
            Matrix mean = e.getMean().plus(K.times(z.minus(H.times(e.getMean()))));
            int n = cov.getRowDimension();
            Matrix newCov = Matrix.identity(n, n).minus(K.times(H)).times(cov);
            return new Estimate(mean, newCov);
        }

        /**
         * One step of filtering, the prediction followed by the update with
         * the new observation.
         */
        public Estimate filter(Estimate e, Matrix z)
        {
            return update(predict(e), z);
        }

        /**
         * Runs the filter over a sequence of observations, from the Gaussian
         * prior.
         *
         * @return the filtered estimate after each observation.
         */
        public List<Estimate> filter(Estimate prior, List<double[]> observations)
        {
            List<Estimate> estimates = new List<Estimate>();
            Estimate e = prior;
            foreach (double[] z in observations)
            {
                e = filter(e, columnVector(z));
                estimates.Add(e);
            }
            return estimates;
        }

        /**
         * @return the values as a column vector.
         */
        public static Matrix columnVector(params double[] values)
        {
            double[][] rows = new double[values.Length][];
            for (int i = 0; i < values.Length; i++)
            {
                rows[i] = new double[] { values[i] };
            }
            return new Matrix(rows);
        }

        public override string ToString()
        {
            return "KalmanFilter(F = " + string.Join(", ", F.getRowPackedCopy()) + ", H = "
                + string.Join(", ", H.getRowPackedCopy()) + ")";
        }
    }
}
