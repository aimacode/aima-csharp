namespace aima.core.probability.domain
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2 (3rd
     * Edition: page 486).<br>
     * <br>
     * A Boolean random variable has the domain {true, false}, in this order.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class BooleanDomain : AbstractFiniteDomain
    {
        public BooleanDomain() : base(new object[] { true, false })
        {

        }

        public override bool isOrdered()
        {
            return false;
        }
    }
}
