using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp.impl
{
    /**
     * Default implementation of the MarkovDecisionProcess interface, with the
     * actions, the transition model and the reward as functions.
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
    public class MDP<S, A> : MarkovDecisionProcess<S, A>
    {
        private readonly ISet<S> _states;
        private readonly S initialState;
        private readonly Func<S, ISet<A>> actionsFunction;
        private readonly Func<S, S, A, double> transitionProbabilityFunction;
        private readonly Func<S, double> rewardFunction;

        /**
         * @param states
         *            the set of states.
         * @param initialState
         *            the initial state.
         * @param actionsFunction
         *            the actions in a state.
         * @param transitionProbabilityFunction
         *            P(s' | s, a), as a function of (s', s, a).
         * @param rewardFunction
         *            R(s).
         */
        public MDP(ISet<S> states, S initialState, Func<S, ISet<A>> actionsFunction,
            Func<S, S, A, double> transitionProbabilityFunction, Func<S, double> rewardFunction)
        {
            this._states = states;
            this.initialState = initialState;
            this.actionsFunction = actionsFunction;
            this.transitionProbabilityFunction = transitionProbabilityFunction;
            this.rewardFunction = rewardFunction;
        }

        // START-MarkovDecisionProcess

        public ISet<S> states()
        {
            return _states;
        }

        public S getInitialState()
        {
            return initialState;
        }

        public ISet<A> actions(S s)
        {
            return actionsFunction(s);
        }

        public double transitionProbability(S sDelta, S s, A a)
        {
            return transitionProbabilityFunction(sDelta, s, a);
        }

        public double reward(S s)
        {
            return rewardFunction(s);
        }

        // END-MarkovDecisionProcess
    }
}
