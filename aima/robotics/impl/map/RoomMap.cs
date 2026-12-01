using aima.core.robotics.impl.datatypes;

namespace aima.core.robotics.impl.map
{
    /**
     * A two-dimensional map for MONTE-CARLO-LOCALIZATION: a rectangular room
     * [0, width] &times; [0, height] with rectangular obstacles, whose walls
     * stop the rays of the range sensor.
     *
     * @author Donato Meoli
     */
    public class RoomMap : IMclMap<Pose2D, Angle, Move2D, RangeReading>
    {
        private readonly double width;
        private readonly double height;
        private readonly List<double[]> obstacles = new List<double[]>();
        // the walls, as segments {x0, y0, x1, y1}
        private readonly List<double[]> walls = new List<double[]>();
        private readonly double sensorNoise;
        private readonly Random random;

        /**
         * @param width
         *            the width of the room.
         * @param height
         *            the height of the room.
         * @param sensorNoise
         *            the standard deviation of the noise of the range
         *            readings cast on the map.
         * @param random
         *            the generator of the random poses.
         */
        public RoomMap(double width, double height, double sensorNoise, Random random)
        {
            this.width = width;
            this.height = height;
            this.sensorNoise = sensorNoise;
            this.random = random;
            addWalls(0.0, 0.0, width, height);
        }

        /**
         * Adds the obstacle [x0, x1] &times; [y0, y1].
         */
        public RoomMap addObstacle(double x0, double y0, double x1, double y1)
        {
            obstacles.Add(new double[] { x0, y0, x1, y1 });
            addWalls(x0, y0, x1, y1);
            return this;
        }

        /**
         * @return a pose uniformly distributed over the free space of the
         *         room, with a uniformly distributed heading.
         */
        public Pose2D randomPose()
        {
            while (true)
            {
                Pose2D pose = new Pose2D(random.NextDouble() * width, random.NextDouble() * height,
                        random.NextDouble() * 2 * Math.PI);
                if (isPoseValid(pose))
                {
                    return pose;
                }
            }
        }

        /**
         * @return the distance from the position of the pose to the nearest
         *         wall in the direction of its heading.
         */
        public RangeReading rayCast(Pose2D pose)
        {
            double dx = Math.Cos(pose.getHeading()), dy = Math.Sin(pose.getHeading());
            double best = double.PositiveInfinity;
            foreach (double[] wall in walls)
            {
                double ex = wall[2] - wall[0], ey = wall[3] - wall[1];
                double den = dx * ey - dy * ex;
                if (Math.Abs(den) < 1e-12)
                {
                    // parallel to the wall
                    continue;
                }
                double ax = wall[0] - pose.getX(), ay = wall[1] - pose.getY();
                // the ray meets the line of the wall at distance t, and the
                // wall at the fraction u of its length
                double t = (ax * ey - ay * ex) / den;
                double u = (ax * dy - ay * dx) / den;
                if (t >= 0 && u >= 0 && u <= 1 && t < best)
                {
                    best = t;
                }
            }
            return new RangeReading(best, sensorNoise);
        }

        public bool isPoseValid(Pose2D pose)
        {
            double x = pose.getX(), y = pose.getY();
            if (!(x > 0 && x < width && y > 0 && y < height))
            {
                return false;
            }
            foreach (double[] o in obstacles)
            {
                if (x >= o[0] && x <= o[2] && y >= o[1] && y <= o[3])
                {
                    return false;
                }
            }
            return true;
        }

        // the four sides of the rectangle [x0, x1] x [y0, y1]
        private void addWalls(double x0, double y0, double x1, double y1)
        {
            walls.Add(new double[] { x0, y0, x1, y0 });
            walls.Add(new double[] { x1, y0, x1, y1 });
            walls.Add(new double[] { x1, y1, x0, y1 });
            walls.Add(new double[] { x0, y1, x0, y0 });
        }
    }
}
