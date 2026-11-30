using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /**
     * Variant of the search interface. Since players can only control the next
     * move, method <code>makeDecision</code> returns only one action, not a
     * sequence of actions.
     * 
     * @author Ruediger Lunde
     */
    public interface AdversarialSearch<S, A>
    {
        /** Returns the action which appears to be the best at the given state. */
        A makeDecision(S state);

        /** Returns all the metrics of the search. */
        Metrics getMetrics();
    }
}
