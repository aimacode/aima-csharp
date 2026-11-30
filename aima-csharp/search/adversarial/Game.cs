namespace aima.core.search.adversarial
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 5.1.1 (3rd
     * Edition: page 165).<br>
     * <br>
     * A game can be formally defined as a kind of search problem with the
     * following elements: <br>
     * <ul>
     * <li>S0: The initial state, which specifies how the game is set up at the
     * start.</li>
     * <li>TO-MOVE(s): Defines which player has the move in a state.</li>
     * <li>ACTIONS(s): Returns the set of legal moves in a state.</li>
     * <li>RESULT(s, a): The transition model, which defines the result of a
     * move.</li>
     * <li>IS-TERMINAL(s): A terminal test, which is true when the game is over
     * and false otherwise. States where the game has ended are called terminal
     * states.</li>
     * <li>UTILITY(s, p): A utility function (also called an objective function or
     * payoff function), defines the final numeric value for a game that ends in
     * terminal state s for a player p. In chess, the outcome is a win, loss, or
     * draw, with values +1, 0, or 1/2.</li>
     * </ul>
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
    public interface Game<S, A, P>
    {
        S getInitialState();

        P[] getPlayers();

        P getPlayer(S state);

        List<A> getActions(S state);

        S getResult(S state, A action);

        bool isTerminal(S state);

        double getUtility(S state, P player);
    }
}
