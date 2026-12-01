using System;
using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.environment.vacuum;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class ReflexVacuumAgentTest
    {
        private class ActionTracker : EnvironmentView
        {
            public readonly List<String> actions = new List<String>();

            public void notify(String msg)
            {

            }

            public void agentAdded(Agent agent, EnvironmentState resultingState)
            {

            }

            public void agentActed(Agent agent, aima.core.agent.Action action, EnvironmentState resultingState)
            {
                actions.Add(((DynamicAction)action).getName());
            }
        }

        private static String run(VacuumEnvironment.LocationState a, VacuumEnvironment.LocationState b)
        {
            var env = new VacuumEnvironment(a, b);
            var tracker = new ActionTracker();
            env.addEnvironmentView(tracker);
            env.addAgent(new ReflexVacuumAgent(), VacuumEnvironment.LOCATION_A);
            env.step(8);
            return string.Join(", ", tracker.actions);
        }

        [Fact]
        public void CleanClean()
        {
            Assert.Equal("Right, Left, Right, Left, Right, Left, Right, Left",
                run(VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LocationState.Clean));
        }

        [Fact]
        public void CleanDirty()
        {
            Assert.Equal("Right, Suck, Left, Right, Left, Right, Left, Right",
                run(VacuumEnvironment.LocationState.Clean, VacuumEnvironment.LocationState.Dirty));
        }

        [Fact]
        public void DirtyClean()
        {
            Assert.Equal("Suck, Right, Left, Right, Left, Right, Left, Right",
                run(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Clean));
        }

        [Fact]
        public void DirtyDirty()
        {
            Assert.Equal("Suck, Right, Suck, Left, Right, Left, Right, Left",
                run(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty));
        }

        [Fact]
        public void BothLocationsEndClean()
        {
            var env = new VacuumEnvironment(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty);
            var agent = new ReflexVacuumAgent();
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            env.step(3);
            Assert.Equal(VacuumEnvironment.LocationState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Equal(VacuumEnvironment.LocationState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_B));
            Assert.Equal(19.0, env.getPerformanceMeasure(agent));
        }
    }
}
