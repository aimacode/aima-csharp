using System;
using System.Collections.Generic;
using aima.core.environment.cellworld;
using aima.core.environment.tictactoe;
using aima.core.learning.reinforcement;
using aima.core.learning.reinforcement.agent;
using aima.core.learning.reinforcement.example;
using Xunit;
using ActionEnum = aima.core.environment.cellworld.CellWorldAction.ActionEnum;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class ReinforcementLearningTest
    {
        // the utilities of Figure 17.3, gamma = 1 and reward -0.04
        private static readonly double[,] utilitiesOfFig17_3 =
        {
            // y = 1, 2, 3
            { 0.705, 0.762, 0.812 }, // x = 1
            { 0.655, double.NaN, 0.868 }, // x = 2
            { 0.611, 0.660, 0.918 }, // x = 3
            { 0.388, -1.0, 1.0 } // x = 4
        };

        // The root mean square error of U(1, 1) over numRuns runs of
        // numTrialsPerRun trials, the agent reset before each run.
        private static double rmseOfUtilityOf1_1(ReinforcementAgent<Cell<double>, ActionEnum> agent,
                CellWorldEnvironment cwe, int numRuns, int numTrialsPerRun)
        {
            Cell<double> cell1_1 = cwe.getCellWorld().getCellAt(1, 1);
            double xSsquared = 0;
            for (int r = 0; r < numRuns; r++)
            {
                agent.reset();
                cwe.executeTrials(agent, numTrialsPerRun);
                Dictionary<Cell<double>, double> u = agent.getUtility();
                Assert.True(u.ContainsKey(cell1_1), "U(1,1) is not present: r=" + r);
                xSsquared += Math.Pow(0.705 - u[cell1_1], 2);
            }
            return Math.Sqrt(xSsquared / numRuns);
        }

        // The 4 x 3 world of Figure 17.1

        [Fact]
        public void CellWorldOfFig17_1()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(1));
            CellWorld<double> cw = cwe.getCellWorld();
            Assert.Equal(11, cw.getCells().Count);
            Assert.Null(cw.getCellAt(2, 2));
            Assert.Null(cw.getCellAt(5, 1));
            Assert.Equal(1.0, cw.getCellAt(4, 3).getContent());
            Assert.Equal(-1.0, cw.getCellAt(4, 2).getContent());
            Assert.Equal(-0.04, cw.getCellAt(1, 1).getContent());
            Assert.Empty(cwe.actions(cw.getCellAt(4, 3)));
            Assert.Equal(4, cwe.actions(cw.getCellAt(1, 1)).Count);

            // Up from (1, 1): (1, 2) with 0.8, (2, 1) with 0.1, and the wall
            // on the left leaves the agent in (1, 1) with 0.1
            Cell<double> cell1_1 = cw.getCellAt(1, 1);
            Assert.Equal(0.8, cwe.transitionProbability(cw.getCellAt(1, 2), cell1_1, ActionEnum.Up), 9);
            Assert.Equal(0.1, cwe.transitionProbability(cw.getCellAt(2, 1), cell1_1, ActionEnum.Up), 9);
            Assert.Equal(0.1, cwe.transitionProbability(cell1_1, cell1_1, ActionEnum.Up), 9);
            // Right from (1, 2) bumps into the wall of (2, 2)
            Assert.Equal(0.8, cwe.transitionProbability(cw.getCellAt(1, 2), cw.getCellAt(1, 2), ActionEnum.Right), 9);
            foreach (Cell<double> s in cw.getCells())
            {
                foreach (ActionEnum a in cwe.actions(s))
                {
                    double total = 0.0;
                    foreach (Cell<double> sDelta in cw.getCells())
                    {
                        total += cwe.transitionProbability(sDelta, s, a);
                    }
                    Assert.Equal(1.0, total, 9);
                }
            }
        }

        // PASSIVE-ADP-AGENT (Figure 22.2)

        [Fact]
        public void PassiveADPAgentLearnsTheUtilitiesOfFig17_3()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            PassiveADPAgent<Cell<double>, ActionEnum> padpa =
                    new PassiveADPAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 1.0, 10);
            cwe.executeTrials(padpa, 2000);

            Dictionary<Cell<double>, double> U = padpa.getUtility();
            // (3, 1) and (4, 1) are not reachable from (1, 1) with the policy
            Assert.False(U.ContainsKey(cw.getCellAt(3, 1)));
            Assert.False(U.ContainsKey(cw.getCellAt(4, 1)));
            Assert.Equal(9, U.Count);
            foreach (KeyValuePair<Cell<double>, double> u in U)
            {
                double expected = utilitiesOfFig17_3[u.Key.getX() - 1, u.Key.getY() - 1];
                Assert.True(Math.Abs(expected - u.Value) < 0.1, "U" + u.Key + " = " + u.Value);
            }
            Assert.True(Math.Abs(U[cw.getCellAt(1, 1)] - 0.705) < 0.03);
            // the learned model of Up from (1, 1)
            Assert.True(Math.Abs(padpa.transitionProbability(cw.getCellAt(1, 2), cw.getCellAt(1, 1), ActionEnum.Up) - 0.8) < 0.05);

            Assert.True(rmseOfUtilityOf1_1(padpa, cwe, 20, 100) < 0.05);
        }

        // PASSIVE-TD-AGENT (Figure 22.4)

        [Fact]
        public void PassiveTDAgentLearnsTheUtilitiesOfFig17_3()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            PassiveTDAgent<Cell<double>, ActionEnum> ptda =
                    new PassiveTDAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 0.2, 1.0);
            cwe.executeTrials(ptda, 10000);

            Dictionary<Cell<double>, double> U = ptda.getUtility();
            Assert.False(U.ContainsKey(cw.getCellAt(3, 1)));
            Assert.False(U.ContainsKey(cw.getCellAt(4, 1)));
            Assert.Equal(9, U.Count);
            // the terminal states keep their rewards
            Assert.Equal(1.0, U[cw.getCellAt(4, 3)]);
            Assert.Equal(-1.0, U[cw.getCellAt(4, 2)]);

            Assert.True(rmseOfUtilityOf1_1(ptda, cwe, 20, 1000) < 0.07);
        }

        // Q-LEARNING-AGENT (Figure 22.8)

        [Fact]
        public void QLearningAgentLearnsTheUtilitiesOfFig17_3()
        {
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            CellWorld<double> cw = cwe.getCellWorld();
            QLearningAgent<Cell<double>, ActionEnum> qla =
                    new QLearningAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0);
            cwe.executeTrials(qla, 100000);

            // without a fixed policy, the agent explores all the states
            Dictionary<Cell<double>, double> U = qla.getUtility();
            Assert.Equal(11, U.Count);
            Assert.Equal(1.0, U[cw.getCellAt(4, 3)]);
            Assert.Equal(-1.0, U[cw.getCellAt(4, 2)]);

            Assert.True(rmseOfUtilityOf1_1(qla, cwe, 20, 10000) < 0.2);
        }

        // Edge cases

        // the 4 x 3 world with every trial starting in a terminal state
        private static CellWorldEnvironment startingAt(int x, int y)
        {
            CellWorld<double> cw = CellWorldEnvironment.createForFig17_1(new Random(1)).getCellWorld();
            return new CellWorldEnvironment(cw, cw.getCellAt(x, y),
                new List<Cell<double>> { cw.getCellAt(4, 3), cw.getCellAt(4, 2) }, new Random(1));
        }

        [Fact]
        public void TrialsStartingInATerminalState()
        {
            CellWorldEnvironment cwe = startingAt(4, 2);
            Cell<double> terminal = cwe.getCellWorld().getCellAt(4, 2);
            Dictionary<Cell<double>, ActionEnum> policy = cwe.getPolicyOfFig17_2();
            var agents = new List<ReinforcementAgent<Cell<double>, ActionEnum>>
            {
                new PassiveADPAgent<Cell<double>, ActionEnum>(policy, 1.0, 10),
                new PassiveTDAgent<Cell<double>, ActionEnum>(policy, 0.2, 1.0),
                new QLearningAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0)
            };
            foreach (var agent in agents)
            {
                // no action is taken, and only the terminal state is known
                Assert.Equal(0, cwe.executeTrial(agent));
                Assert.Single(agent.getUtility());
                Assert.Equal(-1.0, agent.getUtility()[terminal]);
            }
        }

        [Fact]
        public void WithoutDiscountTheUtilitiesAreTheRewards()
        {
            // gamma = 0: U(s) = R(s), whatever the policy reaches
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(17));
            var adp = new PassiveADPAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 0.0, 10);
            var td = new PassiveTDAgent<Cell<double>, ActionEnum>(cwe.getPolicyOfFig17_2(), 0.2, 0.0);
            cwe.executeTrials(adp, 50);
            cwe.executeTrials(td, 50);
            foreach (var agent in new ReinforcementAgent<Cell<double>, ActionEnum>[] { adp, td })
            {
                foreach (KeyValuePair<Cell<double>, double> u in agent.getUtility())
                {
                    Assert.Equal(u.Key.getContent(), u.Value, 12);
                }
            }
        }

        // TD learning of an evaluation function by self-play (Exercise 21.9)
        [Fact]
        public void TDSelfPlayOfTicTacToe()
        {
            TicTacToeGame game = new TicTacToeGame();
            // X in the centre and in a corner, O in the opposite corner: no pairs yet
            Assert.Equal(new double[] { 5, 2, 1, 0, 0, 0, 0, 0 },
                TDSelfPlay.ticTacToeFeatures(new TicTacToeState("O---X---X")));
            // a pair of X, with O to move
            TicTacToeState pair = new TicTacToeState("O---X--X-");
            Assert.Equal(1.0, TDSelfPlay.ticTacToeFeatures(pair)[6]);
            double[] weights = TDSelfPlay.tdSelfPlay(game, TDSelfPlay.ticTacToeFeatures, new Random(0), episodes: 20);
            Assert.Equal(8, weights.Length);
            Func<TicTacToeState, aima.core.util.XYLocation> player =
                TDSelfPlay.linearEvaluationPlayer(game, weights, TDSelfPlay.ticTacToeFeatures);
            Assert.Contains(player(pair), game.getActions(pair));
            // a final state is worth its utility for X, rescaled to [-1, 1]
            Assert.Equal(1.0, TDSelfPlay.linearEvaluation(game, weights, TDSelfPlay.ticTacToeFeatures,
                new TicTacToeState("XXXOO----")));
            Assert.Equal(-1.0, TDSelfPlay.linearEvaluation(game, weights, TDSelfPlay.ticTacToeFeatures,
                new TicTacToeState("OOOXX-X-X")));
            // with no weights, the player still takes a win in one move, at any depth
            TicTacToeState win = new TicTacToeState("XX-OO----");
            foreach (int depth in new[] { 0, 1, 2 })
            {
                Assert.Equal(new aima.core.util.XYLocation(2, 0),
                    TDSelfPlay.linearEvaluationPlayer(game, new double[8], TDSelfPlay.ticTacToeFeatures, depth)(win));
            }
        }

        // a corridor of two cells: from (1, 1), of reward -0.04, Right reaches
        // the terminal (2, 1), of reward +1, with probability 0.8, and the
        // walls keep the agent in place otherwise; with gamma = 1,
        // U(1, 1) = -0.04 + 0.8 + 0.2 U(1, 1), i.e. 0.95
        private static CellWorldEnvironment corridor(int seed)
        {
            CellWorld<double> cw = new CellWorld<double>(2, 1, -0.04);
            cw.getCellAt(2, 1).setContent(1.0);
            return new CellWorldEnvironment(cw, cw.getCellAt(1, 1), new List<Cell<double>> { cw.getCellAt(2, 1) },
                new Random(seed));
        }

        private static Dictionary<Cell<double>, ActionEnum> right(CellWorldEnvironment cwe)
        {
            return new Dictionary<Cell<double>, ActionEnum> { [cwe.getCellWorld().getCellAt(1, 1)] = ActionEnum.Right };
        }

        [Fact]
        public void PassiveAgentsInACorridorOfOneStep()
        {
            CellWorldEnvironment cwe = corridor(3);
            Cell<double> start = cwe.getCellWorld().getCellAt(1, 1);
            var adp = new PassiveADPAgent<Cell<double>, ActionEnum>(right(cwe), 1.0, 10);
            cwe.executeTrials(adp, 500);
            Assert.InRange(adp.getUtility()[start], 0.93, 0.97);
            Assert.InRange(adp.transitionProbability(cwe.getCellWorld().getCellAt(2, 1), start, ActionEnum.Right), 0.75, 0.85);
            var td = new PassiveTDAgent<Cell<double>, ActionEnum>(right(cwe), 0.05, 1.0);
            cwe.executeTrials(td, 2000);
            Assert.InRange(td.getUtility()[start], 0.9, 1.0);
            Assert.Equal(2, td.getUtility().Count);
        }

        [Fact]
        public void QLearningBreaksTiesInTheOrderOfTheActions()
        {
            // at the start every action is unexplored and worth R+ alike: the
            // first action of the state is taken
            CellWorldEnvironment cwe = CellWorldEnvironment.createForFig17_1(new Random(1));
            Cell<double> start = cwe.getCellWorld().getCellAt(1, 1);
            var q = new QLearningAgent<Cell<double>, ActionEnum>(cwe.actions, 0.2, 1.0, 5, 2.0);
            Assert.Equal(cwe.actions(start)[0], q.act(new CellWorldPercept(start)));
        }
    }
}
