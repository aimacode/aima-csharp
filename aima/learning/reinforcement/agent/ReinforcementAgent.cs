namespace aima.core.learning.reinforcement.agent
{
    /**
     * An abstract base class for creating reinforcement based agents. The
     * actions are values (such as the actions of an enumeration), and act
     * returns null for no action, i.e., when the percept is of a terminal
     * state, so that the trial ends.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public abstract class ReinforcementAgent<S, A> where A : struct
    {
        /**
         * Map the given percept to an agent action.
         *
         * @param percept
         *            a percept indicating the current state s' and reward
         *            signal r'.
         * @return the action to take, or null for none.
         */
        public abstract A? act(PerceptStateReward<S> percept);

        /**
         * Get a vector of the currently calculated utilities for states of
         * type S in the world.
         *
         * @return a Map of the currently learned utility values for the states
         *         in the environment (Note: this map may not contain all of the
         *         states in the environment, i.e. the agent has not seen them
         *         yet).
         */
        public abstract Dictionary<S, double> getUtility();

        /**
         * Reset the agent back to its initial state before it has learned
         * anything about its environment.
         */
        public abstract void reset();
    }
}
