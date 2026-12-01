using System.Collections.Generic;

namespace aima.core.probability.mdp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.2.2
     * (3rd Edition: page 656).<br>
     * <br>
     * Given a policy &pi;<sub>i</sub>, calculate U<sub>i</sub> =
     * U<sup>&pi;<sub>i</sub></sup>, the utility of each state if
     * &pi;<sub>i</sub> were to be executed.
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
    public interface PolicyEvaluation<S, A>
    {
        /**
         * @param pi_i
         *            a policy vector indexed by state
         * @param U
         *            a vector of utilities for states in S
         * @param mdp
         *            an MDP with states S, actions A(s), transition model
         *            P(s'|s,a)
         * @return U<sub>i</sub> = U<sup>&pi;<sub>i</sub></sup>, the utility
         *         of each state if &pi;<sub>i</sub> were to be executed.
         */
        Dictionary<S, double> evaluate(Dictionary<S, A> pi_i, Dictionary<S, double> U, MarkovDecisionProcess<S, A> mdp);
    }
}
