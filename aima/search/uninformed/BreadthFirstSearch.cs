using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.9 (3rd
     * Edition: Figure 3.11).<br>
     * <br>
     * 
     * <pre>
     * function BREADTH-FIRST-SEARCH(problem) returns a solution node or failure
     *   node &lt;- NODE(problem.INITIAL)
     *   if problem.IS-GOAL(node.STATE) then return node
     *   frontier &lt;- a FIFO queue, with node as an element
     *   reached &lt;- {problem.INITIAL}
     *   while not IS-EMPTY(frontier) do
     *     node &lt;- POP(frontier)
     *     for each child in EXPAND(problem, node) do
     *       s &lt;- child.STATE
     *       if problem.IS-GOAL(s) then return child
     *       if s is not in reached then
     *         add s to reached
     *         add child to frontier
     *   return failure
     * </pre>
     * 
     * Figure 3.9 Breadth-first search and uniform-cost search algorithms.<br>
     * <br>
     * <b>Note:</b> Supports TreeSearch, GraphSearch, and GraphSearchBFS (the
     * default, whose explored and frontier states form the reached set of the
     * pseudocode). Just provide an instance of the desired QueueSearch
     * implementation to the constructor!
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ciaran O'Reilly
     */
    public class BreadthFirstSearch : QueueBasedSearch
    {
        public BreadthFirstSearch() : this(new GraphSearchBFS())
        {

        }

        public BreadthFirstSearch(QueueSearch impl) : base(impl, QueueFactory.createFifoQueue)
        {
            // Goal test is to be applied to each node when it is generated
            // rather than when it is selected for expansion.
            impl.setEarlyGoalCheck(true);
        }
    }
}
