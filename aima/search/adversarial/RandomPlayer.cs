using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     A player which chooses a legal move at random, the random_player of aima-python.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (4th Edition): Chapter 5. It serves
    ///     as the weakest opponent in the tests of the game-playing algorithms.
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Donato Meoli
    public class RandomPlayer<S, A, P> : AdversarialSearch<S, A>
    {
        private readonly Game<S, A, P> game;
        private readonly Random random;
        private readonly Metrics metrics = new Metrics();

        public RandomPlayer(Game<S, A, P> game) : this(game, new Random())
        {

        }

        public RandomPlayer(Game<S, A, P> game, Random random)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            this.random = random;
        }

        public A makeDecision(S state)
        {
            List<A> actions = MinimaxSearch<S, A, P>.legalActionsOf(game, state);
            return actions[random.Next(actions.Count)];
        }

        public Metrics getMetrics()
        {
            return metrics;
        }
    }
}
