using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 5.3.<br>
     * <br>
     * 
     * <pre>
     * function MINIMAX-SEARCH(game, state) returns an action
     *   player &lt;- game.TO-MOVE(state)
     *   value, move &lt;- MAX-VALUE(game, state)
     *   return move
     * 
     * function MAX-VALUE(game, state) returns a (utility, move) pair
     *   if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
     *   v &lt;- -infinity
     *   for each a in game.ACTIONS(state) do
     *     v2, a2 &lt;- MIN-VALUE(game, game.RESULT(state, a))
     *     if v2 &gt; v then
     *       v, move &lt;- v2, a
     *   return v, move
     * 
     * function MIN-VALUE(game, state) returns a (utility, move) pair
     *   if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
     *   v &lt;- +infinity
     *   for each a in game.ACTIONS(state) do
     *     v2, a2 &lt;- MAX-VALUE(game, game.RESULT(state, a))
     *     if v2 &lt; v then
     *       v, move &lt;- v2, a
     *   return v, move
     * </pre>
     * 
     * Figure 5.3 An algorithm for calculating the optimal move using minimax:
     * the move that leads to a terminal state with maximum utility, under the
     * assumption that the opponent plays to minimize utility. The functions
     * MAX-VALUE and MIN-VALUE go through the whole game tree, all the way to the
     * leaves, to determine the backed-up value of a state and the move to get
     * there.
     * 
     * @author Ruediger Lunde
     * 
     * @param <S>
     *            Type which is used for states in the game.
     * @param <A>
     *            Type which is used for actions in the game.
     * @param <P>
     *            Type which is used for players in the game.
     */
    public class MinimaxSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const String METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly Game<S, A, P> game;
        private Metrics metrics = new Metrics();

        public MinimaxSearch(Game<S, A, P> game)
        {
            this.game = game;
        }

        // function MINIMAX-SEARCH(game, state) returns an action
        public A makeDecision(S state)
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
            // player <- game.TO-MOVE(state)
            P player = game.getPlayer(state);
            // value, move <- MAX-VALUE(game, state)
            // return move
            return maxValue(state, player).move;
        }

        /** Returns the minimax value of the state for the player. */
        public double getValue(S state)
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
            return maxValue(state, game.getPlayer(state)).value;
        }

        // function MAX-VALUE(game, state) returns a (utility, move) pair
        public (double value, A move) maxValue(S state, P player)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            // if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
            if (game.isTerminal(state))
            {
                return (game.getUtility(state, player), default(A));
            }
            // v <- -infinity
            double v = double.NegativeInfinity;
            A move = default(A);
            // for each a in game.ACTIONS(state) do
            foreach (A a in game.getActions(state))
            {
                // v2, a2 <- MIN-VALUE(game, game.RESULT(state, a))
                double v2 = minValue(game.getResult(state, a), player).value;
                // if v2 > v then v, move <- v2, a
                if (v2 > v)
                {
                    v = v2;
                    move = a;
                }
            }
            // return v, move
            return (v, move);
        }

        // function MIN-VALUE(game, state) returns a (utility, move) pair
        public (double value, A move) minValue(S state, P player)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            // if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
            if (game.isTerminal(state))
            {
                return (game.getUtility(state, player), default(A));
            }
            // v <- +infinity
            double v = double.PositiveInfinity;
            A move = default(A);
            // for each a in game.ACTIONS(state) do
            foreach (A a in game.getActions(state))
            {
                // v2, a2 <- MAX-VALUE(game, game.RESULT(state, a))
                double v2 = maxValue(game.getResult(state, a), player).value;
                // if v2 < v then v, move <- v2, a
                if (v2 < v)
                {
                    v = v2;
                    move = a;
                }
            }
            // return v, move
            return (v, move);
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        /// <summary>
        ///     The legal actions of a state from which a decision has to be made,
        ///     failing clearly if there is no decision to make.
        /// </summary>
        /// <remarks>@author Federico Stella</remarks>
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
