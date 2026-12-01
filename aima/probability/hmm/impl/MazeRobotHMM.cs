using System;
using System.Collections.Generic;
using aima.core.probability.domain;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.hmm.impl
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 15.3.2.<br>
     * <br>
     * The localization HMM of the vacuum robot in a maze, given as rows of
     * characters where '#' is a wall. A cell is (row, column) and north is
     * up. The sensor reports a wall bit per heading N, S, W, E (bit 0 to 3 of
     * the evidence value), each wrong with probability epsilon, and the
     * transition model follows the policy of the robot:
     * <ul>
     * <li>Random: a move to a free neighbour chosen uniformly, as in the
     * book;</li>
     * <li>Southeast (exercise 15.7): with probability bias a move to the
     * south or east neighbours if there are any, otherwise a random
     * move;</li>
     * <li>Bump (exercise 15.8): straight on as long as it can, and a new
     * heading at random among the free ones when it meets a wall; its states
     * are (cell, heading).</li>
     * </ul>
     * The prior is uniform.
     *
     * @author Donato Meoli
     */
    public static class MazeRobotHMM
    {
        public enum Policy
        {
            Random,
            Southeast,
            Bump
        }

        public static readonly char[] HEADINGS = { 'N', 'S', 'W', 'E' };

        private static readonly int[][] DELTAS = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };

        /**
         * @return the free cells of the maze, row by row.
         */
        public static List<(int, int)> cells(string[] maze)
        {
            List<(int, int)> result = new List<(int, int)>();
            for (int r = 0; r < maze.Length; r++)
            {
                for (int c = 0; c < maze[r].Length; c++)
                {
                    if (maze[r][c] != '#')
                    {
                        result.Add((r, c));
                    }
                }
            }
            return result;
        }

        /**
         * @return the cell next to the given one in the direction of the
         *         heading.
         */
        public static (int, int) move((int, int) cell, char heading)
        {
            int h = Array.IndexOf(HEADINGS, heading);
            return (cell.Item1 + DELTAS[h][0], cell.Item2 + DELTAS[h][1]);
        }

        /**
         * @return whether the cell next to the given one in the direction of
         *         the heading is free.
         */
        public static bool isFree(string[] maze, (int, int) cell, char heading)
        {
            (int r, int c) = move(cell, heading);
            return r >= 0 && r < maze.Length && c >= 0 && c < maze[r].Length && maze[r][c] != '#';
        }

        /**
         * @return the true reading of the wall sensor in the cell, a bit per
         *         heading.
         */
        public static int walls(string[] maze, (int, int) cell)
        {
            int bits = 0;
            for (int h = 0; h < HEADINGS.Length; h++)
            {
                if (!isFree(maze, cell, HEADINGS[h]))
                {
                    bits |= 1 << h;
                }
            }
            return bits;
        }

        /**
         * @return the cell of a state of these HMMs, with or without a heading.
         */
        public static (int, int) cellOf(object state)
        {
            if (state is ValueTuple<(int, int), char> withHeading)
            {
                return withHeading.Item1;
            }
            return ((int, int))state;
        }

        public static HMM create(string[] maze, double epsilon, Policy policy = Policy.Random, double bias = 0.0)
        {
            List<object> states = new List<object>();
            foreach ((int, int) cell in cells(maze))
            {
                if (policy == Policy.Bump)
                {
                    foreach (char h in HEADINGS)
                    {
                        states.Add((cell, h));
                    }
                }
                else
                {
                    states.Add(cell);
                }
            }
            int n = states.Count;
            Dictionary<object, int> index = new Dictionary<object, int>();
            for (int i = 0; i < n; i++)
            {
                index[states[i]] = i;
            }
            double[][] T = new double[n][];
            for (int i = 0; i < n; i++)
            {
                T[i] = new double[n];
                (int, int) cell = cellOf(states[i]);
                List<char> free = new List<char>();
                foreach (char h in HEADINGS)
                {
                    if (isFree(maze, cell, h))
                    {
                        free.Add(h);
                    }
                }
                if (free.Count == 0)
                {
                    T[i][i] = 1.0;
                    continue;
                }
                if (policy == Policy.Bump)
                {
                    char heading = ((ValueTuple<(int, int), char>)states[i]).Item2;
                    if (free.Contains(heading))
                    {
                        T[i][index[(move(cell, heading), heading)]] += 1.0;
                    }
                    else
                    {
                        foreach (char h in free)
                        {
                            T[i][index[(move(cell, h), h)]] += 1.0 / free.Count;
                        }
                    }
                    continue;
                }
                List<char> southeast = free.FindAll(h => h == 'S' || h == 'E');
                foreach (char h in free)
                {
                    double p = 1.0 / free.Count;
                    if (policy == Policy.Southeast && southeast.Count > 0)
                    {
                        p = (1 - bias) / free.Count + (southeast.Contains(h) ? bias / southeast.Count : 0.0);
                    }
                    T[i][index[move(cell, h)]] += p;
                }
            }
            Dictionary<object, Matrix> sensor = new Dictionary<object, Matrix>();
            for (int bits = 0; bits < 1 << HEADINGS.Length; bits++)
            {
                Matrix O = new Matrix(n, n);
                for (int i = 0; i < n; i++)
                {
                    int truth = walls(maze, cellOf(states[i]));
                    int wrong = 0;
                    for (int h = 0; h < HEADINGS.Length; h++)
                    {
                        if (((bits ^ truth) >> h & 1) == 1)
                        {
                            wrong++;
                        }
                    }
                    O.set(i, i, Math.Pow(epsilon, wrong) * Math.Pow(1 - epsilon, HEADINGS.Length - wrong));
                }
                sensor[bits] = O;
            }
            double[] prior = new double[n];
            for (int i = 0; i < n; i++)
            {
                prior[i] = 1.0 / n;
            }
            RandVar state = new RandVar("MazeState", new ArbitraryTokenDomain(states.ToArray()));
            return new HMM(state, new Matrix(T), sensor, HMM.columnVector(prior));
        }
    }
}
