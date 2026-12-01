namespace aima.core.search.nondeterministic
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 4.3.1 (3rd
     * Edition: page 134).<br>
     * <br>
     * Closely related to {@link aima.core.search.framework.problem.ResultFunction},
     * but for non-deterministic problems; in these problems, the outcome of an
     * action will be a set of results, not a single result. This class implements
     * the deterministic version of the function RESULTS(s, a), which returns the
     * states that might result from doing action a in state s.
     * 
     * @author Donato Meoli
     * @author Andrew Brown
     */
    public interface ResultsFunction
    {
        /**
         * Returns the states that might result from doing action a in state s.
         */
        List<Object> results(Object s, agent.Action a);
    }
}
