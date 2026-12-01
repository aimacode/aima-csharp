using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.probability;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class DTAgentTest
    {
        private class CloudsPercept : Percept
        {
            public readonly bool cloudy;

            public CloudsPercept(bool cloudy)
            {
                this.cloudy = cloudy;
            }
        }

        // The belief that it will rain, updated with the clouds by Bayes' rule.
        private class RainBelief : BeliefState
        {
            public double pRain = 0.1;

            public void update(aima.core.agent.Action action, Percept percept)
            {
                // P(cloudy | rain) = 0.9, P(cloudy | ~rain) = 0.2
                bool cloudy = ((CloudsPercept)percept).cloudy;
                double likelihoodRain = cloudy ? 0.9 : 0.1;
                double likelihoodDry = cloudy ? 0.2 : 0.8;
                pRain = likelihoodRain * pRain / (likelihoodRain * pRain + likelihoodDry * (1 - pRain));
            }
        }

        private class UmbrellaAgent : DTAgent
        {
            public static readonly DynamicAction TAKE = new DynamicAction("TakeUmbrella");
            public static readonly DynamicAction LEAVE = new DynamicAction("LeaveUmbrella");

            public UmbrellaAgent() : base(new RainBelief())
            {

            }

            public override List<aima.core.agent.Action> getActions()
            {
                return new List<aima.core.agent.Action> { LEAVE, TAKE };
            }

            public override List<Pair<object, double>> outcomeProbabilities(aima.core.agent.Action a, BeliefState beliefState)
            {
                double pRain = ((RainBelief)beliefState).pRain;
                string prefix = a == TAKE ? "take" : "leave";
                return new List<Pair<object, double>>
                {
                    new Pair<object, double>(prefix + ",rain", pRain),
                    new Pair<object, double>(prefix + ",dry", 1 - pRain)
                };
            }

            public override double utility(object outcome)
            {
                switch ((string)outcome)
                {
                    case "take,rain":
                        return 70;
                    case "take,dry":
                        return 80;
                    case "leave,rain":
                        return 0;
                    default:
                        return 100;
                }
            }
        }

        [Fact]
        public void DTAgentSelectsTheActionWithTheHighestExpectedUtility()
        {
            UmbrellaAgent agent = new UmbrellaAgent();
            // taking the umbrella is better when P(rain) > 2/9
            // a clear sky: P(rain) = 0.01 / (0.01 + 0.72) = 0.014, EU(leave) = 98.6 > EU(take) = 79.9
            Assert.Same(UmbrellaAgent.LEAVE, agent.execute(new CloudsPercept(false)));
            // then the clouds: P(rain) = 0.059 is still low
            Assert.Same(UmbrellaAgent.LEAVE, agent.execute(new CloudsPercept(true)));

            agent = new UmbrellaAgent();
            // P(rain | cloudy) = 0.09 / (0.09 + 0.18) = 1/3: EU(take) = 76.7 > EU(leave) = 66.7
            Assert.Same(UmbrellaAgent.TAKE, agent.execute(new CloudsPercept(true)));
            Assert.Equal(80 - 10.0 / 3, agent.expectedUtility(agent.outcomeProbabilities(UmbrellaAgent.TAKE,
                    new RainBelief { pRain = 1.0 / 3 })), 9);
        }

        private class NoBelief : BeliefState
        {
            public void update(aima.core.agent.Action action, Percept percept)
            {

            }
        }

        // an agent whose actions each have a certain outcome of the given utility
        private class CertainAgent : DTAgent
        {
            private readonly List<aima.core.agent.Action> actions;
            private readonly Dictionary<string, double> utilities;

            public CertainAgent(Dictionary<string, double> utilities) : base(new NoBelief())
            {
                this.utilities = utilities;
                actions = new List<aima.core.agent.Action>();
                foreach (string name in utilities.Keys)
                {
                    actions.Add(new DynamicAction(name));
                }
            }

            public override List<aima.core.agent.Action> getActions()
            {
                return actions;
            }

            public override List<Pair<object, double>> outcomeProbabilities(aima.core.agent.Action a, BeliefState beliefState)
            {
                return new List<Pair<object, double>> { new Pair<object, double>(((DynamicAction)a).getName(), 1.0) };
            }

            public override double utility(object outcome)
            {
                return utilities[(string)outcome];
            }
        }

        [Fact]
        public void DTAgentBreaksTiesInFavourOfTheFirstAction()
        {
            var agent = new CertainAgent(new Dictionary<string, double> { { "Left", 5 }, { "Right", 5 }, { "Stay", 1 } });
            Assert.Equal("Left", ((DynamicAction)agent.execute(new CloudsPercept(true))).getName());
        }

        [Fact]
        public void DTAgentWithASingleAction()
        {
            // the only action is chosen, however bad
            var agent = new CertainAgent(new Dictionary<string, double> { { "Stay", -10 } });
            Assert.Equal("Stay", ((DynamicAction)agent.execute(new CloudsPercept(false))).getName());
        }
    }
}
