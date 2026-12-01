namespace aima.core.search.framework
{
    /**
     * Factory class for frontiers. Changes made here will affect all queue based
     * search algorithms of this library.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class QueueFactory
    {
        /**
         * Returns a priority queue; note that the node with the smallest value of
         * the priority function comes first.
         */
        public static Frontier createPriorityQueue(Func<Node, double> priority)
        {
            return new PriorityFrontier(priority);
        }

        /** Returns a last-in-first-out queue. */
        public static Frontier createLifoQueue()
        {
            return new LifoFrontier();
        }

        /** Returns a first-in-first-out queue. */
        public static Frontier createFifoQueue()
        {
            return new FifoFrontier();
        }
    }
}
