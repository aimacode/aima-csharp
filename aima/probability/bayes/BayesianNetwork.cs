using System.Collections.Generic;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.1
     * (3rd Edition: page 510).<br>
     * <br>
     * A Bayesian network is a directed acyclic graph in which each node
     * corresponds to a random variable and is annotated with the conditional
     * probability distribution P(X<sub>i</sub> | Parents(X<sub>i</sub>)) that
     * quantifies the effect of the parents on the node. It can represent any
     * full joint probability distribution, and in many cases very concisely.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface BayesianNetwork
    {
        /**
         * @return the random variables of the network, in topological order.
         */
        IList<RandomVariable> getVariablesInTopologicalOrder();

        /**
         * @return the node of the random variable, null if it is not in the
         *         network.
         */
        Node getNode(RandomVariable rv);
    }
}
