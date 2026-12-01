namespace aima.core.probability.mdp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 17.1
     * (3rd Edition: page 647).<br>
     * <br>
     * A solution to a Markov decision process is called a <b>policy</b>. It
     * specifies what the agent should do for any state that the agent might
     * reach. It is traditional to denote a policy by &pi;, and &pi;(s) is the
     * action recommended by the policy &pi; for state s.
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
    public interface Policy<S, A>
    {
        /**
         * @return &pi;(s), the action recommended by the policy for state s
         *         (the default value of A, e.g. null, for a terminal state).
         */
        A action(S s);
    }
}
