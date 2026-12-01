using System.Collections.Generic;

namespace aima.core.probability.domain
{
    /**
     * A domain over a countable and finite set of values, which have a
     * consistent ordering (whether they are ordered by value or not).
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface FiniteDomain : Domain
    {
        /**
         * @return the possible values of this domain, in their consistent
         *         order.
         */
        IList<object> getPossibleValues();

        /**
         * @param value
         *            a value of the domain.
         * @return the offset (starting from 0) of the value in the consistent
         *         order of the possible values.
         * @exception ArgumentException
         *                if the value is not a value of the domain.
         */
        int getOffset(object value);

        /**
         * @param offset
         *            an offset into the consistent order of the domain.
         * @return the value at the offset, null if the offset is not valid.
         */
        object getValueAt(int offset);
    }
}
