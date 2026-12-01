using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Minimax search with alpha-beta pruning.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (3rd Edition): Figure 5.7, page 170.
    ///     <code>
    ///     function ALPHA-BETA-SEARCH(state) returns an action
    ///         v = MAX-VALUE(state, -infinity, +infinity)
    ///         return the action in ACTIONS(state) with value v
    ///
    ///     function MAX-VALUE(state, alpha, beta) returns a utility value
    ///         if TERMINAL-TEST(state) then return UTILITY(state)
    ///         v = -infinity
    ///         for each a in ACTIONS(state) do
    ///             v = MAX(v, MIN-VALUE(RESULT(s,a), alpha, beta))
    ///             if v >= beta then return v
    ///             alpha = MAX(alpha, v)
    ///         return v
    ///
    ///     function MIN-VALUE(state, alpha, beta) returns a utility value
    ///         if TERMINAL-TEST(state) then return UTILITY(state)
    ///         v = +infinity
    ///         for each a in ACTIONS(state) do
    ///             v = MIN(v, MAX-VALUE(RESULT(s,a), alpha, beta))
    ///             if v &lt;= alpha then return v
    ///             beta = MIN(beta, v)
    ///         return v
    ///     </code>
    ///     Figure 5.7 The alpha-beta search algorithm. Notice that these routines are
    ///     the same as the MINIMAX functions in Figure 5.3, except for the two lines in
    ///     each of MIN-VALUE and MAX-VALUE that maintain alpha and beta (and the
    ///     bookkeeping to pass these parameters along).
    ///     <para />
    ///     The top level MAX-VALUE is unrolled in <see cref="makeDecision" /> so that the
    ///     action with value v is remembered while it is found. Ties are broken in favour
    ///     of the first action returned by ACTIONS, so the decision is the same as the one
    ///     of <see cref="MinimaxSearch{S, A, P}" />.
    ///     <para />
    ///     @author Ruediger Lunde
    ///     @author Federico Stella
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Donato Meoli
    public class AlphaBetaSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const string METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly Game<S, A, P> game;
        private Metrics metrics = new Metrics();

        public AlphaBetaSearch(Game<S, A, P> game)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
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
                double value = minValue(game.getResult(state, action), player, alpha, double.PositiveInfinity);
                if (value > alpha)
                {
                    result = action;
                    alpha = value;
                }
            }
            return result;
        }

        /// <summary>
        ///     MAX-VALUE(state, alpha, beta) from the point of view of <paramref name="player" />.
        /// </summary>
        public double maxValue(S state, P player, double alpha, double beta)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            double v = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Max(v, minValue(game.getResult(state, action), player, alpha, beta));
                if (v >= beta)
                {
                    return v;
                }
                alpha = Math.Max(alpha, v);
            }
            return v;
        }

        /// <summary>
        ///     MIN-VALUE(state, alpha, beta) from the point of view of <paramref name="player" />.
        /// </summary>
        public double minValue(S state, P player, double alpha, double beta)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            double v = double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Min(v, maxValue(game.getResult(state, action), player, alpha, beta));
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

        private void resetMetrics()
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
        }
    }
}
