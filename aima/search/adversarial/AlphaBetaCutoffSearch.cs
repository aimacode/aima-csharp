using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Alpha-beta search cut off at a fixed depth, with a heuristic evaluation function.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (4th Edition): Section 5.3 (3rd
    ///     Edition: Section 5.4, page 171).
    ///     <para />
    ///     The ALPHA-BETA-SEARCH of Figure 5.7 with TERMINAL-TEST replaced by
    ///     CUTOFF-TEST(s, d) and UTILITY replaced by EVAL(s), as in H-MINIMAX: this is
    ///     alpha_beta_cutoff_search of aima-python. The default cutoff test is true
    ///     for the terminal states and for the states deeper than the depth limit
    ///     (the children of the state of the decision are at depth 1), and the
    ///     default evaluation of a terminal state is its utility; the evaluation of
    ///     the other states at the cutoff must be given. For a search which deepens
    ///     the limit iteratively see <see cref="IterativeDeepeningAlphaBetaSearch{S, A, P}" />.
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Donato Meoli
    public class AlphaBetaCutoffSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const string METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly Game<S, A, P> game;
        private readonly Func<S, int, bool> cutoffTest;
        private readonly Func<S, P, double> evalFn;
        private Metrics metrics = new Metrics();

        /// <summary>
        ///     Creates a search cut off below the given depth, which evaluates the
        ///     non-terminal states at the cutoff with <paramref name="evalFn" />.
        /// </summary>
        public AlphaBetaCutoffSearch(Game<S, A, P> game, int depth, Func<S, P, double> evalFn)
            : this(game, null, evalFn, depth)
        {

        }

        /// <summary>
        ///     Creates a search with the given cutoff test and evaluation function.
        /// </summary>
        public AlphaBetaCutoffSearch(Game<S, A, P> game, Func<S, int, bool> cutoffTest, Func<S, P, double> evalFn)
            : this(game, cutoffTest, evalFn, 0)
        {
            if (cutoffTest == null)
            {
                throw new ArgumentNullException(nameof(cutoffTest));
            }
        }

        private AlphaBetaCutoffSearch(Game<S, A, P> game, Func<S, int, bool> cutoffTest, Func<S, P, double> evalFn,
            int depth)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            this.cutoffTest = cutoffTest ?? ((state, d) => d > depth || game.isTerminal(state));
            this.evalFn = evalFn ?? throw new ArgumentNullException(nameof(evalFn));
            resetMetrics();
        }

        public A makeDecision(S state)
        {
            resetMetrics();

            List<A> actions = MinimaxSearch<S, A, P>.legalActionsOf(game, state);
            P player = game.getPlayer(state);
            A result = actions[0];
            double alpha = double.NegativeInfinity;
            foreach (A action in actions)
            {
                double value = minValue(game.getResult(state, action), player, alpha, double.PositiveInfinity, 1);
                if (value > alpha)
                {
                    result = action;
                    alpha = value;
                }
            }
            return result;
        }

        /// <summary>
        ///     MAX-VALUE(state, alpha, beta, depth) from the point of view of <paramref name="player" />.
        /// </summary>
        public double maxValue(S state, P player, double alpha, double beta, int depth)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (cutoffTest(state, depth))
            {
                return evaluate(state, player);
            }
            double v = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Max(v, minValue(game.getResult(state, action), player, alpha, beta, depth + 1));
                if (v >= beta)
                {
                    return v;
                }
                alpha = Math.Max(alpha, v);
            }
            return v;
        }

        /// <summary>
        ///     MIN-VALUE(state, alpha, beta, depth) from the point of view of <paramref name="player" />.
        /// </summary>
        public double minValue(S state, P player, double alpha, double beta, int depth)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (cutoffTest(state, depth))
            {
                return evaluate(state, player);
            }
            double v = double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Min(v, maxValue(game.getResult(state, action), player, alpha, beta, depth + 1));
                if (v <= alpha)
                {
                    return v;
                }
                beta = Math.Min(beta, v);
            }
            return v;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        private double evaluate(S state, P player)
        {
            return game.isTerminal(state) ? game.getUtility(state, player) : evalFn(state, player);
        }

        private void resetMetrics()
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
        }
    }
}
