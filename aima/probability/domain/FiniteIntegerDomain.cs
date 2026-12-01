using System.Linq;

namespace aima.core.probability.domain
{
    /**
     * A finite domain of integers, e.g. {1,...,6} for a die.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class FiniteIntegerDomain : AbstractFiniteDomain
    {
        public FiniteIntegerDomain(params int[] values) : base(values.Select(v => (object)v))
        {

        }

        public override bool isOrdered()
        {
            return true;
        }
    }
}
