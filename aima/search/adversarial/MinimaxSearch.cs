using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Minimax decision for deterministic, two-player, zero-sum games of perfect information.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (3rd Edition): Figure 5.3, page 166.
    ///     <code>
    ///     function MINIMAX-DECISION(state) returns an action
    ///         return argmax_[a in ACTIONS(s)] MIN-VALUE(RESULT(state, a))
    ///
    ///     function MAX-VALUE(state) returns a utility value
    ///         if TERMINAL-TEST(state) then return UTILITY(state)
    ///         v = -infinity
    ///         for each a in ACTIONS(state) do
    ///             v = MAX(v, MIN-VALUE(RESULT(s, a)))
    ///         return v
    ///
    ///     function MIN-VALUE(state) returns a utility value
    ///         if TERMINAL-TEST(state) then return UTILITY(state)
    ///         v = infinity
    ///         for each a in ACTIONS(state) do
    ///             v = MIN(v, MAX-VALUE(RESULT(s, a)))
    ///         return v
    ///     </code>
    ///     Figure 5.3 An algorithm for calculating minimax decisions. It returns the
    ///     action corresponding to the best possible move, that is, the move that leads
    ///     to the outcome with the best utility, under the assumption that the opponent
    ///     plays to minimize utility. The functions MAX-VALUE and MIN-VALUE go through
    ///     the whole game tree, all the way to the leaves, to determine the backed-up
    ///     value of a state. The notation argmax_[a in S] f(a) computes the element a of
    ///     set S that has the maximum value of f(a).
    ///     <para />
    ///     UTILITY is always evaluated from the point of view of the player who has the
    ///     move in the state given to <see cref="makeDecision" />. Ties are broken in
    ///     favour of the first action returned by ACTIONS.
    ///     <para />
    ///     @author Ruediger Lunde
    ///     @author Federico Stella
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Donato Meoli
    public class MinimaxSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const string METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly Game<S, A, P> game;
        private Metrics metrics = new Metrics();

        public MinimaxSearch(Game<S, A, P> game)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            resetMetrics();
        }

        public A makeDecision(S state)
        {
            resetMetrics();

            List<A> actions = legalActionsOf(game, state);
            P player = game.getPlayer(state);
            A result = actions[0];
            double resultValue = double.NegativeInfinity;
            foreach (A action in actions)
            {
                double value = minValue(game.getResult(state, action), player);
                if (value > resultValue)
                {
                    result = action;
                    resultValue = value;
                }
            }
            return result;
        }

        /// <summary>
        ///     MAX-VALUE(state): the backed-up value of a state in which <paramref name="player" /> moves.
        /// </summary>
        public double maxValue(S state, P player)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            double v = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Max(v, minValue(game.getResult(state, action), player));
            }
            return v;
        }

        /// <summary>
        ///     MIN-VALUE(state): the backed-up value of a state in which the opponent of <paramref name="player" /> moves.
        /// </summary>
        public double minValue(S state, P player)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            double v = double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Min(v, maxValue(game.getResult(state, action), player));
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

        /// <summary>
        ///     Returns the legal actions of a state from which a decision has to be made,
        ///     failing clearly if there is no decision to make.
        /// </summary>
        internal static List<A> legalActionsOf(Game<S, A, P> game, S state)
        {
            if (game.isTerminal(state))
            {
                throw new ArgumentException("Cannot make a decision in a terminal state.", nameof(state));
            }
            List<A> actions = game.getActions(state);
            if (actions == null || actions.Count == 0)
            {
                throw new ArgumentException("Cannot make a decision in a state without legal actions.", nameof(state));
            }
            return actions;
        }
    }
}
