using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 5.11.<br>
     * <br>
     * 
     * <pre>
     * function MONTE-CARLO-TREE-SEARCH(state) returns an action
     *   tree &lt;- NODE(state)
     *   while IS-TIME-REMAINING() do
     *     leaf &lt;- SELECT(tree)
     *     child &lt;- EXPAND(leaf)
     *     result &lt;- SIMULATE(child)
     *     BACK-PROPAGATE(result, child)
     *   return the move in ACTIONS(state) whose node has highest number of playouts
     * </pre>
     * 
     * Figure 5.11 The Monte Carlo tree search algorithm. A game tree, tree, is
     * initialized, and then we repeat a cycle of SELECT / EXPAND / SIMULATE /
     * BACK-PROPAGATE until we run out of time, and return the move that led to
     * the node with the highest number of playouts.<br>
     * <br>
     * The time is given as a number of iterations. SELECT descends from the root
     * through fully expanded nodes, choosing each time the child with the highest
     * UCB1 value U(n)/N(n) + C * sqrt(log N(PARENT(n)) / N(n)), where N(n) is the
     * number of playouts through n and U(n) the total utility they gave to the
     * player who made the move leading to n (so that each player picks its own
     * best move); EXPAND adds a child for an untried move; SIMULATE plays random
     * moves up to a terminal state; and BACK-PROPAGATE updates N and U of the
     * nodes on the path to the root. The utilities are assumed to lie in [0, 1]
     * (1 for a win, 0.5 for a draw, 0 for a loss), for which C = sqrt(2) is the
     * usual choice. The random choices are drawn from the given random number
     * generator, so that a seeded one gives reproducible decisions.
     * 
     * @author Donato Meoli
     * @author Suyash Jain
     * 
     * @param <S>
     *            Type which is used for states in the game.
     * @param <A>
     *            Type which is used for actions in the game.
     * @param <P>
     *            Type which is used for players in the game.
     */
    public class MonteCarloTreeSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const String METRICS_TREE_SIZE = "treeSize";
        public const String METRICS_ITERATIONS = "iterations";

        private readonly Game<S, A, P> game;
        private readonly int iterations;
        private readonly double explorationConstant;
        private readonly Random random;
        private Metrics metrics = new Metrics();

        public MonteCarloTreeSearch(Game<S, A, P> game, int iterations) : this(game, iterations, new Random())
        {

        }

        public MonteCarloTreeSearch(Game<S, A, P> game, int iterations, Random random)
            : this(game, iterations, Math.Sqrt(2), random)
        {

        }

        public MonteCarloTreeSearch(Game<S, A, P> game, int iterations, double explorationConstant, Random random)
        {
            this.game = game;
            this.iterations = iterations;
            this.explorationConstant = explorationConstant;
            this.random = random;
        }

        // function MONTE-CARLO-TREE-SEARCH(state) returns an action
        public A makeDecision(S state)
        {
            metrics = new Metrics();
            // tree <- NODE(state)
            TreeNode tree = new TreeNode(state, null, default(A), MinimaxSearch<S, A, P>.legalActionsOf(game, state));
            int treeSize = 1;
            // while IS-TIME-REMAINING() do
            for (int i = 0; i < iterations; i++)
            {
                // leaf <- SELECT(tree)
                TreeNode leaf = select(tree);
                // child <- EXPAND(leaf)
                TreeNode child = expand(leaf);
                if (child != leaf)
                {
                    treeSize++;
                }
                // result <- SIMULATE(child)
                S result = simulate(child.state);
                // BACK-PROPAGATE(result, child)
                backPropagate(result, child);
            }
            metrics.set(METRICS_ITERATIONS, iterations);
            metrics.set(METRICS_TREE_SIZE, treeSize);
            // return the move in ACTIONS(state) whose node has highest number of
            // playouts
            TreeNode best = null;
            foreach (TreeNode child in tree.children)
            {
                if (best == null || child.n > best.n)
                {
                    best = child;
                }
            }
            // without iterations no move has been tried, and the first legal one is returned
            return best != null ? best.action : tree.untried[0];
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        // descends through fully expanded nodes, following the highest UCB1 value
        private TreeNode select(TreeNode node)
        {
            while (node.untried.Count == 0 && node.children.Count > 0)
            {
                TreeNode best = null;
                double bestValue = double.NegativeInfinity;
                foreach (TreeNode child in node.children)
                {
                    double value = ucb1(child);
                    if (value > bestValue)
                    {
                        bestValue = value;
                        best = child;
                    }
                }
                node = best;
            }
            return node;
        }

        private double ucb1(TreeNode n)
        {
            return n.u / n.n + explorationConstant * Math.Sqrt(Math.Log(n.parent.n) / n.n);
        }

        // adds a child for a randomly chosen untried move, unless the leaf is terminal
        private TreeNode expand(TreeNode leaf)
        {
            if (leaf.untried.Count == 0)
            {
                return leaf;
            }
            int i = random.Next(leaf.untried.Count);
            A action = leaf.untried[i];
            leaf.untried.RemoveAt(i);
            S childState = game.getResult(leaf.state, action);
            TreeNode child = new TreeNode(childState, leaf, action,
                game.isTerminal(childState) ? new List<A>() : game.getActions(childState));
            leaf.children.Add(child);
            return child;
        }

        // plays random moves from the state up to a terminal state
        private S simulate(S state)
        {
            while (!game.isTerminal(state))
            {
                List<A> actions = game.getActions(state);
                state = game.getResult(state, actions[random.Next(actions.Count)]);
            }
            return state;
        }

        private void backPropagate(S terminal, TreeNode node)
        {
            for (TreeNode n = node; n != null; n = n.parent)
            {
                n.n++;
                if (n.parent != null)
                {
                    // the utility for the player who made the move leading to n
                    n.u += game.getUtility(terminal, game.getPlayer(n.parent.state));
                }
            }
        }

        private class TreeNode
        {
            public readonly S state;
            public readonly TreeNode parent;
            public readonly A action;
            public readonly List<A> untried;
            public readonly List<TreeNode> children = new List<TreeNode>();
            // number of playouts through the node
            public double n;
            // total utility of the playouts for the player who moved into the node
            public double u;

            public TreeNode(S state, TreeNode parent, A action, List<A> untried)
            {
                this.state = state;
                this.parent = parent;
                this.action = action;
                this.untried = new List<A>(untried);
            }
        }
    }
}
