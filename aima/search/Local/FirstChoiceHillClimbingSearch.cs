using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 4.1.1
     * (3rd Edition: Section 4.1.1, page 124).<br>
     * <br>
     * First-choice hill climbing implements stochastic hill climbing by
     * generating successors randomly until one is generated that is better than
     * the current state, which is a good strategy when a state has many
     * successors. The book gives no pseudocode for it; this is the
     * first_choice_hill_climbing of aima-python, which gives up after a given
     * number of tries without a better successor. As in
     * {@link HillClimbingSearch}, the VALUE of a state is minus its heuristic
     * cost estimate h, and the local maximum is given by
     * {@link #getLastSearchState()}.
     *
     * @author Donato Meoli
     */
    public class FirstChoiceHillClimbingSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly Random random;
        private readonly int tries;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();
        private HillClimbingSearch.SearchOutcome outcome = HillClimbingSearch.SearchOutcome.FAILURE;
        private Object lastState = null;

        public FirstChoiceHillClimbingSearch(HeuristicFunction hf) : this(hf, new Random())
        {

        }

        public FirstChoiceHillClimbingSearch(HeuristicFunction hf, Random random) : this(hf, random, 100)
        {

        }

        public FirstChoiceHillClimbingSearch(HeuristicFunction hf, Random random, int tries)
            : this(hf, random, tries, new NodeExpander())
        {

        }

        public FirstChoiceHillClimbingSearch(HeuristicFunction hf, Random random, int tries, NodeExpander nodeExpander)
        {
            this.hf = hf;
            this.random = random;
            this.tries = tries;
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
                List<Node> neighbors = nodeExpander.expand(current, p);
                metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
                Node better = null;
                for (int i = 0; i < tries && neighbors.Count > 0; i++)
                {
                    Node candidate = neighbors[random.Next(neighbors.Count)];
                    if (getValue(candidate) > currentValue)
                    {
                        better = candidate;
                        break;
                    }
                }
                if (better == null)
                {
                    lastState = current.State;
                    if (SearchUtils.isGoalState(p, current))
                    {
                        outcome = HillClimbingSearch.SearchOutcome.SOLUTION_FOUND;
                        return current;
                    }
                    return null;
                }
                current = better;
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
