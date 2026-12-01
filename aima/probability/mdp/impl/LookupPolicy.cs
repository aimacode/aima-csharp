using System.Collections.Generic;

namespace aima.core.probability.mdp.impl
{
    /**
     * Default implementation of the Policy interface, which looks the action
     * of a state up in a dictionary.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class LookupPolicy<S, A> : Policy<S, A>
    {
        private readonly Dictionary<S, A> policy;

        public LookupPolicy(Dictionary<S, A> aPolicy)
        {
            policy = new Dictionary<S, A>(aPolicy);
        }

        // START-Policy

        public A action(S s)
        {
            return policy.GetValueOrDefault(s);
        }

        // END-Policy
    }
}
