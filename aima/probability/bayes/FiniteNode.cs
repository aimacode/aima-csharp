namespace aima.core.probability.bayes
{
    /**
     * A node over a finite random variable, whose conditional distribution is
     * a table.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface FiniteNode : Node
    {
        /**
         * @return the conditional probability table of this node.
         */
        ConditionalProbabilityTable getCPT();
    }
}
