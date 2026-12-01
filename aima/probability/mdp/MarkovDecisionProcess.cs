using System.Collections.Generic;

namespace aima.core.probability.mdp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.1
     * (3rd Edition: page 647).<br>
     * <br>
     * A sequential decision problem for a fully observable, stochastic
     * environment with a Markovian transition model and additive rewards is
     * called a <b>Markov decision process</b>, or <b>MDP</b>, and consists of
     * a set of states (with an initial state s<sub>0</sub>); a set
     * ACTIONS(s) of actions in each state; a transition model P(s' | s, a);
     * and a reward function R(s).<br>
     * <br>
     * <b>Note:</b> the 4th edition writes the reward as R(s, a, s'); the
     * rewards of the examples, as those of the 3rd edition, depend on the
     * state only.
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
    public interface MarkovDecisionProcess<S, A>
    {
        /**
         * @return the set of states of the MDP.
         */
        ISet<S> states();

        /**
         * @return the initial state s<sub>0</sub>.
         */
        S getInitialState();

        /**
         * @return the set of actions in state s, empty for a terminal state.
         */
        ISet<A> actions(S s);

        /**
         * @return P(s' | s, a), the probability of reaching sDelta = s' from s
         *         with action a.
         */
        double transitionProbability(S sDelta, S s, A a);

        /**
         * @return R(s), the reward of being in state s.
         */
        double reward(S s);
    }
}
