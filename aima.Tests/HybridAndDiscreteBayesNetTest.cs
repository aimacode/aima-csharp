using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.hybrid;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class HybridAndDiscreteBayesNetTest
    {
        [Fact]
        public void GaussianProbability()
        {
            HybridDistribution d = new LinearGaussianDistribution(0.5, 1, new Dictionary<string, double> { { "h", 0.5 } });
            Assert.Equal(0.6664492057835993, d.p(1.0, new Dictionary<string, double> { { "h", 0.6 } }), 12);
            HybridDistribution d2 = new LinearGaussianDistribution(0.5, 1,
                new Dictionary<string, double> { { "h1", 0.5 }, { "h2", 1.5 } });
            Assert.Equal(0.2590351913317835,
                d2.p(1.0, new Dictionary<string, double> { { "h1", 0.6 }, { "h2", 0.3 } }), 12);
        }

        [Fact]
        public void LogisticProbability()
        {
            HybridDistribution d = new LogisticDistribution(0.5, 0.1);
            Dictionary<string, double> e = new Dictionary<string, double> { { "h", 0.6 } };
            Assert.Equal(0.16857376940725355, d.p(true, e), 12);
            Assert.Equal(0.8314262305927465, d.p(false, e), 12);
        }

        [Fact]
        public void ContinuousNodeSelectsTheDistributionOfItsDiscreteParents()
        {
            // Cost given Harvest (continuous) and Subsidy (discrete), Figure 13.5
            ContinuousBayesNode cost = new ContinuousBayesNode("Cost", new List<string> { "Subsidy" },
                new List<string> { "Harvest" }, new Dictionary<string, HybridDistribution>
                {
                    { "True", new LinearGaussianDistribution(0.5, 1, new Dictionary<string, double> { { "Harvest", 0.5 } }) },
                    { "False", new LinearGaussianDistribution(0.5, 1, new Dictionary<string, double> { { "Harvest", 1.5 } }) }
                });
            Dictionary<string, double> harvest = new Dictionary<string, double> { { "Harvest", 0.6 } };
            Assert.Equal(0.6664492057835993,
                cost.continuousP(1.0, harvest, new Dictionary<string, object> { { "Subsidy", true } }), 12);
            Assert.Equal(new List<string> { "Subsidy", "Harvest" }, cost.getParents());

            ContinuousBayesNode buys = new ContinuousBayesNode("Buys", new List<string>(), new List<string> { "Cost" },
                new Dictionary<string, HybridDistribution> { { "", new LogisticDistribution(0.5, 0.1) } });
            Assert.Equal(0.16857376940725355,
                buys.continuousP(true, new Dictionary<string, double> { { "Cost", 0.6 } }, new Dictionary<string, object>()), 12);
        }

        [Fact]
        public void InferenceOnAMultiValuedNetwork()
        {
            RandVar rain = new RandVar("Rain", new ArbitraryTokenDomain("none", "light", "heavy"));
            RandVar traffic = new RandVar("Traffic", new ArbitraryTokenDomain("low", "high"));
            FiniteNode rainNode = new FullCPTNode(rain, new double[] { 0.6, 0.3, 0.1 });
            new FullCPTNode(traffic, new double[] { 0.9, 0.1, 0.6, 0.4, 0.2, 0.8 }, rainNode);
            BayesianNetwork net = new BayesNet(rainNode);
            double[] expected = { 0.06 / 0.26, 0.12 / 0.26, 0.08 / 0.26 };
            AssignmentProposition[] e = { new AssignmentProposition(traffic, "high") };
            foreach (BayesInference ask in new BayesInference[] { new EnumerationAsk(), new EliminationAsk() })
            {
                double[] q = ask.ask(new RandomVariable[] { rain }, e, net).getValues();
                for (int i = 0; i < expected.Length; i++)
                {
                    Assert.Equal(expected[i], q[i], 9);
                }
            }
        }

        [Fact]
        public void ReadBIF()
        {
            string bif = @"
    network n { }
    variable A { type discrete [ 2 ] { yes, no }; }
    variable B { type discrete [ 3 ] { lo, mid, hi }; }
    probability ( B | A ) {
      (no)  0.1, 0.1, 0.8;
      (yes) 0.2, 0.3, 0.5;
    }
    probability ( A ) { table 0.3, 0.7; }
";
            BayesianNetwork net = BIFReader.read(bif);
            IList<RandomVariable> vars = net.getVariablesInTopologicalOrder();
            Assert.Equal(new List<string> { "A", "B" }, vars.Select(v => v.getName()).ToList());
            RandomVariable a = vars[0];
            RandomVariable b = vars[1];
            Assert.Equal(new List<object> { "lo", "mid", "hi" }, ((FiniteDomain)b.getDomain()).getPossibleValues().ToList());
            Assert.Equal(new List<RandomVariable> { a }, net.getNode(b).getParents().Select(n => n.getRandomVariable()).ToList());
            Assert.Equal(0.3, net.getNode(a).getCPD().getValue("yes"), 12);
            Assert.Equal(0.8, net.getNode(b).getCPD().getValue("no", "hi"), 12);
            Assert.Equal(0.3, net.getNode(b).getCPD().getValue("yes", "mid"), 12);

            // P(A | B = hi) = alpha <0.3 * 0.5, 0.7 * 0.8>
            double[] q = new EnumerationAsk().ask(new RandomVariable[] { a },
                new[] { new AssignmentProposition(b, "hi") }, net).getValues();
            Assert.Equal(0.15 / 0.71, q[0], 9);
            Assert.Equal(0.56 / 0.71, q[1], 9);
        }

        [Fact]
        public void AContinuousNodeWithoutParents()
        {
            // the linear Gaussian of no parent is the Gaussian of mean b
            ContinuousBayesNode harvest = new ContinuousBayesNode("Harvest", new List<string>(), new List<string>(),
                new Dictionary<string, HybridDistribution>
                {
                    { "", new LinearGaussianDistribution(1, 2, new Dictionary<string, double>()) }
                });
            Assert.Empty(harvest.getParents());
            Assert.Equal(1 / Math.Sqrt(2 * Math.PI),
                harvest.continuousP(2.0, new Dictionary<string, double>(), new Dictionary<string, object>()), 12);
        }

        [Fact]
        public void AContinuousNodeGivenAnUnknownValueOfItsDiscreteParent()
        {
            ContinuousBayesNode cost = new ContinuousBayesNode("Cost", new List<string> { "Subsidy" },
                new List<string> { "Harvest" }, new Dictionary<string, HybridDistribution>
                {
                    { "True", new LinearGaussianDistribution(0.5, 1, new Dictionary<string, double> { { "Harvest", 0.5 } }) },
                    { "False", new LinearGaussianDistribution(0.5, 1, new Dictionary<string, double> { { "Harvest", 1.5 } }) }
                });
            Assert.Throws<ArgumentException>(() => cost.continuousP(1.0, new Dictionary<string, double> { { "Harvest", 0.6 } },
                new Dictionary<string, object> { { "Subsidy", "Maybe" } }));
        }

        [Fact]
        public void ReadBIFOfNothingAndOfASingleVariable()
        {
            Assert.Empty(BIFReader.read("").getVariablesInTopologicalOrder());
            Assert.Empty(BIFReader.read("network n { }").getVariablesInTopologicalOrder());
            BayesianNetwork coin = BIFReader.read(@"
    variable Coin { type discrete [ 2 ] { heads, tails }; }
    probability ( Coin ) { table 0.25, 0.75; }
");
            RandomVariable c = coin.getVariablesInTopologicalOrder().Single();
            Assert.Equal("Coin", c.getName());
            Assert.Equal(0.25, coin.getNode(c).getCPD().getValue("heads"), 12);
            Assert.Equal(new double[] { 0.25, 0.75 },
                new EnumerationAsk().ask(new RandomVariable[] { c }, new AssignmentProposition[0], coin).getValues());
        }

        [Fact]
        public void ReadBIFWithAnUnknownParent()
        {
            // C is a parent of B but is never declared
            Assert.Throws<ArgumentException>(() => BIFReader.read(@"
    variable B { type discrete [ 2 ] { yes, no }; }
    probability ( B | C ) { (yes) 0.5, 0.5; (no) 0.1, 0.9; }
"));
        }

        [Fact]
        public void ANetworkWithoutNodesAndAVariableNotInIt()
        {
            BayesNet empty = new BayesNet();
            Assert.Empty(empty.getVariablesInTopologicalOrder());
            RandVar rain = new RandVar("Rain", new BooleanDomain());
            Assert.Null(empty.getNode(rain));
            BayesNet coin = new BayesNet(new FullCPTNode(new RandVar("Coin", new BooleanDomain()), new double[] { 0.5, 0.5 }));
            Assert.Null(coin.getNode(rain));
        }
    }
}
