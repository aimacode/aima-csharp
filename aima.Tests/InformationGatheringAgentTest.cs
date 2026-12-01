using System;
using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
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
     * @author Donato Meoli
     */
    public class InformationGatheringAgentTest
    {
        private static readonly DynamicAction TAKE = new DynamicAction("TakeUmbrella");
        private static readonly DynamicAction LEAVE = new DynamicAction("LeaveUmbrella");

        private static readonly RandVar RAIN = new RandVar("Rain", new BooleanDomain());
        private static readonly RandVar FORECAST = new RandVar("Forecast", new ArbitraryTokenDomain("rainy", "sunny"));
        private static readonly RandVar UMBRELLA = new RandVar("Umbrella", new ArbitraryTokenDomain(TAKE, LEAVE));

        // P(rain) = 0.3, P(rainy | rain) = 0.9, P(rainy | ~rain) = 0.2; the
        // decision node has a dummy uniform distribution
        private class UmbrellaNetwork : DecisionNetwork
        {
            public UmbrellaNetwork() : base(createNetwork(), UMBRELLA, new RandomVariable[] { RAIN }, new EliminationAsk())
            {

            }

            private static BayesianNetwork createNetwork()
            {
                FullCPTNode rain = new FullCPTNode(RAIN, new double[] { 0.3, 0.7 });
                new FullCPTNode(FORECAST, new double[] { 0.9, 0.1, 0.2, 0.8 }, rain);
                FullCPTNode umbrella = new FullCPTNode(UMBRELLA, new double[] { 0.5, 0.5 });
                return new BayesNet(rain, umbrella);
            }

            public override double getUtility(object action, Dictionary<RandomVariable, object> outcome)
            {
                bool rain = (bool)outcome.GetValueOrDefault(RAIN);
                if (action.Equals(TAKE))
                {
                    return rain ? 70 : 80;
                }
                return rain ? 0 : 100;
            }
        }

        private class ForecastPercept : Percept
        {
            public readonly AssignmentProposition observation;

            public ForecastPercept(AssignmentProposition observation)
            {
                this.observation = observation;
            }
        }

        private class UmbrellaAgent : InformationGatheringAgent
        {
            public static readonly DynamicAction REQUEST_FORECAST = new DynamicAction("RequestForecast");

            private readonly double cost;

            public UmbrellaAgent(double cost) : base(new UmbrellaNetwork(), new RandomVariable[] { FORECAST })
            {
                this.cost = cost;
            }

            protected override List<AssignmentProposition> integratePercept(List<AssignmentProposition> observedEvidence, Percept percept)
            {
                List<AssignmentProposition> evidence = new List<AssignmentProposition>(observedEvidence);
                AssignmentProposition observation = ((ForecastPercept)percept).observation;
                if (null != observation)
                {
                    evidence.Add(observation);
                }
                return evidence;
            }

            public override double getCost(RandomVariable Ej)
            {
                return cost;
            }

            protected override aima.core.agent.Action request(RandomVariable Ej)
            {
                return REQUEST_FORECAST;
            }
        }

        // the closed form of the quantities of the network
        private const double P_RAINY = 0.3 * 0.9 + 0.7 * 0.2;
        private const double P_RAIN_GIVEN_RAINY = 0.3 * 0.9 / P_RAINY;
        private const double P_RAIN_GIVEN_SUNNY = 0.3 * 0.1 / (1 - P_RAINY);

        private static double Meu(double pRain)
        {
            return Math.Max(70 * pRain + 80 * (1 - pRain), 100 * (1 - pRain));
        }

        private static void AssertClose(double expected, double actual)
        {
            Assert.InRange(actual, expected - 1e-9, expected + 1e-9);
        }

        [Fact]
        public void DecisionNetworkExpectedUtilities()
        {
            UmbrellaNetwork d = new UmbrellaNetwork();
            List<AssignmentProposition> none = new List<AssignmentProposition>();
            AssertClose(0.3 * 70 + 0.7 * 80, d.getExpectedUtility(TAKE, none));
            AssertClose(0.7 * 100, d.getExpectedUtility(LEAVE, none));
            Assert.Same(TAKE, d.getBestAction(none));
            AssertClose(Meu(0.3), d.getMaximumExpectedUtility(none));

            List<AssignmentProposition> sunny = new List<AssignmentProposition> { new AssignmentProposition(FORECAST, "sunny") };
            Assert.Same(LEAVE, d.getBestAction(sunny));
            AssertClose(Meu(P_RAIN_GIVEN_SUNNY), d.getMaximumExpectedUtility(sunny));
        }

        [Fact]
        public void ValueOfPerfectInformation()
        {
            UmbrellaNetwork d = new UmbrellaNetwork();
            List<AssignmentProposition> none = new List<AssignmentProposition>();
            double expected = P_RAINY * Meu(P_RAIN_GIVEN_RAINY) + (1 - P_RAINY) * Meu(P_RAIN_GIVEN_SUNNY) - Meu(0.3);
            AssertClose(expected, d.getVPI(FORECAST, none));
            Assert.True(expected > 0);
            // the information on a variable the utility does not depend on,
            // given the forecast, is worth nothing once it is known
            List<AssignmentProposition> sunny = new List<AssignmentProposition> { new AssignmentProposition(FORECAST, "sunny") };
            AssertClose(0.0, d.getVPI(FORECAST, sunny));
            // knowing the rain is worth at least as much as the forecast
            Assert.True(d.getVPI(RAIN, none) >= d.getVPI(FORECAST, none));
        }

        [Fact]
        public void AgentRequestsTheForecastWhenItIsWorthItsCost()
        {
            // VPI(Forecast) is about 9.1
            UmbrellaAgent agent = new UmbrellaAgent(1.0);
            Assert.Same(UmbrellaAgent.REQUEST_FORECAST, agent.execute(new ForecastPercept(null)));
            // once the forecast is known there is nothing left to request
            Assert.Same(LEAVE, agent.execute(new ForecastPercept(new AssignmentProposition(FORECAST, "sunny"))));

            agent = new UmbrellaAgent(1.0);
            agent.execute(new ForecastPercept(null));
            Assert.Same(TAKE, agent.execute(new ForecastPercept(new AssignmentProposition(FORECAST, "rainy"))));
        }

        [Fact]
        public void AgentActsAtOnceWhenTheInformationCostsTooMuch()
        {
            UmbrellaAgent agent = new UmbrellaAgent(20.0);
            Assert.Same(TAKE, agent.execute(new ForecastPercept(null)));
        }

        [Fact]
        public void AgentRequestsOnlyWhenTheInformationIsWorthStrictlyMore()
        {
            double vpi = new UmbrellaNetwork().getVPI(FORECAST, new List<AssignmentProposition>());
            // a forecast that costs exactly its value is not requested
            Assert.Same(TAKE, new UmbrellaAgent(vpi).execute(new ForecastPercept(null)));
            // a free forecast is
            Assert.Same(UmbrellaAgent.REQUEST_FORECAST, new UmbrellaAgent(0.0).execute(new ForecastPercept(null)));
        }
    }
}
