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
