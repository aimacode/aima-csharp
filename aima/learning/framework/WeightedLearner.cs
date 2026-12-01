namespace aima.core.learning.framework
{
    /**
     * A learner that takes a weight for each example, the L(examples, w) of
     * ADABOOST.
     *
     * @author Donato Meoli
     */
    public interface WeightedLearner : Learner
    {
        /**
         * Induces a hypothesis from the examples, the example j counting with
         * the weight w[j].
         */
        void train(DataSet ds, double[] w);
    }
}
