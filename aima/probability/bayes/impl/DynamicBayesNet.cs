using System;
using System.Collections.Generic;

namespace aima.core.probability.bayes.impl
{
    /**
     * Default implementation of the DynamicBayesianNetwork interface: a
     * network over the first two slices, X<sub>0</sub>, X<sub>1</sub> and
     * E<sub>1</sub>, with a separate network for the prior distribution of
     * X<sub>0</sub>.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class DynamicBayesNet : BayesNet, DynamicBayesianNetwork
    {
        private readonly List<RandomVariable> X_0 = new List<RandomVariable>();
        private readonly List<RandomVariable> X_1 = new List<RandomVariable>();
        private readonly List<RandomVariable> E_1 = new List<RandomVariable>();
        private readonly Dictionary<RandomVariable, RandomVariable> X_0_to_X_1 = new Dictionary<RandomVariable, RandomVariable>();
        private readonly Dictionary<RandomVariable, RandomVariable> X_1_to_X_0 = new Dictionary<RandomVariable, RandomVariable>();
        private readonly BayesianNetwork priorNetwork;
        private readonly List<RandomVariable> X_1_VariablesInTopologicalOrder = new List<RandomVariable>();

        public DynamicBayesNet(BayesianNetwork priorNetwork, Dictionary<RandomVariable, RandomVariable> X_0_to_X_1,
            IEnumerable<RandomVariable> E_1, params Node[] rootNodes) : base(rootNodes)
        {
            foreach (KeyValuePair<RandomVariable, RandomVariable> x0_x1 in X_0_to_X_1)
            {
                this.X_0.Add(x0_x1.Key);
                this.X_1.Add(x0_x1.Value);
                this.X_0_to_X_1[x0_x1.Key] = x0_x1.Value;
                this.X_1_to_X_0[x0_x1.Value] = x0_x1.Key;
            }
            this.E_1.AddRange(E_1);

            // Assert the X_0, X_1, and E_1 sets are of expected sizes
            HashSet<RandomVariable> combined = new HashSet<RandomVariable>(X_0);
            combined.UnionWith(X_1);
            combined.UnionWith(this.E_1);
            if (!combined.SetEquals(varToNodeMap.Keys))
            {
                throw new ArgumentException("X_0, X_1, and E_1 do not map correctly to the Nodes describing this Dynamic Bayesian Network.");
            }
            this.priorNetwork = priorNetwork;

            foreach (RandomVariable rv in getVariablesInTopologicalOrder())
            {
                if (!X_0.Contains(rv) && !this.E_1.Contains(rv))
                {
                    X_1_VariablesInTopologicalOrder.Add(rv);
                }
            }
        }

        // START-DynamicBayesianNetwork

        public BayesianNetwork getPriorNetwork()
        {
            return priorNetwork;
        }

        public IList<RandomVariable> getX_0()
        {
            return X_0.AsReadOnly();
        }

        public IList<RandomVariable> getX_1()
        {
            return X_1.AsReadOnly();
        }

        public IList<RandomVariable> getX_1_VariablesInTopologicalOrder()
        {
            return X_1_VariablesInTopologicalOrder.AsReadOnly();
        }

        public Dictionary<RandomVariable, RandomVariable> getX_0_to_X_1()
        {
            return X_0_to_X_1;
        }

        public Dictionary<RandomVariable, RandomVariable> getX_1_to_X_0()
        {
            return X_1_to_X_0;
        }

        public IList<RandomVariable> getE_1()
        {
            return E_1.AsReadOnly();
        }

        // END-DynamicBayesianNetwork
    }
}
