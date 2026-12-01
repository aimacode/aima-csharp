using aima.core.robotics.datatypes;

namespace aima.core.robotics.impl.datatypes
{
    /**
     * A single linear reading of a range, with the angle by which the heading
     * was rotated for the measurement. Its range sensor noise model is a
     * Gaussian: the weight of a range z against the true range z* is
     * exp(-(z - z*)<sup>2</sup> / (2 &sigma;<sup>2</sup>)).
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public class RangeReading : IMclRangeReading<RangeReading, Angle>
    {
        private readonly double value;
        private readonly Angle angle;
        private readonly double sigma;

        /**
         * @param value
         *            the range that was measured.
         * @param angle
         *            the angle by which the heading was rotated for the
         *            measurement.
         * @param sigma
         *            the standard deviation &sigma; of the sensor noise.
         */
        public RangeReading(double value, Angle angle, double sigma)
        {
            this.value = value;
            this.angle = angle;
            this.sigma = sigma;
        }

        /**
         * A reading with the zero angle.
         */
        public RangeReading(double value, double sigma) : this(value, Angle.ZERO_ANGLE, sigma)
        {

        }

        public double getValue()
        {
            return value;
        }

        public Angle getAngle()
        {
            return angle;
        }

        public double calculateWeight(RangeReading secondRange)
        {
            if (double.IsInfinity(value) || double.IsInfinity(secondRange.value))
            {
                return value == secondRange.value ? 1.0 : 0.0;
            }
            double d = value - secondRange.value;
            return Math.Exp(-d * d / (2 * sigma * sigma));
        }

        public override bool Equals(Object o)
        {
            return o is RangeReading && ((RangeReading)o).value == value && ((RangeReading)o).angle.Equals(angle);
        }

        public override int GetHashCode()
        {
            return value.GetHashCode() + 31 * angle.GetHashCode();
        }

        public override String ToString()
        {
            return value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "@" + angle;
        }
    }
}
