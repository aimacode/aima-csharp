using System;
using System.Collections.Generic;

namespace aima.core.probability.domain
{
    /**
     * Base implementation of a finite domain, which indexes its possible
     * values in the order they are given.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public abstract class AbstractFiniteDomain : FiniteDomain
    {
        private readonly List<object> possibleValues = new List<object>();
        private readonly Dictionary<object, int> valueToIdx = new Dictionary<object, int>();

        protected AbstractFiniteDomain(IEnumerable<object> values)
        {
            foreach (object value in values)
            {
                if (null == value)
                {
                    throw new ArgumentException("The values of a domain must not be null.");
                }
                if (!valueToIdx.ContainsKey(value))
                {
                    valueToIdx[value] = possibleValues.Count;
                    possibleValues.Add(value);
                }
            }
        }

        // START-Domain

        public bool isFinite()
        {
            return true;
        }

        public bool isInfinite()
        {
            return false;
        }

        public int size()
        {
            return possibleValues.Count;
        }

        public abstract bool isOrdered();

        // END-Domain

        // START-FiniteDomain

        public IList<object> getPossibleValues()
        {
            return possibleValues.AsReadOnly();
        }

        public int getOffset(object value)
        {
            int idx;
            if (null == value || !valueToIdx.TryGetValue(value, out idx))
            {
                throw new ArgumentException("Value [" + value + "] is not a possible value of this domain.");
            }
            return idx;
        }

        public object getValueAt(int offset)
        {
            if (offset < 0 || offset >= possibleValues.Count)
            {
                return null;
            }
            return possibleValues[offset];
        }

        // END-FiniteDomain

        public override bool Equals(object o)
        {
            if (ReferenceEquals(this, o))
            {
                return true;
            }
            if (null == o || o.GetType() != GetType())
            {
                return false;
            }
            AbstractFiniteDomain other = (AbstractFiniteDomain)o;
            if (isOrdered() != other.isOrdered() || possibleValues.Count != other.possibleValues.Count)
            {
                return false;
            }
            for (int i = 0; i < possibleValues.Count; i++)
            {
                if (!possibleValues[i].Equals(other.possibleValues[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (object value in possibleValues)
            {
                hash = 31 * hash + value.GetHashCode();
            }
            return hash;
        }

        public override string ToString()
        {
            return "[" + string.Join(", ", possibleValues) + "]";
        }
    }
}
