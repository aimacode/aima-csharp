using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 4.1.1
     * (3rd Edition: Section 4.1.1, page 124).<br>
     * <br>
     * Random-restart hill climbing "conducts a series of hill-climbing searches
     * from randomly generated initial states, until a goal is found". The book
     * gives no pseudocode for it; as random_restart_hill_climbing of aima-python,
     * this implementation runs at most a given number of searches of
     * {@link HillClimbingSearch} from the initial states made by a generator, and
     * keeps the best local maximum found. The search stops at the first local
     * maximum which is a goal state; then {@link #search(Problem)} returns the
     * actions which lead to it from {@link #getLastInitialState()}, otherwise it
     * returns failure. The best state found is given by
     * {@link #getLastSearchState()}.
     *
     * @author Donato Meoli
     */
    public class RandomRestartHillClimbingSearch : Search
    {
        public const String METRIC_RESTARTS = "restarts";
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly Func<Object> newState;
        private readonly int restarts;
        private readonly Metrics metrics = new Metrics();
        private HillClimbingSearch.SearchOutcome outcome = HillClimbingSearch.SearchOutcome.FAILURE;
        private Object lastState = null;
        private Object lastInitialState = null;

        /**
         * @param hf
         *            the heuristic cost estimate h, whose opposite is the VALUE.
         * @param newState
         *            the generator of the random initial states.
         * @param restarts
         *            the maximum number of hill-climbing searches.
         */
        public RandomRestartHillClimbingSearch(HeuristicFunction hf, Func<Object> newState, int restarts)
        {
            this.hf = hf;
            this.newState = newState;
            this.restarts = restarts;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /**
         * Returns the node of the first local maximum which is a goal state, or
         * null if no search found a goal.
         */
        public Node findNode(Problem p)
        {
            metrics.set(METRIC_RESTARTS, 0);
            metrics.set(METRIC_NODES_EXPANDED, 0);
            outcome = HillClimbingSearch.SearchOutcome.FAILURE;
            lastState = null;
            lastInitialState = null;
            int expanded = 0;
            for (int i = 0; i < restarts; i++)
            {
                Object initial = newState();
                Problem restart = new Problem(initial, p.getActionsFunction(), p.getResultFunction(),
                    p.getGoalTest(), p.getStepCostFunction());
                HillClimbingSearch hillClimbing = new HillClimbingSearch(hf);
                Node node = hillClimbing.findNode(restart);
                expanded += hillClimbing.getNodeExpander().getNumOfExpandCalls();
                metrics.set(METRIC_RESTARTS, i + 1);
                metrics.set(METRIC_NODES_EXPANDED, expanded);
                Object state = hillClimbing.getLastSearchState();
                if (lastState == null || -hf.h(state) > -hf.h(lastState))
                {
                    lastState = state;
                    lastInitialState = initial;
                    metrics.set(METRIC_NODE_VALUE, -hf.h(state));
                }
                if (node != null)
                {
                    lastState = state;
                    lastInitialState = initial;
                    metrics.set(METRIC_NODE_VALUE, -hf.h(state));
                    outcome = HillClimbingSearch.SearchOutcome.SOLUTION_FOUND;
                    return node;
                }
            }
            return null;
        }

        /** Returns SOLUTION_FOUND if a local maximum was a goal state. */
        public HillClimbingSearch.SearchOutcome getOutcome()
        {
            return outcome;
        }

        /** Returns the best local maximum found by the last search. */
        public Object getLastSearchState()
        {
            return lastState;
        }

        /** Returns the initial state of the search which found the best local maximum. */
        public Object getLastInitialState()
        {
            return lastInitialState;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }
    }
}
