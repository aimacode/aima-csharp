using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 4.4 (3rd
     * Edition: Figure 4.5).<br>
     * <br>
     * 
     * <pre>
     * function SIMULATED-ANNEALING(problem, schedule) returns a solution state
     *   current &lt;- problem.INITIAL
     *   for t = 1 to infinity do
     *     T &lt;- schedule(t)
     *     if T = 0 then return current
     *     next &lt;- a randomly selected successor of current
     *     dE &lt;- VALUE(current) - VALUE(next)
     *     if dE &gt; 0 then current &lt;- next
     *     else current &lt;- next only with probability e^(-dE/T)
     * </pre>
     * 
     * Figure 4.4 The simulated annealing algorithm, a version of stochastic hill
     * climbing where some downhill moves are allowed. The schedule input
     * determines the value of the "temperature" T as a function of time.<br>
     * <br>
     * Here a minimum of the energy is searched, the energy of a state being its
     * heuristic cost estimate h (so that heuristic functions can be used without
     * changing their sign): the move to next is taken if it lowers the energy,
     * and otherwise with probability e^(-dE/T), where dE = h(next) - h(current)
     * is the increase of the energy. The successors are drawn from the given
     * random number generator, so that a seeded one gives reproducible runs.
     * 
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Mike Stampone
     * @author Ruediger Lunde
     */
    public class SimulatedAnnealingSearch : SearchForActions
    {
        public enum SearchOutcome
        {
            FAILURE, SOLUTION_FOUND
        }

        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_TEMPERATURE = "temp";
        public const String METRIC_NODE_VALUE = "nodeValue";

        private readonly HeuristicFunction hf;
        private readonly Scheduler scheduler;
        private readonly Random random;
        private readonly NodeExpander nodeExpander = new NodeExpander();
        private readonly Metrics metrics = new Metrics();
        private SearchOutcome outcome = SearchOutcome.FAILURE;
        private Object lastState = null;

        public SimulatedAnnealingSearch(HeuristicFunction hf) : this(hf, new Scheduler())
        {

        }

        public SimulatedAnnealingSearch(HeuristicFunction hf, Scheduler scheduler) : this(hf, scheduler, new Random())
        {

        }

        public SimulatedAnnealingSearch(HeuristicFunction hf, Scheduler scheduler, Random random)
        {
            this.hf = hf;
            this.scheduler = scheduler;
            this.random = random;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        /**
         * Returns the node current when the temperature reaches 0, as Figure 4.4
         * does, whether or not its state passes the goal test; the outcome
         * records that test (SOLUTION_FOUND only for a goal state).
         */
        // function SIMULATED-ANNEALING(problem, schedule) returns a solution state
        public Node findNode(Problem p)
        {
            clearMetrics();
            outcome = SearchOutcome.FAILURE;
            // current <- problem.INITIAL
            Node current = nodeExpander.createRootNode(p.getInitialState());
            // for t = 1 to infinity do
            for (int timeStep = 0; ; timeStep++)
            {
                // T <- schedule(t)
                double temperature = scheduler.getTemp(timeStep);
                // if T = 0 then return current
                if (temperature == 0.0)
                {
                    lastState = current.State;
                    if (SearchUtils.isGoalState(p, current))
                    {
                        outcome = SearchOutcome.SOLUTION_FOUND;
                    }
                    return current;
                }
                updateMetrics(temperature, getEnergy(current));
                List<Node> children = nodeExpander.expand(current, p);
                metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
                if (children.Count > 0)
                {
                    // next <- a randomly selected successor of current
                    Node next = children[random.Next(children.Count)];
                    // dE <- energy(next) - energy(current)
                    double deltaE = getEnergy(next) - getEnergy(current);
                    // if dE < 0 then current <- next
                    // else current <- next only with probability e^(-dE/T)
                    if (deltaE < 0.0 || random.NextDouble() <= probabilityOfAcceptance(temperature, deltaE))
                    {
                        current = next;
                    }
                }
            }
        }

        /** Returns e^(-dE/T), the probability of accepting a move which raises the energy by dE. */
        public double probabilityOfAcceptance(double temperature, double deltaE)
        {
            return Math.Exp(-deltaE / temperature);
        }

        /** Returns SOLUTION_FOUND if the final state is a goal state. */
        public SearchOutcome getOutcome()
        {
            return outcome;
        }

        /** Returns the final state of the last search. */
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

        private double getEnergy(Node n)
        {
            return hf.h(n.State);
        }

        private void updateMetrics(double temperature, double value)
        {
            metrics.set(METRIC_TEMPERATURE, temperature);
            metrics.set(METRIC_NODE_VALUE, value);
        }

        private void clearMetrics()
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_TEMPERATURE, 0);
            metrics.set(METRIC_NODE_VALUE, 0);
        }
    }
}
