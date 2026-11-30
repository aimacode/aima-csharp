using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.probability.util
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.2
     * (3rd Edition: Section 20.2).<br>
     * <br>
     * A probability distribution formed by observing and counting examples,
     * the maximum-likelihood estimate of the probability of each value as its
     * relative frequency. With a default count of 1 (add-one smoothing) every
     * value asked for counts as observed once more, so that the unseen values
     * do not get probability 0; as in aima-python, asking for the probability
     * of an unseen value adds it to the possible values with the default
     * count.
     *
     * @author Donato Meoli
     */
    public class CountingProbDist<T>
    {
        // the values in the order of their first occurrence
        private readonly List<T> values = new List<T>();
        private readonly Dictionary<T, double> counts = new Dictionary<T, double>();
        private readonly double defaultCount;
        private double total;

        public CountingProbDist(IEnumerable<T> observations = null, double defaultCount = 0)
        {
            this.defaultCount = defaultCount;
            if (observations != null)
            {
                foreach (T o in observations)
                {
                    add(o);
                }
            }
        }

        /**
         * Adds an observation of the value.
         */
        public void add(T o)
        {
            smoothFor(o);
            counts[o] = counts.GetValueOrDefault(o) + 1;
            total++;
        }

        /**
         * Includes the value among the possible ones, with the default count,
         * whether or not it has been observed.
         */
        public void smoothFor(T o)
        {
            if (!counts.ContainsKey(o))
            {
                values.Add(o);
                counts[o] = defaultCount;
                total += defaultCount;
            }
        }

        /**
         * @return the estimate of the probability of the value (0 if nothing
         *         has been observed).
         */
        public double probability(T o)
        {
            smoothFor(o);
            return total == 0 ? 0 : counts.GetValueOrDefault(o) / total;
        }

        public double count(T o)
        {
            return counts.GetValueOrDefault(o);
        }

        public double getTotal()
        {
            return total;
        }

        public List<T> getValues()
        {
            return new List<T>(values);
        }

        /**
         * @return the n most frequent values with their counts, the ties in
         *         the order of the first occurrence.
         */
        public List<(T value, double count)> top(int n)
        {
            return values.Select((v, i) => (v, i)).OrderByDescending(p => counts.GetValueOrDefault(p.v))
                .ThenBy(p => p.i).Take(n).Select(p => (p.v, counts.GetValueOrDefault(p.v))).ToList();
        }

        /**
         * @return a value sampled with the probability of its count.
         */
        public T sample(Random random)
        {
            double r = random.NextDouble() * total;
            foreach (T v in values)
            {
                r -= counts.GetValueOrDefault(v);
                if (r < 0)
                {
                    return v;
                }
            }
            return values[values.Count - 1];
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            CountingProbDist<T> other = (CountingProbDist<T>)o;
            return defaultCount == other.defaultCount && counts.Count == other.counts.Count
                && counts.All(kv => other.counts.TryGetValue(kv.Key, out double c) && c == kv.Value);
        }

        public override int GetHashCode()
        {
            int hashCode = defaultCount.GetHashCode();
            foreach (KeyValuePair<T, double> kv in counts)
            {
                hashCode = unchecked(hashCode + (kv.Key.GetHashCode() ^ kv.Value.GetHashCode()));
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "{" + string.Join(", ", values.Select(v => v + ": " + counts.GetValueOrDefault(v))) + "}";
        }
    }
}
