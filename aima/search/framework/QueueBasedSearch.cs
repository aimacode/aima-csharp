using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;

namespace aima.core.search.framework
{
    /**
     * Base class for all search algorithms which use a queue to manage not yet
     * explored nodes: the search strategy is given by the kind of frontier, and
     * the execution strategy (tree search, graph search, ...) by the
     * {@link QueueSearch} implementation it delegates to.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public abstract class QueueBasedSearch : SearchForActions
    {
        protected readonly QueueSearch impl;
        private readonly Func<Frontier> frontierFactory;

        protected QueueBasedSearch(QueueSearch impl, Func<Frontier> frontierFactory)
        {
            this.impl = impl;
            this.frontierFactory = frontierFactory;
        }

        public virtual List<agent.Action> search(Problem p)
        {
            return impl.search(p, frontierFactory());
        }

        public NodeExpander getNodeExpander()
        {
            return impl.getNodeExpander();
        }

        public Metrics getMetrics()
        {
            return impl.getMetrics();
        }
    }
}
