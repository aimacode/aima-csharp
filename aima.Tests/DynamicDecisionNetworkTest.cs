using System;
using System.Collections.Generic;
using aima.core.probability.mdp;
using aima.core.probability.mdp.search;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class DynamicDecisionNetworkTest
    {
        // action 2 keeps the state and senses it through [[0.8, 0.2], [0.3, 0.7]]
        private static POMDP<string, string> TwoStatePOMDP()
        {
            return new POMDP<string, string>(
                new string[] { "0", "1", "2" },
                new double[][,]
                {
                    new double[,] { { 0.65, 0.35 }, { 0.65, 0.35 } },
                    new double[,] { { 0.65, 0.35 }, { 0.65, 0.35 } },
                    new double[,] { { 1.0, 0.0 }, { 0.0, 1.0 } }
                },
                new double[][,]
                {
                    new double[,] { { 0.5, 0.5 }, { 0.5, 0.5 } },
                    new double[,] { { 0.5, 0.5 }, { 0.5, 0.5 } },
                    new double[,] { { 0.8, 0.2 }, { 0.3, 0.7 } }
                },
                new double[][] { new double[] { 5, -10 }, new double[] { -20, 5 }, new double[] { -1, -1 } },
                new string[] { "0", "1" }, 0.95);
        }

        [Fact]
        public void UpdateBelief()
        {
            DynamicDecisionNetwork<string, string> ddn = new DynamicDecisionNetwork<string, string>(TwoStatePOMDP());
            double[] belief = ddn.updateBelief(new double[] { 0.5, 0.5 }, 2, 0);
            Assert.Equal(0.8 / 1.1, belief[0], 9);
            Assert.Equal(0.3 / 1.1, belief[1], 9);
            Assert.Equal(1.0, belief[0] + belief[1], 9);
        }

        [Fact]
        public void LookaheadCommitsWhenTheStateIsKnownAndSensesOtherwise()
        {
            DynamicDecisionNetwork<string, string> ddn = new DynamicDecisionNetwork<string, string>(TwoStatePOMDP());
            Assert.Equal("0", ddn.lookahead(new double[] { 0.9, 0.1 }, 1));
            Assert.Equal("1", ddn.lookahead(new double[] { 0.1, 0.9 }, 1));
            Assert.Equal("2", ddn.lookahead(new double[] { 0.5, 0.5 }, 2));
            // the one-step utility is the best expected immediate reward
            Assert.Equal(0.9 * 5 + 0.1 * -10, ddn.utility(new double[] { 0.9, 0.1 }, 1), 9);
            Assert.Throws<ArgumentException>(() => ddn.lookahead(new double[] { 0.5, 0.5 }, 0));
        }

        [Fact]
        public void LookaheadOfDepthZero()
        {
            // no decision node: no action is defined, and the utility is 0
            DynamicDecisionNetwork<string, string> ddn = new DynamicDecisionNetwork<string, string>(TwoStatePOMDP());
            Assert.Throws<ArgumentException>(() => ddn.lookahead(new double[] { 0.9, 0.1 }, 0));
            Assert.Equal(0.0, ddn.utility(new double[] { 0.9, 0.1 }, 0));
        }

        [Fact]
        public void LookaheadWithASingleStateAndAction()
        {
            // the only action, worth 3 + 0.5 * 3 over two steps
            var pomdp = new POMDP<string, string>(new string[] { "only" },
                new double[][,] { new double[,] { { 1.0 } } }, new double[][,] { new double[,] { { 1.0 } } },
                new double[][] { new double[] { 3.0 } }, new string[] { "s" }, 0.5);
            DynamicDecisionNetwork<string, string> ddn = new DynamicDecisionNetwork<string, string>(pomdp);
            Assert.Equal("only", ddn.lookahead(new double[] { 1.0 }, 2));
            Assert.Equal(4.5, ddn.utility(new double[] { 1.0 }, 2), 9);
            Assert.Equal(new[] { 1.0 }, ddn.updateBelief(new double[] { 1.0 }, 0, 0));
        }
    }
}
