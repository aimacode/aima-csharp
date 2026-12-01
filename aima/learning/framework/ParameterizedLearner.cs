namespace aima.core.learning.framework
{
    /**
     * A learner whose hypothesis has a complexity set by a parameter size, the
     * Learner(size, examples) of MODEL-SELECTION.
     *
     * @author Donato Meoli
     */
    public interface ParameterizedLearner : Learner
    {
        /**
         * Induces a hypothesis of complexity size from the examples.
         */
        void train(int size, DataSet ds);
    }
}
