using aima.core.search.framework;
using aima.core.search.framework.qsearch;

namespace aima.core.search.informed
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 3.7 (3rd
     * Edition: page 92).<br>
     * <br>
     * 
     * <pre>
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
     * Figure 3.7 The best-first search algorithm. A node is selected for
     * expansion based on an evaluation function, f(n): the node with the lowest
     * evaluation is expanded first.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Ciaran O'Reilly
     * @author Mike Stampone
     */
    public class BestFirstSearch : QueueBasedSearch
    {
        private readonly EvaluationFunction evalFn;

        /**
         * Constructs a best first search from a specified search execution
         * strategy and an evaluation function.
         */
        public BestFirstSearch(QueueSearch impl, EvaluationFunction evalFn)
            : base(impl, () => QueueFactory.createPriorityQueue(evalFn.f))
        {
            this.evalFn = evalFn;
        }

        public EvaluationFunction getEvaluationFunction()
        {
            return evalFn;
        }
    }
}
