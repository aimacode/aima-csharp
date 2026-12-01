using System.Collections.Generic;
using aima.core.probability.hmm;
using aima.core.probability.hmm.impl;
using aima.core.util;

namespace aima.core.probability.example
{
    /**
     * The hidden Markov models of the examples of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class HMMExampleFactory
    {
        /**
         * The umbrella world of Figure 14.2 of the 4th edition (15.2 of the
         * 3rd), with the matrices of Section 14.3.1 (15.3.1).
         */
        public static HiddenMarkovModel getUmbrellaWorldModel()
        {
            Matrix transitionModel = new Matrix(new double[][]
            {
                new double[] { 0.7, 0.3 },
                new double[] { 0.3, 0.7 }
            });
            Dictionary<object, Matrix> sensorModel = new Dictionary<object, Matrix>();
            sensorModel[true] = new Matrix(new double[][]
            {
                new double[] { 0.9, 0.0 },
                new double[] { 0.0, 0.2 }
            });
            sensorModel[false] = new Matrix(new double[][]
            {
                new double[] { 0.1, 0.0 },
                new double[] { 0.0, 0.8 }
            });
            Matrix prior = HMM.columnVector(new double[] { 0.5, 0.5 });
            return new HMM(ExampleRV.RAIN_t_RV, transitionModel, sensorModel, prior);
        }
    }
}
