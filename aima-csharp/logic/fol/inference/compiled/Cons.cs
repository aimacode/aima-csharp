using System.Text;

namespace aima.core.logic.fol.inference.compiled
{
    /**
     * A cell [head | tail] of the lists of compiled logic programs; the empty
     * list is {@link #NIL}.
     *
     * @author Donato Meoli
     */
    public class Cons
    {
        /**
         * The empty list [ ].
         */
        public static readonly Object NIL = new Nil();

        private readonly Object head;
        private readonly Object tail;

        public Cons(Object head, Object tail)
        {
            this.head = head;
            this.tail = tail;
        }

        public Object getHead()
        {
            return head;
        }

        public Object getTail()
        {
            return tail;
        }

        /**
         * @return the list of the given items, ending with the given tail
         *         (NIL for a proper list).
         */
        public static Object list(IEnumerable<Object> items, Object tail)
        {
            Object result = tail;
            foreach (Object item in items.Reverse())
            {
                result = new Cons(item, result);
            }
            return result;
        }

        /**
         * @return the proper list of the given items.
         */
        public static Object list(params Object[] items)
        {
            return list(items, NIL);
        }

        public override String ToString()
        {
            StringBuilder sb = new StringBuilder("[").Append(head);
            Object rest = tail;
            while (rest is Cons)
            {
                Cons cell = (Cons)rest;
                sb.Append(", ").Append(cell.head);
                rest = cell.tail;
            }
            if (rest != NIL)
            {
                sb.Append(" | ").Append(rest);
            }
            return sb.Append("]").ToString();
        }

        // PRIVATE

        private class Nil
        {
            public override String ToString()
            {
                return "[]";
            }
        }
    }
}
