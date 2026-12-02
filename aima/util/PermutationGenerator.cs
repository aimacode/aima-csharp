namespace aima.core.util
{
    /**
     * Generates the r-permutations of a list, i.e. the ordered selections of r
     * distinct elements of it.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public class PermutationGenerator
    {
        /**
         * @param list
         *            the elements to select from.
         * @param r
         *            the number of elements of each permutation.
         * @return all the permutations of r distinct elements of the list (by
         *         position), in lexicographic order of the positions; none if r
         *         is greater than the length of the list.
         */
        public static IEnumerable<List<T>> generatePermutations<T>(List<T> list, int r)
        {
            if (r > list.Count)
            {
                yield break;
            }
            bool[] used = new bool[list.Count];
            List<T> current = new List<T>();
            foreach (List<T> permutation in extend(list, r, used, current))
            {
                yield return permutation;
            }
        }

        // PRIVATE

        private static IEnumerable<List<T>> extend<T>(List<T> list, int r, bool[] used, List<T> current)
        {
            if (current.Count == r)
            {
                yield return new List<T>(current);
                yield break;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (!used[i])
                {
                    used[i] = true;
                    current.Add(list[i]);
                    foreach (List<T> permutation in extend(list, r, used, current))
                    {
                        yield return permutation;
                    }
                    current.RemoveAt(current.Count - 1);
                    used[i] = false;
                }
            }
        }
    }
}
