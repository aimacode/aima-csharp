using System.Collections.Generic;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 14.5
     * (3rd Edition: page 590).<br>
     * <br>
     * A dynamic Bayesian network, or DBN, is a Bayesian network that
     * represents a temporal probability model. It is specified by the prior
     * distribution <b>P</b>(<b>X</b><sub>0</sub>), the transition model
     * <b>P</b>(<b>X</b><sub>1</sub> | <b>X</b><sub>0</sub>) and the sensor
     * model <b>P</b>(<b>E</b><sub>1</sub> | <b>X</b><sub>1</sub>), i.e. by its
     * first two slices.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface DynamicBayesianNetwork : BayesianNetwork
    {
        /**
         * @return a network with just the nodes of the prior distribution
         *         (slice 0).
         */
        BayesianNetwork getPriorNetwork();

        /**
         * @return the state variables of slice 0.
         */
        IList<RandomVariable> getX_0();

        /**
         * @return the state variables of slice 1.
         */
        IList<RandomVariable> getX_1();

        /**
         * @return the state variables of slice 1, in topological order.
         */
        IList<RandomVariable> getX_1_VariablesInTopologicalOrder();

        /**
         * @return the variable of slice 1 for each variable of slice 0.
         */
        Dictionary<RandomVariable, RandomVariable> getX_0_to_X_1();

        /**
         * @return the variable of slice 0 for each variable of slice 1.
         */
        Dictionary<RandomVariable, RandomVariable> getX_1_to_X_0();

        /**
         * @return the evidence variables of slice 1.
         */
        IList<RandomVariable> getE_1();
    }
}
