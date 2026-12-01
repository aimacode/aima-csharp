using System;
using System.Collections.Generic;
using System.Linq;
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

        private static double PTrue(BayesianNetwork bn, RandomVariable X, IEnumerable<AssignmentProposition> e)
        {
            return new EnumerationAsk().ask(new[] { X }, e.ToArray(), bn).getValues()[0];
        }

        // the airport-siting model: the chance nodes AirTraffic, Litigation
        // and Construction, and for each site the outcomes Noise and Deaths
        // (given AirTraffic) and Cost (given Litigation and Construction), all
        // Boolean (high or not); the parameters are p[0..2] for the roots,
        // then for site s at 3 + 8 s: Noise | at, Deaths | at (true, false),
        // Cost | lit, con (TT, TF, FT, FF)
        private static double[] AirportParameters()
        {
            return new[]
            {
                0.5, 0.3, 0.4,
                0.9, 0.6, 0.02, 0.01, 0.5, 0.3, 0.4, 0.1,
                0.5, 0.2, 0.03, 0.02, 0.7, 0.5, 0.6, 0.3,
                0.3, 0.1, 0.05, 0.03, 0.9, 0.7, 0.8, 0.5
            };
        }

        private static readonly RandVar AIR_TRAFFIC = new RandVar("AirTraffic", new BooleanDomain());
        private static readonly RandVar LITIGATION = new RandVar("Litigation", new BooleanDomain());
        private static readonly RandVar CONSTRUCTION = new RandVar("Construction", new BooleanDomain());
        private static readonly RandVar NOISE = new RandVar("Noise", new BooleanDomain());
        private static readonly RandVar DEATHS = new RandVar("Deaths", new BooleanDomain());
        private static readonly RandVar COST = new RandVar("Cost", new BooleanDomain());
        private static readonly RandVar[] ROOTS = { AIR_TRAFFIC, LITIGATION, CONSTRUCTION };

        private static double[] Row(params double[] pTrue)
        {
            return pTrue.SelectMany(p => new[] { p, 1 - p }).ToArray();
        }

        private static BayesianNetwork AirportNet(double[] p, int site)
        {
            int at = 3 + 8 * site;
            FullCPTNode traffic = new FullCPTNode(AIR_TRAFFIC, Row(p[0]));
            FullCPTNode litigation = new FullCPTNode(LITIGATION, Row(p[1]));
            FullCPTNode construction = new FullCPTNode(CONSTRUCTION, Row(p[2]));
            new FullCPTNode(NOISE, Row(p[at], p[at + 1]), traffic);
            new FullCPTNode(DEATHS, Row(p[at + 2], p[at + 3]), traffic);
            new FullCPTNode(COST, Row(p[at + 4], p[at + 5], p[at + 6], p[at + 7]), litigation, construction);
            return new BayesNet(traffic, litigation, construction);
        }

        // the utility is -(wNoise Noise + wDeaths Deaths + wCost Cost), linear
        // in the outcomes, so its expectation is that of the marginals
        private static double[] SiteEUs(double[] p, double[] w, params AssignmentProposition[] e)
        {
            double[] eus = new double[3];
            for (int s = 0; s < 3; s++)
            {
                BayesianNetwork bn = AirportNet(p, s);
                eus[s] = -(w[0] * PTrue(bn, NOISE, e) + w[1] * PTrue(bn, DEATHS, e) + w[2] * PTrue(bn, COST, e));
            }
            return eus;
        }

        private static int Best(double[] eus)
        {
            int best = 0;
            for (int i = 1; i < eus.Length; i++)
            {
                if (eus[i] > eus[best])
                {
                    best = i;
                }
            }
            return best;
        }

        private static readonly double[] WEIGHTS = { 10, 200, 40 };

        // the value of perfect information of a root given no evidence
        private static double AirportVPI(double[] p, double[] w, RandomVariable X)
        {
            double px = PTrue(AirportNet(p, 0), X, new AssignmentProposition[0]);
            return px * SiteEUs(p, w, Is(X, true)).Max() + (1 - px) * SiteEUs(p, w, Is(X, false)).Max() - SiteEUs(p, w).Max();
        }

        // 16-Making-Simple-Decisions/ex_22
        [Fact]
        public void Ch16Ex22AirportSiting()
        {
            double[] p = AirportParameters();
            double[] eus = SiteEUs(p, WEIGHTS);
            // site A by hand: P(noise) 0.75, P(deaths) 0.015, P(cost) 0.268
            AssertClose(-(10 * 0.75 + 200 * 0.015 + 40 * 0.268), eus[0]);
            Assert.Equal(0, Best(eus));
            // tripling the weight of the noise moves the choice to site B
            Assert.Equal(1, Best(SiteEUs(p, new double[] { 30, 200, 40 })));
            foreach (RandomVariable X in ROOTS)
            {
                Assert.True(AirportVPI(p, WEIGHTS, X) >= -1e-12);
            }
        }

        // 16-Making-Simple-Decisions/ex_18
        [Fact]
        public void Ch16Ex18ActionUtilityFormChoosesTheSameSite()
        {
            double[] p = AirportParameters();
            double[] outcomeForm = SiteEUs(p, WEIGHTS);
            // U(site, at, lit, con): the outcomes summed out given the roots,
            // then weighted by the probability of the roots
            double[] actionForm = new double[3];
            for (int m = 0; m < 8; m++)
            {
                bool[] roots = { (m & 1) == 0, (m & 2) == 0, (m & 4) == 0 };
                double pRoots = 1;
                for (int i = 0; i < 3; i++)
                {
                    pRoots *= roots[i] ? p[i] : 1 - p[i];
                }
                AssignmentProposition[] e = { Is(AIR_TRAFFIC, roots[0]), Is(LITIGATION, roots[1]), Is(CONSTRUCTION, roots[2]) };
                double[] u = SiteEUs(p, WEIGHTS, e);
                for (int s = 0; s < 3; s++)
                {
                    actionForm[s] += pRoots * u[s];
                }
            }
            for (int s = 0; s < 3; s++)
            {
                AssertClose(outcomeForm[s], actionForm[s]);
            }
            Assert.Equal(Best(outcomeForm), Best(actionForm));
        }

        // 16-Making-Simple-Decisions/ex_19
        [Fact]
        public void Ch16Ex19SensitivityOfTheBestSite()
        {
            double[] baseline = AirportParameters();
            int best = Best(SiteEUs(baseline, WEIGHTS));
            double eu0 = SiteEUs(baseline, WEIGHTS)[best];
            double Perturbed(int entry, double delta)
            {
                double[] p = AirportParameters();
                p[entry] += delta;
                return SiteEUs(p, WEIGHTS)[best] - eu0;
            }
            int top = -1;
            double topChange = 0;
            for (int i = 0; i < baseline.Length; i++)
            {
                double d1 = Perturbed(i, 0.01), d2 = Perturbed(i, 0.02);
                // the expected utility is linear in each entry
                AssertClose(2 * d1, d2);
                // only the roots and the entries of the chosen site matter
                int site = i < 3 ? -1 : (i - 3) / 8;
                if (site >= 0 && site != best)
                {
                    AssertClose(0, d1);
                }
                if (Math.Abs(d1) > Math.Abs(topChange))
                {
                    top = i;
                    topChange = d1;
                }
            }
            Assert.True(Math.Abs(topChange) > 0);
            // the most sensitive entry: AirTraffic, through Deaths, or the
            // Deaths entries of the chosen site
            int deaths = 3 + 8 * best + 2;
            Assert.Contains(top, new[] { 0, deaths, deaths + 1 });
        }

        // the value of observing the variables obs before the decision D, whose
        // outcome O has utility U(d, o), given e; the networks have D as a root
        private static double VPISet(BayesianNetwork bn, RandomVariable D, RandomVariable O, Func<bool, bool, double> U,
            List<RandomVariable> obs, List<AssignmentProposition> e)
        {
            double Meu(List<AssignmentProposition> ev) => new[] { true, false }.Max(a =>
            {
                List<AssignmentProposition> withA = new List<AssignmentProposition>(ev) { Is(D, a) };
                double po = PTrue(bn, O, withA);
                return po * U(a, true) + (1 - po) * U(a, false);
            });
            // the posterior joint of obs given e by the chain rule
            double Sum(int i, List<AssignmentProposition> ev, double p)
            {
                if (i == obs.Count)
                {
                    return p * Meu(ev);
                }
                double px = PTrue(bn, obs[i], ev);
                double total = 0;
                foreach (bool x in new[] { true, false })
                {
                    double q = x ? px : 1 - px;
                    if (q > 0)
                    {
                        total += Sum(i + 1, new List<AssignmentProposition>(ev) { Is(obs[i], x) }, p * q);
                    }
                }
                return total;
            }
            return Sum(0, e, 1) - Meu(e);
        }

        // 16-Making-Simple-Decisions/ex_24
        [Fact]
        public void Ch16Ex24ValueOfInformationIsNotSubmodular()
        {
            Random random = new Random(24);
            double r() => Math.Round(0.01 + 0.98 * random.NextDouble(), 2);
            RandVar D = new RandVar("D", new BooleanDomain()), S = new RandVar("S", new BooleanDomain());
            RandVar X = new RandVar("X", new BooleanDomain()), Y = new RandVar("Y", new BooleanDomain());
            RandVar O = new RandVar("O", new BooleanDomain()), Z = new RandVar("Z", new BooleanDomain());
            List<AssignmentProposition> none = new List<AssignmentProposition>();
            for (int i = 0; i < 10; i++)
            {
                FullCPTNode d = new FullCPTNode(D, Row(0.5));
                FullCPTNode s = new FullCPTNode(S, Row(r()));
                new FullCPTNode(X, Row(r(), r()), s);
                new FullCPTNode(Y, Row(r(), r()), s);
                new FullCPTNode(O, Row(r(), r(), r(), r()), d, s);
                BayesianNetwork bn = new BayesNet(d, s);
                double[] u = { r() * 10, r() * 10, r() * 10, r() * 10 };
                double U(bool a, bool o) => u[(a ? 2 : 0) + (o ? 1 : 0)];
                double vX = VPISet(bn, D, O, U, new List<RandomVariable> { X }, none);
                double vY = VPISet(bn, D, O, U, new List<RandomVariable> { Y }, none);
                double vXY = VPISet(bn, D, O, U, new List<RandomVariable> { X, Y }, none);
                double vYX = VPISet(bn, D, O, U, new List<RandomVariable> { Y, X }, none);
                Assert.True(vX >= -1e-12 && vY >= -1e-12 && vXY >= -1e-12);
                AssertClose(vXY, vYX);
                // X then Y given X is worth what Y then X given Y is
                double pX = PTrue(bn, X, none), pY = PTrue(bn, Y, none);
                double yAfterX = 0, xAfterY = 0;
                foreach (bool v in new[] { true, false })
                {
                    yAfterX += (v ? pX : 1 - pX) * VPISet(bn, D, O, U, new List<RandomVariable> { Y },
                        new List<AssignmentProposition> { Is(X, v) });
                    xAfterY += (v ? pY : 1 - pY) * VPISet(bn, D, O, U, new List<RandomVariable> { X },
                        new List<AssignmentProposition> { Is(Y, v) });
                }
                AssertClose(vX + yAfterX, vY + xAfterY);
                AssertClose(vXY, vX + yAfterX);
            }
            // guessing Z = X xor Y: X alone is worth nothing, X after Y is
            // worth everything
            FullCPTNode dx = new FullCPTNode(D, Row(0.5));
            FullCPTNode xx = new FullCPTNode(X, Row(0.5));
            FullCPTNode yx = new FullCPTNode(Y, Row(0.5));
            new FullCPTNode(Z, Row(0, 1, 1, 0), xx, yx);
            BayesianNetwork xor = new BayesNet(dx, xx, yx);
            double Guess(bool a, bool z) => a == z ? 1 : 0;
            double F(params RandomVariable[] A) => VPISet(xor, D, Z, Guess, A.ToList(), none);
            double gainAlone = F(X) - F(), gainWithY = F(X, Y) - F(Y);
            AssertClose(0, gainAlone);
            AssertClose(0.5, gainWithY);
        }
    }
}
