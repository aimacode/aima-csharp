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
    }
}
