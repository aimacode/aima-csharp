using System.Collections.Generic;
using aima.core.probability.proposition;
using aima.core.util;

namespace aima.core.probability.hmm
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 14.3
     * (3rd Edition: page 578).<br>
     * <br>
     * A hidden Markov model, or HMM, is a temporal probabilistic model in
     * which the state of the process is described by a single discrete random
     * variable, whose possible values are the possible states of the world.
     * This allows a simple and elegant matrix implementation of the basic
     * algorithms.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public interface HiddenMarkovModel
    {
        /**
         * @return the single discrete random variable that describes the state
         *         of the process.
         */
        RandomVariable getStateVariable();

        /**
         * The transition model <b>P</b>(X<sub>t</sub> | X<sub>t-1</sub>) is
         * an S * S matrix <b>T</b> where <b>T</b><sub>ij</sub> =
         * P(X<sub>t</sub> = j | X<sub>t-1</sub> = i).
         *
         * @return the transition model in matrix form.
         */
        Matrix getTransitionModel();

        /**
         * The sensor model P(e<sub>t</sub> | X<sub>t</sub> = i) for each state
         * i, placed in an S * S diagonal matrix for each value of the
         * evidence.
         *
         * @return the sensor model in matrix form.
         */
        Dictionary<object, Matrix> getSensorModel();

        /**
         * @return the prior distribution as a column vector.
         */
        Matrix getPrior();

        /**
         * @param evidence
         *            the evidence assignment e (a single observation).
         * @return the matrix of the sensor model for the evidence.
         */
        Matrix getEvidence(List<AssignmentProposition> evidence);

        /**
         * @return a new column vector with all values set to 1.0.
         */
        Matrix createUnitMessage();

        /**
         * @return the distribution as a column vector.
         */
        Matrix convert(CategoricalDistribution fromCD);

        /**
         * @return the column vector as a distribution over the state variable.
         */
        CategoricalDistribution convert(Matrix fromMessage);

        /**
         * @return the column vectors as distributions over the state variable.
         */
        List<CategoricalDistribution> convert(List<Matrix> matrixs);

        /**
         * @return a normalized copy of the column vector.
         */
        Matrix normalize(Matrix m);
    }
}
