using aima.core.probability.proposition;

namespace aima.core.probability.bayes.approx
{
    /**
     * Approximate inference in Bayesian networks by sampling: an estimate of
     * the posterior distribution of the query variables given the evidence.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface BayesSampleInference
    {
        /**
         * @param X
         *            the query variables.
         * @param observedEvidence
         *            observed values for variables E.
         * @param bn
         *            a Bayes net with variables {X} &cup; E &cup; Y (Y = hidden
         *            variables).
         * @param N
         *            the total number of samples to be generated.
         * @return an estimate of <b>P</b>(X | e).
         */
        CategoricalDistribution ask(RandomVariable[] X, AssignmentProposition[] observedEvidence, BayesianNetwork bn, int N);
    }
}
