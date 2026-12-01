using System.Numerics;

namespace aima.core.util
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Appendix B.2,
     * the generator of the pseudocode notation (Figure 29.1 in the
     * index of aima-python):<br>
     * <br>
     *
     * <pre>
     * generator POWERS-OF-2() yields ints
     *   i &larr; 1
     *   while true do
     *     yield i
     *     i &larr; 2 &times; i
     * </pre>
     *
     * The generator yields 1, 2, 4, 8, ... for as long as it is asked; the
     * numbers are BigInteger, so they never overflow.
     *
     * @author Donato Meoli
     */
    public static class PowersOfTwo
    {
        public static IEnumerable<BigInteger> generate()
        {
            BigInteger i = BigInteger.One;
            while (true)
            {
                yield return i;
                i = 2 * i;
            }
        }
    }
}
