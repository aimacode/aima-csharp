namespace aima.core.learning.framework
{
    /**
     * A learner: it induces a hypothesis from a training set and uses it to
     * predict the target value of examples.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     */
    public interface Learner
    {
        /**
         * Induces the hypothesis from the specified set of examples.
         */
        void train(DataSet ds);

        /**
         * Returns the outcome predicted for the specified example.
         */
        String predict(Example e);

        /**
         * Returns the number of examples of the test set whose target value is
         * predicted correctly (index 0) and incorrectly (index 1).
         */
        int[] test(DataSet ds);
    }
}
