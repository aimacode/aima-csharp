using aima.core.agent.impl;
using aima.core.probability;
using aima.core.util;

namespace aima.core.agent
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 12.1 (3rd
     * Edition: Figure 13.1, page 484).<br>
     * <br>
     *
     * <pre>
     * function DT-AGENT(percept) returns an action
     *   persistent: belief_state, probabilistic beliefs about the current state of the world
     *               action, the agent's action
     *
     *   update belief_state based on action and percept
     *   calculate outcome probabilities for actions,
     *       given action descriptions and current belief_state
     *   select action with highest expected utility
     *       given probabilities of outcomes and utility information
     *   return action
     * </pre>
     *
     * Figure 12.1 A decision-theoretic agent that selects rational actions.<br>
     * <br>
     * A concrete agent gives the belief state, the action descriptions (the
     * actions it can do now and the probabilities of their outcomes given the
     * belief state) and the utility of the outcomes.
     *
     * @author Donato Meoli
     * @author Ritwik Sharma
     * @author Samagra Sharma
     */
    public abstract class DTAgent : AbstractAgent
    {
        // persistent: belief_state, probabilistic beliefs about the current
        // state of the world
        protected BeliefState beliefState;
        // action, the agent's action
        protected Action action;

        protected DTAgent(BeliefState beliefState)
        {
            this.beliefState = beliefState;
        }

        // function DT-AGENT(percept) returns an action
        public override Action execute(Percept percept)
        {
            // update belief_state based on action and percept
            beliefState.update(action, percept);
            // calculate outcome probabilities for actions,
            // given action descriptions and current belief_state
            // select action with highest expected utility
            // given probabilities of outcomes and utility information
            Action best = null;
            double bestUtility = double.NegativeInfinity;
            foreach (Action a in getActions())
            {
                double utility = expectedUtility(outcomeProbabilities(a, beliefState));
                if (utility > bestUtility)
                {
                    best = a;
                    bestUtility = utility;
                }
            }
            action = best;
            // return action
            return action;
        }

        /**
         * @return the expected utility of the outcomes, given their
         *         probabilities, i.e. the sum of P(outcome) U(outcome).
         */
        public double expectedUtility(List<Pair<Object, double>> outcomes)
        {
            double result = 0;
            foreach (Pair<Object, double> outcome in outcomes)
            {
                result += outcome.getSecond() * utility(outcome.getFirst());
            }
            return result;
        }

        /**
         * @return the actions which the agent can do now, of which it selects
         *         the first with the highest expected utility.
         */
        public abstract List<Action> getActions();

        /**
         * The action description: the probabilities of the outcomes of the
         * action given the belief state.
         *
         * @return the pairs (outcome, probability) of the action.
         */
        public abstract List<Pair<Object, double>> outcomeProbabilities(Action a, BeliefState beliefState);

        /**
         * @return the utility of an outcome.
         */
        public abstract double utility(Object outcome);
    }
}
