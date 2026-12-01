namespace aima.core.robotics.datatypes
{
    /**
     * A movement or a sequence of movements that the robot performed, with
     * the motion noise model.
     *
     * @param <M>
     *            the class that is implementing this interface.
     *
     * @author Donato Meoli
     * @author Arno von Borries
     * @author Jan Phillip Kretzschmar
     * @author Andreas Walscheid
     */
    public interface IMclMove<M> where M : IMclMove<M>
    {
        /**
         * Generates noise onto the move, to mask errors in measuring the
         * performed movements: a sample of the motion model.
         *
         * @return a new move onto which noise has been added.
         */
        M generateNoise();
    }
}
