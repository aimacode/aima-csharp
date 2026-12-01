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
     * Tests of the exercises of chapter 21 (3rd edition), Reinforcement
     * Learning.
     *
     * @author Donato Meoli
     */
    public class Exercises21Test
    {
        // policy evaluation on the true model, gamma = 1: the Bellman update
        // U(s) = R(s) + sum_s' P(s' | s, pi(s)) U(s') repeated to convergence
        private static Dictionary<Cell<double>, double> PolicyEvaluation(CellWorldEnvironment cwe,
            Dictionary<Cell<double>, ActionEnum> policy)
        {
            CellWorld<double> cw = cwe.getCellWorld();
            Dictionary<Cell<double>, double> U = new Dictionary<Cell<double>, double>();
            foreach (Cell<double> s in cw.getCells())
            {
                U[s] = 0;
            }
            for (int k = 0; k < 1000; k++)
            {
                Dictionary<Cell<double>, double> next = new Dictionary<Cell<double>, double>();
                foreach (Cell<double> s in cw.getCells())
                {
                    double u = s.getContent();
                    if (policy.ContainsKey(s))
                    {
                        foreach (Cell<double> s1 in cw.getCells())
                        {
                            u += cwe.transitionProbability(s1, s, policy[s]) * U[s1];
                        }
                    }
                    next[s] = u;
                }
                U = next;
            }
            return U;
        }

        // 21-Reinforcement-Learning/ex_1
        [Fact]
        public void Ch21Ex1PassiveAgentsLearnThePolicyUtilities()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            Dictionary<Cell<double>, ActionEnum> policy = cwe.getPolicyOfFig17_2();
            Dictionary<Cell<double>, double> expected = PolicyEvaluation(cwe, policy);
            // the utilities of Figure 17.3
            Assert.Equal(0.705, expected[cw.getCellAt(1, 1)], 3);
            Assert.Equal(0.918, expected[cw.getCellAt(3, 3)], 3);

            PassiveADPAgent<Cell<double>, ActionEnum> adp = new PassiveADPAgent<Cell<double>, ActionEnum>(policy, 1.0, 10);
            cwe.executeTrials(adp, 2000);
            PassiveTDAgent<Cell<double>, ActionEnum> td = new PassiveTDAgent<Cell<double>, ActionEnum>(policy, 0.05, 1.0);
            cwe.executeTrials(td, 10000);
            PassiveDUEAgent<Cell<double>, ActionEnum> due = new PassiveDUEAgent<Cell<double>, ActionEnum>(policy, 1.0);
            cwe.executeTrials(due, 2000);

            // the cells on the way of the policy from (1, 1), visited in every trial
            foreach (Cell<double> s in new[] { cw.getCellAt(1, 1), cw.getCellAt(1, 2), cw.getCellAt(1, 3),
                cw.getCellAt(2, 3), cw.getCellAt(3, 3) })
            {
                Assert.InRange(adp.getUtility()[s], expected[s] - 0.05, expected[s] + 0.05);
                Assert.InRange(td.getUtility()[s], expected[s] - 0.1, expected[s] + 0.1);
                Assert.InRange(due.getUtility()[s], expected[s] - 0.05, expected[s] + 0.05);
            }
        }
    }
}
