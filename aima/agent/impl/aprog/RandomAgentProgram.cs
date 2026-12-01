namespace aima.core.agent.impl.aprog
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 2.4.<br>
     * <br>
     * An agent program which chooses an action at random among the given ones,
     * ignoring all percepts, the RandomAgentProgram of aima-python. The book uses
     * randomization as an escape from the infinite loops of simple reflex agents
     * (Section 2.4.2).
     *
     * @author Donato Meoli
     */
    public class RandomAgentProgram : AgentProgram
    {
        private readonly List<Action> actions;
        private readonly Random random;

        public RandomAgentProgram(List<Action> actions) : this(actions, new Random())
        {

        }

        public RandomAgentProgram(List<Action> actions, Random random)
        {
            if (actions == null || actions.Count == 0)
            {
                throw new ArgumentException("There must be at least one action.", nameof(actions));
            }
            this.actions = new List<Action>(actions);
            this.random = random;
        }

        public Action execute(Percept percept)
        {
            return actions[random.Next(actions.Count)];
        }
    }
}
