using aima.core.robotics.datatypes;

namespace aima.core.robotics
{
    /**
     * A map of an environment for a robot to perform Monte-Carlo-Localization
     * in.
     *
     * @param <P>
     *            a pose.
     * @param <V>
     *            the vector of an angle between two rays in the environment.
     * @param <M>
     *            a movement (or sequence of movements) of the robot.
     * @param <R>
     *            a range measurement.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public interface IMclMap<P, V, M, R>
            where P : IMclPose<P, V, M>
            where V : IMclVector
            where M : IMclMove<M>
            where R : IMclRangeReading<R, V>
    {
        /**
         * @return a random valid pose on the map, a sample of P(X<sub>0</sub>).
         */
        P randomPose();

        /**
         * RAYCAST: the length of a ray cast in the direction of a pose.
         *
         * @return the length of the ray as a range reading.
         */
        R rayCast(P pose);

        /**
         * @return true if the pose is inside the map boundaries and not within
         *         an obstacle.
         */
        bool isPoseValid(P pose);
    }
}
