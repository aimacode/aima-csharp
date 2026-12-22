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
     * {i}) - v(C) to the players before it, checks whether a division of
     * the value is in the core, i.e., whether no coalition would be better off
     * on its own, and finds a division in the core, if there is one, by
     * linear programming.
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

        /**
         * A payoff in the core, or null if the core is empty. Since a payoff
         * in the core gives each player i at least v({i}), it is written as
         * x<sub>i</sub> = v({i}) + z<sub>i</sub> with z &ge; 0, and z solves
         * the linear program min &Sigma;<sub>i</sub> z<sub>i</sub> s.t.
         * z(C) &ge; v(C) - &Sigma;<sub>i in C</sub> v({i}) for every nonempty
         * coalition C, the grand coalition included: the core is nonempty if
         * and only if the minimum of &Sigma;<sub>i</sub> x<sub>i</sub> is
         * v(N), and then every optimal x is in the core. The program is the
         * dual of max &Sigma;<sub>C</sub> (v(C) - &Sigma;<sub>i in C</sub>
         * v({i})) y<sub>C</sub> s.t. &Sigma;<sub>C &ni; i</sub> y<sub>C</sub>
         * &le; 1 for each player i, y &ge; 0, whose right-hand sides are
         * nonnegative, so that the simplex method of NormalFormGame solves it
         * from the slack basis and returns z as its dual solution.
         */
        public Dictionary<P, double> corePoint()
        {
            int n = players.Count;
            if (n == 0)
            {
                return new Dictionary<P, double>();
            }
            double[] single = players.Select(p => value(new[] { p })).ToArray();
            int coalitions = (1 << n) - 1;
            double[,] A = new double[n, coalitions];
            double[] c = new double[coalitions];
            for (int mask = 1; mask <= coalitions; mask++)
            {
                List<P> coalition = new List<P>();
                double excess = 0;
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0)
                    {
                        coalition.Add(players[i]);
                        A[i, mask - 1] = 1;
                        excess -= single[i];
                    }
                }
                c[mask - 1] = excess + value(coalition);
            }
            NormalFormGame.simplex(A, Enumerable.Repeat(1.0, n).ToArray(), c, out double[] z, out double _);
            Dictionary<P, double> x = new Dictionary<P, double>();
            for (int i = 0; i < n; i++)
            {
                x[players[i]] = single[i] + z[i];
            }
            double total = x.Values.Sum();
            double grand = value(players);
            if (total > grand + TOLERANCE * Math.Max(1, Math.Abs(grand)))
            {
                return null;
            }
            return x;
        }

        /**
         * @return true if the core is empty, i.e., if every division of v(N)
         *         leaves some coalition that would be better off on its own.
         */
        public bool isCoreEmpty()
        {
            return corePoint() == null;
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
