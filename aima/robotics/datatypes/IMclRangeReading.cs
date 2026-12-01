namespace aima.core.robotics.datatypes
{
    /**
     * A range measurement, with the angle by which the robot was rotated
     * from its heading to take it, and the range sensor noise model.
     *
     * @param <R>
     *            the class that is implementing this interface.
     * @param <V>
     *            the vector of an angle between two rays in the environment.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public interface IMclRangeReading<R, V> where R : IMclRangeReading<R, V> where V : IMclVector
    {
        /**
         * @return the angle by which the robot was rotated for this range
         *         reading.
         */
        V getAngle();

        /**
         * The range sensor noise model P(z|z*): a weight between 0 and 1 of
         * how likely this range reading is, if the true range is the second
         * one.
         *
         * @param secondRange
         *            the second range to be weighted against, e.g., the
         *            range cast on the map.
         * @return a weight between 0 and 1.
         */
        double calculateWeight(R secondRange);
    }
}
