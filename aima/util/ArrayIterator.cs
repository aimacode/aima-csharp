using System.Collections;

namespace aima.core.util
{
    /**
     * Iterates efficiently through an array.
     * 
     * @author Shobhit Lamba
     * @author Ruediger Lunde
     */
    public class ArrayIterator<T> : IEnumerator<T>
    {
        T[] values;
        int counter;

        public T Current
        {
            get
            {
                return values[counter];
            }
        }

        object IEnumerator.Current
        {
            get
            {
                return Current;
            }
        }

        public ArrayIterator(T[] values)
        {
            this.values = values;
            counter = 0;
        }

        public bool hasNext()
        {
            return counter < values.Length;
        }

        public T next()
        {
            return values[counter++];
        }

        public void remove()
        {
            throw new NotSupportedException();
        }

        public bool MoveNext()
        {
            counter++;
            return (counter < values.Length);
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public void Reset()
        {
            throw new NotImplementedException();
        }
    }
}
