namespace aima.core.search.adversarial
{
    /// <summary>
    ///     A game formally defined as a kind of search problem.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (3rd Edition): page 165.
    ///     <para />
    ///     A game can be formally defined as a kind of search problem with the
    ///     following elements:
    ///     <list type="bullet">
    ///         <item>S0: The initial state, which specifies how the game is set up at the start.</item>
    ///         <item>PLAYER(s): Defines which player has the move in a state.</item>
    ///         <item>ACTIONS(s): Returns the set of legal moves in a state.</item>
    ///         <item>RESULT(s, a): The transition model, which defines the result of a move.</item>
    ///         <item>
    ///             TERMINAL-TEST(s): A terminal test, which is true when the game is over and
    ///             false otherwise. States where the game has ended are called terminal states.
    ///         </item>
    ///         <item>
    ///             UTILITY(s, p): A utility function (also called an objective function or
    ///             payoff function), defines the final numeric value for a game that ends in
    ///             terminal state s for a player p. In chess, the outcome is a win, loss, or
    ///             draw, with values +1, 0, or 1/2.
    ///         </item>
    ///     </list>
    ///     <para />
    ///     @author Ravi Mohan
    ///     @author Ruediger Lunde
    ///     @author Federico Stella
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Donato Meoli
    public interface Game<S, A, P>
    {
        /// <summary>
        ///     S0: the initial state of the game.
        /// </summary>
        S getInitialState();

        /// <summary>
        ///     All the players of the game.
        /// </summary>
        P[] getPlayers();

        /// <summary>
        ///     PLAYER(s): the player who has the move in the given state.
        /// </summary>
        P getPlayer(S state);

        /// <summary>
        ///     ACTIONS(s): the legal moves in the given state. Empty for terminal states.
        /// </summary>
        List<A> getActions(S state);

        /// <summary>
        ///     RESULT(s, a): the state that results from applying the action to the state.
        ///     The given state must not be modified.
        /// </summary>
        S getResult(S state, A action);

        /// <summary>
        ///     TERMINAL-TEST(s): true if the game is over in the given state.
        /// </summary>
        bool isTerminal(S state);

        /// <summary>
        ///     UTILITY(s, p): the final numeric value of the terminal state for the given player.
        ///     Higher values are better for that player.
        /// </summary>
        double getUtility(S state, P player);
    }
}
