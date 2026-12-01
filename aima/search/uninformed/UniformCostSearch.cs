using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.uninformed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.9 (3rd
     * Edition: Figure 3.14).<br>
     * <br>
     * 
     * <pre>
     * function UNIFORM-COST-SEARCH(problem) returns a solution node, or failure
     *   return BEST-FIRST-SEARCH(problem, PATH-COST)
     * 
     * function BEST-FIRST-SEARCH(problem, f) returns a solution node or failure
     *   node &lt;- NODE(STATE=problem.INITIAL)
     *   frontier &lt;- a priority queue ordered by f, with node as an element
     *   reached &lt;- a lookup table, with one entry with key problem.INITIAL and value node
     *   while not IS-EMPTY(frontier) do
     *     node &lt;- POP(frontier)
     *     if problem.IS-GOAL(node.STATE) then return node
     *     for each child in EXPAND(problem, node) do
     *       s &lt;- child.STATE
     *       if s is not in reached or child.PATH-COST &lt; reached[s].PATH-COST then
     *         reached[s] &lt;- child
     *         add child to frontier
     *   return failure
     * </pre>
     * 
     * Figure 3.9 Breadth-first search and uniform-cost search algorithms; Figure
     * 3.7 The best-first search algorithm.<br>
     * <br>
     * This implementation is more general. It supports TreeSearch and
     * GraphSearch by delegating search execution to an instance of type
     * {@link QueueSearch}; with GraphSearch (the default), a node whose state was
     * already expanded is discarded when it reaches the head of the frontier,
     * which has the same effect as replacing the costlier frontier node.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ciaran O'Reilly
     */
    public class UniformCostSearch : QueueBasedSearch
    {
        /** Creates a UniformCostSearch instance using GraphSearch. */
        public UniformCostSearch() : this(new GraphSearch())
        {

        }

        /**
         * Combines UniformCostSearch queue definition with the specified search
         * execution strategy.
         */
        public UniformCostSearch(QueueSearch impl)
            : base(impl, () => QueueFactory.createPriorityQueue(node => node.PathCost))
        {

        }
    }
}
