namespace aima.core.search.framework
{
    /**
     * The collection of nodes that are waiting to be expanded by a queue based
     * search: a FIFO queue, a LIFO queue (stack), or a priority queue. It takes the
     * place of the java.util.Queue used by the Java implementation; instances are
     * created by {@link QueueFactory}.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public abstract class Frontier
    {
        /** Inserts the node into the frontier. */
        public abstract void add(Node node);

        /** Removes and returns the node at the head of the frontier. */
        public abstract Node remove();

        /** Returns, without removing it, the node at the head of the frontier. */
        public abstract Node peek();

        /** Returns the number of nodes in the frontier. */
        public abstract int size();

        public bool isEmpty()
        {
            return size() == 0;
        }
    }

    /** First-in-first-out frontier. */
    public class FifoFrontier : Frontier
    {
        private readonly Queue<Node> queue = new Queue<Node>();

        public override void add(Node node)
        {
            queue.Enqueue(node);
        }

        public override Node remove()
        {
            return queue.Dequeue();
        }

        public override Node peek()
        {
            return queue.Peek();
        }

        public override int size()
        {
            return queue.Count;
        }
    }

    /** Last-in-first-out frontier (stack). */
    public class LifoFrontier : Frontier
    {
        private readonly Stack<Node> stack = new Stack<Node>();

        public override void add(Node node)
        {
            stack.Push(node);
        }

        public override Node remove()
        {
            return stack.Pop();
        }

        public override Node peek()
        {
            return stack.Peek();
        }

        public override int size()
        {
            return stack.Count;
        }
    }

    /**
     * Priority queue frontier: the node with the lowest value of the priority
     * function comes first, and nodes with equal priority come out in the order in
     * which they were inserted, so that the search is deterministic.
     */
    public class PriorityFrontier : Frontier
    {
        private readonly Func<Node, double> priority;
        private readonly PriorityQueue<Node, (double, long)> queue = new PriorityQueue<Node, (double, long)>();
        private long insertions = 0;

        public PriorityFrontier(Func<Node, double> priority)
        {
            this.priority = priority;
        }

        /** Returns the priority function of this frontier (lower comes first). */
        public double getPriority(Node node)
        {
            return priority(node);
        }

        public override void add(Node node)
        {
            queue.Enqueue(node, (priority(node), insertions++));
        }

        public override Node remove()
        {
            return queue.Dequeue();
        }

        public override Node peek()
        {
            return queue.Peek();
        }

        public override int size()
        {
            return queue.Count;
        }
    }
}
