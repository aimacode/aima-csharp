namespace aima.core.search.adversarial
{
    /// <summary>
    ///     A game which includes a random element, such as the throw of dice.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (4th Edition): Section 5.5 (3rd
    ///     Edition: Section 5.5, page 177).
    ///     <para />
    ///     The game tree of a stochastic game includes chance nodes in addition to MAX
    ///     and MIN nodes. In a chance node the outcome is not chosen by a player but
    ///     drawn at random among the possible outcomes, each with its probability; the
    ///     state reached by the outcome is again a node of a player or a chance node.
    ///     This is the StochasticGame of aima-python, where the chances, the outcome and
    ///     the probability of a chance are given by the game. In a chance node
    ///     <see cref="Game{S, A, P}.getActions" /> is not called, and
    ///     <see cref="Game{S, A, P}.getPlayer" /> may return any player.
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// <typeparam name="C">Type which is used for the chance outcomes in the game.</typeparam>
    /// @author Donato Meoli
    public interface StochasticGame<S, A, P, C> : Game<S, A, P>
    {
        /// <summary>
        ///     True if the outcome of the given non-terminal state is drawn at random.
        /// </summary>
        bool isChanceNode(S state);

        /// <summary>
        ///     The possible outcomes of a chance node.
        /// </summary>
        List<C> getChances(S state);

        /// <summary>
        ///     The state reached from a chance node by the given outcome.
        /// </summary>
        S getOutcome(S state, C chance);

        /// <summary>
        ///     The probability of the given outcome in a chance node.
        /// </summary>
        double getProbability(S state, C chance);
    }
}
