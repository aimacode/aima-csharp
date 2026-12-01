namespace aima.core.environment.polygon
{
    /**
     * A convex polygonal obstacle of a plane, given by the list of its vertices
     * (in either orientation), as in the navigation problem of exercise 3.9
     * (exercise 3.16 of the 4th edition). Points are (x, y) tuples.
     *
     * @author Donato Meoli
     */
    public class PolygonObstacle
    {
        private const double EPS = 1e-9;

        private readonly List<(double, double)> vertices;
        private readonly int orientation;

        public PolygonObstacle(IEnumerable<(double, double)> vertices)
        {
            this.vertices = new List<(double, double)>(vertices);
            double area = 0;
            for (int i = 0; i < this.vertices.Count; i++)
            {
                (double x1, double y1) = this.vertices[i];
                (double x2, double y2) = this.vertices[(i + 1) % this.vertices.Count];
                area += x1 * y2 - x2 * y1;
            }
            orientation = area > 0 ? 1 : -1;
        }

        public List<(double, double)> getVertices()
        {
            return vertices;
        }

        /**
         * @return the fraction t of the segment p -> q at which it first enters
         *         the interior of the polygon, or null if it never does (touching
         *         a side or a vertex is not entering).
         */
        public double? entry((double, double) p, (double, double) q)
        {
            // p + t (q - p) is inside iff a + t b > 0 for every side (Cyrus-Beck clipping)
            double dx = q.Item1 - p.Item1, dy = q.Item2 - p.Item2;
            double lo = 0.0, hi = 1.0;
            for (int i = 0; i < vertices.Count; i++)
            {
                (double x1, double y1) = vertices[i];
                (double x2, double y2) = vertices[(i + 1) % vertices.Count];
                double ex = x2 - x1, ey = y2 - y1;
                double a = orientation * (ex * (p.Item2 - y1) - ey * (p.Item1 - x1));
                double b = orientation * (ex * dy - ey * dx);
                if (Math.Abs(b) < 1e-12)
                {
                    if (a <= EPS)
                    {
                        return null;
                    }
                }
                else if (b > 0)
                {
                    lo = Math.Max(lo, (EPS - a) / b);
                }
                else
                {
                    hi = Math.Min(hi, (EPS - a) / b);
                }
            }
            return lo < hi - 1e-9 ? lo : (double?)null;
        }

        /** Is the point strictly inside the polygon? */
        public bool contains((double, double) point)
        {
            for (int i = 0; i < vertices.Count; i++)
            {
                (double x1, double y1) = vertices[i];
                (double x2, double y2) = vertices[(i + 1) % vertices.Count];
                if (orientation * ((x2 - x1) * (point.Item2 - y1) - (y2 - y1) * (point.Item1 - x1)) <= EPS)
                {
                    return false;
                }
            }
            return true;
        }

        /** The Euclidean distance between two points. */
        public static double distance((double, double) p, (double, double) q)
        {
            double dx = p.Item1 - q.Item1, dy = p.Item2 - q.Item2;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /** Can one go from p to q in a straight line without entering any of the obstacles? */
        public static bool visible(IEnumerable<PolygonObstacle> obstacles, (double, double) p, (double, double) q)
        {
            return obstacles.All(o => o.entry(p, q) == null);
        }
    }
}
