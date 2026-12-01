using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.robotics;
using aima.core.robotics.datatypes;
using aima.core.robotics.impl.datatypes;
using aima.core.robotics.impl.map;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.local;
using aima.core.search.online;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 25 (3rd edition), Robotics.
     *
     * @author Donato Meoli
     */
    public class Exercises25Test
    {
        // 25-Robotics/ex_2
        [Fact]
        public void Ch25Ex2GlobalLocalizationWithRangeSensors()
        {
            Random random = new Random(7);
            // a room of 10 x 6 with an obstacle that breaks its symmetries
            RoomMap map = new RoomMap(10.0, 6.0, 1.0, random).addObstacle(6.0, 1.0, 8.0, 3.0);
            MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading> mcl =
                new MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading>(map, random);
            // the robot does not know where it is: the samples cover the room
            List<Pose2D> samples = mcl.generateCloud(1000);

            // it starts in (8.5, 4.5) heading left, goes left 4 and down 3
            Pose2D robot = new Pose2D(8.5, 4.5, Math.PI);
            List<Move2D> moves = new List<Move2D>();
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 4));
            moves.Add(new Move2D(Math.PI / 2, 1.0, 0.05, 0.1, random));
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 2));
            foreach (Move2D move in moves)
            {
                robot = robot.applyMovement(new Move2D(move.getRotation(), move.getDistance()));
                Assert.True(map.isPoseValid(robot));
                RangeReading[] readings = new RangeReading[8];
                for (int j = 0; j < 8; j++)
                {
                    Angle angle = Angle.degreeAngle(45 * j);
                    readings[j] = new RangeReading(map.rayCast(robot.addAngle(angle)).getValue(), angle, 1.0);
                }
                samples = mcl.localize(samples, move, readings);
            }
            Assert.Equal(4.5, robot.getX(), 9);
            Assert.Equal(1.5, robot.getY(), 9);
            // most of the samples are near the robot
            double near = samples.Count(sample => sample.distanceTo(robot) < 1.0) / 1000.0;
            Assert.True(near > 0.5, near + " of the samples are near the robot");
        }

        // P(z | x) of a sensor reading z = true in each cell of a corridor of
        // four cells
        private static readonly double[] SENSOR = { 0.8, 0.4, 0.1, 0.1 };

        // the corridor for MONTE-CARLO-LOCALIZATION: a pose is a cell, the
        // robot does not move, and the weight of a sample is P(z | its cell)
        private class CorridorAngle : IMclVector
        {
        }

        private class Stay : IMclMove<Stay>
        {
            public Stay generateNoise()
            {
                return this;
            }
        }

        private class CorridorPose : IMclPose<CorridorPose, CorridorAngle, Stay>
        {
            public readonly int cell;

            public CorridorPose(int cell)
            {
                this.cell = cell;
            }

            public CorridorPose applyMovement(Stay move)
            {
                return this;
            }

            public CorridorPose addAngle(CorridorAngle angle)
            {
                return this;
            }

            public CorridorPose clone()
            {
                return new CorridorPose(cell);
            }

            public double distanceTo(CorridorPose pose)
            {
                return Math.Abs(cell - pose.cell);
            }
        }

        // the reading expected in a cell, or the reading z = true (cell -1)
        private class CorridorReading : IMclRangeReading<CorridorReading, CorridorAngle>
        {
            public readonly int cell;

            public CorridorReading(int cell)
            {
                this.cell = cell;
            }

            public CorridorAngle getAngle()
            {
                return new CorridorAngle();
            }

            public double calculateWeight(CorridorReading expected)
            {
                return SENSOR[expected.cell];
            }
        }

        private class CorridorMap : IMclMap<CorridorPose, CorridorAngle, Stay, CorridorReading>
        {
            private readonly Random random;

            public CorridorMap(Random random)
            {
                this.random = random;
            }

            public CorridorPose randomPose()
            {
                return new CorridorPose(random.Next(4));
            }

            public CorridorReading rayCast(CorridorPose pose)
            {
                return new CorridorReading(pose.cell);
            }

            public bool isPoseValid(CorridorPose pose)
            {
                return true;
            }
        }

        // the exact distribution of one particle resampled after weighting n
        // uniform samples by P(z | x), over every way of drawing the samples
        private static double[] Resampled(int n)
        {
            double[] distribution = new double[4];
            int draws = (int)Math.Pow(4, n);
            for (int m = 0; m < draws; m++)
            {
                int[] xs = Enumerable.Range(0, n).Select(k => m / (int)Math.Pow(4, k) % 4).ToArray();
                double total = xs.Sum(x => SENSOR[x]);
                foreach (int x in xs)
                {
                    distribution[x] += SENSOR[x] / total / draws;
                }
            }
            return distribution;
        }

        // 25-Robotics/ex_1
        [Fact]
        public void Ch25Ex1OneResampledParticleIsBiasedForFiniteN()
        {
            double[] posterior = SENSOR.Select(p => p / SENSOR.Sum()).ToArray();
            Func<double[], double> kl = P => P.Select((p, i) => p > 0 ? p * Math.Log(p / posterior[i]) : 0).Sum();
            List<double[]> exact = Enumerable.Range(1, 6).Select(Resampled).ToList();
            Assert.All(exact[0], p => Assert.Equal(0.25, p, 12));
            Assert.All(exact, d => Assert.Equal(1.0, d.Sum(), 12));
            // the distribution approaches the posterior as n grows, but never
            // reaches it
            for (int i = 1; i < exact.Count; i++)
            {
                Assert.True(kl(exact[i]) < kl(exact[i - 1]));
            }
            Assert.True(kl(exact[5]) > 0);
            // the first particle MONTE-CARLO-LOCALIZATION resamples from n = 2
            // uniform samples follows the exact distribution
            Random random = new Random(25);
            MonteCarloLocalization<CorridorPose, CorridorAngle, Stay, CorridorReading> mcl =
                new MonteCarloLocalization<CorridorPose, CorridorAngle, Stay, CorridorReading>(new CorridorMap(random),
                    random);
            int[] counts = new int[4];
            int runs = 4000;
            for (int r = 0; r < runs; r++)
            {
                List<CorridorPose> samples = mcl.localize(mcl.generateCloud(2), new Stay(),
                    new[] { new CorridorReading(-1) });
                counts[samples[0].cell]++;
            }
            for (int i = 0; i < 4; i++)
            {
                Assert.InRange((double)counts[i] / runs, exact[1][i] - 0.03, exact[1][i] + 0.03);
            }
            // as in the community answer: Q_N and KL(Q_N, P), KL(P, Q_N) for N = 2, 5, 10
            var table = new Dictionary<int, (double[], double, double)>
            {
                [2] = (new[] { 0.3681, 0.3042, 0.1639, 0.1639 }, 0.1293, 0.1149),
                [5] = (new[] { 0.4886, 0.3115, 0.1000, 0.1000 }, 0.0176, 0.0168),
                [10] = (new[] { 0.5328, 0.3006, 0.0833, 0.0833 }, 0.0036, 0.0035)
            };
            foreach (var entry in table)
            {
                double[] q = Resampled(entry.Key);
                Assert.Equal(entry.Value.Item1, q.Select(x => Math.Round(x, 4)));
                Assert.Equal(entry.Value.Item2, Math.Round(kl(q), 4));
                Assert.Equal(entry.Value.Item3, Math.Round(posterior.Select((p, i) => p * Math.Log(p / q[i])).Sum(), 4));
            }
        }

        private static readonly (int, int)[] NEIGHBOURS = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        // the connected obstacles of the grid, labelled 1, 2, ...
        private static Dictionary<(int, int), int> Components(bool[,] grid)
        {
            Dictionary<(int, int), int> labels = new Dictionary<(int, int), int>();
            int k = 0;
            for (int r = 0; r < grid.GetLength(0); r++)
            {
                for (int c = 0; c < grid.GetLength(1); c++)
                {
                    if (!grid[r, c] || labels.ContainsKey((r, c)))
                    {
                        continue;
                    }
                    k++;
                    Stack<(int, int)> frontier = new Stack<(int, int)>();
                    frontier.Push((r, c));
                    labels[(r, c)] = k;
                    while (frontier.Count > 0)
                    {
                        (int x, int y) = frontier.Pop();
                        foreach ((int dx, int dy) in NEIGHBOURS)
                        {
                            (int, int) n = (x + dx, y + dy);
                            if (n.Item1 >= 0 && n.Item1 < grid.GetLength(0) && n.Item2 >= 0 && n.Item2 < grid.GetLength(1)
                                && grid[n.Item1, n.Item2] && !labels.ContainsKey(n))
                            {
                                labels[n] = k;
                                frontier.Push(n);
                            }
                        }
                    }
                }
            }
            return labels;
        }

        // the free cells of the Voronoi graph: as far (in grid steps) from
        // two different obstacles as from the nearest, by a wavefront from
        // every obstacle cell labelled by its obstacle
        private static HashSet<(int, int)> Voronoi(bool[,] grid)
        {
            Dictionary<(int, int), int> labels = Components(grid);
            Dictionary<(int, int), int> distance = new Dictionary<(int, int), int>();
            Dictionary<(int, int), HashSet<int>> owners = new Dictionary<(int, int), HashSet<int>>();
            Queue<(int, int)> frontier = new Queue<(int, int)>();
            foreach (KeyValuePair<(int, int), int> cell in labels)
            {
                distance[cell.Key] = 0;
                owners[cell.Key] = new HashSet<int> { cell.Value };
                frontier.Enqueue(cell.Key);
            }
            while (frontier.Count > 0)
            {
                (int x, int y) = frontier.Dequeue();
                foreach ((int dx, int dy) in NEIGHBOURS)
                {
                    (int, int) n = (x + dx, y + dy);
                    if (n.Item1 < 0 || n.Item1 >= grid.GetLength(0) || n.Item2 < 0 || n.Item2 >= grid.GetLength(1))
                    {
                        continue;
                    }
                    if (!distance.ContainsKey(n))
                    {
                        distance[n] = distance[(x, y)] + 1;
                        owners[n] = new HashSet<int>(owners[(x, y)]);
                        frontier.Enqueue(n);
                    }
                    else if (distance[n] == distance[(x, y)] + 1)
                    {
                        owners[n].UnionWith(owners[(x, y)]);
                    }
                }
            }
            return new HashSet<(int, int)>(distance.Keys.Where(c => !grid[c.Item1, c.Item2] && owners[c].Count > 1));
        }

        // 25-Robotics/ex_7
        [Fact]
        public void Ch25Ex7TheVoronoiGraphOfAGrid()
        {
            Random random = new Random(7);
            int tested = 0;
            for (int g = 0; g < 10; g++)
            {
                bool[,] grid = new bool[9, 9];
                for (int r = 0; r < 9; r++)
                {
                    for (int c = 0; c < 9; c++)
                    {
                        grid[r, c] = random.NextDouble() < 0.15;
                    }
                }
                Dictionary<(int, int), int> labels = Components(grid);
                if (labels.Values.Distinct().Count() < 2)
                {
                    continue;
                }
                tested++;
                HashSet<(int, int)> cells = Voronoi(grid);
                // a free cell is on the graph exactly when its two nearest
                // obstacles are at the same distance
                for (int r = 0; r < 9; r++)
                {
                    for (int c = 0; c < 9; c++)
                    {
                        if (grid[r, c])
                        {
                            continue;
                        }
                        List<int> nearest = labels.GroupBy(l => l.Value)
                            .Select(o => o.Min(l => Math.Abs(l.Key.Item1 - r) + Math.Abs(l.Key.Item2 - c)))
                            .OrderBy(d => d).ToList();
                        Assert.Equal(nearest.Count > 1 && nearest[0] == nearest[1], cells.Contains((r, c)));
                    }
                }
            }
            Assert.True(tested > 0);
        }

        // the moves of the robot in an unknown maze, and the free neighbours
        // it senses in each cell
        private static readonly Dictionary<aima.core.agent.Action, (int, int)> MOVES =
            new Dictionary<aima.core.agent.Action, (int, int)>
            {
                [new DynamicAction("Down")] = (1, 0), [new DynamicAction("Up")] = (-1, 0),
                [new DynamicAction("Right")] = (0, 1), [new DynamicAction("Left")] = (0, -1)
            };

        private class MazeActions : ActionsFunction
        {
            private readonly bool[,] grid;

            public MazeActions(bool[,] grid)
            {
                this.grid = grid;
            }

            public HashSet<aima.core.agent.Action> actions(object s)
            {
                (int r, int c) = ((int, int))s;
                return new HashSet<aima.core.agent.Action>(MOVES.Where(m =>
                {
                    int x = r + m.Value.Item1, y = c + m.Value.Item2;
                    return x >= 0 && x < grid.GetLength(0) && y >= 0 && y < grid.GetLength(1) && !grid[x, y];
                }).Select(m => m.Key));
            }
        }

        private class CellPercept : Percept
        {
            public readonly (int, int) cell;

            public CellPercept((int, int) cell)
            {
                this.cell = cell;
            }
        }

        private class CellOfPercept : PerceptToStateFunction
        {
            public object getState(Percept p)
            {
                return ((CellPercept)p).cell;
            }
        }

        // the free cells reachable from the start
        private static HashSet<(int, int)> Reachable(bool[,] grid, (int, int) start)
        {
            HashSet<(int, int)> seen = new HashSet<(int, int)> { start };
            Stack<(int, int)> frontier = new Stack<(int, int)>();
            frontier.Push(start);
            while (frontier.Count > 0)
            {
                (int x, int y) = frontier.Pop();
                foreach ((int dx, int dy) in NEIGHBOURS)
                {
                    (int, int) n = (x + dx, y + dy);
                    if (n.Item1 >= 0 && n.Item1 < grid.GetLength(0) && n.Item2 >= 0 && n.Item2 < grid.GetLength(1)
                        && !grid[n.Item1, n.Item2] && seen.Add(n))
                    {
                        frontier.Push(n);
                    }
                }
            }
            return seen;
        }

        // 25-Robotics/ex_10
        [Fact]
        public void Ch25Ex10OnlineDepthFirstSearchEscapesUnknownMazes()
        {
            Random random = new Random(10);
            int tested = 0;
            while (tested < 10)
            {
                bool[,] grid = new bool[8, 8];
                for (int r = 0; r < 8; r++)
                {
                    for (int c = 0; c < 8; c++)
                    {
                        grid[r, c] = random.NextDouble() < 0.3;
                    }
                }
                grid[0, 0] = grid[7, 7] = false;
                HashSet<(int, int)> free = Reachable(grid, (0, 0));
                if (!free.Contains((7, 7)))
                {
                    continue;
                }
                tested++;
                OnlineDFSAgent agent = new OnlineDFSAgent(
                    new OnlineSearchProblem(new MazeActions(grid), new DefaultGoalTest((7, 7))), new CellOfPercept());
                (int, int) state = (0, 0);
                // the walk stays within twice the number of moves between free cells
                int moves = free.Sum(f => new MazeActions(grid).actions(f).Count);
                for (int steps = 0; steps < 2 * moves; steps++)
                {
                    aima.core.agent.Action a = agent.execute(new CellPercept(state));
                    if (a.isNoOp())
                    {
                        break;
                    }
                    state = (state.Item1 + MOVES[a].Item1, state.Item2 + MOVES[a].Item2);
                    Assert.False(grid[state.Item1, state.Item2]);
                }
                Assert.Equal((7, 7), state);
            }
        }

        // the moves of a problem in a given order, which is the order in which
        // hill climbing breaks ties
        private class OrderedActions : ActionsFunction
        {
            private readonly ActionsFunction inner;
            private readonly List<aima.core.agent.Action> order;

            public OrderedActions(ActionsFunction inner, List<aima.core.agent.Action> order)
            {
                this.inner = inner;
                this.order = order;
            }

            public HashSet<aima.core.agent.Action> actions(object s)
            {
                HashSet<aima.core.agent.Action> legal = inner.actions(s);
                return new HashSet<aima.core.agent.Action>(order.Where(legal.Contains));
            }
        }

        private static IEnumerable<List<T>> Permutations<T>(List<T> items)
        {
            if (items.Count == 0)
            {
                yield return new List<T>();
                yield break;
            }
            for (int i = 0; i < items.Count; i++)
            {
                List<T> rest = new List<T>(items);
                rest.RemoveAt(i);
                foreach (List<T> p in Permutations(rest))
                {
                    p.Insert(0, items[i]);
                    yield return p;
                }
            }
        }

        // 25-Robotics/ex_4
        [Fact]
        public void Ch25Ex4HillClimbingOnThePotentialFieldOfTwoSlidingBlocks()
        {
            (double x, double y) start = (-0.5, 7), goal = (-0.5, -7);
            SlidingManipulatorsProblem plain = new SlidingManipulatorsProblem(start, goal);
            // rewards A for leaving the path of B (|x| >= 2.5) while B has not gone past A
            Func<(double x, double y), double> outOfTheWay = s =>
                plain.defaultPotential(s) + (s.y > -2 ? 10 * Math.Max(0, 2.5 - Math.Abs(s.x)) : 0);
            SlidingManipulatorsProblem helped = new SlidingManipulatorsProblem(start, goal, potential: outOfTheWay);
            List<aima.core.agent.Action> moves = new List<aima.core.agent.Action>
            {
                new SlidingManipulatorsProblem.Move(0.5, 0), new SlidingManipulatorsProblem.Move(-0.5, 0),
                new SlidingManipulatorsProblem.Move(0, 0.5), new SlidingManipulatorsProblem.Move(0, -0.5)
            };
            // every order of the moves, i.e. every way of breaking ties
            foreach (List<aima.core.agent.Action> order in Permutations(moves))
            {
                HillClimbingSearch search = new HillClimbingSearch(plain);
                search.findNode(new Problem(start, new OrderedActions(plain, order), plain, plain.getGoalTest()));
                (double x, double y) stuck = ((double, double))search.getLastSearchState();
                // B stops above A, in a local minimum of the potential
                Assert.NotEqual(goal, stuck);
                Assert.True(stuck.y > 2);
                Assert.All(plain.actions(stuck), a => Assert.True(plain.value(((double, double))plain.result(stuck, a))
                                                                  < plain.value(stuck)));
                search = new HillClimbingSearch(helped);
                Assert.NotNull(search.findNode(new Problem(start, new OrderedActions(helped, order), helped,
                    helped.getGoalTest())));
                Assert.Equal(goal, ((double, double))search.getLastSearchState());
                // as in the community answer: B stops just above A, at potential 94.25
                Assert.Equal((-0.5, 2.5), stuck);
                Assert.Equal(94.25, plain.defaultPotential(stuck), 9);
            }
            Assert.Equal(196.04, plain.defaultPotential(start), 2);
        }

        // 25-Robotics/ex_10
        [Fact]
        public void Ch25Ex10AReactiveAndADeliberateControllerInACup()
        {
            // as in the community answer: a cup open toward the start, between the start
            // (0, 2) and the goal (4, 2)
            bool[,] cup = new bool[5, 5];
            foreach ((int r, int c) in new[] { (1, 1), (2, 1), (2, 2), (2, 3), (1, 3) })
            {
                cup[r, c] = true;
            }
            (int, int) start = (0, 2), goal = (4, 2);
            (int, int)[] steps = { (1, 0), (-1, 0), (0, 1), (0, -1) };
            Func<(int, int), bool> free = c => c.Item1 >= 0 && c.Item1 < 5 && c.Item2 >= 0 && c.Item2 < 5 && !cup[c.Item1, c.Item2];
            Func<(int, int), int> distance = c => Math.Abs(c.Item1 - goal.Item1) + Math.Abs(c.Item2 - goal.Item2);
            // memoryless and deterministic: a free neighbour closer to the goal, else the first free one
            (int, int) state = start;
            for (int t = 0; t < 1000 && state != goal; t++)
            {
                List<(int, int)> moves = steps.Select(d => (state.Item1 + d.Item1, state.Item2 + d.Item2)).Where(free).ToList();
                List<(int, int)> closer = moves.Where(m => distance(m) < distance(state)).ToList();
                state = (closer.Count > 0 ? closer : moves)[0];
            }
            // back and forth in the cup
            Assert.NotEqual(goal, state);
            // the deliberate controller: plan by breadth-first search on the map, where the
            // cells not yet sensed as occupied are taken as free, take one step, sense, replan
            var occupied = new HashSet<(int, int)>();
            int taken = 0;
            state = start;
            while (state != goal)
            {
                foreach (var d in steps)
                {
                    var n = (state.Item1 + d.Item1, state.Item2 + d.Item2);
                    if (n.Item1 >= 0 && n.Item1 < 5 && n.Item2 >= 0 && n.Item2 < 5 && cup[n.Item1, n.Item2])
                    {
                        occupied.Add(n);
                    }
                }
                var parent = new Dictionary<(int, int), (int, int)> { [state] = state };
                var frontier = new Queue<(int, int)>();
                frontier.Enqueue(state);
                while (frontier.Count > 0)
                {
                    var (r, c) = frontier.Dequeue();
                    foreach (var n in new[] { (r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1) })
                    {
                        if (n.Item1 >= 0 && n.Item1 < 5 && n.Item2 >= 0 && n.Item2 < 5 && !occupied.Contains(n) && !parent.ContainsKey(n))
                        {
                            parent[n] = (r, c);
                            frontier.Enqueue(n);
                        }
                    }
                }
                Assert.True(parent.ContainsKey(goal));
                var cell = goal;
                while (parent[cell] != state)
                {
                    cell = parent[cell];
                }
                state = cell;
                taken++;
            }
            Assert.Equal(10, taken);
        }

        // 25-Robotics/ex_5
        [Fact]
        public void Ch25Ex5TheTwoSolutionsOfTheInverseKinematics()
        {
            // base 60 cm, upper arm and forearm 40 cm each
            Func<double, double, (double, double)> forward = (phiS, phiE) =>
                (40 * Math.Cos(phiS) + 40 * Math.Cos(phiS + phiE), 60 + 40 * Math.Sin(phiS) + 40 * Math.Sin(phiS + phiE));
            Func<double, double, List<(double, double)>> inverse = (x, z) =>
            {
                double rho = Math.Sqrt(x * x + (z - 60) * (z - 60)), gamma = Math.Atan2(z - 60, x);
                if (rho > 80)
                {
                    return new List<(double, double)>();
                }
                double phiE = 2 * Math.Acos(Math.Min(1.0, rho / 80));
                return new[] { phiE, -phiE }.Select(e => (Math.Round(gamma - e / 2, 12), Math.Round(e, 12))).Distinct().ToList();
            };
            Random random = new Random(5);
            for (int trial = 0; trial < 200; trial++)
            {
                double phiS = (random.NextDouble() * 2 - 1) * Math.PI, phiE = random.NextDouble() * 6 - 3;
                var (x, z) = forward(phiS, phiE);
                List<(double, double)> solutions = inverse(x, z);
                Assert.Equal(2, solutions.Count); // as in the community answer: elbow up and elbow down
                foreach (var (s, e) in solutions)
                {
                    var (fx, fz) = forward(s, e);
                    Assert.InRange(fx - x, -1e-9, 1e-9);
                    Assert.InRange(fz - z, -1e-9, 1e-9);
                }
            }
            Assert.Single(inverse(80 * Math.Cos(0.3), 60 + 80 * Math.Sin(0.3))); // as in the community answer: rho = 80
            Assert.Empty(inverse(81, 60));
        }

        // 25-Robotics/ex_9
        [Fact]
        public void Ch25Ex9TheUncertaintyOfTwoRotationsAndTwoMoves()
        {
            // the position after the two rotations (in degrees) and the moves of 1 and 2
            Func<double, double, (double x, double y)> final = (phi1, phi2) =>
            {
                double r1 = phi1 * Math.PI / 180, r2 = phi2 * Math.PI / 180;
                return (Math.Cos(r1) + 2 * Math.Cos(r2), Math.Sin(r1) + 2 * Math.Sin(r2));
            };
            var (x, y) = final(60, 85);
            Assert.Equal((0.674, 2.858), (Math.Round(x, 3), Math.Round(y, 3))); // as in the community answer
            var states = new List<((double x, double y) p, double phi)>();
            for (int a = -100; a <= 100; a++)
            {
                for (int b = -100; b <= 100; b++)
                {
                    states.Add((final(60 + a / 10.0, 85 + a / 10.0 + b / 10.0), 85 + a / 10.0 + b / 10.0));
                }
            }
            Assert.Equal((-0.176, 1.488), (Math.Round(states.Min(s => s.p.x), 3), Math.Round(states.Max(s => s.p.x), 3))); // as in the community answer
            Assert.Equal((2.579, 2.940), (Math.Round(states.Min(s => s.p.y), 3), Math.Round(states.Max(s => s.p.y), 3))); // as in the community answer
            Assert.Equal((65.0, 105.0), (states.Min(s => s.phi), states.Max(s => s.phi))); // as in the community answer
            Assert.Equal(new[] { 2.579, 2.758, 2.932, 2.872 }, new[] { final(50, 65), final(50, 85), final(70, 85), final(70, 105) }
                .Select(c => Math.Round(c.y, 3))); // as in the community answer
            // part (c): the mean of points of the unit circle lies inside it
            Random random = new Random(9);
            double sumCos = 0, sumSin = 0;
            const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                double normal = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
                double theta = Math.PI / 2 + 10 * Math.PI / 180 * normal;
                sumCos += Math.Cos(theta);
                sumSin += Math.Sin(theta);
            }
            Assert.True(Math.Sqrt(sumCos / n * (sumCos / n) + sumSin / n * (sumSin / n)) < 0.99);
        }
    }
}
