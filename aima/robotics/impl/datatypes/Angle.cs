using aima.core.robotics.datatypes;

namespace aima.core.robotics.impl.datatypes
{
    /**
     * An angle in radians, passed from a range reading to a pose.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public class Angle : IMclVector
    {
        /**
         * The zero angle represents 0.0 radians.
         */
        public static readonly Angle ZERO_ANGLE = new Angle(0.0);

        private readonly double value;

        /**
         * @param value
         *            the radian value of the angle.
         */
        public Angle(double value)
        {
            this.value = value;
        }

        /**
         * Creates a new angle based on a degree value.
         */
        public static Angle degreeAngle(double value)
        {
            return new Angle(value * Math.PI / 180.0);
        }

        /**
         * @return the radian value of the angle.
         */
        public double getValue()
        {
            return value;
        }

        /**
         * @return the degree value of the angle.
         */
        public double getDegreeValue()
        {
            return value * 180.0 / Math.PI;
        }

        public override bool Equals(Object o)
        {
            return o is Angle && ((Angle)o).value == value;
        }

        public override int GetHashCode()
        {
            return value.GetHashCode();
        }

        public override String ToString()
        {
            return getDegreeValue().ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "º";
        }
    }
}
