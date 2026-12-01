using System.Collections.Generic;

namespace aima.core.probability
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.3.2
     * (3rd Edition: page 524).<br>
     * <br>
     * The intermediate results of variable elimination are matrices called
     * <b>factors</b>, one value for each assignment to their argument
     * variables, which are combined by the pointwise product and summed out.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface Factor
    {
        /**
         * @return the argument variables of the factor, in order.
         */
        IList<RandomVariable> getArgumentVariables();

        /**
         * @return true if the variable is an argument of the factor.
         */
        bool contains(RandomVariable rv);

        /**
         * @return the values of the factor (not a copy).
         */
        double[] getValues();

        /**
         * @return the factor over the remaining variables obtained by adding
         *         up the submatrices formed by fixing the given variables to
         *         each of their values in turn.
         */
        Factor sumOut(params RandomVariable[] vars);

        /**
         * @return the pointwise product of this factor and the multiplier,
         *         over the union of their variables.
         */
        Factor pointwiseProduct(Factor multiplier);

        /**
         * @return the pointwise product of this factor and the multiplier, with
         *         its variables in the order given (they must be the union of
         *         the variables of the two factors).
         */
        Factor pointwiseProductPOS(Factor multiplier, params RandomVariable[] prodVarOrder);
    }
}
