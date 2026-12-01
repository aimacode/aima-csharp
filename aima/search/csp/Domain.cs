using System.Collections;

namespace aima.core.search.csp
{
    /**
     * A domain Di consists of a set of allowable values {v1, ... , vk} for the
     * corresponding variable Xi and defines a default order on those values. This
     * implementation guarantees, that domains are never changed after they have
     * been created. Domain restriction is implemented by replacement of old
     * domains by new domains.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class Domain<VAL> : IEnumerable<VAL>
    {
        private readonly VAL[] values;

        public Domain(List<VAL> values)
        {
            this.values = values.ToArray();
        }

        public Domain(params VAL[] values)
        {
            this.values = (VAL[])values.Clone();
        }

        public int size()
        {
            return values.Length;
        }

        public VAL get(int index)
        {
            return values[index];
        }

        public bool isEmpty()
        {
            return values.Length == 0;
        }

        public bool contains(VAL value)
        {
            return values.Contains(value);
        }

        public IEnumerator<VAL> GetEnumerator()
        {
            return ((IEnumerable<VAL>)values).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public List<VAL> asList()
        {
            return new List<VAL>(values);
        }

        public override bool Equals(Object obj)
        {
            return obj is Domain<VAL> other && GetType() == obj.GetType() && values.SequenceEqual(other.values);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (VAL v in values)
            {
                hash = hash * 31 + (v == null ? 0 : v.GetHashCode());
            }
            return hash;
        }

        public override String ToString()
        {
            return "{" + string.Join(", ", values) + "}";
        }
    }
}
