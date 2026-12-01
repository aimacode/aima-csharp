using aima.core.robotics.datatypes;

namespace aima.core.robotics.impl.datatypes
{
    /**
     * A move in the plane: a rotation of the heading followed by a straight
     * movement of a distance. Its motion noise model adds a Gaussian noise
     * to the rotation and to the distance.
     *
     * @author Donato Meoli
     */
    public class Move2D : IMclMove<Move2D>
    {
        private readonly double rotation;
        private readonly double distance;
        private readonly double rotationNoise;
        private readonly double distanceNoise;
        private readonly Random random;

        /**
         * A move without noise.
         */
        public Move2D(double rotation, double distance) : this(rotation, distance, 0.0, 0.0, null)
        {

        }

        /**
         * @param rotation
         *            the rotation of the heading, in radians.
         * @param distance
         *            the distance moved along the new heading.
         * @param rotationNoise
         *            the standard deviation of the noise of the rotation.
         * @param distanceNoise
         *            the standard deviation of the noise of the distance.
         * @param random
         *            the generator of the noise.
         */
        public Move2D(double rotation, double distance, double rotationNoise, double distanceNoise, Random random)
        {
            this.rotation = rotation;
            this.distance = distance;
            this.rotationNoise = rotationNoise;
            this.distanceNoise = distanceNoise;
            this.random = random;
        }

        public double getRotation()
        {
            return rotation;
        }

        public double getDistance()
        {
            return distance;
        }

        /**
         * @return a move without noise whose rotation and distance are
         *         sampled from the Gaussians centred on those of this move.
         */
        public Move2D generateNoise()
        {
            if (random == null)
            {
                return new Move2D(rotation, distance);
            }
            return new Move2D(rotation + rotationNoise * gaussian(), distance + distanceNoise * gaussian());
        }

        public override bool Equals(Object o)
        {
            return o is Move2D && ((Move2D)o).rotation == rotation && ((Move2D)o).distance == distance;
        }

        public override int GetHashCode()
        {
            return rotation.GetHashCode() + 31 * distance.GetHashCode();
        }

        public override String ToString()
        {
            return "Move2D(" + rotation + ", " + distance + ")";
        }

        // a sample of the standard normal distribution (Box-Muller)
        private double gaussian()
        {
            double u1 = 1.0 - random.NextDouble();
            double u2 = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
