using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Expectiminimax search of a stochastic game.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (4th Edition): Section 5.5.1 (3rd
    ///     Edition: Section 5.5, page 178).
    ///     <code>
    ///     EXPECTIMINIMAX(s) =
    ///         UTILITY(s, MAX)                                  if IS-TERMINAL(s)
    ///         max_a EXPECTIMINIMAX(RESULT(s, a))               if TO-MOVE(s) = MAX
    ///         min_a EXPECTIMINIMAX(RESULT(s, a))               if TO-MOVE(s) = MIN
    ///         sum_r P(r) EXPECTIMINIMAX(RESULT(s, r))          if TO-MOVE(s) = CHANCE
    ///     </code>
    ///     where r is a possible dice roll (or other chance event) and RESULT(s, r) is
    ///     the same state as s, with the additional fact that the result of the dice
    ///     roll is r. This is expect_minmax of aima-python: MAX is the player to move
    ///     in the state of the decision, and every other player is MIN. The search
    ///     goes all the way to the terminal states, and ties are broken in favour of
    ///     the first action returned by ACTIONS.
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// <typeparam name="C">Type which is used for the chance outcomes in the game.</typeparam>
    /// @author Donato Meoli
    public class ExpectiminimaxSearch<S, A, P, C> : AdversarialSearch<S, A>
    {
        public const string METRICS_NODES_EXPANDED = "nodesExpanded";

        private readonly StochasticGame<S, A, P, C> game;
        private Metrics metrics = new Metrics();

        public ExpectiminimaxSearch(StochasticGame<S, A, P, C> game)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            resetMetrics();
        }

        public A makeDecision(S state)
        {
            resetMetrics();
            if (game.isChanceNode(state))
            {
                throw new ArgumentException("Cannot make a decision in a chance node.", nameof(state));
            }
            List<A> actions = MinimaxSearch<S, A, P>.legalActionsOf(game, state);
            P player = game.getPlayer(state);
            A result = actions[0];
            double resultValue = double.NegativeInfinity;
            foreach (A action in actions)
            {
                double value = expectiminimax(game.getResult(state, action), player);
                if (value > resultValue)
                {
                    result = action;
                    resultValue = value;
                }
            }
            return result;
        }

        /// <summary>
        ///     EXPECTIMINIMAX(state) from the point of view of <paramref name="player" />, who is MAX.
        /// </summary>
        public double expectiminimax(S state, P player)
        {
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            if (game.isChanceNode(state))
            {
                double sum = 0;
                foreach (C chance in game.getChances(state))
                {
                    sum += game.getProbability(state, chance) * expectiminimax(game.getOutcome(state, chance), player);
                }
                return sum;
            }
            bool isMax = EqualityComparer<P>.Default.Equals(game.getPlayer(state), player);
            double v = isMax ? double.NegativeInfinity : double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                double value = expectiminimax(game.getResult(state, action), player);
                v = isMax ? Math.Max(v, value) : Math.Min(v, value);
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
