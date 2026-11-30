using System;
using System.Collections.Generic;
using aima.core.environment.cellworld;
using aima.core.learning.reinforcement.agent;
using aima.core.learning.reinforcement.example;
using Xunit;
using ActionEnum = aima.core.environment.cellworld.CellWorldAction.ActionEnum;

namespace aima.test
{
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
    }
}
