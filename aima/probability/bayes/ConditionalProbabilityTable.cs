using aima.core.probability.proposition;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.1
     * (3rd Edition: page 512).<br>
     * <br>
     * A conditional probability table, or CPT, represents the conditional
     * distribution of a discrete (finite) random variable. Each row of a CPT
     * contains the conditional probability of each value of the node for a
     * <b>conditioning case</b>.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface ConditionalProbabilityTable : ConditionalProbabilityDistribution
    {
        /**
         * @param evidence
         *            observed values, which may include variables that are not
         *            in the table.
         * @return the factor over the variables of the table that are not
         *         evidence, with the evidence variables fixed to their values.
         */
        Factor getFactorFor(params AssignmentProposition[] evidence);
    }
}
