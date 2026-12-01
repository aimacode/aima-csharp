using System;
using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.agent.impl.aprog;
using aima.core.agent.impl.aprog.simplerule;
using aima.core.environment.vacuum;
using aima.core.environment.xyenv;
using aima.core.util;
using Xunit;
using Env = aima.core.agent.Environment;
using LocState = aima.core.environment.vacuum.VacuumEnvironment.LocationState;

namespace aima.test
{
    /**
     * The agents of aima-python's agents module missing before, in the two-location vacuum world.
     *
     * @author Donato Meoli
     */
    public class AgentsExtrasTest
    {
        private static VacuumEnvironment run(Agent agent, LocState a, LocState b, int steps)
        {
            var env = new VacuumEnvironment(a, b);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            env.step(steps);
            return env;
        }

        private static void assertBothClean(VacuumEnvironment env)
        {
            Assert.Equal(LocState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Equal(LocState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_B));
        }

        [Fact]
        public void RandomAgentProgramChoosesAmongItsActions()
        {
            var actions = new List<aima.core.agent.Action> { VacuumEnvironment.ACTION_MOVE_LEFT, VacuumEnvironment.ACTION_SUCK };
            var program = new RandomAgentProgram(actions, new Random(1));
            var chosen = new HashSet<aima.core.agent.Action>();
            for (int i = 0; i < 100; i++)
            {
                aima.core.agent.Action a = program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty));
                Assert.Contains(a, actions);
                chosen.Add(a);
            }
            Assert.Equal(2, chosen.Count);
            Assert.Throws<ArgumentException>(() => new RandomAgentProgram(new List<aima.core.agent.Action>()));
        }

        [Fact]
        public void RandomVacuumAgentCleansBothLocations()
        {
            foreach (LocState a in new[] { LocState.Clean, LocState.Dirty })
            {
                foreach (LocState b in new[] { LocState.Clean, LocState.Dirty })
                {
                    assertBothClean(run(new RandomVacuumAgent(new Random(42)), a, b, 1000));
                }
            }
        }

        [Fact]
        public void TableDrivenVacuumAgentCleansBothLocations()
        {
            var agent = new TableDrivenVacuumAgent();
            VacuumEnvironment env = run(agent, LocState.Dirty, LocState.Dirty, 10);
            assertBothClean(env);
            // Suck, Right, Suck, and then NoOp for the sequence missing from the table
            Assert.Equal(19.0, env.getPerformanceMeasure(agent));
            Assert.True(env.isDone());
        }

        [Fact]
        public void TableDrivenAgentProgramLooksUpTheWholePerceptSequence()
        {
            var aDirty = new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty);
            var aClean = new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Clean);
            var table = new Dictionary<List<Percept>, aima.core.agent.Action>
            {
                { new List<Percept> { aDirty }, VacuumEnvironment.ACTION_SUCK },
                { new List<Percept> { aDirty, aClean }, VacuumEnvironment.ACTION_MOVE_RIGHT },
            };
            var program = new TableDrivenAgentProgram(table);
            Assert.Same(VacuumEnvironment.ACTION_SUCK, program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty)));
            Assert.Same(VacuumEnvironment.ACTION_MOVE_RIGHT, program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Clean)));
            Assert.True(program.execute(aClean).isNoOp());
        }

        [Fact]
        public void ModelBasedVacuumAgentStopsWhenBothLocationsAreClean()
        {
            foreach (LocState a in new[] { LocState.Clean, LocState.Dirty })
            {
                foreach (LocState b in new[] { LocState.Clean, LocState.Dirty })
                {
                    var agent = new ModelBasedVacuumAgent();
                    VacuumEnvironment env = run(agent, a, b, 10);
                    assertBothClean(env);
                    Assert.True(env.isDone());
                }
            }
            var dirty = new ModelBasedVacuumAgent();
            // Suck, Right, Suck, NoOp
            Assert.Equal(19.0, run(dirty, LocState.Dirty, LocState.Dirty, 10).getPerformanceMeasure(dirty));
        }

        // SIMPLE-REFLEX-AGENT (Figure 2.10): the rules of the reflex vacuum agent
        // of Figure 2.8 on percepts with the attributes location and status
        private static HashSet<Rule> vacuumRules()
        {
            return new HashSet<Rule>
            {
                new Rule(new EQUALCondition("status", LocState.Dirty), VacuumEnvironment.ACTION_SUCK),
                new Rule(new EQUALCondition("location", VacuumEnvironment.LOCATION_A), VacuumEnvironment.ACTION_MOVE_RIGHT),
                new Rule(new EQUALCondition("location", VacuumEnvironment.LOCATION_B), VacuumEnvironment.ACTION_MOVE_LEFT),
            };
        }

        [Fact]
        public void SimpleReflexAgentProgramActsOnTheFirstMatchingRule()
        {
            var program = new SimpleReflexAgentProgram(vacuumRules());
            Assert.Same(VacuumEnvironment.ACTION_SUCK,
                program.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_A, "status", LocState.Dirty)));
            Assert.Same(VacuumEnvironment.ACTION_SUCK,
                program.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_B, "status", LocState.Dirty)));
            Assert.Same(VacuumEnvironment.ACTION_MOVE_RIGHT,
                program.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_A, "status", LocState.Clean)));
            Assert.Same(VacuumEnvironment.ACTION_MOVE_LEFT,
                program.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_B, "status", LocState.Clean)));
            // no rule matches: NoOp
            Assert.True(program.execute(new DynamicPercept("location", "C", "status", LocState.Clean)).isNoOp());
            // the conditions combine
            var both = new SimpleReflexAgentProgram(new HashSet<Rule>
            {
                new Rule(new ANDCondition(new EQUALCondition("status", LocState.Clean),
                    new NOTCondition(new EQUALCondition("location", VacuumEnvironment.LOCATION_B))), VacuumEnvironment.ACTION_MOVE_RIGHT),
            });
            Assert.Same(VacuumEnvironment.ACTION_MOVE_RIGHT,
                both.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_A, "status", LocState.Clean)));
            Assert.True(both.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_B, "status", LocState.Clean)).isNoOp());
        }

        // MODEL-BASED-REFLEX-AGENT (Figure 2.12): the state remembers the status of
        // each location, and a rule stops the agent once both are clean
        private class VacuumModelBasedProgram : ModelBasedReflexAgentProgram
        {
            protected override void init()
            {
                setState(new DynamicState());
                setRules(new HashSet<Rule>
                {
                    new Rule(new ANDCondition(new EQUALCondition(VacuumEnvironment.LOCATION_A, LocState.Clean),
                        new EQUALCondition(VacuumEnvironment.LOCATION_B, LocState.Clean)), NoOpAction.NO_OP),
                    new Rule(new EQUALCondition("status", LocState.Dirty), VacuumEnvironment.ACTION_SUCK),
                    new Rule(new EQUALCondition("location", VacuumEnvironment.LOCATION_A), VacuumEnvironment.ACTION_MOVE_RIGHT),
                    new Rule(new EQUALCondition("location", VacuumEnvironment.LOCATION_B), VacuumEnvironment.ACTION_MOVE_LEFT),
                });
            }

            protected override DynamicState updateState(DynamicState state, aima.core.agent.Action action,
                Percept percept, Model model)
            {
                var vp = (VacuumPercept)percept;
                state.setAttribute("location", vp.getCurrLocation());
                state.setAttribute("status", vp.getCurrState());
                state.setAttribute(vp.getCurrLocation(), vp.getCurrState());
                // Suck cleans the current location
                if (action == VacuumEnvironment.ACTION_SUCK)
                {
                    state.setAttribute(vp.getCurrLocation(), LocState.Clean);
                }
                return state;
            }
        }

        private class VacuumModelBasedAgent : AbstractAgent
        {
            public VacuumModelBasedAgent() : base(new VacuumModelBasedProgram())
            {

            }
        }

        [Fact]
        public void ModelBasedReflexAgentProgramUsesItsModelOfTheWorld()
        {
            var program = new VacuumModelBasedProgram();
            Assert.Same(VacuumEnvironment.ACTION_SUCK,
                program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty)));
            Assert.Same(VacuumEnvironment.ACTION_MOVE_RIGHT,
                program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Clean)));
            // A is known to be clean: a simple reflex agent would move Left
            Assert.True(program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_B, LocState.Clean)).isNoOp());

            foreach (LocState a in new[] { LocState.Clean, LocState.Dirty })
            {
                foreach (LocState b in new[] { LocState.Clean, LocState.Dirty })
                {
                    VacuumEnvironment env = run(new VacuumModelBasedAgent(), a, b, 10);
                    assertBothClean(env);
                    Assert.True(env.isDone());
                }
            }
            var agent = new VacuumModelBasedAgent();
            // Suck, Right, Suck, NoOp
            Assert.Equal(19.0, run(agent, LocState.Dirty, LocState.Dirty, 10).getPerformanceMeasure(agent));
        }

        // The environment simulator

        private static Env vacuumWorld(int i, Agent agent)
        {
            // the four initial states of the two-location world, the agent in A
            var env = new VacuumEnvironment(i % 2 == 0 ? LocState.Clean : LocState.Dirty,
                i / 2 == 0 ? LocState.Clean : LocState.Dirty);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            return env;
        }

        [Fact]
        public void EnvironmentSimulatorComparesAgentsOnTheSameEnvironments()
        {
            var env = new VacuumEnvironment(LocState.Dirty, LocState.Dirty);
            var model = new ModelBasedVacuumAgent();
            env.addAgent(model, VacuumEnvironment.LOCATION_A);
            // Suck, Right, Suck, NoOp: done after 4 steps
            Assert.Equal(4, EnvironmentSimulator.run(env, 100));
            Assert.Equal(19.0, env.getPerformanceMeasure(model));
            Assert.Equal(0, EnvironmentSimulator.run(env, 100));

            // the reflex agent never stops: in 10 steps it scores 12, -10, 1 and 1
            Assert.Equal(1.0, EnvironmentSimulator.testAgent(vacuumWorld, () => new ReflexVacuumAgent(), 4, 10), 9);
            // the model-based one stops once both are clean: 19, -1, 9 and 9
            Assert.Equal(9.0, EnvironmentSimulator.testAgent(vacuumWorld, () => new ModelBasedVacuumAgent(), 4, 10), 9);
            List<double> scores = EnvironmentSimulator.compareAgents(vacuumWorld,
                new List<Func<Agent>> { () => new ReflexVacuumAgent(), () => new ModelBasedVacuumAgent() }, 4, 10);
            Assert.Equal(2, scores.Count);
            Assert.Equal(1.0, scores[0], 9);
            Assert.Equal(9.0, scores[1], 9);
        }

        // The XY environment

        private class EastAgent : AbstractAgent
        {
            // moves East until it bumps, then North
            public EastAgent() : base(new SimpleReflexAgentProgram(new HashSet<Rule>
            {
                new Rule(new EQUALCondition(XYEnvironment.BUMP, false), XYEnvironment.ACTION_MOVE_EAST),
                new Rule(new EQUALCondition(XYEnvironment.BUMP, true), XYEnvironment.ACTION_MOVE_NORTH),
            }))
            {

            }
        }

        [Fact]
        public void XYEnvironmentMovesObjectsUnlessBlocked()
        {
            var env = new XYEnvironment(10, 12);
            var agent = new EastAgent();
            env.addObjectToLocation(agent, new XYLocation(3, 4));
            Assert.Equal(new XYLocation(3, 4), env.getCurrentLocationFor(agent));
            Assert.Contains<Agent>(agent, env.getAgents());
            Assert.True(env.moveObject(agent, XYLocation.Direction.East));
            Assert.Equal(new XYLocation(4, 4), env.getCurrentLocationFor(agent));

            var wall = new Wall();
            env.addObjectToLocation(wall, new XYLocation(5, 4));
            Assert.True(env.isBlocked(new XYLocation(5, 4)));
            Assert.False(env.moveObject(agent, XYLocation.Direction.East));
            Assert.Equal(new XYLocation(4, 4), env.getCurrentLocationFor(agent));
            Assert.Equal(new List<EnvironmentObject> { wall }, env.getObjectsAt(new XYLocation(5, 4)));
            Assert.Equal(new List<EnvironmentObject> { wall }, env.getObjectsNear(agent, 1));
            Assert.Empty(env.getObjectsNear(agent, 0));
            // outside the grid
            Assert.True(env.isBlocked(new XYLocation(10, 0)));
            Assert.True(env.isBlocked(new XYLocation(-1, 0)));
            Assert.False(env.isBlocked(new XYLocation(9, 11)));
        }

        [Fact]
        public void XYEnvironmentRunsAnAgentInsideItsWalls()
        {
            var env = new XYEnvironment(6, 5);
            env.makePerimeter();
            Assert.True(env.isBlocked(new XYLocation(0, 0)));
            Assert.True(env.isBlocked(new XYLocation(5, 2)));
            Assert.True(env.isBlocked(new XYLocation(3, 4)));
            Assert.False(env.isBlocked(new XYLocation(1, 1)));
            // 2 * 6 + 2 * 3 walls
            Assert.Equal(18, env.getEnvironmentObjects().Count);

            var agent = new EastAgent();
            env.addObjectToLocation(agent, new XYLocation(1, 3));
            var percept = (DynamicPercept)env.getPerceptSeenBy(agent);
            Assert.Equal(new XYLocation(1, 3), percept.getAttribute(XYEnvironment.LOCATION));
            Assert.False((bool)percept.getAttribute(XYEnvironment.BUMP));
            // East to (4, 3), a bump into the wall, then North to (4, 1) and bumps
            Assert.Equal(10, EnvironmentSimulator.run(env, 10));
            Assert.Equal(new XYLocation(4, 1), env.getCurrentLocationFor(agent));
            Assert.True((bool)((DynamicPercept)env.getPerceptSeenBy(agent)).getAttribute(XYEnvironment.BUMP));
        }

        [Fact]
        public void TableDrivenAgentProgramWithAnEmptyTableDoesNothing()
        {
            var program = new TableDrivenAgentProgram(new Dictionary<List<Percept>, aima.core.agent.Action>());
            Assert.True(program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty)).isNoOp());
        }

        [Fact]
        public void EnvironmentWithoutAgentsIsDone()
        {
            var env = new VacuumEnvironment(LocState.Dirty, LocState.Dirty);
            Assert.True(env.isDone());
            env.stepUntilDone();
            Assert.Equal(LocState.Dirty, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Empty(env.getAgents());
        }
    

        private class PolygonTestAgent : AbstractAgent
        {
        }

        // edge cases

        [Fact]
        public void SimpleReflexAgentProgramWithoutRulesDoesNothing()
        {
            var program = new SimpleReflexAgentProgram(new HashSet<Rule>());
            Assert.True(program.execute(new DynamicPercept("location", VacuumEnvironment.LOCATION_A, "status",
                LocState.Dirty)).isNoOp());
        }

        [Fact]
        public void ModelBasedReflexAgentProgramWithoutAMatchingRuleDoesNothing()
        {
            // a location the rules do not know, clean: no rule matches
            var program = new VacuumModelBasedProgram();
            Assert.True(program.execute(new VacuumPercept("C", LocState.Clean)).isNoOp());
        }

        [Fact]
        public void TableDrivenVacuumAgentInACleanWorld()
        {
            // Right, then the sequence [A Clean, B Clean] is missing from the
            // table: NoOp, and the environment is done
            var agent = new TableDrivenVacuumAgent();
            var env = new VacuumEnvironment(LocState.Clean, LocState.Clean);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            Assert.Equal(2, EnvironmentSimulator.run(env, 10));
            assertBothClean(env);
            Assert.Equal(-1.0, env.getPerformanceMeasure(agent));
            Assert.True(env.isDone());
        }

        [Fact]
        public void RandomAgentProgramWithASingleAction()
        {
            var program = new RandomAgentProgram(new List<aima.core.agent.Action> { VacuumEnvironment.ACTION_SUCK },
                new Random(3));
            for (int i = 0; i < 10; i++)
            {
                Assert.Same(VacuumEnvironment.ACTION_SUCK,
                    program.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Clean)));
            }
        }

        [Fact]
        public void EnvironmentSimulatorWithZeroSteps()
        {
            var agent = new ModelBasedVacuumAgent();
            var env = new VacuumEnvironment(LocState.Dirty, LocState.Dirty);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            Assert.Equal(0, EnvironmentSimulator.run(env, 0));
            Assert.Equal(LocState.Dirty, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Equal(0.0, env.getPerformanceMeasure(agent));
            Assert.Equal(0.0, EnvironmentSimulator.testAgent(vacuumWorld, () => new ModelBasedVacuumAgent(), 4, 0), 9);
        }

        [Fact]
        public void AnAgentWithoutAProgramDoesNothing()
        {
            var agent = new PolygonTestAgent();
            Assert.True(agent.execute(new VacuumPercept(VacuumEnvironment.LOCATION_A, LocState.Dirty)).isNoOp());
            var env = new VacuumEnvironment(LocState.Dirty, LocState.Clean);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            Assert.Equal(1, EnvironmentSimulator.run(env, 10));
            Assert.Equal(LocState.Dirty, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Equal(0.0, env.getPerformanceMeasure(agent));
        }

        [Fact]
        public void PolygonWorld()
        {
            var square = new aima.core.environment.polygon.PolygonObstacle(
                new[] { (1.0, 1.0), (3.0, 1.0), (3.0, 3.0), (1.0, 3.0) });
            Assert.True(square.contains((2, 2)));
            Assert.False(square.contains((1, 2)));
            Assert.False(square.contains((4, 2)));
            Assert.Equal(0.25, square.entry((0, 2), (4, 2)).Value, 6);
            // touching a side or a vertex is not entering
            Assert.Null(square.entry((1, 1), (3, 1)));
            Assert.Null(square.entry((0, 0), (1, 1)));
            var world = new aima.core.environment.polygon.PolygonWorld(
                new[] { new[] { (1.0, 1.0), (3.0, 1.0), (3.0, 3.0), (1.0, 3.0) } }, (4, 2), new Random(1));
            var agent = new PolygonTestAgent();
            world.addAgent(agent, (0, 2));
            var percept = (aima.core.environment.polygon.PolygonWorld.VisibleVerticesPercept)world.getPerceptSeenBy(agent);
            var seen = new List<(double, double)>(percept.vertices);
            seen.Sort();
            Assert.Equal(new List<(double, double)> { (1, -1), (1, 1) }, seen);
            // stopped by the square
            world.executeAction(agent, new aima.core.environment.polygon.PolygonWorld.MoveByAction(4, 0));
            Assert.Equal(1.0, world.getLocation(agent).Item1, 6);
            Assert.Equal(2.0, world.getLocation(agent).Item2, 6);
            Assert.Equal(-1.0, world.getPerformanceMeasure(agent), 6);
            // at the goal: reward and teleport
            world.setLocation(agent, (4, 2));
            world.executeAction(agent, new aima.core.environment.polygon.PolygonWorld.MoveByAction(0, 0));
            Assert.Equal(1, world.getGoalsReached());
            Assert.Equal(999.0, world.getPerformanceMeasure(agent), 6);
            Assert.NotEqual((4.0, 2.0), world.getLocation(agent));
            Assert.False(square.contains(world.getLocation(agent)));
        }
    }
}
