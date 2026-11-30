using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.gametheory
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 18.2
     * (3rd Edition: Section 17.5).<br>
     * <br>
     * Non-cooperative games in normal form between two players. The payoff
     * matrices are indexed [row][column]: payoff1 is the payoff of the row
     * player and payoff2 that of the column player when the row player plays
     * the strategy of the row and the column player that of the column. The
     * class holds dominance (strong or weak) and its iterated elimination,
     * the pure strategy Nash equilibria, and the solution by linear
     * programming of a zero-sum game, whose value and optimal mixed strategies
     * exist by von Neumann's minimax theorem.
     *
     * @author Donato Meoli
     */
    public static class NormalFormGame
    {
        private const double EPSILON = 1e-12;

        /**
         * @return true if, for the player whose payoffs are the rows of the
         *         matrix (one row for each of its strategies, one column for
         *         each strategy of the opponent), strategy s dominates
         *         strategy t: strongly if s is better against every opponent
         *         strategy, weakly if it is never worse and better against at
         *         least one.
         */
        public static bool dominates(double[][] payoff, int s, int t, bool strongly = true)
        {
            return dominates(payoff[s], payoff[t], Enumerable.Range(0, payoff[s].Length).ToList(), strongly);
        }

        /**
         * @return the strategy (row) that dominates all the other strategies
         *         of the player, or null if there is none. For the column
         *         player, pass the transpose of its payoff matrix.
         */
        public static int? dominantStrategy(double[][] payoff, bool strongly = true)
        {
            for (int s = 0; s < payoff.Length; s++)
            {
                bool dominant = true;
                for (int t = 0; t < payoff.Length && dominant; t++)
                {
                    if (t != s && !dominates(payoff, s, t, strongly))
                    {
                        dominant = false;
                    }
                }
                if (dominant)
                {
                    return s;
                }
            }
            return null;
        }

        /**
         * Iterated elimination of dominated strategies: a rational player
         * never plays a dominated strategy, so any strategy of either player
         * dominated among those still in play is removed, until none is left.
         *
         * @return the surviving strategies of the row and of the column player.
         */
        public static (List<int> rows, List<int> cols) iteratedDominance(double[][] payoff1, double[][] payoff2,
            bool strongly = true)
        {
            List<int> rows = Enumerable.Range(0, payoff1.Length).ToList();
            List<int> cols = Enumerable.Range(0, payoff1[0].Length).ToList();
            double[][] payoff2T = transpose(payoff2);
            bool eliminated = true;
            while (eliminated)
            {
                int? row = findDominated(payoff1, rows, cols, strongly);
                if (row.HasValue)
                {
                    rows.Remove(row.Value);
                }
                int? col = findDominated(payoff2T, cols, rows, strongly);
                if (col.HasValue)
                {
                    cols.Remove(col.Value);
                }
                eliminated = row.HasValue || col.HasValue;
            }
            return (rows, cols);
        }

        /**
         * @return the pure strategy Nash equilibria (row, column), the
         *         profiles in which each player plays a best response to the
         *         other, in the order of the rows and then of the columns.
         */
        public static List<(int row, int col)> pureNashEquilibria(double[][] payoff1, double[][] payoff2)
        {
            List<(int, int)> equilibria = new List<(int, int)>();
            int m = payoff1.Length;
            int n = payoff1[0].Length;
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    bool rowBest = Enumerable.Range(0, m).All(k => payoff1[i][j] >= payoff1[k][j]);
                    bool colBest = Enumerable.Range(0, n).All(k => payoff2[i][j] >= payoff2[i][k]);
                    if (rowBest && colBest)
                    {
                        equilibria.Add((i, j));
                    }
                }
            }
            return equilibria;
        }

        /**
         * Solves a two-player zero-sum game by linear programming. The payoff
         * is that of the row (maximizing) player, the column player receiving
         * its negation. With the payoffs shifted by k to be positive, the
         * column player solves max &Sigma;<sub>j</sub> w<sub>j</sub> s.t.
         * &Sigma;<sub>j</sub> payoff[i][j] w<sub>j</sub> &le; 1 for each row
         * i, w &ge; 0; the value is 1 / &Sigma;<sub>j</sub> w<sub>j</sub> - k,
         * the column strategy is w normalized and the row strategy is the
         * normalized solution of the dual program, i.e., of the linear program
         * of the row player.
         *
         * @return the value of the game and the optimal mixed strategies of
         *         the row and of the column player.
         */
        public static (double value, double[] rowStrategy, double[] colStrategy) solveZeroSumGame(double[][] payoff)
        {
            int m = payoff.Length;
            int n = payoff[0].Length;
            double min = payoff.SelectMany(r => r).Min();
            double k = 1 - Math.Min(min, 0);
            double[,] A = new double[m, n];
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    A[i, j] = payoff[i][j] + k;
                }
            }
            double[] w = simplex(A, Enumerable.Repeat(1.0, m).ToArray(), Enumerable.Repeat(1.0, n).ToArray(),
                out double[] dual, out double sum);
            double shiftedValue = 1 / sum;
            double[] colStrategy = w.Select(x => x * shiftedValue).ToArray();
            double[] rowStrategy = dual.Select(x => x * shiftedValue).ToArray();
            return (shiftedValue - k, rowStrategy, colStrategy);
        }

        /**
         * The simplex method, with Bland's rule against cycling, for max c w
         * s.t. A w &le; b, w &ge; 0, with b &ge; 0 so that the slack
         * variables are a feasible basis.
         *
         * @param dual
         *            on return, the optimal solution of the dual program.
         * @param value
         *            on return, the optimal value.
         * @return the optimal solution.
         */
        public static double[] simplex(double[,] A, double[] b, double[] c, out double[] dual, out double value)
        {
            int m = b.Length;
            int n = c.Length;
            int rhs = n + m;
            double[,] t = new double[m + 1, n + m + 1];
            int[] basis = new int[m];
            for (int i = 0; i < m; i++)
            {
                if (b[i] < 0)
                {
                    throw new ArgumentException("The right-hand sides must be nonnegative.");
                }
                for (int j = 0; j < n; j++)
                {
                    t[i, j] = A[i, j];
                }
                t[i, n + i] = 1;
                t[i, rhs] = b[i];
                basis[i] = n + i;
            }
            for (int j = 0; j < n; j++)
            {
                t[m, j] = -c[j];
            }
            while (true)
            {
                int enter = -1;
                for (int j = 0; j < n + m && enter < 0; j++)
                {
                    if (t[m, j] < -EPSILON)
                    {
                        enter = j;
                    }
                }
                if (enter < 0)
                {
                    break;
                }
                int leave = -1;
                double best = double.PositiveInfinity;
                for (int i = 0; i < m; i++)
                {
                    if (t[i, enter] > EPSILON)
                    {
                        double ratio = t[i, rhs] / t[i, enter];
                        if (leave < 0 || ratio < best - EPSILON
                            || (Math.Abs(ratio - best) <= EPSILON && basis[i] < basis[leave]))
                        {
                            best = ratio;
                            leave = i;
                        }
                    }
                }
                if (leave < 0)
                {
                    throw new ArgumentException("The linear program is unbounded.");
                }
                double pivot = t[leave, enter];
                for (int j = 0; j <= rhs; j++)
                {
                    t[leave, j] /= pivot;
                }
                for (int i = 0; i <= m; i++)
                {
                    if (i != leave && t[i, enter] != 0)
                    {
                        double factor = t[i, enter];
                        for (int j = 0; j <= rhs; j++)
                        {
                            t[i, j] -= factor * t[leave, j];
                        }
                    }
                }
                basis[leave] = enter;
            }
            double[] x = new double[n];
            for (int i = 0; i < m; i++)
            {
                if (basis[i] < n)
                {
                    x[basis[i]] = t[i, rhs];
                }
            }
            dual = new double[m];
            for (int i = 0; i < m; i++)
            {
                dual[i] = t[m, n + i];
            }
            value = t[m, rhs];
            return x;
        }

        // a strategy of own dominated by another against the opponent
        // strategies still in play
        private static int? findDominated(double[][] payoff, List<int> own, List<int> opponent, bool strongly)
        {
            foreach (int s in own)
            {
                foreach (int t in own)
                {
                    if (s != t && dominates(payoff[t], payoff[s], opponent, strongly))
                    {
                        return s;
                    }
                }
            }
            return null;
        }

        private static bool dominates(double[] better, double[] worse, List<int> columns, bool strongly)
        {
            if (strongly)
            {
                return columns.All(j => better[j] > worse[j]);
            }
            return columns.All(j => better[j] >= worse[j]) && columns.Any(j => better[j] > worse[j]);
        }

        private static double[][] transpose(double[][] a)
        {
            double[][] t = new double[a[0].Length][];
            for (int j = 0; j < t.Length; j++)
            {
                t[j] = new double[a.Length];
                for (int i = 0; i < a.Length; i++)
                {
                    t[j][i] = a[i][j];
                }
            }
            return t;
        }
    }
}
