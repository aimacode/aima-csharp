namespace aima.core.agent.impl
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 2.4.<br>
     * <br>
     * A general-purpose environment simulator, which places an agent in a
     * simulated environment, observes its behavior over time, and evaluates it
     * according to the performance measure of the environment. Since an agent is
     * judged on an environment class rather than on a single environment, the
     * environments are drawn from an environment generator, and the result is the
     * average performance (Environment.run, test_agent and compare_agents of
     * aima-python).
     *
     * @author Donato Meoli
     */
    public static class EnvironmentSimulator
    {
        /**
         * Runs the environment for at most the specified number of steps, or
         * until it is done.
         *
         * @return the number of steps executed.
         */
        public static int run(Environment env, int steps)
        {
            int s = 0;
            while (s < steps && !env.isDone())
            {
                env.step();
                s++;
            }
            return s;
        }

        /**
         * Runs a new agent in each of the first n environments of the generator,
         * for at most the specified number of steps (or until the environment is
         * done), and returns the average performance measure.
         *
         * @param environments
         *            the environment generator: environments(i, agent) returns a
         *            new copy of the i-th environment of the class, with the agent
         *            placed in it, so that every agent is tested on the same
         *            environments.
         * @param agentFactory
         *            returns a new agent for each environment.
         */
        public static double testAgent(Func<int, Agent, Environment> environments, Func<Agent> agentFactory,
            int n, int steps)
        {
            double total = 0;
            for (int i = 0; i < n; i++)
            {
                Agent agent = agentFactory();
                Environment env = environments(i, agent);
                run(env, steps);
                total += env.getPerformanceMeasure(agent);
            }
            return total / n;
        }

        /**
         * Returns the average performance measure of each agent on the same n
         * environments of the generator, in the order of the agent factories.
         */
        public static List<double> compareAgents(Func<int, Agent, Environment> environments,
            List<Func<Agent>> agentFactories, int n, int steps)
        {
            List<double> result = new List<double>();
            foreach (Func<Agent> agentFactory in agentFactories)
            {
                result.Add(testAgent(environments, agentFactory, n, steps));
            }
            return result;
        }
    }
}
