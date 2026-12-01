using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 4.1.3
     * (3rd Edition: Section 4.1.3, page 125).<br>
     * <br>
     * The local beam search keeps track of k states rather than just one. It
     * begins with k states; at each step all the successors of all k states are
     * generated. If any one is a goal, the algorithm halts. Otherwise, it selects
     * the k best successors from the complete list and repeats. The book gives no
     * pseudocode for it; as local_beam_search of aima-python, this
     * implementation also stops when the best successor is no better than the
     * best current state, or after a given number of iterations. The k initial
     * states are made by a generator, or are all the initial state of the
     * problem. As in {@link HillClimbingSearch}, the VALUE of a state is minus its
     * heuristic cost estimate h; ties among the successors are broken in favour of
     * the first generated.
     *
     * @author Donato Meoli
     */
    public class LocalBeamSearch : Search
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly int k;
        private readonly Func<Object> newState;
        private readonly int iterations;
        private readonly NodeExpander nodeExpander = new NodeExpander();
        private readonly Metrics metrics = new Metrics();
        private HillClimbingSearch.SearchOutcome outcome = HillClimbingSearch.SearchOutcome.FAILURE;
        private Object lastState = null;

        public LocalBeamSearch(HeuristicFunction hf, int k) : this(hf, k, null)
        {

        }

        public LocalBeamSearch(HeuristicFunction hf, int k, Func<Object> newState) : this(hf, k, newState, 1000)
        {

        }

        /**
         * @param hf
         *            the heuristic cost estimate h, whose opposite is the VALUE.
         * @param k
         *            the number of states kept.
         * @param newState
         *            the generator of the k initial states, or null to start k
         *            times from the initial state of the problem.
         * @param iterations
         *            the maximum number of steps.
         */
        public LocalBeamSearch(HeuristicFunction hf, int k, Func<Object> newState, int iterations)
        {
            this.hf = hf;
            this.k = k;
            this.newState = newState;
            this.iterations = iterations;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /**
         * Returns the goal node found, or null if the search stopped without
         * generating a goal; the best state found is given by
         * {@link #getLastSearchState()}.
         */
        public Node findNode(Problem p)
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            outcome = HillClimbingSearch.SearchOutcome.FAILURE;
            List<Node> current = new List<Node>();
            for (int i = 0; i < k; i++)
            {
                current.Add(nodeExpander.createRootNode(newState != null ? newState() : p.getInitialState()));
            }
            foreach (Node node in current)
            {
                if (SearchUtils.isGoalState(p, node))
                {
                    return found(node);
                }
            }
            for (int i = 0; i < iterations; i++)
            {
                List<Node> successors = new List<Node>();
                foreach (Node node in current)
                {
                    successors.AddRange(nodeExpander.expand(node, p));
                }
                metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
                if (successors.Count == 0)
                {
                    break;
                }
                foreach (Node node in successors)
                {
                    if (SearchUtils.isGoalState(p, node))
                    {
                        return found(node);
                    }
                }
                // OrderByDescending is stable, so ties keep the order of generation
                List<Node> best = successors.OrderByDescending(n => getValue(n)).Take(k).ToList();
                if (getValue(best[0]) <= current.Max(n => getValue(n)))
                {
                    break;
                }
                current = best;
            }
            Node bestNode = current.OrderByDescending(n => getValue(n)).First();
            lastState = bestNode.State;
            metrics.set(METRIC_NODE_VALUE, getValue(bestNode));
            return null;
        }

        /** Returns SOLUTION_FOUND if the search generated a goal state. */
        public HillClimbingSearch.SearchOutcome getOutcome()
        {
            return outcome;
        }

        /** Returns the goal state, or the best state found by the last search. */
        public Object getLastSearchState()
        {
            return lastState;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        private Node found(Node node)
        {
            outcome = HillClimbingSearch.SearchOutcome.SOLUTION_FOUND;
            lastState = node.State;
            metrics.set(METRIC_NODE_VALUE, getValue(node));
            return node;
        }

        private double getValue(Node n)
        {
            return -hf.h(n.State);
        }
    }
}
