using System;
using System.Collections.Generic;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 16 (Making Simple Decisions).
     *
     * @author Donato Meoli
     */
    public class Exercises16Test
    {
        private const double EPS = 1e-9;

        private static AssignmentProposition Is(RandomVariable rv, object value)
        {
            return new AssignmentProposition(rv, value);
        }

        private static void AssertClose(double expected, double actual, double delta = EPS)
        {
            Assert.InRange(actual, expected - delta, expected + delta);
        }

        // a decision network whose utility is a function of the action and
        // of the values of the utility parents
        private class FunctionDecisionNetwork : DecisionNetwork
        {
            private readonly Func<object, Dictionary<RandomVariable, object>, double> utility;

            public FunctionDecisionNetwork(BayesianNetwork network, RandomVariable decision, RandomVariable[] utilityParents,
                Func<object, Dictionary<RandomVariable, object>, double> utility)
                : base(network, decision, utilityParents, new EnumerationAsk())
            {
                this.utility = utility;
            }

            public override double getUtility(object action, Dictionary<RandomVariable, object> outcome)
            {
                return utility(action, outcome);
            }
        }

        private static readonly RandVar FLAVOR = new RandVar("Flavor", new ArbitraryTokenDomain("strawberry", "anchovy"));
        private static readonly RandVar WRAPPER = new RandVar("Wrapper", new ArbitraryTokenDomain("red", "brown"));
        private static readonly RandVar SHAPE = new RandVar("Shape", new ArbitraryTokenDomain("round", "square"));

        // the candy network Flavor -> Wrapper, Flavor -> Shape: pS
        // strawberry, of which round and red the fractions sRound and sRed,
        // while of the anchovy candies aRound are round and aRed red
        private static void Candy(double pS, double sRound, double sRed, double aRound, double aRed)
        {
            FullCPTNode flavor = new FullCPTNode(FLAVOR, new double[] { pS, 1 - pS });
            new FullCPTNode(WRAPPER, new double[] { sRed, 1 - sRed, aRed, 1 - aRed }, flavor);
            new FullCPTNode(SHAPE, new double[] { sRound, 1 - sRound, aRound, 1 - aRound }, flavor);
            BayesianNetwork bn = new BayesNet(flavor);
            BayesInference inference = new EnumerationAsk();
            double pRed = inference.ask(new RandomVariable[] { WRAPPER }, new AssignmentProposition[0], bn).getValue("red");
            AssertClose(pS * sRed + (1 - pS) * aRed, pRed);
            double strawberry = pS * sRound * sRed, anchovy = (1 - pS) * aRound * aRed;
            double posterior = inference.ask(new RandomVariable[] { FLAVOR },
                new[] { Is(SHAPE, "round"), Is(WRAPPER, "red") }, bn).getValue("strawberry");
            AssertClose(strawberry / (strawberry + anchovy), posterior);
            AssertClose(posterior, new EliminationAsk().ask(new RandomVariable[] { FLAVOR },
                new[] { Is(SHAPE, "round"), Is(WRAPPER, "red") }, bn).getValue("strawberry"));
        }

        // 16-Making-Simple-Decisions/ex_6
        [Fact]
        public void Ch16Ex6SurpriseCandy()
        {
            Candy(0.75, 0.7, 0.7, 0.1, 0.1);
        }

        // 16-Making-Simple-Decisions/ex_7
        [Fact]
        public void Ch16Ex7SurpriseCandy()
        {
            Candy(0.7, 0.8, 0.8, 0.1, 0.1);
        }

        private static readonly RandVar BUY = new RandVar("Buy", new ArbitraryTokenDomain("buy", "notbuy"));
        private static readonly RandVar MASTERED = new RandVar("Mastered", new BooleanDomain());
        private static readonly RandVar PASSED = new RandVar("Passed", new BooleanDomain());

        // the textbook decision network of 16-Making-Simple-Decisions/ex_21
        private static FunctionDecisionNetwork Textbook()
        {
            FullCPTNode b = new FullCPTNode(BUY, new double[] { 0.5, 0.5 });
            FullCPTNode m = new FullCPTNode(MASTERED, new double[] { 0.9, 0.1, 0.7, 0.3 }, b);
            // rows (B, M)
            new FullCPTNode(PASSED, new double[] { 0.9, 0.1, 0.5, 0.5, 0.8, 0.2, 0.3, 0.7 }, b, m);
            return new FunctionDecisionNetwork(new BayesNet(b), BUY, new RandomVariable[] { PASSED },
                (action, outcome) => ("buy".Equals(action) ? -100 : 0) + ((bool)outcome[PASSED] ? 2000 : 0));
        }

        // 16-Making-Simple-Decisions/ex_20
        [Fact]
        public void Ch16Ex20DecisionNetworkAndInformationValue()
        {
            foreach (FunctionDecisionNetwork d in new[] { Textbook(), UsedCar() })
            {
                List<AssignmentProposition> none = new List<AssignmentProposition>();
                object best = d.getBestAction(none);
                foreach (object action in d.getActions())
                {
                    Assert.True(d.getExpectedUtility(best, none) >= d.getExpectedUtility(action, none));
                }
                AssertClose(d.getExpectedUtility(best, none), d.getMaximumExpectedUtility(none));
            }
            // the value of information is nonnegative for every chance
            // variable observed before the decision, with or without evidence
            FunctionDecisionNetwork car = UsedCar();
            foreach (RandomVariable v in new RandomVariable[] { QUALITY, PASS })
            {
                Assert.True(car.getVPI(v, new List<AssignmentProposition>()) >= -EPS);
                foreach (bool p in new[] { true, false })
                {
                    Assert.True(car.getVPI(v, new List<AssignmentProposition> { Is(PASS, p) }) >= -EPS);
                }
            }
            // perfect information on the quality is worth more than the test
            Assert.True(car.getVPI(QUALITY, new List<AssignmentProposition>()) >= car.getVPI(PASS, new List<AssignmentProposition>()));
        }

        // 16-Making-Simple-Decisions/ex_21
        [Fact]
        public void Ch16Ex21BuyTheTextbook()
        {
            FunctionDecisionNetwork d = Textbook();
            List<AssignmentProposition> none = new List<AssignmentProposition>();
            double buy = -100 + 2000 * (0.9 * 0.9 + 0.1 * 0.5);
            double notBuy = 2000 * (0.7 * 0.8 + 0.3 * 0.3);
            AssertClose(buy, d.getExpectedUtility("buy", none));
            AssertClose(notBuy, d.getExpectedUtility("notbuy", none));
            Assert.Equal("buy", d.getBestAction(none));
        }

        private static readonly RandVar QUALITY = new RandVar("Quality", new ArbitraryTokenDomain("good", "bad"));
        private static readonly RandVar PASS = new RandVar("Pass", new BooleanDomain());
        private static readonly RandVar BUY_CAR = new RandVar("BuyCar", new ArbitraryTokenDomain("buy", "notbuy"));

        // the used car of 16-Making-Simple-Decisions/ex_23: buying gains
        // 2000 - 1500 in good shape, 700 less in bad shape
        private static FunctionDecisionNetwork UsedCar()
        {
            FullCPTNode q = new FullCPTNode(QUALITY, new double[] { 0.7, 0.3 });
            new FullCPTNode(PASS, new double[] { 0.8, 0.2, 0.35, 0.65 }, q);
            FullCPTNode a = new FullCPTNode(BUY_CAR, new double[] { 0.5, 0.5 });
            return new FunctionDecisionNetwork(new BayesNet(q, a), BUY_CAR, new RandomVariable[] { QUALITY },
                (action, outcome) => "buy".Equals(action) ? ("good".Equals(outcome[QUALITY]) ? 500 : -200) : 0);
        }

        // 16-Making-Simple-Decisions/ex_23
        [Fact]
        public void Ch16Ex23UsedCarTest()
        {
            FunctionDecisionNetwork d = UsedCar();
            double pPass = 0.7 * 0.8 + 0.3 * 0.35;
            double goodGivenPass = 0.7 * 0.8 / pPass, goodGivenFail = 0.7 * 0.2 / (1 - pPass);
            BayesianNetwork bn = d.getNetwork();
            AssertClose(goodGivenPass, new EnumerationAsk().ask(new RandomVariable[] { QUALITY }, new[] { Is(PASS, true) }, bn).getValue("good"));
            AssertClose(goodGivenFail, new EnumerationAsk().ask(new RandomVariable[] { QUALITY }, new[] { Is(PASS, false) }, bn).getValue("good"));

            List<AssignmentProposition> none = new List<AssignmentProposition>();
            AssertClose(0.7 * 500 + 0.3 * -200, d.getExpectedUtility("buy", none));
            Func<double, double> meu = pGood => Math.Max(0, pGood * 500 + (1 - pGood) * -200);
            double withTest = pPass * meu(goodGivenPass) + (1 - pPass) * meu(goodGivenFail);
            AssertClose(withTest - meu(0.7), d.getVPI(PASS, none));
            AssertClose(meu(goodGivenPass), d.getMaximumExpectedUtility(new List<AssignmentProposition> { Is(PASS, true) }));
            AssertClose(meu(goodGivenFail), d.getMaximumExpectedUtility(new List<AssignmentProposition> { Is(PASS, false) }));
        }
    }
}
