using System;
using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability.bayes.impl
{
    /**
     * Default implementation of the ConditionalProbabilityTable interface,
     * over a probability table whose last variable is the one the table is on.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class CPT : ConditionalProbabilityTable
    {
        private readonly RandomVariable on;
        private readonly List<RandomVariable> parents = new List<RandomVariable>();
        private readonly ProbabilityTable table;

        public CPT(RandomVariable on, double[] values, params RandomVariable[] conditionedOn)
        {
            this.on = on;
            if (null == conditionedOn)
            {
                conditionedOn = new RandomVariable[0];
            }
            RandomVariable[] tableVars = new RandomVariable[conditionedOn.Length + 1];
            for (int i = 0; i < conditionedOn.Length; i++)
            {
                tableVars[i] = conditionedOn[i];
                parents.Add(conditionedOn[i]);
            }
            tableVars[conditionedOn.Length] = on;
            table = new ProbabilityTable(values, tableVars);
            checkEachRowTotalsOne();
        }

        public double probabilityFor(params object[] values)
        {
            return table.getValue(values);
        }

        // START-ConditionalProbabilityDistribution

        public RandomVariable getOn()
        {
            return on;
        }

        public IList<RandomVariable> getParents()
        {
            return parents.AsReadOnly();
        }

        public IList<RandomVariable> getFor()
        {
            return table.getFor();
        }

        public bool contains(RandomVariable rv)
        {
            return table.contains(rv);
        }

        public double getValue(params object[] eventValues)
        {
            return table.getValue(eventValues);
        }

        public double getValue(params AssignmentProposition[] eventValues)
        {
            return table.getValue(eventValues);
        }

        public object getSample(double probabilityChoice, params object[] parentValues)
        {
            return ProbUtil.sample(probabilityChoice, on, getConditioningCase(parentValues).getValues());
        }

        public object getSample(double probabilityChoice, params AssignmentProposition[] parentValues)
        {
            return ProbUtil.sample(probabilityChoice, on, getConditioningCase(parentValues).getValues());
        }

        public CategoricalDistribution getConditioningCase(params object[] parentValues)
        {
            if (parentValues.Length != parents.Count)
            {
                throw new ArgumentException("The number of parent value arguments [" + parentValues.Length
                    + "] is not equal to the number of parents [" + parents.Count + "] for this CPT.");
            }
            AssignmentProposition[] aps = new AssignmentProposition[parentValues.Length];
            for (int i = 0; i < parentValues.Length; i++)
            {
                aps[i] = new AssignmentProposition(parents[i], parentValues[i]);
            }
            return getConditioningCase(aps);
        }

        public CategoricalDistribution getConditioningCase(params AssignmentProposition[] parentValues)
        {
            if (parentValues.Length != parents.Count)
            {
                throw new ArgumentException("The number of parent value arguments [" + parentValues.Length
                    + "] is not equal to the number of parents [" + parents.Count + "] for this CPT.");
            }
            ProbabilityTable cc = new ProbabilityTable(on);
            int idx = 0;
            table.iterateOverTable((possibleWorld, probability) =>
            {
                cc.getValues()[idx] = probability;
                idx++;
            }, parentValues);
            return cc;
        }

        // END-ConditionalProbabilityDistribution

        // START-ConditionalProbabilityTable

        public Factor getFactorFor(params AssignmentProposition[] evidence)
        {
            List<RandomVariable> fofVars = new List<RandomVariable>(table.getFor());
            List<AssignmentProposition> tableEvidence = new List<AssignmentProposition>();
            foreach (AssignmentProposition ap in evidence)
            {
                if (table.contains(ap.getTermVariable()))
                {
                    fofVars.Remove(ap.getTermVariable());
                    tableEvidence.Add(ap);
                }
            }
            ProbabilityTable fof = new ProbabilityTable(fofVars);
            object[] termValues = new object[fofVars.Count];
            table.iterateOverTable((possibleWorld, probability) =>
            {
                for (int i = 0; i < termValues.Length; i++)
                {
                    termValues[i] = possibleWorld.GetValueOrDefault(fofVars[i]);
                }
                fof.getValues()[fof.getIndex(termValues)] += probability;
            }, tableEvidence.ToArray());
            return fof;
        }

        // END-ConditionalProbabilityTable

        public override string ToString()
        {
            return "P(" + on + (parents.Count > 0 ? " | " + string.Join(", ", parents) : "") + ") = " + table;
        }

        private void checkEachRowTotalsOne()
        {
            int rowSize = on.getDomain().size();
            double[] values = table.getValues();
            for (int row = 0; row < values.Length / rowSize; row++)
            {
                double rowProb = 0;
                for (int j = 0; j < rowSize; j++)
                {
                    rowProb += values[row * rowSize + j];
                }
                if (Math.Abs(1 - rowProb) > ProbUtil.DEFAULT_ROUNDING_THRESHOLD)
                {
                    throw new ArgumentException("Row " + (row + 1) + " of CPT does not sum to 1.0.");
                }
            }
        }
    }
}
