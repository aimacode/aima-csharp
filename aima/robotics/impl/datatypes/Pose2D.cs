using aima.core.robotics.datatypes;

namespace aima.core.robotics.impl.datatypes
{
    /**
     * A pose in the plane: the coordinates (x, y) and the heading, in radians
     * counterclockwise from the x axis.
     *
     * @author Donato Meoli
     */
    public class Pose2D : IMclPose<Pose2D, Angle, Move2D>
    {
        private readonly double x;
        private readonly double y;
        private readonly double heading;

        public Pose2D(double x, double y, double heading)
        {
            this.x = x;
            this.y = y;
            this.heading = heading;
        }

        public double getX()
        {
            return x;
        }

        public double getY()
        {
            return y;
        }

        public double getHeading()
        {
            return heading;
        }

        /**
         * @return the pose rotated by the rotation of the move and then moved
         *         by its distance along the new heading.
         */
        public Pose2D applyMovement(Move2D move)
        {
            double newHeading = heading + move.getRotation();
            return new Pose2D(x + move.getDistance() * Math.Cos(newHeading),
                    y + move.getDistance() * Math.Sin(newHeading), newHeading);
        }

        public Pose2D addAngle(Angle angle)
        {
            return new Pose2D(x, y, heading + angle.getValue());
        }

        public Pose2D clone()
        {
            return new Pose2D(x, y, heading);
        }

        public double distanceTo(Pose2D pose)
        {
            double dx = x - pose.x, dy = y - pose.y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public override bool Equals(Object o)
        {
            return o is Pose2D && ((Pose2D)o).x == x && ((Pose2D)o).y == y && ((Pose2D)o).heading == heading;
        }

        public override int GetHashCode()
        {
            return x.GetHashCode() + 31 * (y.GetHashCode() + 31 * heading.GetHashCode());
        }

        public override String ToString()
        {
            return "Pose2D(" + x + ", " + y + ", " + heading + ")";
        }
    }
}
