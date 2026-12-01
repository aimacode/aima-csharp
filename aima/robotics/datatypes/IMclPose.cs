namespace aima.core.robotics.datatypes
{
    /**
     * A pose: a position in the environment and a heading in which the pose
     * is facing. In a two-dimensional environment this is a point (x, y) and
     * an angle.
     *
     * @param <P>
     *            the class that is implementing this interface.
     * @param <V>
     *            the vector of an angle between two rays in the environment.
     * @param <M>
     *            a movement (or sequence of movements) of the robot.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public interface IMclPose<P, V, M> where P : IMclPose<P, V, M> where V : IMclVector where M : IMclMove<M>
    {
        /**
         * @return a new pose, moved according to the move.
         */
        P applyMovement(M move);

        /**
         * @return a new pose, rotated by the angle.
         */
        P addAngle(V angle);

        /**
         * @return a new pose with the same position and heading.
         */
        P clone();

        /**
         * @return the length of the straight line between this pose and
         *         another pose.
         */
        double distanceTo(P pose);
    }
}
