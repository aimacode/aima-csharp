using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.mdp;
using aima.core.probability.mdp.impl;
using aima.core.probability.mdp.search;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 17 (making complex
     * decisions).
     *
     * @author Donato Meoli
     */
    public class Exercises4e17Test
    {
        private static bool near(double x, double y, double tol = 1e-9)
        {
            return Math.Abs(x - y) <= tol;
        }

        // transitions[s][a] = [(p, s', r), ...]
        private sealed class Transitions : Dictionary<object, Dictionary<object, List<(double p, object s1, double r)>>>
        {
        }

        // an MDP from transitions[s][a], with the reward function R(s, a, s') that
        // valueIterationSequence takes; the terminals have no actions
        private static (MDP<object, object>, Func<object, object, object, double>) mdpWithRewards(Transitions transitions,
            params object[] terminals)
        {
            var rewards = new Dictionary<(object, object, object), double>();
            foreach (var s in transitions)
            {
                foreach (var a in s.Value)
                {
                    foreach ((double p, object s1, double r) in a.Value)
                    {
                        rewards[(s.Key, a.Key, s1)] = r;
                    }
                }
            }
            var states = new HashSet<object>(transitions.Keys.Concat(terminals));
            var mdp = new MDP<object, object>(states, null,
                s => transitions.TryGetValue(s, out var acts) ? new HashSet<object>(acts.Keys) : new HashSet<object>(),
                (s1, s, a) => transitions[s][a].Where(o => o.s1.Equals(s1)).Sum(o => o.p), s => 0);
            return (mdp, (s, a, s1) => rewards[(s, a, s1)]);
        }

        private static List<Dictionary<object, double>> valueIterationSequence(MDP<object, object> mdp, double gamma, int k,
            Func<object, object, object, double> reward)
        {
            return new ValueIteration<object, object>(gamma).valueIterationSequence(mdp, k, reward);
        }

        // the first k from which V_k stays equal to the last V (in state s, or everywhere)
        private static int convergedAt(List<Dictionary<object, double>> V, object s = null)
        {
            List<object> keys = s != null ? new List<object> { s } : V[V.Count - 1].Keys.ToList();
            return Enumerable.Range(0, V.Count).First(k =>
                Enumerable.Range(k, V.Count - k).All(j => keys.All(x => near(V[j][x], V[V.Count - 1][x]))));
        }

        // a board of width 4 and height 4, as its filled cells; a piece is a
        // horizontal row of 1 or 2 cells
        private const int WIDTH = 4, HEIGHT = 4;
        private static readonly int[] PIECES = { 1, 2 };

        private static string key(IEnumerable<(int, int)> cells)
        {
            return string.Join(" ", cells.OrderBy(c => c.Item1).ThenBy(c => c.Item2).Select(c => c.Item1 + "," + c.Item2));
        }

        private static HashSet<(int, int)> cellsOf(string board)
        {
            return new HashSet<(int, int)>(board.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Split(',')).Select(c => (int.Parse(c[0]), int.Parse(c[1]))));
        }

        // the board after the piece falls at column, the lines cleared, and
        // whether the game is over
        private static (string, int, bool) drop(string board, int piece, int column)
        {
            HashSet<(int, int)> cells = cellsOf(board);
            int bottom = Enumerable.Range(column, piece)
                .Max(c => cells.Where(xy => xy.Item1 == c).Select(xy => xy.Item2 + 1).DefaultIfEmpty(0).Max());
            if (bottom >= HEIGHT)
            {
                return (board, 0, true);
            }
            foreach (int c in Enumerable.Range(column, piece))
            {
                cells.Add((c, bottom));
            }
            List<int> full = Enumerable.Range(0, HEIGHT).Where(y => Enumerable.Range(0, WIDTH).All(x => cells.Contains((x, y))))
                .ToList();
            var left = cells.Where(xy => !full.Contains(xy.Item2)).Select(xy => (xy.Item1, xy.Item2 - full.Count(f => f < xy.Item2)));
            return (key(left), full.Count, false);
        }

        private static int[] placements(int piece)
        {
            return Enumerable.Range(0, WIDTH - piece + 1).ToArray();
        }

        private static int play(Func<string, int, int> choose, Random rng, int pieces = 30)
        {
            string board = "";
            int total = 0;
            for (int i = 0; i < pieces; i++)
            {
                int piece = PIECES[rng.Next(PIECES.Length)];
                (string after, int lines, bool over) = drop(board, piece, choose(board, piece));
                board = after;
                total += lines;
                if (over)
                {
                    break;
                }
            }
            return total;
        }

        // the first of the items with the largest key
        private static T argmax<T>(IEnumerable<T> items, Func<T, double> f)
        {
            T best = default;
            double bestValue = double.NegativeInfinity;
            bool first = true;
            foreach (T x in items)
            {
                double v = f(x);
                if (first || v > bestValue)
                {
                    best = x;
                    bestValue = v;
                    first = false;
                }
            }
            return best;
        }

        // UCT for the Tetris MDP: decision nodes are (board, piece), the next piece
        // is the chance outcome, and the rollouts are random
        private static int uct(string board, int piece, Random rng, int simulations = 40, int depth = 8)
        {
            double C = Math.Sqrt(2);
            var N = new Dictionary<string, int>();
            var Q = new Dictionary<(string, int), double[]>();

            int rollout(string b, int d)
            {
                int total = 0;
                for (int i = 0; i < d; i++)
                {
                    int p = PIECES[rng.Next(PIECES.Length)];
                    int[] options = placements(p);
                    (string after, int lines, bool over) = drop(b, p, options[rng.Next(options.Length)]);
                    b = after;
                    total += lines;
                    if (over)
                    {
                        break;
                    }
                }
                return total;
            }

            double simulate(string b, int p, int d)
            {
                if (d == 0)
                {
                    return 0;
                }
                string node = b + "|" + p;
                int[] options = placements(p);
                if (!N.ContainsKey(node))
                {
                    N[node] = 0;
                    foreach (int a in options)
                    {
                        Q[(node, a)] = new double[] { 0, 0 };
                    }
                    (string next, int cleared, bool end) = drop(b, p, options[rng.Next(options.Length)]);
                    return cleared + (end ? 0 : rollout(next, d - 1));
                }
                int chosen = argmax(options, a => Q[(node, a)][0] == 0 ? double.PositiveInfinity
                    : Q[(node, a)][1] / Q[(node, a)][0] + C * Math.Sqrt(Math.Log(N[node]) / Q[(node, a)][0]));
                (string after, int lines, bool over) = drop(b, p, chosen);
                double value = lines + (over ? 0 : simulate(after, PIECES[rng.Next(PIECES.Length)], d - 1));
                N[node]++;
                Q[(node, chosen)][0]++;
                Q[(node, chosen)][1] += value;
                return value;
            }

            for (int i = 0; i < simulations; i++)
            {
                simulate(board, piece, depth);
            }
            return argmax(placements(piece), a => Q[(board + "|" + piece, a)][0]);
        }

        // 4e17-Making-Complex-Decisions/ex_1
        // 4e/17/UCTT
        [Fact]
        public void Ch4e17Ex01UctForTetris()
        {
            // dropping and clearing lines
            (string board, int lines, bool over) = drop("", 2, 0);
            (board, lines, over) = drop(board, 2, 2);
            Assert.True(lines == 1 && board == "" && !over);
            // UCT clears more lines than the random policy, on the same sequences of pieces
            Random chooser = new Random(0), planner = new Random(1);
            int randomPolicy = Enumerable.Range(0, 4).Sum(s =>
                play((b, p) => placements(p)[chooser.Next(placements(p).Length)], new Random(s), 20));
            int withUct = Enumerable.Range(0, 4).Sum(s => play((b, p) => uct(b, p, planner), new Random(s), 20));
            Assert.True(withUct > randomPolicy);
        }

        private static (MDP<object, object>, Func<object, object, object, double>) cube(int N, double p)
        {
            var goal = (N, N, N);
            var steps = new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) };
            var transitions = new Transitions();
            foreach (int x in Enumerable.Range(0, N + 1))
            {
                foreach (int y in Enumerable.Range(0, N + 1))
                {
                    foreach (int z in Enumerable.Range(0, N + 1))
                    {
                        var c = (x, y, z);
                        if (c == goal)
                        {
                            continue;
                        }
                        var acts = new Dictionary<object, List<(double p, object s1, double r)>> { { "stay", new() { (1, c, 0) } } };
                        foreach (var d in steps)
                        {
                            var c1 = (x + d.Item1, y + d.Item2, z + d.Item3);
                            if (new[] { c1.Item1, c1.Item2, c1.Item3 }.All(v => 0 <= v && v <= N))
                            {
                                acts[d] = new() { (p, c1, c1 == goal ? 1 : 0), (1 - p, c, 0) };
                            }
                        }
                        transitions[c] = acts;
                    }
                }
            }
            return mdpWithRewards(transitions, goal);
        }

        // 4e17-Making-Complex-Decisions/ex_4
        // 4e/17/CUGD
        [Fact]
        public void Ch4e17Ex04TheCubeWithAGoalCorner()
        {
            int N = 1;
            double p = 0.5, gamma = 0.9;
            (var mdp, var reward) = cube(N, p);
            List<Dictionary<object, double>> V = valueIterationSequence(mdp, gamma, 400, reward);
            object origin = (0, 0, 0);
            int k = Enumerable.Range(0, V.Count).First(i => V[i][origin] > 0);
            // as in the authors' answer: k = 3N, then (gamma p)^3N / gamma, and V*
            Assert.Equal(3 * N, k);
            Assert.True(near(V[k][origin], Math.Pow(gamma * p, 3 * N) / gamma));
            Assert.True(near(V[V.Count - 1][origin], Math.Pow(gamma * p / (1 - gamma + gamma * p), 3 * N) / gamma));
        }

        // 4e17-Making-Complex-Decisions/ex_5
        // 4e/17/VALG
        [Fact]
        public void Ch4e17Ex05ValueIterationFromBelow()
        {
            Random rng = new Random(5);
            for (int trial = 0; trial < 20; trial++)
            {
                int[] states = { 0, 1, 2, 3 };
                string[] actions = { "a", "b" };
                var transitions = new Transitions();
                foreach (int s in states)
                {
                    transitions[s] = new Dictionary<object, List<(double p, object s1, double r)>>();
                    foreach (string a in actions)
                    {
                        double[] w = states.Select(i => rng.NextDouble()).ToArray();
                        transitions[s][a] = states.Select(s1 => (w[s1] / w.Sum(), (object)s1, 5 * rng.NextDouble())).ToList();
                    }
                }
                (var mdp, var reward) = mdpWithRewards(transitions);
                List<Dictionary<object, double>> V = valueIterationSequence(mdp, 0.8, 150, reward);
                // V_1 is the best expected reward of one step
                Assert.All(states, s => Assert.True(near(V[1][s], actions.Max(a => transitions[s][a].Sum(o => o.p * o.r)))));
                // with nonnegative rewards, V_k never decreases and never passes V*
                for (int i = 0; i + 1 < V.Count; i++)
                {
                    Assert.All(states, s => Assert.True(V[i][s] <= V[i + 1][s] + 1e-12 && V[i][s] <= V[V.Count - 1][s] + 1e-9));
                }
            }
        }

        private static readonly Dictionary<string, (int, int)> MOVES = new Dictionary<string, (int, int)>
        {
            { "up", (0, 1) }, { "down", (0, -1) }, { "left", (-1, 0) }, { "right", (1, 0) }
        };

        // a deterministic grid world: moves into a wall stay, the cells in exits have
        // the action exit, with their reward, to the terminal T; every other reward
        // is 0, and the rewards are changed to scale * R + shift
        private static (MDP<object, object>, Func<object, object, object, double>, Transitions) exitGrid(
            List<(int, int)> cells, Dictionary<(int, int), double> exits, double shift = 0, double scale = 1)
        {
            var transitions = new Transitions();
            foreach (var c in cells)
            {
                var acts = new Dictionary<object, List<(double p, object s1, double r)>>();
                foreach (var move in MOVES)
                {
                    var c1 = (c.Item1 + move.Value.Item1, c.Item2 + move.Value.Item2);
                    acts[move.Key] = new() { (1, cells.Contains(c1) ? c1 : c, shift) };
                }
                if (exits.ContainsKey(c))
                {
                    acts["exit"] = new() { (1, "T", scale * exits[c] + shift) };
                }
                transitions[c] = acts;
            }
            (var mdp, var reward) = mdpWithRewards(transitions, "T");
            return (mdp, reward, transitions);
        }

        private static Dictionary<object, HashSet<object>> optimalActions(Transitions transitions, Dictionary<object, double> V,
            double gamma)
        {
            Func<object, object, double> q = (s, a) => transitions[s][a].Sum(o => o.p * (o.r + gamma * V[o.s1]));
            return transitions.ToDictionary(kv => kv.Key, kv => new HashSet<object>(kv.Value.Keys.Where(a =>
                near(q(kv.Key, a), kv.Value.Keys.Max(b => q(kv.Key, b))))));
        }

        private static readonly List<(int, int)> GMDP = Enumerable.Range(0, 4)
            .SelectMany(x => Enumerable.Range(0, 3).Select(y => (x, y))).Where(c => c != (1, 1)).ToList();

        private static bool samePolicy(Dictionary<object, HashSet<object>> a, Dictionary<object, HashSet<object>> b)
        {
            return a.Count == b.Count && a.All(kv => b.ContainsKey(kv.Key) && kv.Value.SetEquals(b[kv.Key]));
        }

        // 4e17-Making-Complex-Decisions/ex_6
        // 4e/17/GMDP
        [Fact]
        public void Ch4e17Ex06GridWorldsWithExits()
        {
            // (a)(ii) a discount factor can change the optimal policy: two states with a reward of
            // 1 for each move between them, and an exit from B worth 100
            foreach ((double gamma, string best) in new[] { (0.5, "exit"), (0.999, "move") })
            {
                var transitions = new Transitions
                {
                    { "A", new Dictionary<object, List<(double p, object s1, double r)>> { { "move", new() { (1, "B", 1) } } } },
                    {
                        "B", new Dictionary<object, List<(double p, object s1, double r)>>
                        {
                            { "move", new() { (1, "A", 1) } }, { "exit", new() { (1, "T", 100) } }
                        }
                    }
                };
                (var mdp, var reward) = mdpWithRewards(transitions, "T");
                List<Dictionary<object, double>> V = valueIterationSequence(mdp, gamma, 20000, reward);
                Assert.True(optimalActions(transitions, V[V.Count - 1], gamma)["B"].SetEquals(new object[] { best }));
            }
            // (b) the first grid, with A = (1, 0) and B = (0, 2)
            var exits = new Dictionary<(int, int), double> { { (3, 2), 1 }, { (3, 0), 100 } };
            {
                (var mdp, var reward, var transitions) = exitGrid(GMDP, exits);
                List<Dictionary<object, double>> V = valueIterationSequence(mdp, 0.5, 40, reward);
                // as in the authors' answer
                Assert.True(near(V[V.Count - 1][(1, 0)], 25) && near(V[V.Count - 1][(0, 2)], 25.0 / 8));
                Assert.Equal(6, convergedAt(V));
                Dictionary<object, HashSet<object>> policy = optimalActions(transitions, V[V.Count - 1], 0.5);
                var same = new List<string>();
                foreach ((string name, double scale, double shift, bool square) in new[]
                         {
                             ("I", 10.0, 0.0, false), ("II", 1.0, 1.0, false), ("III", 1.0, 0.0, true), ("IV", 0.0, -1.0, false)
                         })
                {
                    var changed = square ? exits.ToDictionary(kv => kv.Key, kv => kv.Value * kv.Value) : exits;
                    (var m, var rw, var t) = exitGrid(GMDP, changed, shift, scale);
                    List<Dictionary<object, double>> W = valueIterationSequence(m, 0.5, 200, rw);
                    if (samePolicy(optimalActions(t, W[W.Count - 1], 0.5), policy))
                    {
                        same.Add(name);
                    }
                }
                Assert.Equal(new[] { "I", "II", "III" }, same);
            }
            // (c) the second grid, with an exit worth x at (0, 0); C = (1, 2)
            foreach (double x in new double[] { 40, 49, 50, 51, 100, 200, 201, 250 })
            {
                var withX = new Dictionary<(int, int), double>(exits) { [(0, 0)] = x };
                (var mdp, var reward, var transitions) = exitGrid(GMDP, withX);
                List<Dictionary<object, double>> V = valueIterationSequence(mdp, 0.5, 60, reward);
                HashSet<object> atC = optimalActions(transitions, V[V.Count - 1], 0.5)[(1, 2)];
                bool left = atC.SetEquals(new object[] { "left" });
                Assert.Equal(x > 50, left);
                Assert.True((convergedAt(V) == 4) == (50 <= x && x <= 200) && convergedAt(V) >= 4);
            }
        }

        // the grid of the figure: S = (0, 1), A at the end of the top row, B = (1, 0),
        // and extra cells added between C = (1, 2) and A
        private static (List<Dictionary<object, double>>, string) runPacman(int extra = 0, int iterations = 300, double RA = 64,
            double gamma = 0.5, double shift = 0, double scale = 1)
        {
            List<(int, int)> top = Enumerable.Range(0, 3 + extra).Select(x => (x, 2)).ToList();
            List<(int, int)> cells = top.Concat(new[] { (0, 1), (0, 0), (1, 0) }).ToList();
            var A = top[top.Count - 1];
            (var mdp, var reward, var transitions) = exitGrid(cells, new Dictionary<(int, int), double> { { A, RA }, { (1, 0), 16 } },
                shift, scale);
            List<Dictionary<object, double>> V = valueIterationSequence(mdp, gamma, iterations, reward);
            Dictionary<object, HashSet<object>> policy = optimalActions(transitions, V[V.Count - 1], gamma);
            // follow the optimal policy from S, when it is unique
            object s = (0, 1);
            var seen = new HashSet<object>();
            while (!seen.Contains(s) && policy[s].Count == 1)
            {
                seen.Add(s);
                object a = policy[s].Single();
                if (a.Equals("exit"))
                {
                    return (V, s.Equals(A) ? "A" : "B");
                }
                s = transitions[s][a][0].s1;
            }
            return (V, policy[s].Count > 1 ? "tie" : "never");
        }

        // 4e17-Making-Complex-Decisions/ex_8
        // 4e/17/DLR
        [Fact]
        public void Ch4e17Ex08DiscountsAndRewardsForPacman()
        {
            (List<Dictionary<object, double>> V, string exitCell) = runPacman();
            object S = (0, 1);
            // (a) as in the authors' answer: up, towards A, with V*(S) = 8 from k = 4, through 0, 4, 8
            Assert.True(exitCell == "A" && near(V[V.Count - 1][S], 8));
            Assert.Equal(4, convergedAt(V, S));
            Assert.Equal(new[] { 0.0, 4, 8 }, V.Select(v => Math.Round(v[S], 9)).Distinct().OrderBy(v => v));
            // (b)(i), (ii) exit from B for gamma < 1/4 and for R(A) < 32
            Assert.Equal(new[] { "B", "B", "A", "A" }, new[] { 0.2, 0.24, 0.26, 0.3 }.Select(g => runPacman(gamma: g).Item2));
            Assert.Equal(new[] { "B", "B", "A", "A" }, new double[] { 16, 31, 33, 64 }.Select(r => runPacman(RA: r).Item2));
            // (iii) the changes that stop the exit from A: (B), (D), (E)
            var changes = new[]
            {
                ("A", 1.0, 1.0), ("B", 100.0, 1.0), ("C", -1.0, 1.0), ("D", -100.0, 1.0), ("E", 0.0, -1.0), ("F", 0.0, 2.0)
            };
            Assert.Equal(new[] { "B", "D", "E" },
                changes.Where(c => runPacman(shift: c.Item2, scale: c.Item3).Item2 != "A").Select(c => c.Item1));
            // (iv) one cell more makes a tie, two make Pacman exit from B: x >= 2
            Assert.Equal(new[] { "A", "tie", "B", "B" }, new[] { 0, 1, 2, 3 }.Select(x => runPacman(extra: x).Item2));
            // (c) only (D), +1 with gamma = 1, never converges
            foreach ((string name, double shift, double gamma) in new[]
                     {
                         ("A", 100.0, 0.9), ("B", -100.0, 0.9), ("C", -1.0, 1.0), ("D", 1.0, 1.0)
                     })
            {
                List<Dictionary<object, double>> W = runPacman(iterations: 400, shift: shift, gamma: gamma).Item1;
                Assert.Equal(name == "D", Math.Abs(W[W.Count - 1][S] - W[W.Count - 2][S]) > 1e-6);
            }
        }

        // [Section 17.4] action 0 saves, 1 deletes and 2 asks
        private static POMDP<string, string> voicemail()
        {
            var transitions = new List<double[,]>
            {
                new[,] { { 0.65, 0.35 }, { 0.65, 0.35 } }, new[,] { { 0.65, 0.35 }, { 0.65, 0.35 } }, new[,] { { 1.0, 0.0 }, { 0.0, 1.0 } }
            };
            var evidences = new List<double[,]>
            {
                new[,] { { 0.5, 0.5 }, { 0.5, 0.5 } }, new[,] { { 0.5, 0.5 }, { 0.5, 0.5 } }, new[,] { { 0.8, 0.2 }, { 0.3, 0.7 } }
            };
            var rewards = new List<double[]> { new double[] { 5, -10 }, new double[] { -20, 5 }, new double[] { -1, -1 } };
            return new POMDP<string, string>(new[] { "0", "1", "2" }, transitions, evidences, rewards, new[] { "0", "1" }, 0.95);
        }

        // the value of the depth-step look-ahead of the dynamic decision network
        private static double exactValue(POMDP<string, string> pomdp, double[] belief, int depth)
        {
            if (depth == 0)
            {
                return 0;
            }
            double best = double.NegativeInfinity;
            for (int i = 0; i < pomdp.actions().Count; i++)
            {
                double[,] T = pomdp.getTransitionModel(i), O = pomdp.getSensorModel(i);
                double value = Enumerable.Range(0, 2).Sum(s => belief[s] * pomdp.getReward(i)[s]);
                double[] predicted = Enumerable.Range(0, 2).Select(s1 => Enumerable.Range(0, 2).Sum(s => belief[s] * T[s, s1])).ToArray();
                for (int o = 0; o < 2; o++)
                {
                    double p = Enumerable.Range(0, 2).Sum(s1 => predicted[s1] * O[s1, o]);
                    if (p > 0)
                    {
                        value += pomdp.getDiscount() * p * exactValue(pomdp, pomdp.updateBelief(belief, i, o), depth - 1);
                    }
                }
                best = Math.Max(best, value);
            }
            return best;
        }

        // an index drawn with probability proportional to its weight
        private static int choice(Func<int, double> weight, int n, Random rng)
        {
            double r = rng.NextDouble() * Enumerable.Range(0, n).Sum(weight);
            for (int i = 0; i < n - 1; i++)
            {
                r -= weight(i);
                if (r < 0)
                {
                    return i;
                }
            }
            return n - 1;
        }

        // POMCP with the POMDP as a generative model: each simulation samples a state
        // from the particles of the root, and UCT runs over the histories of actions
        // and percepts
        private static (int, double) pomcp(POMDP<string, string> pomdp, List<int> particles, int depth, int simulations, Random rng,
            double C = 30)
        {
            var N = new Dictionary<string, int>();
            var Q = new Dictionary<(string, int), double[]>();
            int actions = pomdp.actions().Count;

            double simulate(int s, string h, int d)
            {
                if (d == 0)
                {
                    return 0;
                }
                if (!N.ContainsKey(h))
                {
                    N[h] = 0;
                    for (int b = 0; b < actions; b++)
                    {
                        Q[(h, b)] = new double[] { 0, 0 };
                    }
                }
                int a = argmax(Enumerable.Range(0, actions), b => Q[(h, b)][0] == 0 ? double.PositiveInfinity
                    : Q[(h, b)][1] / Q[(h, b)][0] + C * Math.Sqrt(Math.Log(N[h]) / Q[(h, b)][0]));
                double[,] T = pomdp.getTransitionModel(a), O = pomdp.getSensorModel(a);
                int s1 = choice(j => T[s, j], 2, rng);
                int o = choice(j => O[s1, j], 2, rng);
                double value = pomdp.getReward(a)[s] + pomdp.getDiscount() * simulate(s1, h + "(" + a + "," + o + ")", d - 1);
                N[h]++;
                Q[(h, a)][0]++;
                Q[(h, a)][1] += value;
                return value;
            }

            for (int i = 0; i < simulations; i++)
            {
                simulate(particles[rng.Next(particles.Count)], "", depth);
            }
            int best = argmax(Enumerable.Range(0, actions), b => Q[("", b)][0]);
            return (best, Q[("", best)][1] / Q[("", best)][0]);
        }

        // 4e17-Making-Complex-Decisions/ex_11
        // 4e/17/POMC
        [Fact]
        public void Ch4e17Ex11PomcpForTheVoicemail()
        {
            POMDP<string, string> pomdp = voicemail();
            Random rng = new Random(11);
            foreach (double[] belief in new[] { new[] { 0.5, 0.5 }, new[] { 0.9, 0.1 }, new[] { 0.1, 0.9 } })
            {
                List<int> particles = Enumerable.Range(0, 1000).Select(i => choice(j => belief[j], 2, rng)).ToList();
                (int action, double value) = pomcp(pomdp, particles, 3, 20000, rng);
                // POMCP chooses the action of the exact look-ahead, and estimates its value
                Assert.Equal(new DynamicDecisionNetwork<string, string>(pomdp).lookahead(belief, 3), pomdp.actions()[action]);
                Assert.True(Math.Abs(value - exactValue(pomdp, belief, 3)) < 1.5);
            }
        }
    }
}
