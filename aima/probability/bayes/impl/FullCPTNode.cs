namespace aima.core.probability.bayes.impl
{
    /**
     * A finite node whose conditional distribution is a fully specified
     * conditional probability table. The values are given row by row, one row
     * for each assignment to the parents (the first parent varying slowest)
     * and one value in each row for each value of the variable, e.g. for
     * <i>Alarm</i> with parents <i>Burglary</i> and <i>Earthquake</i>:
     * P(a | b, e), P(&not;a | b, e), P(a | b, &not;e), ...
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class FullCPTNode : AbstractNode, FiniteNode
    {
        private readonly ConditionalProbabilityTable cpt;

        public FullCPTNode(RandomVariable rv, double[] values, params Node[] parents) : base(rv, parents)
        {
            RandomVariable[] conditionedOn = new RandomVariable[getParents().Count];
            int i = 0;
            foreach (Node p in getParents())
            {
                conditionedOn[i++] = p.getRandomVariable();
            }
            cpt = new CPT(rv, values, conditionedOn);
        }

        // START-Node

        public override ConditionalProbabilityDistribution getCPD()
        {
            return getCPT();
        }

        // END-Node

        // START-FiniteNode

        public ConditionalProbabilityTable getCPT()
        {
            return cpt;
        }

        // END-FiniteNode
    }
}
