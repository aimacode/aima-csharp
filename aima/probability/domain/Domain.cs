namespace aima.core.probability.domain
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2 (3rd
     * Edition: page 486).<br>
     * <br>
     * Every random variable has a <b>domain</b>, the set of possible values it
     * can take on. The domain of <i>Total</i> for two dice is the set
     * {2,...,12} and the domain of Die<sub>1</sub> is {1,...,6}. A Boolean
     * random variable has the domain {true, false}.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface Domain
    {
        /**
         * @return true if the domain is finite, false otherwise (i.e. discrete,
         *         like the integers, or continuous, like the reals).
         */
        bool isFinite();

        /**
         * @return !isFinite().
         */
        bool isInfinite();

        /**
         * @return the size of the domain, only applicable if isFinite().
         */
        int size();

        /**
         * @return true if the values of the domain are ordered.
         */
        bool isOrdered();
    }
}
