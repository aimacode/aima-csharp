using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 5.7.<br>
     * <br>
     * 
     * <pre>
     * function ALPHA-BETA-SEARCH(game, state) returns an action
     *   player &lt;- game.TO-MOVE(state)
     *   value, move &lt;- MAX-VALUE(game, state, -infinity, +infinity)
     *   return move
     * 
     * function MAX-VALUE(game, state, alpha, beta) returns a (utility, move) pair
     *   if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
     *   v &lt;- -infinity
     *   for each a in game.ACTIONS(state) do
     *     v2, a2 &lt;- MIN-VALUE(game, game.RESULT(state, a), alpha, beta)
     *     if v2 &gt; v then
     *       v, move &lt;- v2, a
     *       alpha &lt;- MAX(alpha, v)
     *     if v &gt;= beta then return v, move
     *   return v, move
     * 
     * function MIN-VALUE(game, state, alpha, beta) returns a (utility, move) pair
     *   if game.IS-TERMINAL(state) then return game.UTILITY(state, player), null
     *   v &lt;- +infinity
     *   for each a in game.ACTIONS(state) do
     *     v2, a2 &lt;- MAX-VALUE(game, game.RESULT(state, a), alpha, beta)
     *     if v2 &lt; v then
     *       v, move &lt;- v2, a
     *       beta &lt;- MIN(beta, v)
     *     if v &lt;= alpha then return v, move
     *   return v, move
     * </pre>
     * 
     * Figure 5.7 The alpha-beta search algorithm. Notice that these functions are
     * the same as the MINIMAX-SEARCH functions in Figure 5.3, except that we
     * maintain bounds in the variables alpha and beta, and use them to cut off
     * search when a value is outside the bounds.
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
    public class AlphaBetaSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const String METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly Game<S, A, P> game;
        private Metrics metrics = new Metrics();

        public AlphaBetaSearch(Game<S, A, P> game)
        {
            this.game = game;
        }

        // function ALPHA-BETA-SEARCH(game, state) returns an action
        public A makeDecision(S state)
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
            // player <- game.TO-MOVE(state)
            P player = game.getPlayer(state);
            // value, move <- MAX-VALUE(game, state, -infinity, +infinity)
            // return move
            return maxValue(state, player, double.NegativeInfinity, double.PositiveInfinity).move;
        }

        /** Returns the minimax value of the state for the player to move. */
        public double getValue(S state)
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
            return maxValue(state, game.getPlayer(state), double.NegativeInfinity, double.PositiveInfinity).value;
        }

        // function MAX-VALUE(game, state, alpha, beta) returns a (utility, move)
        // pair
        public (double value, A move) maxValue(S state, P player, double alpha, double beta)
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
                // v2, a2 <- MIN-VALUE(game, game.RESULT(state, a), alpha, beta)
                double v2 = minValue(game.getResult(state, a), player, alpha, beta).value;
                // if v2 > v then
                if (v2 > v)
                {
                    // v, move <- v2, a
                    v = v2;
                    move = a;
                    // alpha <- MAX(alpha, v)
                    alpha = Math.Max(alpha, v);
                }
                // if v >= beta then return v, move
                if (v >= beta)
                {
                    return (v, move);
                }
            }
            // return v, move
            return (v, move);
        }

        // function MIN-VALUE(game, state, alpha, beta) returns a (utility, move)
        // pair
        public (double value, A move) minValue(S state, P player, double alpha, double beta)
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
                // v2, a2 <- MAX-VALUE(game, game.RESULT(state, a), alpha, beta)
                double v2 = maxValue(game.getResult(state, a), player, alpha, beta).value;
                // if v2 < v then
                if (v2 < v)
                {
                    // v, move <- v2, a
                    v = v2;
                    move = a;
                    // beta <- MIN(beta, v)
                    beta = Math.Min(beta, v);
                }
                // if v <= alpha then return v, move
                if (v <= alpha)
                {
                    return (v, move);
                }
            }
            // return v, move
            return (v, move);
        }

        public Metrics getMetrics()
        {
            return metrics;
        }
    }
}
