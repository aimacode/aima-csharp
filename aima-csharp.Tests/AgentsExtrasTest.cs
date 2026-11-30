using System;
using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.agent.impl.aprog;
using aima.core.environment.vacuum;
using Xunit;
using LocState = aima.core.environment.vacuum.VacuumEnvironment.LocationState;

namespace aima.test
{
    /** The agents of aima-python's agents module missing before, in the two-location vacuum world. */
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
    }
}
