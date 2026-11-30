using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.bayes.impl;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.bayes.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 14.5.2
     * (3rd Edition: Section 15.5.2).<br>
     * <br>
     * Exact inference in a dynamic Bayesian network by unrolling: the slices
     * 0, ..., t are replicated into an ordinary Bayesian network (the prior
     * network for slice 0, the transition and sensor models for each of the
     * slices 1, ..., t), which is then queried with an exact inference
     * algorithm. Filtering is the query for a state variable of the last
     * slice given the whole sequence of observations. The variable of slice
     * k is named after the state or evidence variable of the DBN, followed by
     * "_k".
     *
     * @author Donato Meoli
     */
    public class DBNUnrolling
    {
        private readonly DynamicBayesianNetwork dbn;
        // for each slice, the variable of the slice for each variable of X_1
        // and E_1 of the network
        private readonly List<Dictionary<RandomVariable, RandomVariable>> slices =
            new List<Dictionary<RandomVariable, RandomVariable>>();

        public DBNUnrolling(DynamicBayesianNetwork dbn)
        {
            this.dbn = dbn;
        }

        /**
         * @return the Bayesian network over the slices 0, ..., steps, with
         *         the evidence variables in the slices 1, ..., steps.
         */
        public BayesianNetwork unroll(int steps)
        {
            slices.Clear();
            List<FiniteNode> roots = new List<FiniteNode>();
            // slice 0 from the prior network over X_0
            Dictionary<RandomVariable, RandomVariable> slice0 = new Dictionary<RandomVariable, RandomVariable>();
            Dictionary<RandomVariable, FiniteNode> nodes0 = new Dictionary<RandomVariable, FiniteNode>();
            BayesianNetwork prior = dbn.getPriorNetwork();
            foreach (RandomVariable x0 in prior.getVariablesInTopologicalOrder())
            {
                RandomVariable x1 = dbn.getX_0_to_X_1().GetValueOrDefault(x0);
                RandomVariable rv = new RandVar(x1.getName() + "_0", x0.getDomain());
                Node node = prior.getNode(x0);
                FiniteNode copy = new FullCPTNode(rv, cptValues(node),
                    node.getParents().Select(p => (Node)nodes0.GetValueOrDefault(p.getRandomVariable())).ToArray());
                nodes0[x0] = copy;
                slice0[x1] = rv;
                if (copy.isRoot())
                {
                    roots.Add(copy);
                }
            }
            slices.Add(slice0);
            Dictionary<RandomVariable, FiniteNode> previous = new Dictionary<RandomVariable, FiniteNode>();
            foreach (KeyValuePair<RandomVariable, FiniteNode> x0node in nodes0)
            {
                previous[dbn.getX_0_to_X_1().GetValueOrDefault(x0node.Key)] = x0node.Value;
            }
            for (int t = 1; t <= steps; t++)
            {
                Dictionary<RandomVariable, RandomVariable> slice = new Dictionary<RandomVariable, RandomVariable>();
                Dictionary<RandomVariable, FiniteNode> current = new Dictionary<RandomVariable, FiniteNode>();
                foreach (RandomVariable v in dbn.getVariablesInTopologicalOrder())
                {
                    if (dbn.getX_0().Contains(v))
                    {
                        continue;
                    }
                    RandomVariable rv = new RandVar(v.getName() + "_" + t, v.getDomain());
                    Node node = dbn.getNode(v);
                    Node[] parents = node.getParents().Select(p =>
                    {
                        RandomVariable prv = p.getRandomVariable();
                        if (dbn.getX_0_to_X_1().TryGetValue(prv, out RandomVariable x1))
                        {
                            return (Node)previous.GetValueOrDefault(x1);
                        }
                        return (Node)current.GetValueOrDefault(prv);
                    }).ToArray();
                    if (parents.Any(p => p == null))
                    {
                        throw new ArgumentException("A parent of " + v + " is not in the slices.");
                    }
                    FiniteNode copy = new FullCPTNode(rv, cptValues(node), parents);
                    current[v] = copy;
                    slice[v] = rv;
                    if (copy.isRoot())
                    {
                        roots.Add(copy);
                    }
                }
                slices.Add(slice);
                previous = current;
            }
            return new BayesNet(roots.ToArray());
        }

        /**
         * @return the variable of the slice for a variable of X_1 or E_1 of
         *         the network, after the last unrolling.
         */
        public RandomVariable variableAt(RandomVariable rv, int slice)
        {
            if (slice < 0 || slice >= slices.Count || !slices[slice].TryGetValue(rv, out RandomVariable result))
            {
                throw new ArgumentException("No variable " + rv + " in slice " + slice);
            }
            return result;
        }

        /**
         * Filtering: the distribution of the state variable at the last slice
         * given the observations of each step.
         *
         * @param evidence
         *            for each step 1, ..., t, the observed values of the
         *            evidence variables of E_1.
         * @param query
         *            a state variable of X_1.
         * @param inference
         *            the exact inference algorithm.
         */
        public CategoricalDistribution filter(List<List<AssignmentProposition>> evidence, RandomVariable query,
            BayesInference inference)
        {
            int steps = evidence.Count;
            BayesianNetwork net = unroll(steps);
            List<AssignmentProposition> e = new List<AssignmentProposition>();
            for (int t = 1; t <= steps; t++)
            {
                foreach (AssignmentProposition ap in evidence[t - 1])
                {
                    e.Add(new AssignmentProposition(variableAt(ap.getTermVariable(), t), ap.getValue()));
                }
            }
            return inference.ask(new RandomVariable[] { variableAt(query, steps) }, e.ToArray(), net);
        }

        // the values of the CPT of the node, row by row as FullCPTNode takes
        // them
        private static double[] cptValues(Node node)
        {
            return ((FiniteNode)node).getCPT().getFactorFor().getValues();
        }
    }
}
