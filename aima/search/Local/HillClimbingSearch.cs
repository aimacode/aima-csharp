using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 4.2.<br>
     * <br>
     * 
     * <pre>
     * function HILL-CLIMBING(problem) returns a state that is a local maximum
     *   current &lt;- problem.INITIAL
     *   while true do
     *     neighbor &lt;- a highest-valued successor state of current
     *     if VALUE(neighbor) &lt;= VALUE(current) then return current
     *     current &lt;- neighbor
     * </pre>
     * 
     * Figure 4.2 The hill-climbing search algorithm, which is the most basic
     * local search technique. At each step the current node is replaced by the
     * best neighbor.<br>
     * <br>
     * Here the VALUE of a state is minus its heuristic cost estimate h, so the
     * search climbs to the neighbor with the lowest h. The search returns the
     * actions which lead to the local maximum if it is a goal state, and failure
     * otherwise; the local maximum itself is given by {@link #getLastSearchState()}.
     * 
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Mike Stampone
     * @author Ruediger Lunde
     */
    public class HillClimbingSearch : SearchForActions
    {
        public enum SearchOutcome
        {
            FAILURE, SOLUTION_FOUND
        }

        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();
        private SearchOutcome outcome = SearchOutcome.FAILURE;
        private Object lastState = null;

        public HillClimbingSearch(HeuristicFunction hf) : this(hf, new NodeExpander())
        {

        }

        public HillClimbingSearch(HeuristicFunction hf, NodeExpander nodeExpander)
        {
            this.hf = hf;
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
        // function HILL-CLIMBING(problem) returns a state that is a local maximum
        public Node findNode(Problem p)
        {
            clearMetrics();
            outcome = SearchOutcome.FAILURE;
            // current <- problem.INITIAL
            Node current = nodeExpander.createRootNode(p.getInitialState());
            // while true do
            while (true)
            {
                metrics.set(METRIC_NODE_VALUE, getValue(current));
                List<Node> children = nodeExpander.expand(current, p);
                metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
                // neighbor <- a highest-valued successor state of current
                Node neighbor = getHighestValuedNodeFrom(children);
                // if VALUE(neighbor) <= VALUE(current) then return current
                if (neighbor == null || getValue(neighbor) <= getValue(current))
                {
                    lastState = current.State;
                    if (SearchUtils.isGoalState(p, current))
                    {
                        outcome = SearchOutcome.SOLUTION_FOUND;
                        return current;
                    }
                    return null;
                }
                // current <- neighbor
                current = neighbor;
            }
        }

        /** Returns SOLUTION_FOUND if the local maximum is a goal state. */
        public SearchOutcome getOutcome()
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

        private Node getHighestValuedNodeFrom(List<Node> children)
        {
            double highestValue = double.NegativeInfinity;
            Node nodeWithHighestValue = null;
            foreach (Node child in children)
            {
                double value = getValue(child);
                if (value > highestValue)
                {
                    highestValue = value;
                    nodeWithHighestValue = child;
                }
            }
            return nodeWithHighestValue;
        }

        private double getValue(Node n)
        {
            // assumption greater heuristic value => HIGHER on hill;
            // 0 == goal state; hence the minus sign
            return -hf.h(n.State);
        }

        private void clearMetrics()
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_NODE_VALUE, 0);
        }
    }
}
