using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.gametheory
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 18.3.
     * <br>
     * <br>
     * A cooperative game (N, v): the players and the characteristic function
     * v, which gives the value of each coalition. It computes the Shapley
     * value, the fair division that pays each player the average, over all
     * the orderings of the players, of its marginal contribution v(C &cup;
     * {i}) - v(C) to the players before it, and checks whether a division of
     * the value is in the core, i.e., whether no coalition would be better off
     * on its own.
     *
     * @author Donato Meoli
     */
    public class CooperativeGame<P>
    {
        private const double TOLERANCE = 1e-9;

        private readonly List<P> players;
        private readonly Func<ISet<P>, double> v;

        /**
         * @param players
         *            the players N.
         * @param characteristicFunction
         *            the value v(C) of each coalition C.
         */
        public CooperativeGame(IEnumerable<P> players, Func<ISet<P>, double> characteristicFunction)
        {
            this.players = new List<P>(players);
            this.v = characteristicFunction;
        }

        public List<P> getPlayers()
        {
            return new List<P>(players);
        }

        public double value(IEnumerable<P> coalition)
        {
            return v(new HashSet<P>(coalition));
        }

        /**
         * @return the Shapley value of each player.
         */
        public Dictionary<P, double> shapleyValue()
        {
            Dictionary<P, double> phi = players.ToDictionary(p => p, p => 0.0);
            int orderings = 0;
            foreach (List<P> order in permutations(players))
            {
                orderings++;
                HashSet<P> preceding = new HashSet<P>();
                double before = v(new HashSet<P>(preceding));
                foreach (P i in order)
                {
                    preceding.Add(i);
                    double after = v(new HashSet<P>(preceding));
                    phi[i] = phi.GetValueOrDefault(i) + after - before;
                    before = after;
                }
            }
            return players.ToDictionary(p => p, p => phi.GetValueOrDefault(p) / orderings);
        }

        /**
         * @return true if the payoff is in the core: it divides exactly the
         *         value of the grand coalition, and each coalition C receives
         *         at least v(C).
         */
        public bool isInCore(Dictionary<P, double> payoff)
        {
            if (Math.Abs(players.Sum(p => payoff.GetValueOrDefault(p)) - value(players)) > TOLERANCE)
            {
                return false;
            }
            int n = players.Count;
            for (int mask = 1; mask < (1 << n) - 1; mask++)
            {
                List<P> coalition = new List<P>();
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0)
                    {
                        coalition.Add(players[i]);
                    }
                }
                if (coalition.Sum(p => payoff.GetValueOrDefault(p)) < value(coalition) - TOLERANCE)
                {
                    return false;
                }
            }
            return true;
        }

        private static IEnumerable<List<P>> permutations(List<P> items)
        {
            if (items.Count == 0)
            {
                yield return new List<P>();
                yield break;
            }
            for (int i = 0; i < items.Count; i++)
            {
                List<P> rest = new List<P>(items);
                rest.RemoveAt(i);
                foreach (List<P> tail in permutations(rest))
                {
                    tail.Insert(0, items[i]);
                    yield return tail;
                }
            }
        }

        public override string ToString()
        {
            return "CooperativeGame(" + string.Join(", ", players) + ")";
        }
    }
}
