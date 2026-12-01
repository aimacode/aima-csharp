using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.environment.vacuum;
using Xunit;
using AAction = aima.core.agent.Action;
using LocState = aima.core.environment.vacuum.VacuumEnvironment.LocationState;

namespace aima.test
{
    /**
     * Tests for the exercises of chapter 2 (Intelligent Agents).
     *
     * @author Donato Meoli
     */
    public class Exercises02Test
    {
        private static readonly LocState[] STATES = { LocState.Clean, LocState.Dirty };
        private static readonly String[] LOCATIONS = { VacuumEnvironment.LOCATION_A, VacuumEnvironment.LOCATION_B };

        /**
         * The vacuum world with the performance measure of one point for each
         * clean square at each time step, recording the history of the states.
         */
        private class CleanSquareVacuumEnvironment : VacuumEnvironment
        {
            public double points = 0;
            public readonly List<int> cleanSquares = new List<int>();
            public readonly List<String> actions = new List<String>();

            public CleanSquareVacuumEnvironment(LocState a, LocState b) : base(a, b)
            {
            }

            public override EnvironmentState executeAction(Agent agent, AAction action)
            {
                EnvironmentState state = base.executeAction(agent, action);
                int clean = getLocations().Count(l => getLocationState(l) == LocState.Clean);
                points += clean;
                cleanSquares.Add(clean);
                actions.Add(action.isNoOp() ? "NoOp" : ((DynamicAction)action).getName());
                return state;
            }
        }

        private class FnProgram : AgentProgram
        {
            private readonly Func<Percept, AAction> f;

            public FnProgram(Func<Percept, AAction> f)
            {
                this.f = f;
            }

            public AAction execute(Percept percept)
            {
                return f(percept);
            }
        }

        private class ProgramAgent : AbstractAgent
        {
            public ProgramAgent(AgentProgram program) : base(program)
            {
            }
        }

        private static CleanSquareVacuumEnvironment run(Agent agent, LocState a, LocState b, String location, int steps)
        {
            var env = new CleanSquareVacuumEnvironment(a, b);
            env.addAgent(agent, location);
            env.step(steps);
            return env;
        }

        /**
         * The best score of any sequence of the given length of Left, Right and
         * Suck in the two-square world, from the agent location (0 or 1) and
         * the dirt of the two squares, found by enumerating all the sequences.
         */
        private static int bestScore(int location, bool dirtA, bool dirtB, int steps)
        {
            if (steps == 0)
            {
                return 0;
            }
            int best = int.MinValue;
            for (int action = 0; action < 3; action++)
            {
                int loc = location;
                bool a = dirtA;
                bool b = dirtB;
                if (action == 0)
                {
                    loc = 0;
                }
                else if (action == 1)
                {
                    loc = 1;
                }
                else if (location == 0)
                {
                    a = false;
                }
                else
                {
                    b = false;
                }
                int clean = (a ? 0 : 1) + (b ? 0 : 1);
                best = Math.Max(best, clean + bestScore(loc, a, b, steps - 1));
            }
            return best;
        }

        // 2-Intelligent-Agent/ex_2
        [Fact]
        public void Ch02Ex2ReflexVacuumAgentIsRationalInTheTwoSquareWorld()
        {
            const int steps = 6;
            foreach (LocState a in STATES)
            {
                foreach (LocState b in STATES)
                {
                    for (int l = 0; l < 2; l++)
                    {
                        var env = run(new ReflexVacuumAgent(), a, b, LOCATIONS[l], steps);
                        Assert.Equal((double)bestScore(l, a == LocState.Dirty, b == LocState.Dirty, steps), env.points);
                    }
                }
            }
            // over 1000 steps, starting in A, as in the community answer
            Assert.Equal(2000.0, run(new ReflexVacuumAgent(), LocState.Clean, LocState.Clean, VacuumEnvironment.LOCATION_A, 1000).points);
            Assert.Equal(2000.0, run(new ReflexVacuumAgent(), LocState.Dirty, LocState.Clean, VacuumEnvironment.LOCATION_A, 1000).points);
            Assert.Equal(1999.0, run(new ReflexVacuumAgent(), LocState.Clean, LocState.Dirty, VacuumEnvironment.LOCATION_A, 1000).points);
            Assert.Equal(1998.0, run(new ReflexVacuumAgent(), LocState.Dirty, LocState.Dirty, VacuumEnvironment.LOCATION_A, 1000).points);
            // going to B first when both are dirty scores 1996, as in the community answer
            var plan = new Queue<AAction>(new[] { VacuumEnvironment.ACTION_MOVE_RIGHT, VacuumEnvironment.ACTION_SUCK,
                VacuumEnvironment.ACTION_MOVE_LEFT, VacuumEnvironment.ACTION_SUCK });
            var planned = new ProgramAgent(new FnProgram(p => plan.Count > 0 ? plan.Dequeue() : NoOpAction.NO_OP));
            Assert.Equal(1996.0, run(planned, LocState.Dirty, LocState.Dirty, VacuumEnvironment.LOCATION_A, 1000).points);
        }

        /** The reflex agent over 1000 steps from each of the 8 configurations, in the order of the answers. */
        private static List<double> reflexScoresOver1000Steps()
        {
            var scores = new List<double>();
            foreach (LocState a in STATES)
            {
                foreach (LocState b in STATES)
                {
                    foreach (String location in LOCATIONS)
                    {
                        scores.Add(run(new ReflexVacuumAgent(), a, b, location, 1000).points);
                    }
                }
            }
            return scores;
        }

        // 2-Intelligent-Agent/ex_11
        [Fact]
        public void Ch02Ex11PerformanceMeasuringSimulatorScoresTheHistory()
        {
            const int steps = 7;
            var agent = new ReflexVacuumAgent();
            var env = run(agent, LocState.Dirty, LocState.Dirty, VacuumEnvironment.LOCATION_A, steps);
            Assert.Equal(steps, env.cleanSquares.Count);
            // one point per clean square per step, recomputed from the history
            Assert.Equal((double)env.cleanSquares.Sum(), env.points);
            // Suck (1 clean), Right (1), Suck (2), and then moves with both clean
            Assert.Equal(new List<int> { 1, 1, 2, 2, 2, 2, 2 }, env.cleanSquares);
            // the measure of the library: 10 points for each square sucked, -1 for each move
            int sucked = 0;
            int moves = 0;
            int previous = 0;
            for (int i = 0; i < steps; i++)
            {
                if (env.actions[i] == "Suck" && env.cleanSquares[i] > previous)
                {
                    sucked++;
                }
                if (env.actions[i] == "Left" || env.actions[i] == "Right")
                {
                    moves++;
                }
                previous = env.cleanSquares[i];
            }
            Assert.Equal(10.0 * sucked - moves, env.getPerformanceMeasure(agent));
            // the reflex agent averages 1999.25 over the 8 configurations, as in the community answer
            Assert.Equal(1999.25, reflexScoresOver1000Steps().Average());
        }

        // 2-Intelligent-Agent/ex_12
        [Fact]
        public void Ch02Ex12ReflexAgentOverAllInitialConfigurations()
        {
            const int steps = 10;
            var scores = new List<double>();
            double total = 0;
            foreach (LocState a in STATES)
            {
                foreach (LocState b in STATES)
                {
                    foreach (String location in LOCATIONS)
                    {
                        var env = run(new ReflexVacuumAgent(), a, b, location, steps);
                        Assert.Equal(LocState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_A));
                        Assert.Equal(LocState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_B));
                        Assert.Equal((double)env.cleanSquares.Sum(), env.points);
                        scores.Add(env.points);
                        total += env.cleanSquares.Sum();
                    }
                }
            }
            Assert.Equal(8, scores.Count);
            Assert.Equal(total / 8, scores.Average(), 9);
            // a dirty square costs one point at the start and one more for each
            // step the agent needs to reach it
            Assert.Equal(20.0, scores.Max());
            Assert.True(scores.Min() >= 17.0);
            // as in the community answer
            var longRun = reflexScoresOver1000Steps();
            Assert.Equal(new List<double> { 2000, 2000, 1999, 2000, 2000, 1999, 1998, 1998 }, longRun);
            Assert.Equal(1999.25, longRun.Average());
        }

        // 2-Intelligent-Agent/ex_13
        [Fact]
        public void Ch02Ex13ModelBasedAgentStopsMovingWithAMovementPenalty()
        {
            const int steps = 10;
            foreach (LocState a in STATES)
            {
                foreach (LocState b in STATES)
                {
                    foreach (String location in LOCATIONS)
                    {
                        var model = new ModelBasedVacuumAgent();
                        var modelEnv = run(model, a, b, location, steps);
                        var reflex = new ReflexVacuumAgent();
                        var reflexEnv = run(reflex, a, b, location, steps);
                        // the library measure costs one point for each move
                        Assert.True(modelEnv.getPerformanceMeasure(model) >= reflexEnv.getPerformanceMeasure(reflex));
                        Assert.Equal(LocState.Clean, modelEnv.getLocationState(VacuumEnvironment.LOCATION_A));
                        Assert.Equal(LocState.Clean, modelEnv.getLocationState(VacuumEnvironment.LOCATION_B));
                        // once it does nothing, it never moves again
                        int stop = modelEnv.actions.IndexOf("NoOp");
                        Assert.True(stop >= 0);
                        Assert.All(modelEnv.actions.Skip(stop), x => Assert.Equal("NoOp", x));
                        Assert.True(modelEnv.actions.Count(x => x == "Left" || x == "Right") <= 2);
                    }
                }
            }
        }

        // a walled room of unknown geography, for exercises 2.14 and 2.15

        /** A deterministic xorshift generator of doubles in [0, 1). */
        private class XorShift
        {
            private uint x;

            public XorShift(uint seed)
            {
                x = seed;
            }

            public double next()
            {
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                return x / 4294967296.0;
            }
        }

        /**
         * A square room of the given size whose border squares are walls, with
         * obstacles and dirt inside; the agent starts at (1, 1) heading along x
         * and perceives only whether its square is dirty and whether its last
         * move bumped into a wall or an obstacle.
         */
        private class Room
        {
            private readonly int width, height;
            private readonly HashSet<(int, int)> obstacles;
            public readonly HashSet<(int, int)> dirt;
            public int x = 1, y = 1;
            private int dx = 1, dy = 0;
            private bool bump;

            public Room(int size, (int, int)[] obstacles, (int, int)[] dirt) : this(size, size, obstacles, dirt)
            {
            }

            public Room(int width, int height, (int, int)[] obstacles, (int, int)[] dirt)
            {
                this.width = width;
                this.height = height;
                this.obstacles = new HashSet<(int, int)>(obstacles);
                this.dirt = new HashSet<(int, int)>(dirt);
            }

            public bool blocked(int cx, int cy)
            {
                return cx <= 0 || cy <= 0 || cx >= width - 1 || cy >= height - 1 || obstacles.Contains((cx, cy));
            }

            public void step(Func<bool, bool, String> program)
            {
                String action = program(dirt.Contains((x, y)), bump);
                bump = false;
                if (action == "Suck")
                {
                    dirt.Remove((x, y));
                }
                else if (action == "Forward")
                {
                    if (blocked(x + dx, y + dy))
                    {
                        bump = true;
                    }
                    else
                    {
                        x += dx;
                        y += dy;
                    }
                }
                else if (action == "TurnRight")
                {
                    int t = dx;
                    dx = -dy;
                    dy = t;
                }
                else if (action == "TurnLeft")
                {
                    int t = dx;
                    dx = dy;
                    dy = -t;
                }
            }
        }

        /** A reflex agent that sucks, and otherwise moves forward or turns at random. */
        private static Func<bool, bool, String> randomizedReflex(XorShift random)
        {
            return (dirty, bump) =>
            {
                if (dirty)
                {
                    return "Suck";
                }
                double r = random.next();
                if (bump)
                {
                    return r < 0.5 ? "TurnLeft" : "TurnRight";
                }
                return r < 0.7 ? "Forward" : r < 0.85 ? "TurnLeft" : "TurnRight";
            };
        }

        // 2-Intelligent-Agent/ex_14
        [Fact]
        public void Ch02Ex14RandomizedReflexAgentCleansAnUnknownRoom()
        {
            var layouts = new[]
            {
                (6, new (int, int)[0], new[] { (2, 2), (3, 3), (4, 1) }),
                (7, new[] { (3, 2), (3, 3) }, new[] { (2, 3), (4, 3), (5, 5), (2, 5) })
            };
            Func<bool, bool, String> deterministic = (dirty, bump) => dirty ? "Suck" : bump ? "TurnRight" : "Forward";
            foreach (var (size, obstacles, dirt) in layouts)
            {
                var room = new Room(size, obstacles, dirt);
                var program = randomizedReflex(new XorShift(14));
                for (int t = 0; t < 5000 && room.dirt.Count > 0; t++)
                {
                    room.step(program);
                }
                Assert.Empty(room.dirt);
                // the deterministic agent goes round the walls and never reaches the inner dirt
                var loop = new Room(size, obstacles, dirt);
                var seen = new HashSet<(int, int)>();
                for (int t = 0; t < 500; t++)
                {
                    loop.step(deterministic);
                    seen.Add((loop.x, loop.y));
                }
                Assert.NotEmpty(loop.dirt);
                Assert.False(seen.Contains(dirt[0]));
            }
        }

        // 2-Intelligent-Agent/ex_15
        [Fact]
        public void Ch02Ex15BumpOnlyAgentVisitsEveryReachableSquare()
        {
            const int size = 7;
            var obstacles = new[] { (3, 2), (3, 3), (2, 4) };
            var room = new Room(size, obstacles, new (int, int)[0]);
            // the squares reachable from the start, by breadth-first search
            var reachable = new HashSet<(int, int)> { (1, 1) };
            var queue = new Queue<(int, int)>(reachable);
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var c in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (!room.blocked(c.Item1, c.Item2) && reachable.Add(c))
                    {
                        queue.Enqueue(c);
                    }
                }
            }
            Assert.Equal((size - 2) * (size - 2) - obstacles.Length, reachable.Count);
            // without a location sensor, the agent turns at random on a bump
            var random = new XorShift(15);
            var wander = randomizedReflex(random);
            Func<bool, bool, String> program = (dirty, bump) =>
                bump ? (random.next() < 0.5 ? "TurnLeft" : "TurnRight") : wander(false, false);
            var visited = new HashSet<(int, int)> { (room.x, room.y) };
            for (int t = 0; t < 3000 && visited.Count < reachable.Count; t++)
            {
                room.step(program);
                visited.Add((room.x, room.y));
            }
            Assert.True(reachable.SetEquals(visited));
            // the agent of the community answer keeps its position relative to
            // the start by dead reckoning and explores depth first
            var finished = new List<(int, int)>();
            foreach (var (width, height, walls, dirt) in LAYOUTS)
            {
                var r = new Room(width, height, walls, dirt);
                var cells = new HashSet<(int, int)>();
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        if (!r.blocked(x, y))
                        {
                            cells.Add((x, y));
                        }
                    }
                }
                var explorer = new BumpOnlyExplorer();
                var seen = new HashSet<(int, int)> { (r.x, r.y) };
                int done = -1;
                for (int t = 1; t <= 16 * cells.Count; t++)
                {
                    r.step(explorer.program);
                    seen.Add((r.x, r.y));
                    if (done < 0 && seen.SetEquals(cells) && r.dirt.Count == 0)
                    {
                        done = t;
                    }
                }
                Assert.True(seen.SetEquals(cells));
                Assert.Empty(r.dirt);
                finished.Add((cells.Count, done));
            }
            // as in the community answer
            Assert.Equal(new List<(int, int)> { (16, 36), (13, 35), (20, 79) }, finished);
        }

        // the rooms of the community answer: width, height, inner walls and dirt; all their squares are connected
        private static readonly (int, int, (int, int)[], (int, int)[])[] LAYOUTS =
        {
            (6, 6, new (int, int)[0], new[] { (2, 2), (3, 3), (1, 4) }),
            (7, 5, new[] { (3, 1), (3, 2) }, new[] { (4, 1), (2, 3), (5, 3) }),
            (8, 6, new[] { (2, 2), (3, 2), (5, 3), (5, 4) }, new[] { (4, 3), (6, 1), (1, 4) })
        };

        /**
         * A reflex agent with state that uses only the dirt and bump percepts:
         * it keeps its position relative to the start by dead reckoning, with y
         * growing downwards, and explores depth first.
         */
        private class BumpOnlyExplorer
        {
            private static readonly (char, int, int)[] MOVES = { ('R', 1, 0), ('L', -1, 0), ('U', 0, -1), ('D', 0, 1) };
            // the headings in clockwise order
            private const String ORDER = "URDL";
            private (int, int) pos = (0, 0);
            private char heading = 'R';
            private readonly HashSet<(int, int)> visited = new HashSet<(int, int)> { (0, 0) };
            private readonly HashSet<(int, int)> blockedSquares = new HashSet<(int, int)>();
            private readonly List<(int, int)> path = new List<(int, int)>();
            private char pendingDirection;
            private bool pendingBacktracking;
            private bool pending;
            private readonly List<String> plan = new List<String>();

            private void go(char direction, bool backtracking)
            {
                plan.Clear();
                int k = ((ORDER.IndexOf(direction) - ORDER.IndexOf(heading)) % 4 + 4) % 4;
                if (k == 3)
                {
                    plan.Add("TurnLeft");
                }
                else
                {
                    plan.AddRange(Enumerable.Repeat("TurnRight", k));
                }
                plan.Add("Forward");
                pendingDirection = direction;
                pendingBacktracking = backtracking;
                pending = true;
            }

            public String program(bool dirty, bool bump)
            {
                if (dirty)
                {
                    return "Suck";
                }
                if (plan.Count > 0)
                {
                    String action = plan[0];
                    plan.RemoveAt(0);
                    if (action == "TurnRight")
                    {
                        heading = ORDER[(ORDER.IndexOf(heading) + 1) % 4];
                    }
                    else if (action == "TurnLeft")
                    {
                        heading = ORDER[(ORDER.IndexOf(heading) + 3) % 4];
                    }
                    return action;
                }
                if (pending)
                {
                    pending = false;
                    var (_, dx, dy) = MOVES.First(m => m.Item1 == pendingDirection);
                    var target = (pos.Item1 + dx, pos.Item2 + dy);
                    if (bump)
                    {
                        blockedSquares.Add(target);
                    }
                    else
                    {
                        if (!pendingBacktracking)
                        {
                            path.Add(pos);
                        }
                        pos = target;
                        visited.Add(target);
                    }
                }
                var (x, y) = pos;
                foreach (var (direction, dx, dy) in MOVES)
                {
                    var n = (x + dx, y + dy);
                    if (!visited.Contains(n) && !blockedSquares.Contains(n))
                    {
                        go(direction, false);
                        return program(dirty, bump);
                    }
                }
                if (path.Count == 0)
                {
                    return "NoOp";
                }
                var (px, py) = path[path.Count - 1];
                path.RemoveAt(path.Count - 1);
                go(MOVES.First(m => m.Item2 == px - x && m.Item3 == py - y).Item1, true);
                return program(dirty, bump);
            }
        }
    }
}
