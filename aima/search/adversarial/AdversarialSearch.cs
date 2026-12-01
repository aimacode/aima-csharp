using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Variant of the search interface. Since players can only control the next
    ///     move, <see cref="makeDecision" /> returns only one action, not a sequence
    ///     of actions.
    /// </summary>
    /// <remarks>
    ///     @author Ravi Mohan
    ///     @author Ruediger Lunde
    ///     @author Federico Stella
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// @author Donato Meoli
    public interface AdversarialSearch<S, A>
    {
        /// <summary>
        ///     Returns the action which appears to be the best for the player to move
        ///     in the given state.
        /// </summary>
        /// <exception cref="ArgumentException">If the state is terminal or has no legal actions.</exception>
        A makeDecision(S state);

        /// <summary>
        ///     Returns all the metrics of the last search.
        /// </summary>
        Metrics getMetrics();
    }
}
