using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using aima.core.probability.domain;
using aima.core.probability.proposition;

namespace aima.core.probability.util
{
    /**
     * A table of values, one for each assignment to a set of finite random
     * variables. It is the implementation of both the CategoricalDistribution
     * and the Factor interfaces, which rest on the same data structure. The
     * assignments are enumerated with the first variable varying slowest and
     * the values of each domain in their order, e.g. for two Booleans X, Y:
     * (true, true), (true, false), (false, true), (false, false), as in the
     * tables of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class ProbabilityTable : CategoricalDistribution, Factor
    {
        /**
         * Called for each possible assignment to the variables of the table,
         * with the value of the table for it. The dictionary is reused between
         * calls, so it must not be kept.
         */
        public delegate void Iterator(Dictionary<RandomVariable, object> possibleWorld, double probability);

        private readonly double[] values;
        private readonly List<RandomVariable> vars = new List<RandomVariable>();
        private readonly Dictionary<RandomVariable, int> varIdx = new Dictionary<RandomVariable, int>();
        private readonly FiniteDomain[] domains;
        // the number of entries between two consecutive values of each variable
        private readonly int[] strides;

        public ProbabilityTable(IEnumerable<RandomVariable> vars) : this(vars.ToArray())
        {

        }

        public ProbabilityTable(params RandomVariable[] vars) : this(new double[ProbUtil.expectedSizeOfProbabilityTable(vars)], vars)
        {

        }

        public ProbabilityTable(double[] vals, params RandomVariable[] vars)
        {
            if (null == vals)
            {
                throw new ArgumentException("Values must be specified.");
            }
            if (null == vars)
            {
                vars = new RandomVariable[0];
            }
            int expected = ProbUtil.expectedSizeOfProbabilityTable(vars);
            if (vals.Length != expected)
            {
                throw new ArgumentException("ProbabilityTable of length " + vals.Length
                    + " is not the correct size, should be " + expected
                    + " in order to represent all possible combinations.");
            }
            foreach (RandomVariable rv in vars)
            {
                if (varIdx.ContainsKey(rv))
                {
                    throw new ArgumentException("Variable " + rv + " appears twice in the table.");
                }
                varIdx[rv] = this.vars.Count;
                this.vars.Add(rv);
            }
            domains = new FiniteDomain[this.vars.Count];
            strides = new int[this.vars.Count];
            int stride = 1;
            for (int i = this.vars.Count - 1; i >= 0; i--)
            {
                domains[i] = (FiniteDomain)this.vars[i].getDomain();
                strides[i] = stride;
                stride *= domains[i].size();
            }
            values = new double[vals.Length];
            Array.Copy(vals, values, vals.Length);
        }

        public int size()
        {
            return values.Length;
        }

        // START-CategoricalDistribution

        public IList<RandomVariable> getFor()
        {
            return vars.AsReadOnly();
        }

        public bool contains(RandomVariable rv)
        {
            return varIdx.ContainsKey(rv);
        }

        public double getValue(params object[] assignments)
        {
            return values[getIndex(assignments)];
        }

        public double getValue(params AssignmentProposition[] assignments)
        {
            if (assignments.Length != vars.Count)
            {
                throw new ArgumentException("Assignments passed in is not the same size as variables making up the table.");
            }
            int idx = 0;
            foreach (AssignmentProposition ap in assignments)
            {
                int i;
                if (!varIdx.TryGetValue(ap.getTermVariable(), out i))
                {
                    throw new ArgumentException("Assignment passed for a variable that is not part of this table: " + ap.getTermVariable());
                }
                idx += strides[i] * domains[i].getOffset(ap.getValue());
            }
            return values[idx];
        }

        public double[] getValues()
        {
            return values;
        }

        public void setValue(int idx, double value)
        {
            values[idx] = value;
        }

        public double getSum()
        {
            double sum = 0;
            foreach (double v in values)
            {
                sum += v;
            }
            return sum;
        }

        public CategoricalDistribution normalize()
        {
            double s = getSum();
            if (s != 0 && s != 1.0)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    values[i] = values[i] / s;
                }
            }
            return this;
        }

        public int getIndex(params object[] assignments)
        {
            if (assignments.Length != vars.Count)
            {
                throw new ArgumentException("Assignments passed in is not the same size as variables making up the table.");
            }
            int idx = 0;
            for (int i = 0; i < assignments.Length; i++)
            {
                idx += strides[i] * domains[i].getOffset(assignments[i]);
            }
            return idx;
        }

        public CategoricalDistribution marginal(params RandomVariable[] vars)
        {
            return (ProbabilityTable)sumOut(vars);
        }

        public CategoricalDistribution multiplyBy(CategoricalDistribution multiplier)
        {
            return (ProbabilityTable)pointwiseProduct((ProbabilityTable)multiplier);
        }

        // END-CategoricalDistribution

        // START-Factor

        public IList<RandomVariable> getArgumentVariables()
        {
            return vars.AsReadOnly();
        }

        public Factor sumOut(params RandomVariable[] vars)
        {
            List<RandomVariable> remaining = new List<RandomVariable>(this.vars);
            foreach (RandomVariable rv in vars)
            {
                remaining.Remove(rv);
            }
            ProbabilityTable summedOut = new ProbabilityTable(remaining);
            iterateOverTable((possibleWorld, probability) =>
            {
                summedOut.values[summedOut.indexOf(possibleWorld)] += probability;
            });
            return summedOut;
        }

        public Factor pointwiseProduct(Factor multiplier)
        {
            List<RandomVariable> prodVars = new List<RandomVariable>(vars);
            foreach (RandomVariable rv in multiplier.getArgumentVariables())
            {
                if (!prodVars.Contains(rv))
                {
                    prodVars.Add(rv);
                }
            }
            return pointwiseProductPOS(multiplier, prodVars.ToArray());
        }

        public Factor pointwiseProductPOS(Factor multiplier, params RandomVariable[] prodVarOrder)
        {
            ProbabilityTable other = (ProbabilityTable)multiplier;
            ProbabilityTable product = new ProbabilityTable(prodVarOrder);
            HashSet<RandomVariable> union = new HashSet<RandomVariable>(vars);
            union.UnionWith(other.vars);
            if (!union.SetEquals(product.vars))
            {
                throw new ArgumentException("Specified list detailing order of multiplier is inconsistent.");
            }
            int idx = 0;
            product.iterateOverTable((possibleWorld, probability) =>
            {
                product.values[idx] = values[indexOf(possibleWorld)] * other.values[other.indexOf(possibleWorld)];
                idx++;
            });
            return product;
        }

        // END-Factor

        /**
         * Iterate over the possible assignments to the variables of this table
         * that agree with the fixed values (all of them if none is given), in
         * the order of the table.
         *
         * @param pti
         *            the iterator to call for each assignment.
         * @param fixedValues
         *            fixed values for a subset of the variables of the table.
         */
        public void iterateOverTable(Iterator pti, params AssignmentProposition[] fixedValues)
        {
            int[] fixedOffsets = new int[vars.Count];
            for (int i = 0; i < fixedOffsets.Length; i++)
            {
                fixedOffsets[i] = -1;
            }
            foreach (AssignmentProposition ap in fixedValues)
            {
                int i;
                if (!varIdx.TryGetValue(ap.getTermVariable(), out i))
                {
                    throw new ArgumentException("Assignment proposition [" + ap + "] does not belong to this table.");
                }
                fixedOffsets[i] = domains[i].getOffset(ap.getValue());
            }
            Dictionary<RandomVariable, object> possibleWorld = new Dictionary<RandomVariable, object>();
            for (int idx = 0; idx < values.Length; idx++)
            {
                bool consistent = true;
                for (int i = 0; i < vars.Count && consistent; i++)
                {
                    int offset = (idx / strides[i]) % domains[i].size();
                    if (fixedOffsets[i] >= 0 && fixedOffsets[i] != offset)
                    {
                        consistent = false;
                    }
                    else
                    {
                        possibleWorld[vars[i]] = domains[i].getValueAt(offset);
                    }
                }
                if (consistent)
                {
                    pti(possibleWorld, values[idx]);
                }
            }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<");
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(values[i]);
            }
            sb.Append(">");
            return sb.ToString();
        }

        // the index of the entry for the values of the variables of the table
        // in a possible world over (at least) those variables.
        private int indexOf(Dictionary<RandomVariable, object> possibleWorld)
        {
            int idx = 0;
            for (int i = 0; i < vars.Count; i++)
            {
                idx += strides[i] * domains[i].getOffset(possibleWorld.GetValueOrDefault(vars[i]));
            }
            return idx;
        }
    }
}
