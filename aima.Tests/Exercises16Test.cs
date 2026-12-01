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
        private static BayesianNetwork Candy(double pS, double sRound, double sRed, double aRound, double aRed)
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
            return bn;
        }

        private static double Query(BayesianNetwork bn, RandomVariable X, object value, params AssignmentProposition[] e)
        {
            return new EnumerationAsk().ask(new[] { X }, e, bn).getValue(value);
        }

        // 16-Making-Simple-Decisions/ex_6
        [Fact]
        public void Ch16Ex6SurpriseCandy()
        {
            BayesianNetwork bn = Candy(0.75, 0.7, 0.7, 0.1, 0.1);
            // as in the community answer
            AssertClose(0.55, Query(bn, WRAPPER, "red"));
            AssertClose(0.37 / 0.55, Query(bn, WRAPPER, "red", Is(SHAPE, "round")));
            double posterior = Query(bn, FLAVOR, "strawberry", Is(SHAPE, "round"), Is(WRAPPER, "red"));
            AssertClose(0.3675 / 0.37, posterior);
            Assert.Equal(0.993, Math.Round(posterior, 3));
            // the wrapped candies are worth, on average, what the unopened box is worth
            double strawRed = Query(bn, FLAVOR, "strawberry", Is(WRAPPER, "red"));
            double strawBrown = Query(bn, FLAVOR, "strawberry", Is(WRAPPER, "brown"));
            AssertClose(0.525 / 0.55, strawRed);
            AssertClose(0.5, strawBrown);
            AssertClose(0.75, 0.55 * strawRed + 0.45 * strawBrown);
        }

        // 16-Making-Simple-Decisions/ex_7
        [Fact]
        public void Ch16Ex7SurpriseCandy()
        {
            BayesianNetwork bn = Candy(0.7, 0.8, 0.8, 0.1, 0.1);
            // as in the community answer
            double red = Query(bn, WRAPPER, "red");
            AssertClose(0.59, red);
            double posterior = Query(bn, FLAVOR, "strawberry", Is(SHAPE, "round"), Is(WRAPPER, "red"));
            AssertClose(0.448 / 0.451, posterior);
            Assert.Equal(0.9933, Math.Round(posterior, 4));
            // a wrapped candy has the same expected value as the unopened box, for any s and a
            double s = 3.0, a = -1.0;
            double strawRed = Query(bn, FLAVOR, "strawberry", Is(WRAPPER, "red"));
            double strawBrown = Query(bn, FLAVOR, "strawberry", Is(WRAPPER, "brown"));
            AssertClose(0.56 / 0.59, strawRed);
            AssertClose(0.14 / 0.41, strawBrown);
            double wrapped = red * (strawRed * s + (1 - strawRed) * a) + (1 - red) * (strawBrown * s + (1 - strawBrown) * a);
            AssertClose(0.7 * s + 0.3 * a, wrapped);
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

            // the drilling decision of the community answer: oil with probability 0.4, a
            // survey positive with probability 0.9 on oil and 0.2 without
            RandVar oil = new RandVar("Oil", new BooleanDomain()), survey = new RandVar("Survey", new BooleanDomain());
            RandVar drill = new RandVar("Drill", new ArbitraryTokenDomain("drill", "pass"));
            FullCPTNode oilNode = new FullCPTNode(oil, new[] { 0.4, 0.6 });
            new FullCPTNode(survey, new[] { 0.9, 0.1, 0.2, 0.8 }, oilNode);
            FullCPTNode drillNode = new FullCPTNode(drill, new[] { 0.5, 0.5 });
            FunctionDecisionNetwork drilling = new FunctionDecisionNetwork(new BayesNet(oilNode, drillNode), drill,
                new RandomVariable[] { oil }, (action, outcome) => "drill".Equals(action) ? ((bool)outcome[oil] ? 30 : -20) : 0);
            List<AssignmentProposition> nothing = new List<AssignmentProposition>();
            // as in the community answer
            AssertClose(0, drilling.getExpectedUtility("drill", nothing), 1e-12);
            AssertClose(0, drilling.getExpectedUtility("pass", nothing), 1e-12);
            AssertClose(8.4, drilling.getVPI(survey, nothing));
            AssertClose(12, drilling.getVPI(oil, nothing));
            Assert.Equal("drill", drilling.getBestAction(new List<AssignmentProposition> { Is(survey, true) }));
            Assert.Equal("pass", drilling.getBestAction(new List<AssignmentProposition> { Is(survey, false) }));
            AssertClose(0.75, Query(drilling.getNetwork(), oil, true, Is(survey, true)));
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
            // as in the community answer
            AssertClose(1620, d.getExpectedUtility("buy", none));
            AssertClose(1300, d.getExpectedUtility("notbuy", none));
            AssertClose(0.86, Query(d.getNetwork(), PASSED, true, Is(BUY, "buy")));
            AssertClose(0.65, Query(d.getNetwork(), PASSED, true, Is(BUY, "notbuy")));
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
            // as in the community answer
            AssertClose(0.665, pPass);
            Assert.Equal((0.8421, 0.4179), (Math.Round(goodGivenPass, 4), Math.Round(goodGivenFail, 4)));
            List<AssignmentProposition> passed = new List<AssignmentProposition> { Is(PASS, true) };
            List<AssignmentProposition> failed = new List<AssignmentProposition> { Is(PASS, false) };
            AssertClose(259 / 0.665, d.getExpectedUtility("buy", passed));
            AssertClose(31 / 0.335, d.getExpectedUtility("buy", failed));
            Assert.Equal((389.47, 92.54), (Math.Round(259 / 0.665, 2), Math.Round(31 / 0.335, 2)));
            Assert.Equal("buy", d.getBestAction(passed));
            Assert.Equal("buy", d.getBestAction(failed));
            AssertClose(0, d.getVPI(PASS, none));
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

        private static readonly string[] ANSWER_SITES = { "S1", "S2", "S3" };

        // the airport model of the community answers of exercises 16.18 and 16.19: the
        // action-utility table U(site, traffic, litigation, construction), with the
        // Deaths node summed out, and the joint of the three chance nodes as worlds
        // (traffic, litigation, construction) with their probabilities
        private static (Func<string, int, bool, bool, double>, List<((int, bool, bool), double)>) AirportAnswer(
            Dictionary<int, double> traffic = null, double pLitigation = 0.3, double pConstruction = 0.2,
            double noiseWeight = 10, double noiseScale = 1.0, Dictionary<(string, int), double> pDeaths = null)
        {
            traffic = traffic ?? new Dictionary<int, double> { [100] = 0.3, [200] = 0.5, [300] = 0.2 };
            var baseCost = new Dictionary<string, double> { ["S1"] = 1800, ["S2"] = 2300, ["S3"] = 2600 };
            var litigation = new Dictionary<string, double> { ["S1"] = 600, ["S2"] = 300, ["S3"] = 100 };
            var construction = new Dictionary<string, double> { ["S1"] = 200, ["S2"] = 300, ["S3"] = 1000 };
            var r = new Dictionary<string, double> { ["S1"] = 0.04, ["S2"] = 0.05, ["S3"] = 0.06 };
            var n = new Dictionary<string, double> { ["S1"] = 30, ["S2"] = 8, ["S3"] = 1 };
            pDeaths = pDeaths ?? new Dictionary<(string, int), double>();
            Dictionary<(string, int), double> deathsTable = pDeaths;
            Func<string, int, bool, bool, double> utility = (site, t, lit, con) =>
            {
                double deaths = 150 * (deathsTable.TryGetValue((site, t), out double pd) ? pd : r[site] * t / 100);
                double noise = noiseScale * n[site] * t / 100;
                return -(baseCost[site] + litigation[site] * (lit ? 1 : 0) + construction[site] * (con ? 1 : 0) + 10 * deaths
                    + noiseWeight * noise);
            };
            var worlds = new List<((int, bool, bool), double)>();
            foreach (var entry in traffic)
            {
                foreach (bool lit in new[] { true, false })
                {
                    foreach (bool con in new[] { true, false })
                    {
                        worlds.Add(((entry.Key, lit, con),
                            entry.Value * (lit ? pLitigation : 1 - pLitigation) * (con ? pConstruction : 1 - pConstruction)));
                    }
                }
            }
            return (utility, worlds);
        }

        private static double AnswerEU(Func<string, int, bool, bool, double> utility, List<((int, bool, bool), double)> worlds,
            string site, Func<(int, bool, bool), bool> given = null)
        {
            var weighted = worlds.Where(w => given == null || given(w.Item1)).ToList();
            return weighted.Sum(w => w.Item2 * utility(site, w.Item1.Item1, w.Item1.Item2, w.Item1.Item3)) / weighted.Sum(w => w.Item2);
        }

        private static double AnswerMEU(Func<string, int, bool, bool, double> utility, List<((int, bool, bool), double)> worlds,
            Func<(int, bool, bool), bool> given = null)
        {
            return ANSWER_SITES.Max(s => AnswerEU(utility, worlds, s, given));
        }

        // the value of perfect information of the chance node at the index (0 traffic,
        // 1 litigation, 2 construction)
        private static double AnswerVPI(Func<string, int, bool, bool, double> utility, List<((int, bool, bool), double)> worlds,
            int index)
        {
            Func<(int, bool, bool), object> component = w => index == 0 ? w.Item1 : index == 1 ? (object)w.Item2 : w.Item3;
            double value = 0;
            foreach (object x in worlds.Select(w => component(w.Item1)).Distinct())
            {
                double px = worlds.Where(w => component(w.Item1).Equals(x)).Sum(w => w.Item2);
                value += px * AnswerMEU(utility, worlds, w => component(w).Equals(x));
            }
            return value - AnswerMEU(utility, worlds);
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
            // as in the community answer
            var cases = new (Func<(Func<string, int, bool, bool, double>, List<((int, bool, bool), double)>)>, double[], double[])[]
            {
                (() => AirportAnswer(), new[] { -2704, -2744.5, -3020 }, new[] { 37, 50.85, 0 }),
                (() => AirportAnswer(noiseScale: 0.5), new[] { -2419, -2668.5, -3010.5 }, new double[] { 0, 0, 0 }),
                (() => AirportAnswer(noiseWeight: 30), new[] { -3844, -3048.5, -3058 }, new[] { 46, 39.15, 104.4 })
            };
            foreach (var (model, eus, vpis) in cases)
            {
                var (utility, worlds) = model();
                for (int s = 0; s < 3; s++)
                {
                    AssertClose(eus[s], AnswerEU(utility, worlds, ANSWER_SITES[s]));
                    AssertClose(vpis[s], AnswerVPI(utility, worlds, s));
                }
            }
            var (answerU, ws) = AirportAnswer();
            AssertClose(-3680, answerU("S1", 300, true, true));
            AssertClose(-3100, AnswerEU(answerU, ws, "S1", w => w.Item1 == 300));
            AssertClose(-2915, AnswerEU(answerU, ws, "S2", w => w.Item1 == 300));
            // the traffic coefficients a = 15 r + 0.1 n of the table
            double[] coefficients = { 3.6, 1.55, 1.0 };
            for (int s = 0; s < 3; s++)
            {
                AssertClose(-100 * coefficients[s], answerU(ANSWER_SITES[s], 200, false, false) - answerU(ANSWER_SITES[s], 100, false, false));
            }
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

            // as in the community answer: the derivatives of MEU = EU(S1) with respect to
            // the entries of the CPTs
            var (utility, worlds) = AirportAnswer();
            double meu = AnswerMEU(utility, worlds), h = 1e-6;
            Func<(Func<string, int, bool, bool, double>, List<((int, bool, bool), double)>), double> slope = model =>
                (AnswerMEU(model.Item1, model.Item2) - meu) / h;
            AssertClose(-2704, meu);
            AssertClose(-600, slope(AirportAnswer(pLitigation: 0.3 + h)), 600e-5);
            AssertClose(-200, slope(AirportAnswer(pConstruction: 0.2 + h)), 200e-5);
            AssertClose(-720, slope(AirportAnswer(new Dictionary<int, double> { [100] = 0.3 - h, [200] = 0.5, [300] = 0.2 + h })), 720e-5);
            AssertClose(-360, slope(AirportAnswer(new Dictionary<int, double> { [100] = 0.3 - h, [200] = 0.5 + h, [300] = 0.2 })), 360e-5);
            AssertClose(-360, slope(AirportAnswer(new Dictionary<int, double> { [100] = 0.3, [200] = 0.5 - h, [300] = 0.2 + h })), 360e-5);
            foreach (var (t, d) in new[] { (100, -450.0), (200, -750.0), (300, -300.0) })
            {
                AssertClose(d, slope(AirportAnswer(pDeaths: new Dictionary<(string, int), double> { [("S1", t)] = 0.04 * t / 100 + h })),
                    Math.Abs(d) * 1e-5);
                AssertClose(0, slope(AirportAnswer(pDeaths: new Dictionary<(string, int), double> { [("S2", t)] = 0.05 * t / 100 + h })),
                    1e-6);
            }
            Func<(Func<string, int, bool, bool, double>, List<((int, bool, bool), double)>), string> bestSite = model =>
                ANSWER_SITES.OrderByDescending(s => AnswerEU(model.Item1, model.Item2, s)).First();
            // how far each entry must move before S2 becomes the best site
            Assert.Equal("S1", bestSite(AirportAnswer(pLitigation: 0.434)));
            Assert.Equal("S2", bestSite(AirportAnswer(pLitigation: 0.436)));
            Assert.Equal("S1", bestSite(AirportAnswer(pDeaths: new Dictionary<(string, int), double> { [("S1", 200)] = 0.134 })));
            Assert.Equal("S2", bestSite(AirportAnswer(pDeaths: new Dictionary<(string, int), double> { [("S1", 200)] = 0.135 })));
            Assert.Equal("S1", bestSite(AirportAnswer(new Dictionary<int, double> { [100] = 0.202, [200] = 0.5, [300] = 0.298 })));
            Assert.Equal("S2", bestSite(AirportAnswer(new Dictionary<int, double> { [100] = 0.2, [200] = 0.5, [300] = 0.3 })));
            Assert.All(new[] { 0.0, 0.5, 1.0 }, pc => Assert.Equal("S1", bestSite(AirportAnswer(pConstruction: pc))));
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
            // as in the community answer
            Func<AssignmentProposition[], double> meuXor = e => new[] { true, false }.Max(a =>
            {
                double pz = PTrue(xor, Z, e.Concat(new[] { Is(D, a) }));
                return a ? pz : 1 - pz;
            });
            AssertClose(0.5, meuXor(new AssignmentProposition[0]));
            AssertClose(0.5, meuXor(new[] { Is(X, true) }));
            AssertClose(0, F(X), 1e-12);
            AssertClose(0, F(Y), 1e-12);
            AssertClose(0.5, F(X, Y));
        }

        // the standard normal cumulative distribution, by the erf approximation 7.1.26 of
        // Abramowitz and Stegun (absolute error below 1.5e-7)
        private static double NormalCdf(double x)
        {
            double z = Math.Abs(x) / Math.Sqrt(2), t = 1 / (1 + 0.3275911 * z);
            double erf = 1 - t * (0.254829592 + t * (-0.284496736 + t * (1.421413741 + t * (-1.453152027 + t * 1.061405429))))
                * Math.Exp(-z * z);
            return x >= 0 ? (1 + erf) / 2 : (1 - erf) / 2;
        }

        // the expected maximum of k independent standard normal variables, by Simpson's
        // rule on [-12, 12]
        private static double ExpectedMaxNormal(int k)
        {
            const int intervals = 24000;
            double a = -12, h = 24.0 / intervals, sum = 0;
            for (int i = 0; i <= intervals; i++)
            {
                double x = a + i * h;
                double f = x * k * Math.Exp(-x * x / 2) / Math.Sqrt(2 * Math.PI) * Math.Pow(NormalCdf(x), k - 1);
                sum += (i == 0 || i == intervals ? 1 : i % 2 == 1 ? 4 : 2) * f;
            }
            return sum * h / 3;
        }

        // a root of a continuous function that changes sign on [lo, hi], by bisection
        private static double Bisect(Func<double, double> f, double lo, double hi)
        {
            bool lowNegative = f(lo) < 0;
            for (int i = 0; i < 200; i++)
            {
                double mid = (lo + hi) / 2;
                if ((f(mid) < 0) == lowNegative)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            return (lo + hi) / 2;
        }

        // 16-Making-Simple-Decisions/ex_1
        [Fact]
        public void Ch16Ex1CalibrationOfTwentyQuartileIntervals()
        {
            double p = Enumerable.Range(0, 6).Sum(k => Binomial(20, k)) / Math.Pow(2, 20);
            Assert.Equal(0.02, Math.Round(p, 2)); // at most 5 of 20 hit, as in the community answer
            Assert.Equal(2.2, Math.Round(Math.Sqrt(20 * 0.5 * 0.5), 1)); // as in the community answer
        }

        private static double Binomial(int n, int k)
        {
            double r = 1;
            for (int i = 1; i <= k; i++)
            {
                r = r * (n - k + i) / i;
            }
            return r;
        }

        // 16-Making-Simple-Decisions/ex_2
        [Fact]
        public void Ch16Ex2ExpectedMaximumOfFourAndTenNormals()
        {
            double e4 = ExpectedMaxNormal(4), e10 = ExpectedMaxNormal(10);
            Assert.Equal((1.03, 1.54), (Math.Round(e4, 2), Math.Round(e10, 2))); // as in the community answer
            Assert.Equal(0.51, Math.Round(e10 - e4, 2)); // as in the community answer
        }

        // 16-Making-Simple-Decisions/ex_3
        [Fact]
        public void Ch16Ex3ExpectedMaximumOfFiveAndElevenNormals()
        {
            double e5 = ExpectedMaxNormal(5), e11 = ExpectedMaxNormal(11);
            Assert.Equal((1.16, 1.59), (Math.Round(e5, 2), Math.Round(e11, 2))); // as in the community answer
            Assert.Equal(0.42, Math.Round(e11 - e5, 2)); // as in the community answer
        }

        // 16-Making-Simple-Decisions/ex_4
        [Fact]
        public void Ch16Ex4TheStPetersburgGameWithALogarithmicUtility()
        {
            double a = 3.0, b = 1.0;
            double eu = Enumerable.Range(1, 199).Sum(n => Math.Pow(2, -n) * (a * n + b));
            AssertClose(2 * a + b, eu); // as in the community answer
            AssertClose(a * Math.Log(4, 2) + b, eu); // as in the community answer
            // the most one with k coins pays to play
            Func<double, double> maxPrice = k => Bisect(c => Enumerable.Range(1, 199)
                .Sum(n => Math.Pow(2, -n) * Math.Log(k - c + Math.Pow(2, n), 2)) - Math.Log(k, 2), 0, k + 1.999);
            var table = new Dictionary<double, double>
            {
                [1] = 2.82, [10] = 4.97, [100] = 7.79, [1000] = 10.95, [10000] = 14.24, [1e6] = 20.87, [1e9] = 30.84
            };
            foreach (var entry in table)
            {
                Assert.Equal(entry.Value, Math.Round(maxPrice(entry.Key), 2)); // as in the community answer
            }
        }

        // 16-Making-Simple-Decisions/ex_10
        [Fact]
        public void Ch16Ex10TheLotteryTicket()
        {
            AssertClose(-0.3, 10.0 / 50 + 1000000.0 / 2000000 - 1); // as in the community answer
            // EU(buy) = (1/50) 10 U1 + U_M / 2e6 > U1 <=> U_M > 1.6e6 U1 (with U1 = U(S_k+1) = 1)
            Func<double, double> euBuy = uMillion => 10.0 / 50 + uMillion / 2000000;
            AssertClose(1, euBuy(1600000)); // as in the community answer
            Assert.True(euBuy(1600001) > 1 && 1 > euBuy(1000000));
        }

        // 16-Making-Simple-Decisions/ex_11
        [Fact]
        public void Ch16Ex11AnExponentialUtilityThroughACertaintyEquivalent()
        {
            const double M2 = 10000;
            Func<double, double, double> U = (x, R) => (1 - Math.Exp(-x / R)) / (1 - Math.Exp(-M2 / R));
            // certainty equivalent 3000 for [0.5, 10000; 0.5, 0]
            double R = Bisect(r => U(3000, r) - 0.5, 100, 1e6);
            Assert.Equal(5550, Math.Round(R / 10) * 10); // as in the community answer
            var table = new Dictionary<double, double> { [500] = 0.10, [1000] = 0.20, [2000] = 0.36, [3000] = 0.50, [5000] = 0.71, [7500] = 0.89 };
            foreach (var entry in table)
            {
                Assert.Equal(entry.Value, Math.Round(U(entry.Key, R), 2)); // as in the community answer
            }
        }

        // U(sure), EU([p, prize; 1 - p, 0]) and the certainty equivalent for U(x) = -exp(-x/R)
        private static (double, double, double) ExponentialUtilityLottery(double R, double sure, double p, double prize)
        {
            Func<double, double> U = x => -Math.Exp(-x / R);
            double eu = p * U(prize) + (1 - p) * U(0);
            return (U(sure), eu, -R * Math.Log(-eu));
        }

        // the R at which 100 for sure is worth [0.5, 500; 0.5, 0] with U(x) = -exp(-x/R)
        private static double IndifferenceR()
        {
            Func<double, double, double> U = (x, R) => -Math.Exp(-x / R);
            return Bisect(R => U(100, R) - 0.5 * U(500, R) - 0.5 * U(0, R), 10, 10000);
        }

        // 16-Making-Simple-Decisions/ex_14
        [Fact]
        public void Ch16Ex14AnExponentialUtilityWithR500()
        {
            var (sure, lottery, ce) = ExponentialUtilityLottery(500, 500, 0.6, 5000);
            Assert.Equal((-0.3679, -0.4000), (Math.Round(sure, 4), Math.Round(lottery, 4))); // as in the community answer
            Assert.True(sure > lottery);
            Assert.Equal(458, Math.Round(ce)); // as in the community answer
            double R = IndifferenceR();
            Assert.Equal((152.38, 0.5188), (Math.Round(R, 2), Math.Round(Math.Exp(-100 / R), 4))); // as in the community answer
        }

        // 16-Making-Simple-Decisions/ex_15
        [Fact]
        public void Ch16Ex15AnExponentialUtilityWithR400()
        {
            var (sure, lottery, ce) = ExponentialUtilityLottery(400, 400, 0.6, 5000);
            Assert.Equal((-0.3679, -0.4000), (Math.Round(sure, 4), Math.Round(lottery, 4))); // as in the community answer
            Assert.True(sure > lottery);
            Assert.Equal(367, Math.Round(ce)); // as in the community answer
            Assert.Equal(152, Math.Round(IndifferenceR())); // as in the community answer
        }

        // 16-Making-Simple-Decisions/ex_16
        [Fact]
        public void Ch16Ex16RiskAttitudeBetweenTwoGames()
        {
            var game1 = new[] { (0.5, 100.0), (0.5, 0.0) };
            var game2 = new[] { (0.25, 100.0), (0.5, 50.0), (0.25, 0.0) };
            Func<(double, double)[], double> mean = g => g.Sum(o => o.Item1 * o.Item2);
            Func<(double, double)[], double> variance = g => g.Sum(o => o.Item1 * Math.Pow(o.Item2 - mean(g), 2));
            Assert.Equal((50.0, 50.0), (mean(game1), mean(game2))); // as in the community answer
            Assert.Equal((2500.0, 1250.0), (variance(game1), variance(game2))); // as in the community answer
            Func<(double, double)[], Func<double, double>, double> eu = (g, U) => g.Sum(o => o.Item1 * U(o.Item2));
            // risk averse: game 2 preferred
            foreach (Func<double, double> U in new Func<double, double>[] { Math.Sqrt, x => Math.Log(1 + x) })
            {
                Assert.True(eu(game2, U) > eu(game1, U));
            }
            // risk seeking: game 1 preferred
            Assert.True(eu(game2, x => x * x) < eu(game1, x => x * x));
        }

        // 16-Making-Simple-Decisions/ex_17
        [Fact]
        public void Ch16Ex17PreferencesWithoutMutualPreferentialIndependence()
        {
            var g = new Dictionary<(int, int), int> { [(0, 0)] = 0, [(0, 1)] = 1, [(1, 1)] = 2, [(1, 0)] = 3 };
            Func<int[], int> V = x => 4 * x[0] + g[(x[1], x[2])];
            List<int[]> outcomes = Enumerable.Range(0, 8).Select(i => new[] { i >> 2, (i >> 1) & 1, i & 1 }).ToList();
            Assert.Equal(new[] { "000", "001", "011", "010", "100", "101", "111", "110" },
                outcomes.OrderBy(V).Select(x => string.Concat(x))); // as in the community answer
            // the order of the outcomes differing only on the pair is the same for every
            // value of the third attribute
            Func<int, int, bool> preferentiallyIndependent = (i, j) =>
            {
                int k = 3 - i - j;
                Func<int, string> order = z => string.Join(" ", new[] { (0, 0), (0, 1), (1, 0), (1, 1) }.OrderBy(ab =>
                {
                    int[] x = new int[3];
                    x[i] = ab.Item1;
                    x[j] = ab.Item2;
                    x[k] = z;
                    return V(x);
                }));
                return order(0) == order(1);
            };
            Assert.True(preferentiallyIndependent(0, 1)); // as in the community answer
            Assert.True(preferentiallyIndependent(1, 2)); // as in the community answer
            Assert.False(preferentiallyIndependent(0, 2)); // as in the community answer
        }
    }
}
