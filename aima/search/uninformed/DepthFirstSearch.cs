using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 3.4.3
     * (3rd Edition: page 85).<br>
     * <br>
     * Depth-first search always expands the deepest node in the current frontier
     * of the search tree: it is best-first search with a LIFO queue as frontier.
     * <br>
     * <b>Note:</b> Supports TreeSearch and GraphSearch. Just provide an instance
     * of the desired QueueSearch implementation to the constructor!
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ravi Mohan
     */
    public class DepthFirstSearch : QueueBasedSearch
    {
        public DepthFirstSearch(QueueSearch impl) : base(impl, QueueFactory.createLifoQueue)
        {

        }
    }
}
