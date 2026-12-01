using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 4.1.1
     * (3rd Edition: Section 4.1.1, page 124).<br>
     * <br>
     * Stochastic hill climbing chooses at random from among the uphill moves,
     * instead of taking the steepest one, and stops when no neighbor is better
     * than the current state. The book gives no pseudocode for it; this is the
     * stochastic_hill_climbing of aima-python. As in {@link HillClimbingSearch},
     * the VALUE of a state is minus its heuristic cost estimate h, and the search
     * returns the actions which lead to the local maximum if it is a goal state,
     * and failure otherwise; the local maximum itself is given by
     * {@link #getLastSearchState()}.
     *
     * @author Donato Meoli
     */
    public class StochasticHillClimbingSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly Random random;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();
        private HillClimbingSearch.SearchOutcome outcome = HillClimbingSearch.SearchOutcome.FAILURE;
        private Object lastState = null;

        public StochasticHillClimbingSearch(HeuristicFunction hf) : this(hf, new Random())
        {

        }

        public StochasticHillClimbingSearch(HeuristicFunction hf, Random random) : this(hf, random, new NodeExpander())
        {

        }

        public StochasticHillClimbingSearch(HeuristicFunction hf, Random random, NodeExpander nodeExpander)
        {
            this.hf = hf;
            this.random = random;
            this.nodeExpander = nodeExpander;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /**
         * Returns the node of the local maximum if its state is a goal state, and
         * null otherwise.
         */
        public Node findNode(Problem p)
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            outcome = HillClimbingSearch.SearchOutcome.FAILURE;
            Node current = nodeExpander.createRootNode(p.getInitialState());
            while (true)
            {
                double currentValue = getValue(current);
                metrics.set(METRIC_NODE_VALUE, currentValue);
                List<Node> uphill = nodeExpander.expand(current, p).Where(n => getValue(n) > currentValue).ToList();
                metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
                if (uphill.Count == 0)
                {
                    lastState = current.State;
                    if (SearchUtils.isGoalState(p, current))
                    {
                        outcome = HillClimbingSearch.SearchOutcome.SOLUTION_FOUND;
                        return current;
                    }
                    return null;
                }
                current = uphill[random.Next(uphill.Count)];
            }
        }

        /** Returns SOLUTION_FOUND if the local maximum is a goal state. */
        public HillClimbingSearch.SearchOutcome getOutcome()
        {
            return outcome;
        }

        /** Returns the local maximum found by the last search. */
        public Object getLastSearchState()
        {
            return lastState;
        }

        public NodeExpander getNodeExpander()
        {
            return nodeExpander;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        private double getValue(Node n)
        {
            return -hf.h(n.State);
        }
    }
}
