using System;
using System.Collections.Generic;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.hmm.impl
{
    /**
     * Default implementation of the HiddenMarkovModel interface.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class HMM : HiddenMarkovModel
    {
        private readonly RandomVariable stateVariable;
        private readonly FiniteDomain stateVariableDomain;
        private readonly Matrix transitionModel;
        private readonly Dictionary<object, Matrix> sensorModel;
        private readonly Matrix prior;

        /**
         * @param stateVariable
         *            the single discrete random variable that describes the
         *            states 1,...,S of the process.
         * @param transitionModel
         *            the S * S matrix <b>T</b> where <b>T</b><sub>ij</sub> =
         *            P(X<sub>t</sub> = j | X<sub>t-1</sub> = i).
         * @param sensorModel
         *            for each value e of the evidence, the S * S diagonal
         *            matrix of P(e | X<sub>t</sub> = i).
         * @param prior
         *            the prior distribution as a column vector.
         */
        public HMM(RandomVariable stateVariable, Matrix transitionModel, Dictionary<object, Matrix> sensorModel, Matrix prior)
        {
            if (!stateVariable.getDomain().isFinite())
            {
                throw new ArgumentException("State Variable for HHM must be finite.");
            }
            this.stateVariable = stateVariable;
            stateVariableDomain = (FiniteDomain)stateVariable.getDomain();
            if (transitionModel.getRowDimension() != transitionModel.getColumnDimension())
            {
                throw new ArgumentException("Transition Model row and column dimensions must match.");
            }
            if (stateVariableDomain.size() != transitionModel.getRowDimension())
            {
                throw new ArgumentException("Transition Model Matrix does not map correctly to the HMM's State Variable.");
            }
            this.transitionModel = transitionModel;
            foreach (Matrix smVal in sensorModel.Values)
            {
                if (smVal.getRowDimension() != smVal.getColumnDimension())
                {
                    throw new ArgumentException("Sensor Model row and column dimensions must match.");
                }
                if (stateVariableDomain.size() != smVal.getRowDimension())
                {
                    throw new ArgumentException("Sensor Model Matrix does not map correctly to the HMM's State Variable.");
                }
            }
            this.sensorModel = sensorModel;
            if (transitionModel.getRowDimension() != prior.getRowDimension() || prior.getColumnDimension() != 1)
            {
                throw new ArgumentException("Prior is not of the correct dimensions.");
            }
            this.prior = prior;
        }

        /**
         * @return the values as a column vector.
         */
        public static Matrix columnVector(double[] values)
        {
            double[][] rows = new double[values.Length][];
            for (int i = 0; i < values.Length; i++)
            {
                rows[i] = new double[] { values[i] };
            }
            return new Matrix(rows);
        }

        /**
         * @return the possible values of the state variable, in the order of
         *         the rows of the transition model.
         */
        public IList<object> getStates()
        {
            return stateVariableDomain.getPossibleValues();
        }

        /**
         * Samples a run of the process: X<sub>0</sub> from the prior (or from
         * the given weights over the states), then for t = 1, ..., steps a
         * transition and an evidence value drawn from the sensor model.
         *
         * @param steps
         *            the number of steps.
         * @param random
         *            the source of randomness.
         * @param start
         *            weights of X<sub>0</sub> over the states, not necessarily
         *            normalized, or null for the prior.
         * @param states
         *            on return, X<sub>1</sub>, ..., X<sub>steps</sub>.
         * @param evidence
         *            on return, e<sub>1</sub>, ..., e<sub>steps</sub>.
         */
        public void sample(int steps, Random random, double[] start, out List<object> states,
            out List<object> evidence)
        {
            int n = transitionModel.getRowDimension();
            List<object> symbols = new List<object>(sensorModel.Keys);
            double[] weights = start ?? prior.getRowPackedCopy();
            int i = draw(random, weights);
            states = new List<object>();
            evidence = new List<object>();
            for (int t = 0; t < steps; t++)
            {
                double[] row = new double[n];
                for (int j = 0; j < n; j++)
                {
                    row[j] = transitionModel.get(i, j);
                }
                i = draw(random, row);
                states.Add(stateVariableDomain.getValueAt(i));
                double[] likelihoods = new double[symbols.Count];
                for (int k = 0; k < symbols.Count; k++)
                {
                    likelihoods[k] = sensorModel[symbols[k]].get(i, i);
                }
                evidence.Add(symbols[draw(random, likelihoods)]);
            }
        }

        // an index drawn with probability proportional to its weight
        private static int draw(Random random, double[] weights)
        {
            double total = 0;
            foreach (double w in weights)
            {
                total += w;
            }
            double r = random.NextDouble() * total;
            int last = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] > 0)
                {
                    last = i;
                    r -= weights[i];
                    if (r < 0)
                    {
                        return i;
                    }
                }
            }
            return last;
        }

        /**
         * AIMA3e Exercise 15.9: the HMM of a process that follows one of
         * several HMMs, chosen at the start with the given probabilities and
         * kept for ever. Its states are the pairs (k, state of hmms[k]), its
         * transition model is block diagonal, and the filtered distribution
         * summed over each block is the posterior of each model.
         *
         * @param hmms
         *            the models.
         * @param weights
         *            the prior of each model, or null for uniform.
         * @return the mixture.
         */
        public static HMM mixture(IList<HMM> hmms, double[] weights = null)
        {
            int count = hmms.Count;
            List<object> states = new List<object>();
            List<int> offsets = new List<int>();
            foreach (HMM h in hmms)
            {
                offsets.Add(states.Count);
                foreach (object s in h.getStates())
                {
                    states.Add((offsets.Count - 1, s));
                }
            }
            int n = states.Count;
            double[][] T = new double[n][];
            double[] p = new double[n];
            for (int i = 0; i < n; i++)
            {
                T[i] = new double[n];
            }
            List<object> symbols = new List<object>();
            for (int k = 0; k < count; k++)
            {
                HMM h = hmms[k];
                int o = offsets[k], m = h.getStates().Count;
                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < m; j++)
                    {
                        T[o + i][o + j] = h.transitionModel.get(i, j);
                    }
                    p[o + i] = (weights == null ? 1.0 / count : weights[k]) * h.prior.get(i, 0);
                }
                foreach (object e in h.sensorModel.Keys)
                {
                    if (!symbols.Contains(e))
                    {
                        symbols.Add(e);
                    }
                }
            }
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>();
            foreach (object e in symbols)
            {
                Matrix O = new Matrix(n, n);
                for (int k = 0; k < count; k++)
                {
                    HMM h = hmms[k];
                    if (h.sensorModel.TryGetValue(e, out Matrix Ok))
                    {
                        for (int i = 0; i < h.getStates().Count; i++)
                        {
                            O.set(offsets[k] + i, offsets[k] + i, Ok.get(i, i));
                        }
                    }
                }
                sensor[e] = O;
            }
            RandVar state = new RandVar("Mixture", new ArbitraryTokenDomain(states.ToArray()));
            return new HMM(state, new Matrix(T), sensor, columnVector(p));
        }

        // START-HiddenMarkovModel

        public RandomVariable getStateVariable()
        {
            return stateVariable;
        }

        public Matrix getTransitionModel()
        {
            return transitionModel;
        }

        public Dictionary<object, Matrix> getSensorModel()
        {
            return sensorModel;
        }

        public Matrix getPrior()
        {
            return prior;
        }

        public Matrix getEvidence(List<AssignmentProposition> evidence)
        {
            if (evidence.Count != 1)
            {
                throw new ArgumentException("Only a single evidence observation value should be provided.");
            }
            Matrix e;
            if (!sensorModel.TryGetValue(evidence[0].getValue(), out e))
            {
                throw new ArgumentException("Evidence does not map to sensor model.");
            }
            return e;
        }

        public Matrix createUnitMessage()
        {
            double[] values = new double[stateVariableDomain.size()];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = 1.0;
            }
            return columnVector(values);
        }

        public Matrix convert(CategoricalDistribution fromCD)
        {
            return columnVector(fromCD.getValues());
        }

        public CategoricalDistribution convert(Matrix fromMessage)
        {
            return new ProbabilityTable(fromMessage.getRowPackedCopy(), stateVariable);
        }

        public List<CategoricalDistribution> convert(List<Matrix> matrixs)
        {
            List<CategoricalDistribution> cds = new List<CategoricalDistribution>();
            foreach (Matrix m in matrixs)
            {
                cds.Add(convert(m));
            }
            return cds;
        }

        public Matrix normalize(Matrix m)
        {
            return columnVector(Util.normalize(m.getRowPackedCopy()));
        }

        // END-HiddenMarkovModel
    }
}
