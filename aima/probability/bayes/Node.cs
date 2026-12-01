using System.Collections.Generic;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.1
     * (3rd Edition: page 511).<br>
     * <br>
     * A node is annotated with quantitative probability information. Each node
     * corresponds to a random variable, which may be discrete or continuous.
     * If there is an arrow from node X to node Y in a Bayesian network, X is
     * said to be a parent of Y and Y is a child of X. Each node X<sub>i</sub>
     * has a conditional probability distribution P(X<sub>i</sub> |
     * Parents(X<sub>i</sub>)) that quantifies the effect of the parents on the
     * node.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface Node
    {
        /**
         * @return the random variable of this node.
         */
        RandomVariable getRandomVariable();

        /**
         * @return true if this node has no parents.
         */
        bool isRoot();

        /**
         * @return the parents of this node, in order.
         */
        IList<Node> getParents();

        /**
         * @return the children of this node.
         */
        IList<Node> getChildren();

        /**
         * A node is conditionally independent of all other nodes in the
         * network, given its parents, children, and children's parents, that
         * is, given its <b>Markov blanket</b>.
         *
         * @return the Markov blanket of this node.
         */
        IList<Node> getMarkovBlanket();

        /**
         * @return the conditional probability distribution of this node.
         */
        ConditionalProbabilityDistribution getCPD();
    }
}
