using aima.core.probability.domain;

namespace aima.core.probability
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2 (3rd
     * Edition: page 486).<br>
     * <br>
     * Variables in probability theory are called random variables and their
     * names begin with an uppercase letter. Every random variable has a domain,
     * the set of possible values it can take on.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface RandomVariable
    {
        /**
         * @return the name used to uniquely identify this variable.
         */
        string getName();

        /**
         * @return the set of possible values the random variable can take on.
         */
        Domain getDomain();
    }
}
