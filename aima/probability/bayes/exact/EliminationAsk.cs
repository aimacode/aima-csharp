using System;
using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.bayes.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.13
     * (3rd Edition: Figure 14.11, page 528).<br>
     * <br>
     *
     * <pre>
     * function ELIMINATION-ASK(X, e, bn) returns a distribution over X
     *   inputs: X, the query variable
     *           e, observed values for variables E
     *           bn, a Bayesian network with variables vars
     *
     *   factors &lt;- []
     *   for each V in ORDER(vars) do
     *       factors &lt;- [MAKE-FACTOR(V, e)] + factors
     *       if V is a hidden variable then factors &lt;- SUM-OUT(V, factors)
     *   return NORMALIZE(POINTWISE-PRODUCT(factors))
     * </pre>
     *
     * Figure 13.13 The variable elimination algorithm for exact inference in
     * Bayes nets. <br>
     * <br>
     * <b>Note:</b> The implementation has been extended to handle queries with
     * multiple variables. <br>
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class EliminationAsk : BayesInference
    {
        private static readonly ProbabilityTable _identity = new ProbabilityTable(new double[] { 1.0 });

        public EliminationAsk()
        {

        }

        // function ELIMINATION-ASK(X, e, bn) returns a distribution over X
        /**
         * The ELIMINATION-ASK algorithm.
         *
         * @param X
         *            the query variables.
         * @param e
         *            observed values for variables E.
         * @param bn
         *            a Bayes net with variables {X} &cup; E &cup; Y (Y = hidden
         *            variables).
         * @return a distribution over the query variables.
         */
        public CategoricalDistribution eliminationAsk(RandomVariable[] X, AssignmentProposition[] e, BayesianNetwork bn)
        {
            // the evidence on query variables is applied to the result, as
            // MAKE-FACTOR would remove them from the factors
            AssignmentProposition[] eOnX = ProbUtil.splitEvidence(X, e, true);
            e = ProbUtil.splitEvidence(X, e, false);
            HashSet<RandomVariable> hidden = new HashSet<RandomVariable>();
            List<RandomVariable> VARS = new List<RandomVariable>();
            calculateVariables(X, e, bn, hidden, VARS);

            // factors <- []
            List<Factor> factors = new List<Factor>();
            // for each V in ORDER(vars) do
            foreach (RandomVariable V in order(bn, VARS))
            {
                // factors <- [MAKE-FACTOR(V, e)] + factors
                factors.Insert(0, makeFactor(V, e, bn));
                // if V is a hidden variable then factors <- SUM-OUT(V, factors)
                if (hidden.Contains(V))
                {
                    factors = sumOut(V, factors);
                }
            }
            // return NORMALIZE(POINTWISE-PRODUCT(factors))
            Factor product = pointwiseProduct(factors);
            // Note: the order of the product must match the query variables
            ProbabilityTable result = (ProbabilityTable)product.pointwiseProductPOS(_identity, X);
            ProbUtil.removeInconsistentAssignments(result, eOnX);
            return result.normalize();
        }

        // START-BayesInference

        public CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn)
        {
            return eliminationAsk(X, observedEvidence, bn);
        }

        // END-BayesInference

        /**
         * Calculate the hidden variables and the variables of the network to
         * iterate over. A subclass can remove every variable that is not an
         * ancestor of a query or evidence variable, as it is irrelevant to
         * the query (it sums to 1); this implementation keeps them all.
         *
         * @param hidden
         *            to be populated with the relevant hidden variables Y.
         * @param bnVARS
         *            to be populated with the variables of the network that
         *            are relevant to the query.
         */
        protected virtual void calculateVariables(RandomVariable[] X, AssignmentProposition[] e, BayesianNetwork bn,
            HashSet<RandomVariable> hidden, List<RandomVariable> bnVARS)
        {
            bnVARS.AddRange(bn.getVariablesInTopologicalOrder());
            hidden.UnionWith(bnVARS);
            foreach (RandomVariable x in X)
            {
                hidden.Remove(x);
            }
            foreach (AssignmentProposition ap in e)
            {
                hidden.Remove(ap.getTermVariable());
            }
        }

        /**
         * The order in which the variables are eliminated. This one is the
         * reverse of the topological order, so that the factors depending on a
         * hidden variable have all been made when it is summed out; a subclass
         * can use a better one, e.g. the greedy order that eliminates the
         * variable that minimizes the size of the next factor.
         */
        protected virtual List<RandomVariable> order(BayesianNetwork bn, List<RandomVariable> vars)
        {
            List<RandomVariable> ordered = new List<RandomVariable>(vars);
            ordered.Reverse();
            return ordered;
        }

        private Factor makeFactor(RandomVariable rv, AssignmentProposition[] e, BayesianNetwork bn)
        {
            Node n = bn.getNode(rv);
            if (!(n is FiniteNode))
            {
                throw new ArgumentException("Elimination-Ask only works with finite Nodes.");
            }
            FiniteNode fn = (FiniteNode)n;
            List<AssignmentProposition> evidence = new List<AssignmentProposition>();
            foreach (AssignmentProposition ap in e)
            {
                if (fn.getCPT().contains(ap.getTermVariable()))
                {
                    evidence.Add(ap);
                }
            }
            return fn.getCPT().getFactorFor(evidence.ToArray());
        }

        private List<Factor> sumOut(RandomVariable rv, List<Factor> factors)
        {
            List<Factor> summedOutFactors = new List<Factor>();
            List<Factor> toMultiply = new List<Factor>();
            foreach (Factor f in factors)
            {
                if (f.contains(rv))
                {
                    toMultiply.Add(f);
                }
                else
                {
                    // the factors that do not contain the variable need not
                    // be summed out
                    summedOutFactors.Add(f);
                }
            }
            summedOutFactors.Add(pointwiseProduct(toMultiply).sumOut(rv));
            return summedOutFactors;
        }

        private Factor pointwiseProduct(List<Factor> factors)
        {
            Factor product = factors[0];
            for (int i = 1; i < factors.Count; i++)
            {
                product = product.pointwiseProduct(factors[i]);
            }
            return product;
        }
    }
}
