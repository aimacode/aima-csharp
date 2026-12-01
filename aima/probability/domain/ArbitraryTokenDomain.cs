namespace aima.core.probability.domain
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 12.2 (3rd
     * Edition: page 486).<br>
     * <br>
     * As in CSPs, domains can be sets of arbitrary tokens; we might choose the
     * domain of <i>Age</i> to be {<i>juvenile, teen, adult</i>} and the domain
     * of <i>Weather</i> might be {<i>sun, rain, cloud, snow</i>}.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class ArbitraryTokenDomain : AbstractFiniteDomain
    {
        private readonly bool ordered;

        public ArbitraryTokenDomain(params object[] values) : this(false, values)
        {

        }

        public ArbitraryTokenDomain(bool ordered, params object[] values) : base(values)
        {
            this.ordered = ordered;
        }

        public override bool isOrdered()
        {
            return ordered;
        }
    }
}
