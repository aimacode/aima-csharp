using aima.core.agent;

namespace aima.core.probability
{
    /**
     * The probabilistic beliefs of an agent about the current state of the
     * world, which it updates after each action and percept.
     *
     * @author Donato Meoli
     * @author Ritwik Sharma
     * @author Samagra Sharma
     */
    public interface BeliefState
    {
        /**
         * Update the beliefs based on the last action of the agent and on the
         * percept that followed it.
         *
         * @param action
         *            the last action of the agent (null before the first
         *            action).
         * @param percept
         *            the current percept.
         */
        void update(aima.core.agent.Action action, Percept percept);
    }
}
