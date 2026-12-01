namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Plays a game between players, the play_game of aima-python.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (4th Edition): Chapter 5. Each
    ///     player is an <see cref="AdversarialSearch{S, A}" />, given in the order of
    ///     <see cref="Game{S, A, P}.getPlayers" />; the player to move in a state
    ///     chooses the move, until a terminal state is reached.
    /// </remarks>
    /// @author Donato Meoli
    public static class GamePlay
    {
        /// <summary>
        ///     Plays the game from its initial state and returns the utility of the
        ///     terminal state for the player who moves first.
        /// </summary>
        public static double playGame<S, A, P>(Game<S, A, P> game, params AdversarialSearch<S, A>[] players)
        {
            S state = play(game, game.getInitialState(), players, null, null);
            return game.getUtility(state, game.getPlayer(game.getInitialState()));
        }

        /// <summary>
        ///     Plays a stochastic game from its initial state, drawing the outcome of
        ///     every chance node with the given random generator, and returns the
        ///     utility of the terminal state for the first player of
        ///     <see cref="Game{S, A, P}.getPlayers" />.
        /// </summary>
        public static double playStochasticGame<S, A, P, C>(StochasticGame<S, A, P, C> game, Random random,
            params AdversarialSearch<S, A>[] players)
        {
            Func<S, S> draw = s =>
            {
                List<C> chances = game.getChances(s);
                double r = random.NextDouble();
                double cumulative = 0;
                foreach (C chance in chances)
                {
                    cumulative += game.getProbability(s, chance);
                    if (r < cumulative)
                    {
                        return game.getOutcome(s, chance);
                    }
                }
                return game.getOutcome(s, chances[chances.Count - 1]);
            };
            S state = play(game, game.getInitialState(), players, game.isChanceNode, draw);
            return game.getUtility(state, game.getPlayers()[0]);
        }

        private static S play<S, A, P>(Game<S, A, P> game, S state, AdversarialSearch<S, A>[] players,
            Func<S, bool> isChanceNode, Func<S, S> draw)
        {
            P[] order = game.getPlayers();
            if (players.Length != order.Length)
            {
                throw new ArgumentException("There must be a player for each player of the game.", nameof(players));
            }
            while (!game.isTerminal(state))
            {
                if (isChanceNode != null && isChanceNode(state))
                {
                    state = draw(state);
                    continue;
                }
                int index = Array.IndexOf(order, game.getPlayer(state));
                state = game.getResult(state, players[index].makeDecision(state));
            }
            return state;
        }
    }
}
