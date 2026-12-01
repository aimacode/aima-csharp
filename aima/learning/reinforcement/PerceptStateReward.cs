using aima.core.agent;

namespace aima.core.learning.reinforcement
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 22.1
     * (3rd Edition: page 832).<br>
     * <br>
     * A percept that supplies both the current state and the reward signal.
     * Our framework for agents regards the reward as part of the input
     * percept, but the agent must be "hardwired" to recognize that part as a
     * reward rather than as just another sensory input.
     *
     * @param <S>
     *            the state type.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public interface PerceptStateReward<S> : Percept
    {
        /**
         * @return the current state associated with the percept.
         */
        S state();

        /**
         * @return the reward part of the percept ('hardwired').
         */
        double reward();
    }
}
