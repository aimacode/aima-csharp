using System.Text;

namespace aima.core.search.csp.solver.inference
{
    /**
     * Provides information which might be useful for a caller of a constraint
     * propagation algorithm. It maintains old domains for variables and provides
     * means to restore the initial state of the CSP (before domain reduction
     * started). Additionally, a flag indicates whether an empty domain has been
     * found during propagation.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class DomainLog<VAR, VAL> : InferenceLog<VAR, VAL> where VAR : Variable
    {
        private readonly List<(VAR var, Domain<VAL> domain)> savedDomains = new List<(VAR var, Domain<VAL> domain)>();
        private readonly HashSet<VAR> affectedVariables = new HashSet<VAR>();
        private bool emptyDomainObserved;

        public void clear()
        {
            savedDomains.Clear();
            affectedVariables.Clear();
        }

        /**
         * Stores the specified domain for the specified variable if a domain has
         * not yet been stored for the variable.
         */
        public void storeDomainFor(VAR var, Domain<VAL> domain)
        {
            if (affectedVariables.Add(var))
            {
                savedDomains.Add((var, domain));
            }
        }

        public void setEmptyDomainFound(bool b)
        {
            emptyDomainObserved = b;
        }

        public bool isEmpty()
        {
            return savedDomains.Count == 0;
        }

        public void undo(CSP<VAR, VAL> csp)
        {
            foreach (var saved in savedDomains)
            {
                csp.setDomain(saved.var, saved.domain);
            }
        }

        public bool inconsistencyFound()
        {
            return emptyDomainObserved;
        }

        public override String ToString()
        {
            StringBuilder result = new StringBuilder();
            foreach (var saved in savedDomains)
            {
                result.Append(saved.var).Append('=').Append(saved.domain).Append(' ');
            }
            if (emptyDomainObserved)
            {
                result.Append('!');
            }
            return result.ToString();
        }
    }
}
