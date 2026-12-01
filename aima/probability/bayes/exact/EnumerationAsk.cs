using System;
using System.Collections.Generic;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.bayes.exact
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 13.11
     * (3rd Edition: Figure 14.9, page 525).<br>
     * <br>
     *
     * <pre>
     * function ENUMERATION-ASK(X, e, bn) returns a distribution over X
     *   inputs: X, the query variable
     *           e, observed values for variables E
     *           bn, a Bayes net with variables vars
     *
     *   Q(X) &lt;- a distribution over X, initially empty
     *   for each value x<sub>i</sub> of X do
     *       Q(x<sub>i</sub>) &lt;- ENUMERATE-ALL(vars, e<sub>x<sub>i</sub></sub>)
     *          where e<sub>x<sub>i</sub></sub> is e extended with X = x<sub>i</sub>
     *   return NORMALIZE(Q(X))
     *
     * function ENUMERATE-ALL(vars, e) returns a real number
     *   if EMPTY?(vars) then return 1.0
     *   V &lt;- FIRST(vars)
     *   if V is an evidence variable with value v in e
     *       then return P(v | parents(V)) * ENUMERATE-ALL(REST(vars), e)
     *       else return &sum;<sub>v</sub> P(v | parents(V)) * ENUMERATE-ALL(REST(vars), e<sub>v</sub>)
     *           where e<sub>v</sub> is e extended with V = v
     * </pre>
     *
     * Figure 13.11 The enumeration algorithm for exact inference in Bayes nets.
     * <br>
     * <br>
     * <b>Note:</b> The implementation has been extended to handle queries with
     * multiple variables. <br>
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class EnumerationAsk : BayesInference
    {
        public EnumerationAsk()
        {

        }

        // function ENUMERATION-ASK(X, e, bn) returns a distribution over X
        /**
         * The ENUMERATION-ASK algorithm, which evaluates the expression trees
         * of the query (Figure 13.10 of the 4th edition) by depth-first
         * recursion.
         *
         * @param X
         *            the query variables.
         * @param observedEvidence
         *            observed values for variables E.
         * @param bn
         *            a Bayes net with variables {X} &cup; E &cup; Y (Y = hidden
         *            variables).
         * @return a distribution over the query variables.
         */
        public CategoricalDistribution enumerationAsk(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn)
        {
            // the evidence on query variables is applied to the result, as
            // the query variables are extended with each of their values
            AssignmentProposition[] eOnX = ProbUtil.splitEvidence(X, observedEvidence, true);
            observedEvidence = ProbUtil.splitEvidence(X, observedEvidence, false);
            // Q(X) <- a distribution over X, initially empty
            ProbabilityTable Q = new ProbabilityTable(X);
            ObservedEvidence e = new ObservedEvidence(X, observedEvidence, bn);
            // for each value x_i of X do
            int cnt = 0;
            Q.iterateOverTable((possibleWorld, probability) =>
            {
                // Q(x_i) <- ENUMERATE-ALL(vars, e_x_i)
                // where e_x_i is e extended with X = x_i
                for (int i = 0; i < X.Length; i++)
                {
                    e.setExtendedValue(X[i], possibleWorld.GetValueOrDefault(X[i]));
                }
                Q.setValue(cnt, enumerateAll(bn.getVariablesInTopologicalOrder(), 0, e));
                cnt++;
            });
            ProbUtil.removeInconsistentAssignments(Q, eOnX);
            // return NORMALIZE(Q(X))
            return Q.normalize();
        }

        // START-BayesInference

        public CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn)
        {
            return enumerationAsk(X, observedEvidence, bn);
        }

        // END-BayesInference

        // function ENUMERATE-ALL(vars, e) returns a real number
        // (vars are the variables from index first on, so REST(vars) is the
        // same list from index first + 1)
        protected double enumerateAll(IList<RandomVariable> vars, int first, ObservedEvidence e)
        {
            // if EMPTY?(vars) then return 1.0
            if (first >= vars.Count)
            {
                return 1;
            }
            // V <- FIRST(vars)
            RandomVariable V = vars[first];
            // if V is an evidence variable with value v in e
            if (e.containsValue(V))
            {
                // then return P(v | parents(V)) * ENUMERATE-ALL(REST(vars), e)
                return e.posteriorForParents(V) * enumerateAll(vars, first + 1, e);
            }
            // else return sum_v P(v | parents(V)) * ENUMERATE-ALL(REST(vars), e_v)
            // where e_v is e extended with V = v
            double sum = 0;
            foreach (object v in ((FiniteDomain)V.getDomain()).getPossibleValues())
            {
                e.setExtendedValue(V, v);
                sum += e.posteriorForParents(V) * enumerateAll(vars, first + 1, e);
            }
            return sum;
        }

        /**
         * The evidence e extended with values for the query and the hidden
         * variables. The query variables come first, then the observed
         * evidence, then the hidden variables in topological order; a variable
         * has a value in e if its slot is not after the last one assigned.
         */
        protected class ObservedEvidence
        {
            private readonly BayesianNetwork bn;
            private readonly object[] extendedValues;
            private readonly int hiddenStart;
            private int extendedIdx;
            private readonly Dictionary<RandomVariable, int> varIdxs = new Dictionary<RandomVariable, int>();

            public ObservedEvidence(RandomVariable[] queryVariables, AssignmentProposition[] e, BayesianNetwork bn)
            {
                this.bn = bn;
                int maxSize = bn.getVariablesInTopologicalOrder().Count;
                extendedValues = new object[maxSize];
                // query variables go first
                int idx = 0;
                for (int i = 0; i < queryVariables.Length; i++)
                {
                    varIdxs[queryVariables[i]] = idx;
                    idx++;
                }
                // initial evidence variables go next
                for (int i = 0; i < e.Length; i++)
                {
                    varIdxs[e[i].getTermVariable()] = idx;
                    extendedValues[idx] = e[i].getValue();
                    idx++;
                }
                extendedIdx = idx - 1;
                hiddenStart = idx;
                // the remaining slots are left open for the hidden variables
                foreach (RandomVariable rv in bn.getVariablesInTopologicalOrder())
                {
                    if (!varIdxs.ContainsKey(rv))
                    {
                        varIdxs[rv] = idx;
                        idx++;
                    }
                }
            }

            public void setExtendedValue(RandomVariable rv, object value)
            {
                int idx = varIdxs.GetValueOrDefault(rv);
                extendedValues[idx] = value;
                if (idx >= hiddenStart)
                {
                    extendedIdx = idx;
                }
                else
                {
                    extendedIdx = hiddenStart - 1;
                }
            }

            public bool containsValue(RandomVariable rv)
            {
                return varIdxs.GetValueOrDefault(rv) <= extendedIdx;
            }

            public double posteriorForParents(RandomVariable rv)
            {
                Node n = bn.getNode(rv);
                if (!(n is FiniteNode))
                {
                    throw new ArgumentException("Enumeration-Ask only works with finite Nodes.");
                }
                FiniteNode fn = (FiniteNode)n;
                object[] vals = new object[1 + fn.getParents().Count];
                int idx = 0;
                foreach (Node pn in n.getParents())
                {
                    vals[idx] = extendedValues[varIdxs.GetValueOrDefault(pn.getRandomVariable())];
                    idx++;
                }
                vals[idx] = extendedValues[varIdxs.GetValueOrDefault(rv)];
                return fn.getCPT().getValue(vals);
            }
        }
    }
}
