using System;
using System.Collections.Generic;
using aima.core.environment.cellworld;
using aima.core.learning.reinforcement.agent;
using aima.core.learning.reinforcement.example;
using Xunit;
using ActionEnum = aima.core.environment.cellworld.CellWorldAction.ActionEnum;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class ReinforcementLearningExtrasTest
    {
        [Fact]
        public void PassiveDUEAgentEstimatesTheUtilitiesOfThePolicy()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            PassiveDUEAgent<Cell<double>, ActionEnum> due =
                new PassiveDUEAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 1.0);
            cwe.executeTrials(due, 2000);

            Dictionary<Cell<double>, double> U = due.getUtility();
            Assert.False(U.ContainsKey(cw.getCellAt(3, 1)));
            Assert.False(U.ContainsKey(cw.getCellAt(4, 1)));
            Assert.Equal(9, U.Count);
            Assert.Equal(1.0, U.GetValueOrDefault(cw.getCellAt(4, 3)), 9);
            Assert.Equal(-1.0, U.GetValueOrDefault(cw.getCellAt(4, 2)), 9);
            // the utilities of Figure 17.3: 0.705 in (1, 1), 0.762 in (1, 2)
            Assert.InRange(U.GetValueOrDefault(cw.getCellAt(1, 1)), 0.655, 0.755);
            Assert.InRange(U.GetValueOrDefault(cw.getCellAt(1, 2)), 0.712, 0.812);

            due.reset();
            Assert.Empty(due.getUtility());
        }

        [Fact]
        public void SARSAAgentLearnsSensibleQValues()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            SARSAAgent<Cell<double>, ActionEnum> sarsa =
                new SARSAAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0);
            cwe.executeTrials(sarsa, 20000);

            Dictionary<Cell<double>, double> U = sarsa.getUtility();
            Assert.Equal(11, U.Count);
            Assert.Equal(1.0, U.GetValueOrDefault(cw.getCellAt(4, 3)), 9);
            Assert.Equal(-1.0, U.GetValueOrDefault(cw.getCellAt(4, 2)), 9);
            // up from (1, 2) is on the way to the reward
            Assert.True(sarsa.getQ(cw.getCellAt(1, 2), ActionEnum.Up) >= -0.5);
            // right from (3, 3) reaches it
            Assert.True(sarsa.getQ(cw.getCellAt(3, 3), ActionEnum.Right) > sarsa.getQ(cw.getCellAt(3, 3), ActionEnum.Left));
            // the cell next to the reward is worth more than the start
            Assert.True(U.GetValueOrDefault(cw.getCellAt(3, 3)) > U.GetValueOrDefault(cw.getCellAt(1, 1)));
        }

        // The exploratory ADP agent (section 22.3.1)

        [Fact]
        public void ExploratoryADPAgentLearnsTheUtilitiesOfFig17_3()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            var agent = new ExploratoryADPAgent<Cell<double>, ActionEnum>(cwe.actions, 1.0, 5, 2.0, 10);
            Assert.Equal(2.0, agent.f(0.5, 4));
            Assert.Equal(0.5, agent.f(0.5, 5));
            cwe.executeTrials(agent, 300);

            // unlike the passive agents, it explores all the states
            Dictionary<Cell<double>, double> U = agent.getUtility();
            Assert.Equal(11, U.Count);
            Assert.Equal(1.0, U[cw.getCellAt(4, 3)], 9);
            Assert.Equal(-1.0, U[cw.getCellAt(4, 2)], 9);
            // once every action has been tried Ne times the optimism is gone, and
            // the utilities are close to those of Figure 17.3
            Assert.InRange(U[cw.getCellAt(1, 1)], 0.645, 0.765);
            Assert.InRange(U[cw.getCellAt(1, 2)], 0.702, 0.822);
            Assert.InRange(U[cw.getCellAt(3, 3)], 0.858, 0.978);
            // the learned model of Up from (1, 1)
            Assert.InRange(agent.transitionProbability(cw.getCellAt(1, 2), cw.getCellAt(1, 1), ActionEnum.Up), 0.7, 0.9);

            agent.reset();
            Assert.Empty(agent.getUtility());
        }

        // Edge cases

        [Fact]
        public void TrialsStartingInATerminalState()
        {
            CellWorld<double> cw = CellWorldEnvironment.createForFig17_1(new Random(1)).getCellWorld();
            CellWorldEnvironment cwe = new CellWorldEnvironment(cw, cw.getCellAt(4, 3),
                new List<Cell<double>> { cw.getCellAt(4, 3), cw.getCellAt(4, 2) }, new Random(1));
            var agents = new List<ReinforcementAgent<Cell<double>, ActionEnum>>
            {
                new PassiveDUEAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 1.0),
                new SARSAAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0),
                new ExploratoryADPAgent<Cell<double>, ActionEnum>(cwe.actions, 1.0, 5, 2.0, 10)
            };
            foreach (var agent in agents)
            {
                Assert.Equal(0, cwe.executeTrial(agent));
                Assert.Single(agent.getUtility());
                Assert.Equal(1.0, agent.getUtility()[cw.getCellAt(4, 3)], 9);
            }
        }

        // the corridor of two cells of ReinforcementLearningTest, U(1, 1) = 0.95
        private static CellWorldEnvironment corridor(int seed)
        {
            CellWorld<double> cw = new CellWorld<double>(2, 1, -0.04);
            cw.getCellAt(2, 1).setContent(1.0);
            return new CellWorldEnvironment(cw, cw.getCellAt(1, 1), new List<Cell<double>> { cw.getCellAt(2, 1) },
                new Random(seed));
        }

        [Fact]
        public void DirectUtilityEstimationWithoutTrialsAndInACorridorOfOneStep()
        {
            CellWorldEnvironment cwe = corridor(4);
            Cell<double> start = cwe.getCellWorld().getCellAt(1, 1);
            var policy = new Dictionary<Cell<double>, ActionEnum> { [start] = ActionEnum.Right };
            var due = new PassiveDUEAgent<Cell<double>, ActionEnum>(policy, 1.0);
            // no trial, no estimate
            Assert.Empty(due.getUtility());
            cwe.executeTrials(due, 2000);
            Assert.InRange(due.getUtility()[start], 0.94, 0.96);
            Assert.Equal(1.0, due.getUtility()[cwe.getCellWorld().getCellAt(2, 1)], 9);
        }

        [Fact]
        public void ExploratoryADPAgentInACorridorOfOneStep()
        {
            // Right is the best action; the others leave the agent in place
            CellWorldEnvironment cwe = corridor(5);
            Cell<double> start = cwe.getCellWorld().getCellAt(1, 1);
            var agent = new ExploratoryADPAgent<Cell<double>, ActionEnum>(cwe.actions, 1.0, 5, 2.0, 10);
            cwe.executeTrials(agent, 300);
            Assert.InRange(agent.getUtility()[start], 0.92, 0.98);
        }

        [Fact]
        public void SARSABreaksTiesInTheOrderOfTheActions()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(1));
            Cell<double> start = cwe.getCellWorld().getCellAt(1, 1);
            var sarsa = new SARSAAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0);
            Assert.Equal(cwe.actions(start)[0], sarsa.act(new CellWorldPercept(start)));
        }
    }
}
