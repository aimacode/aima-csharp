using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.14.<br>
     * <br>
     * 
     * <pre>
     * function BIBF-SEARCH(problemF, fF, problemB, fB) returns a solution node, or failure
     *   nodeF &lt;- NODE(problemF.INITIAL)   // Node for a start state
     *   nodeB &lt;- NODE(problemB.INITIAL)   // Node for a goal state
     *   frontierF &lt;- a priority queue ordered by fF, with nodeF as an element
     *   frontierB &lt;- a priority queue ordered by fB, with nodeB as an element
     *   reachedF &lt;- a lookup table, with one key nodeF.STATE and value nodeF
     *   reachedB &lt;- a lookup table, with one key nodeB.STATE and value nodeB
     *   solution &lt;- failure
     *   while not TERMINATED(solution, frontierF, frontierB) do
     *     if fF(TOP(frontierF)) &lt; fB(TOP(frontierB)) then
     *       solution &lt;- PROCEED(F, problemF, frontierF, reachedF, reachedB, solution)
     *     else solution &lt;- PROCEED(B, problemB, frontierB, reachedB, reachedF, solution)
     *   return solution
     * 
     * function PROCEED(dir, problem, frontier, reached, reached2, solution) returns a solution
     *   // Expand node on frontier; check against the other frontier in reached2.
     *   // The variable "dir" is the direction: either F for forward or B for backward.
     *   node &lt;- POP(frontier)
     *   for each child in EXPAND(problem, node) do
     *     s &lt;- child.STATE
     *     if s not in reached or PATH-COST(child) &lt; PATH-COST(reached[s]) then
     *       reached[s] &lt;- child
     *       add child to frontier
     *       if s is in reached2 then
     *         solution2 &lt;- JOIN-NODES(dir, child, reached2[s]))
     *         if PATH-COST(solution2) &lt; PATH-COST(solution) then
     *           solution &lt;- solution2
     *   return solution
     * </pre>
     * 
     * Figure 3.14 Bidirectional best-first search keeps two frontiers and two
     * tables of reached states. When a path in one frontier reaches a state that
     * was also reached in the other half of the search, the two paths are joined
     * (by the function JOIN-NODES) to form a solution. The first solution we get
     * is not guaranteed to be the best; the function TERMINATED determines when
     * to stop looking for new solutions.<br>
     * <br>
     * The problem must be a {@link BidirectionalProblem}, whose reverse problem
     * searches backward from the goal state. TERMINATED holds when a frontier is
     * empty (every path from the start, or to the goal, has then been joined with
     * the other half), or when the cost of the solution is not greater than the
     * larger of the f-values of the two top nodes; this stops at the optimal
     * solution if fF and fB never overestimate the cost of a solution through a
     * node (e.g., the path cost, which is the default and gives bidirectional
     * uniform-cost search, or the path cost plus an admissible heuristic), since
     * a path which was not joined yet goes through a node of each frontier.
     * JOIN-NODES follows the backward path from the meeting state to the goal state and, for
     * each of its steps, looks for the action of the original problem which
     * performs it; it fails if some step cannot be reversed.
     * 
     * @author Donato Meoli
     */
    public class BidirectionalBestFirstSearch : SearchForActions
    {
        public const String METRIC_NODES_EXPANDED = "nodesExpanded";
        public const String METRIC_PATH_COST = "pathCost";

        private readonly EvaluationFunction fF;
        private readonly EvaluationFunction fB;
        private readonly NodeExpander nodeExpander;
        private readonly Metrics metrics = new Metrics();

        /** Bidirectional uniform-cost search: both frontiers are ordered by path cost. */
        public BidirectionalBestFirstSearch() : this(new PathCostEvaluationFunction(), new PathCostEvaluationFunction())
        {

        }

        public BidirectionalBestFirstSearch(EvaluationFunction fF, EvaluationFunction fB)
            : this(fF, fB, new NodeExpander())
        {

        }

        public BidirectionalBestFirstSearch(EvaluationFunction fF, EvaluationFunction fB, NodeExpander nodeExpander)
        {
            this.fF = fF;
            this.fB = fB;
            this.nodeExpander = nodeExpander;
        }

        public List<agent.Action> search(Problem p)
        {
            Node node = findNode(p);
            return node != null ? SearchUtils.getSequenceOfActions(node) : SearchUtils.failure();
        }

        // function BIBF-SEARCH(problemF, fF, problemB, fB) returns a solution
        // node, or failure
        public Node findNode(Problem p)
        {
            clearMetrics();
            BidirectionalProblem bp = (BidirectionalProblem)p;
            Problem problemF = bp.getOriginalProblem();
            Problem problemB = bp.getReverseProblem();
            // nodeF <- NODE(problemF.INITIAL)
            Node nodeF = nodeExpander.createRootNode(problemF.getInitialState());
            // nodeB <- NODE(problemB.INITIAL)
            Node nodeB = nodeExpander.createRootNode(problemB.getInitialState());
            // missing in pseudocode: the start state can be the goal state
            if (SearchUtils.isGoalState(problemF, nodeF))
            {
                return nodeF;
            }
            // frontierF <- a priority queue ordered by fF, with nodeF as an element
            Frontier frontierF = QueueFactory.createPriorityQueue(fF.f);
            frontierF.add(nodeF);
            // frontierB <- a priority queue ordered by fB, with nodeB as an element
            Frontier frontierB = QueueFactory.createPriorityQueue(fB.f);
            frontierB.add(nodeB);
            // reachedF <- a lookup table, with one key nodeF.STATE and value nodeF
            Dictionary<Object, Node> reachedF = new Dictionary<Object, Node> { [nodeF.State] = nodeF };
            // reachedB <- a lookup table, with one key nodeB.STATE and value nodeB
            Dictionary<Object, Node> reachedB = new Dictionary<Object, Node> { [nodeB.State] = nodeB };
            // solution <- failure
            Node solution = null;
            // while not TERMINATED(solution, frontierF, frontierB) do
            while (!terminated(solution, frontierF, frontierB))
            {
                // if fF(TOP(frontierF)) < fB(TOP(frontierB)) then
                if (fF.f(frontierF.peek()) < fB.f(frontierB.peek()))
                {
                    // solution <- PROCEED(F, problemF, frontierF, reachedF, reachedB, solution)
                    solution = proceed(true, problemF, frontierF, reachedF, reachedB, solution, problemF);
                }
                else
                {
                    // else solution <- PROCEED(B, problemB, frontierB, reachedB, reachedF, solution)
                    solution = proceed(false, problemB, frontierB, reachedB, reachedF, solution, problemF);
                }
            }
            if (solution != null)
            {
                metrics.set(METRIC_PATH_COST, solution.PathCost);
            }
            // return solution
            return solution;
        }

        public NodeExpander getNodeExpander()
        {
            return nodeExpander;
        }

        public Metrics getMetrics()
        {
            metrics.set(METRIC_NODES_EXPANDED, nodeExpander.getNumOfExpandCalls());
            return metrics;
        }

        private bool terminated(Node solution, Frontier frontierF, Frontier frontierB)
        {
            if (frontierF.isEmpty() || frontierB.isEmpty())
            {
                return true;
            }
            return solution != null
                && solution.PathCost <= Math.Max(fF.f(frontierF.peek()), fB.f(frontierB.peek()));
        }

        // function PROCEED(dir, problem, frontier, reached, reached2, solution)
        // returns a solution
        private Node proceed(bool forward, Problem problem, Frontier frontier, Dictionary<Object, Node> reached,
            Dictionary<Object, Node> reached2, Node solution, Problem problemF)
        {
            // node <- POP(frontier)
            Node node = frontier.remove();
            // for each child in EXPAND(problem, node) do
            foreach (Node child in nodeExpander.expand(node, problem))
            {
                // s <- child.STATE
                Object s = child.State;
                // if s not in reached or PATH-COST(child) < PATH-COST(reached[s]) then
                if (!reached.TryGetValue(s, out Node old) || child.PathCost < old.PathCost)
                {
                    // reached[s] <- child
                    reached[s] = child;
                    // add child to frontier
                    frontier.add(child);
                    // if s is in reached2 then
                    if (reached2.TryGetValue(s, out Node other))
                    {
                        // solution2 <- JOIN-NODES(dir, child, reached2[s]))
                        Node solution2 = forward ? joinNodes(nodeExpander, problemF, child, other)
                            : joinNodes(nodeExpander, problemF, other, child);
                        // if PATH-COST(solution2) < PATH-COST(solution) then
                        if (solution2 != null && (solution == null || solution2.PathCost < solution.PathCost))
                        {
                            // solution <- solution2
                            solution = solution2;
                        }
                    }
                }
            }
            // return solution
            return solution;
        }

        /**
         * Computes a node whose sequence of parents corresponds to a sequence of
         * actions which leads from the initial state of the original problem to
         * the state of nodeF and then to the initial state of the reverse
         * problem, following reverse actions to the parents of nodeB. Returns null
         * if some step of the backward path cannot be reversed.
         */
        internal static Node joinNodes(NodeExpander nodeExpander, Problem problemF, Node nodeF, Node nodeB)
        {
            Node result = nodeF;
            for (Node revNode = nodeB; revNode.Parent != null; revNode = revNode.Parent)
            {
                Object currState = revNode.State;
                Object nextState = revNode.Parent.State;
                agent.Action action = getReverseAction(problemF, currState, nextState);
                if (action == null)
                {
                    return null;
                }
                double stepCost = problemF.getStepCostFunction().c(currState, action, nextState);
                result = nodeExpander.createNode(nextState, result, action, stepCost);
            }
            return result;
        }

        /**
         * Returns the action of the original problem which leads from currState to
         * nextState, if there is one.
         */
        private static agent.Action getReverseAction(Problem problemF, Object currState, Object nextState)
        {
            foreach (agent.Action action in problemF.getActionsFunction().actions(currState))
            {
                if (nextState.Equals(problemF.getResultFunction().result(currState, action)))
                {
                    return action;
                }
            }
            return null;
        }

        private void clearMetrics()
        {
            nodeExpander.resetCounter();
            metrics.set(METRIC_NODES_EXPANDED, 0);
            metrics.set(METRIC_PATH_COST, 0);
        }

        /** The evaluation function f(n) = g(n). */
        public class PathCostEvaluationFunction : EvaluationFunction
        {
            public double f(Node n)
            {
                return n.PathCost;
            }
        }
    }
}
