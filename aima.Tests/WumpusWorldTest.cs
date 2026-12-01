using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.environment.wumpusworld;
using aima.core.logic.propositional.inference;
using aima.core.search.framework.problem;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class WumpusWorldTest
    {
        private static EntailmentChecker newChecker(bool optimized)
        {
            return optimized ? new OptimizedDPLL() : new DPLL();
        }

        private static LinkedHashSet<Room> rooms(params int[] xys)
        {
            LinkedHashSet<Room> result = new LinkedHashSet<Room>();
            for (int i = 0; i < xys.Length; i += 2)
            {
                result.Add(new Room(xys[i], xys[i + 1]));
            }
            return result;
        }

        private static LinkedHashSet<Room> allRooms(int caveDimensions)
        {
            LinkedHashSet<Room> allRooms = new LinkedHashSet<Room>();
            for (int x = 1; x <= caveDimensions; x++)
            {
                for (int y = 1; y <= caveDimensions; y++)
                {
                    allRooms.Add(new Room(x, y));
                }
            }
            return allRooms;
        }

        private static void assertSameRooms(ISet<Room> expected, ISet<Room> actual)
        {
            Assert.True(expected.SetEquals(actual), "expected " + string.Join(" ", expected) + " but got "
                    + string.Join(" ", actual));
        }

        private static AgentPercept percept(bool stench = false, bool breeze = false, bool glitter = false,
                bool bump = false, bool scream = false)
        {
            return new AgentPercept(stench, breeze, glitter, bump, scream);
        }

        private static void step(WumpusKnowledgeBase kb, AgentPercept percept, int t)
        {
            kb.tellTemporalPhysicsSentences(t);
            kb.makePerceptSentence(percept, t);
        }

        private static WumpusKnowledgeBase kb2x2FacingEast(bool optimized)
        {
            return new WumpusKnowledgeBase(2, 2, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST),
                    newChecker(optimized));
        }

        // The functions of the route problems

        [Fact]
        public void ActionsAndResultsOfTheRouteProblems()
        {
            WumpusCave completeCave = new WumpusCave(4, 4);
            ActionsFunction actionsFn = WumpusFunctions.createActionsFunction(completeCave);
            ResultFunction resultFn = WumpusFunctions.createResultFunction(completeCave);

            AgentPosition pos11n = new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH);
            HashSet<aima.core.agent.Action> actions = actionsFn.actions(pos11n);
            Assert.Equal(3, actions.Count);
            Assert.Contains(WumpusAction.FORWARD, actions);
            Assert.Contains(WumpusAction.TURN_LEFT, actions);
            Assert.Contains(WumpusAction.TURN_RIGHT, actions);
            Assert.Equal("[1,2]->FacingNorth", resultFn.result(pos11n, WumpusAction.FORWARD).ToString());
            Assert.Equal("[1,1]->FacingWest", resultFn.result(pos11n, WumpusAction.TURN_LEFT).ToString());
            Assert.Equal("[1,1]->FacingEast", resultFn.result(pos11n, WumpusAction.TURN_RIGHT).ToString());

            // In front of a wall the forward action is not possible
            Assert.DoesNotContain(WumpusAction.FORWARD,
                actionsFn.actions(new AgentPosition(3, 1, AgentPosition.Orientation.FACING_SOUTH)));
            Assert.DoesNotContain(WumpusAction.FORWARD,
                actionsFn.actions(new AgentPosition(4, 1, AgentPosition.Orientation.FACING_EAST)));
        }

        [Fact]
        public void CaveConfiguration()
        {
            WumpusCave cave = new WumpusCave(2, 2, "W . S G ");
            Assert.Equal(new Room(1, 2), cave.getWumpus());
            Assert.Equal(new Room(2, 1), cave.getGold());
            Assert.Equal(new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH), cave.getStart());
            Assert.Equal("W . \nS G \n", cave.ToString());
        }

        // The wumpus knowledge base

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AskCurrentPosition(bool optimized)
        {
            // NOTE: in the 2x2 cave there are no pits and the wumpus is in [2,2],
            // which keeps the KB consistent.
            WumpusKnowledgeBase kb = kb2x2FacingEast(optimized);
            int t = 0;
            step(kb, percept(), t);
            Assert.Equal(new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST), kb.askCurrentPosition(t));
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++;
            step(kb, percept(stench: true), t);
            Assert.Equal(new AgentPosition(2, 1, AgentPosition.Orientation.FACING_EAST), kb.askCurrentPosition(t));
            kb.makeActionSentence(WumpusAction.TURN_LEFT, t);
            t++;
            step(kb, percept(stench: true), t);
            Assert.Equal(new AgentPosition(2, 1, AgentPosition.Orientation.FACING_NORTH), kb.askCurrentPosition(t));
            kb.makeActionSentence(WumpusAction.TURN_LEFT, t);
            t++;
            step(kb, percept(stench: true), t);
            Assert.Equal(new AgentPosition(2, 1, AgentPosition.Orientation.FACING_WEST), kb.askCurrentPosition(t));
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++;
            step(kb, percept(), t);
            Assert.Equal(new AgentPosition(1, 1, AgentPosition.Orientation.FACING_WEST), kb.askCurrentPosition(t));
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++;
            step(kb, percept(bump: true), t);
            Assert.Equal(new AgentPosition(1, 1, AgentPosition.Orientation.FACING_WEST), kb.askCurrentPosition(t));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AskSafeRooms(bool optimized)
        {
            WumpusKnowledgeBase kb = kb2x2FacingEast(optimized);
            step(kb, percept(), 0);
            assertSameRooms(rooms(1, 1, 1, 2, 2, 1), kb.askSafeRooms(0));

            kb = kb2x2FacingEast(optimized);
            step(kb, percept(stench: true), 0);
            assertSameRooms(rooms(1, 1), kb.askSafeRooms(0));

            kb = kb2x2FacingEast(optimized);
            step(kb, percept(breeze: true), 0);
            assertSameRooms(rooms(1, 1), kb.askSafeRooms(0));

            kb = kb2x2FacingEast(optimized);
            step(kb, percept(stench: true, breeze: true), 0);
            assertSameRooms(rooms(1, 1), kb.askSafeRooms(0));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AskGlitter(bool optimized)
        {
            WumpusKnowledgeBase kb = kb2x2FacingEast(optimized);
            step(kb, percept(), 0);
            Assert.False(kb.askGlitter(0));
            step(kb, percept(), 1);
            Assert.False(kb.askGlitter(1));
            step(kb, percept(glitter: true), 2);
            Assert.True(kb.askGlitter(2));
            step(kb, percept(), 3);
            Assert.False(kb.askGlitter(3));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AskUnvisitedRooms(bool optimized)
        {
            WumpusKnowledgeBase kb = kb2x2FacingEast(optimized);
            int t = 0;
            step(kb, percept(), t);
            assertSameRooms(rooms(1, 2, 2, 1, 2, 2), kb.askUnvisitedRooms(t));
            kb.makeActionSentence(WumpusAction.FORWARD, t); // Move agent to [2,1]
            t++;
            step(kb, percept(stench: true), t); // NOTE: Wumpus in [2,2] so have stench
            assertSameRooms(rooms(1, 2, 2, 2), kb.askUnvisitedRooms(t));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AskPossibleWumpusAndNotUnsafeRooms(bool optimized)
        {
            WumpusKnowledgeBase kb = new WumpusKnowledgeBase(2, 2, newChecker(optimized));
            step(kb, percept(), 0);
            assertSameRooms(rooms(2, 2), kb.askPossibleWumpusRooms(0));
            assertSameRooms(rooms(1, 1, 1, 2, 2, 1), kb.askNotUnsafeRooms(0));

            kb = new WumpusKnowledgeBase(2, 2, newChecker(optimized));
            step(kb, percept(stench: true), 0);
            assertSameRooms(rooms(1, 2, 2, 1), kb.askPossibleWumpusRooms(0));
            assertSameRooms(rooms(1, 1, 1, 2, 2, 1, 2, 2), kb.askNotUnsafeRooms(0));

            kb = new WumpusKnowledgeBase(3, 3, newChecker(optimized));
            step(kb, percept(), 0);
            assertSameRooms(rooms(1, 3, 2, 2, 2, 3, 3, 1, 3, 2, 3, 3), kb.askPossibleWumpusRooms(0));
        }

        [Fact]
        public void ExampleOfSection7_2()
        {
            // a 3x3 cave covers all the rooms of the example, and makes the
            // inference faster
            WumpusKnowledgeBase kb = new WumpusKnowledgeBase(3, 3,
                    new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST), new OptimizedDPLL());
            int t = 0;
            step(kb, percept(), t);
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++; // 1
            step(kb, percept(breeze: true), t);
            kb.makeActionSentence(WumpusAction.TURN_RIGHT, t);
            t++; // 2
            step(kb, percept(breeze: true), t);
            kb.makeActionSentence(WumpusAction.TURN_RIGHT, t);
            t++; // 3
            step(kb, percept(breeze: true), t);
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++; // 4
            step(kb, percept(), t);
            kb.makeActionSentence(WumpusAction.TURN_RIGHT, t);
            t++; // 5
            step(kb, percept(), t);
            kb.makeActionSentence(WumpusAction.FORWARD, t);
            t++; // 6
            step(kb, percept(stench: true), t);
            Assert.True(kb.ask(kb.newSymbol(WumpusKnowledgeBase.LOCATION, t, 1, 2)));
            Assert.True(kb.ask(kb.newSymbol(WumpusKnowledgeBase.WUMPUS, 1, 3)));
            Assert.True(kb.ask(kb.newSymbol(WumpusKnowledgeBase.PIT, 3, 1)));
            Assert.True(kb.ask(kb.newSymbol(WumpusKnowledgeBase.OK_TO_MOVE_INTO, t, 2, 2)));
        }

        // HYBRID-WUMPUS-AGENT (Figure 7.20)

        [Fact]
        public void PlanRoute()
        {
            HybridWumpusAgent hwa = new HybridWumpusAgent(4, 4, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST));
            // Should be an empty plan as we are already at the goal.
            Assert.Empty(hwa.planRouteToRooms(rooms(1, 1), allRooms(4)));

            hwa = new HybridWumpusAgent(4, 4, new AgentPosition(2, 1, AgentPosition.Orientation.FACING_EAST));
            Assert.Equal(new[] { WumpusAction.TURN_LEFT, WumpusAction.TURN_LEFT, WumpusAction.FORWARD },
                    hwa.planRouteToRooms(rooms(1, 1), allRooms(4)));

            hwa = new HybridWumpusAgent(4, 4, new AgentPosition(3, 1, AgentPosition.Orientation.FACING_EAST));
            LinkedHashSet<Room> allowed = allRooms(4);
            allowed.Remove(new Room(2, 1));
            allowed.Remove(new Room(2, 2));
            Assert.Equal(new[]
                    {
                        WumpusAction.TURN_LEFT, WumpusAction.FORWARD, WumpusAction.FORWARD,
                        WumpusAction.TURN_LEFT, WumpusAction.FORWARD, WumpusAction.FORWARD,
                        WumpusAction.TURN_LEFT, WumpusAction.FORWARD, WumpusAction.FORWARD
                    },
                    hwa.planRouteToRooms(rooms(1, 1), allowed));
        }

        [Fact]
        public void PlanShot()
        {
            HybridWumpusAgent hwa = new HybridWumpusAgent(4, 4, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST));
            // Should be just shoot as we are facing the Wumpus
            Assert.Equal(new[] { WumpusAction.SHOOT }, hwa.planShot(rooms(3, 1), allRooms(4)));
            Assert.Equal(new[] { WumpusAction.TURN_LEFT, WumpusAction.SHOOT }, hwa.planShot(rooms(1, 2), allRooms(4)));
            Assert.Equal(new[] { WumpusAction.FORWARD, WumpusAction.TURN_LEFT, WumpusAction.SHOOT },
                    hwa.planShot(rooms(2, 2), allRooms(4)));
        }

        [Fact]
        public void GrabAndClimb()
        {
            HybridWumpusAgent hwa = new HybridWumpusAgent(2, 2, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH));
            // The gold is in the first square
            Assert.Equal(WumpusAction.GRAB, hwa.execute(percept(stench: true, breeze: true, glitter: true)));
            Assert.Equal(WumpusAction.CLIMB, hwa.execute(percept(stench: true, breeze: true, glitter: true)));
        }

        private class ActionTracker : EnvironmentView
        {
            public readonly List<string> actions = new List<string>();

            public void notify(string msg)
            {

            }

            public void agentAdded(Agent agent, EnvironmentState resultingState)
            {

            }

            public void agentActed(Agent agent, aima.core.agent.Action action, EnvironmentState resultingState)
            {
                actions.Add(action.ToString());
            }
        }

        [Fact]
        public void SimulationOfA2x2Cave()
        {
            WumpusCave cave = new WumpusCave(2, 2, ""
                    + "W . "
                    + "S G ");
            WumpusEnvironment env = new WumpusEnvironment(cave);
            ActionTracker view = new ActionTracker();
            env.addEnvironmentView(view);
            HybridWumpusAgent agent = new HybridWumpusAgent(cave.getCaveXDimension(), cave.getCaveYDimension(), cave.getStart());
            env.addAgent(agent);
            env.stepUntilDone();
            Assert.Equal("SHOOT, FORWARD, TURN_RIGHT, FORWARD, TURN_RIGHT, FORWARD, GRAB, TURN_RIGHT, FORWARD, CLIMB",
                    string.Join(", ", view.actions));
            Assert.True(env.isGoalGrabbed());
            Assert.False(env.isWumpusAlive());
        }
            [Fact]
        public void ProbabilisticWumpusAgentDanger()
        {
            // breezes in [1,2] and [2,1]: the pit probabilities of Section 13.6, 0.31 and 0.86
            ProbabilisticWumpusAgent agent = new ProbabilisticWumpusAgent(4);
            agent.observe(new Room(1, 1), false, false);
            Assert.True(agent.isSafe(new Room(1, 2)));
            Assert.True(agent.isSafe(new Room(2, 1)));
            Assert.False(agent.isSafe(new Room(2, 2)));
            agent.observe(new Room(1, 2), true, false);
            agent.observe(new Room(2, 1), true, false);
            Dictionary<Room, double> danger = agent.danger();
            Assert.Equal(0.31, danger[new Room(1, 3)], 2);
            Assert.Equal(0.86, danger[new Room(2, 2)], 2);
            Assert.Equal(new Room(3, 1), agent.chooseRisk(new List<Room> { new Room(2, 2), new Room(3, 1) }));
            Assert.False(agent.isUnsafe(new Room(2, 2)));
            // no breeze in [1,3] leaves [2,2] as the only pit next to [1,2]
            agent.observe(new Room(1, 3), false, false);
            Assert.True(agent.isUnsafe(new Room(2, 2)));
            Assert.Equal(1.0, agent.danger()[new Room(2, 2)], 12);
        }

        [Fact]
        public void ProbabilisticWumpusAgentGrabsTheGoldAndClimbsOut()
        {
            // the gold next to the start, nothing dangerous nearby
            WumpusCave cave = new WumpusCave(4, 4, ". . . W " + ". . . . " + "G . . P " + "S . . . ");
            WumpusEnvironment env = new WumpusEnvironment(cave);
            ProbabilisticWumpusAgent agent = new ProbabilisticWumpusAgent(4);
            env.addAgent(agent);
            for (int t = 0; t < 50 && !env.isDone(); t++)
            {
                env.step();
            }
            Assert.True(env.isDone());
            Assert.True(env.isGoalGrabbed());
            Assert.Equal(new Room(1, 1), env.getAgentPosition(agent).getRoom());
            Assert.Empty(agent.getRisks());
        }
    

        [Fact]
        public void RandomCaveKeepsTheStartFreeAndEverythingInsideTheCave()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                WumpusCave cave = WumpusCave.random(4, 0.2, new System.Random(seed));
                Assert.False(cave.isPit(new Room(1, 1)));
                Assert.False(cave.isPit(cave.getGold()));
                foreach (Room r in new[] { cave.getWumpus(), cave.getGold() })
                {
                    Assert.NotEqual(new Room(1, 1), r);
                    Assert.InRange(r.getX(), 1, 4);
                    Assert.InRange(r.getY(), 1, 4);
                }
                Assert.All(cave.getAllRooms().Where(cave.isPit), r => Assert.InRange(r.getX(), 1, 4));
            }
        }

        [Fact]
        public void WumpusEntailedLiteralsAgreeWithModelChecking()
        {
            // every world of a 3 x 3 cave: a set of pits and a wumpus square
            const int n = 3;
            var squares = new List<(int, int)>();
            for (int x = 1; x <= n; x++)
            {
                for (int y = 1; y <= n; y++)
                {
                    squares.Add((x, y));
                }
            }
            var random = new System.Random(7);
            for (int trial = 0; trial < 5; trial++)
            {
                var pits = new HashSet<(int, int)>(squares.Skip(1).Where(s => random.NextDouble() < 0.3));
                (int, int) wumpus = squares[1 + random.Next(squares.Count - 1)];
                var literals = new Dictionary<(char, int, int), bool> { [('P', 1, 1)] = false, [('W', 1, 1)] = false };
                foreach ((int, int) s in squares.OrderBy(q => random.Next()).Take(3))
                {
                    literals[('B', s.Item1, s.Item2)] = WumpusBeliefs.neighbours(s, n).Any(pits.Contains);
                    literals[('S', s.Item1, s.Item2)] = WumpusBeliefs.neighbours(s, n).Contains(wumpus);
                }
                // the worlds consistent with the literals, by enumeration
                var worlds = new List<(HashSet<(int, int)>, (int, int))>();
                for (int mask = 0; mask < 1 << squares.Count; mask++)
                {
                    var p = new HashSet<(int, int)>(squares.Where((s, i) => (mask >> i & 1) == 1));
                    foreach ((int, int) w in squares)
                    {
                        bool consistent = literals.All(l =>
                        {
                            (int, int) s = (l.Key.Item2, l.Key.Item3);
                            switch (l.Key.Item1)
                            {
                                case 'P': return p.Contains(s) == l.Value;
                                case 'W': return w.Equals(s) == l.Value;
                                case 'B': return WumpusBeliefs.neighbours(s, n).Any(p.Contains) == l.Value;
                                default: return WumpusBeliefs.neighbours(s, n).Contains(w) == l.Value;
                            }
                        });
                        if (consistent)
                        {
                            worlds.Add((p, w));
                        }
                    }
                }
                Assert.NotEmpty(worlds);
                var entailed = WumpusBeliefs.entailedLiterals(n, literals);
                foreach ((int, int) s in squares)
                {
                    foreach (char kind in new[] { 'P', 'W' })
                    {
                        var values = worlds.Select(m => kind == 'P' ? m.Item1.Contains(s) : m.Item2.Equals(s))
                            .Distinct().ToList();
                        bool known = entailed.TryGetValue((kind, s.Item1, s.Item2), out bool v);
                        if (values.Count == 1)
                        {
                            Assert.True(known && v == values[0], kind + "" + s);
                        }
                        else
                        {
                            Assert.False(known, kind + "" + s);
                        }
                    }
                }
            }
        }

        [Fact]
        public void OneCnfWumpusAgentFirstMoves()
        {
            var nothing = new AgentPercept(false, false, false, false, false);
            var breeze = new AgentPercept(false, true, false, false, false);
            var agent = new OneCNFWumpusAgent(4);
            // nothing in [1,1]: [2,1] and [1,2] are safe, and the agent heads east to [2,1]
            Assert.Equal(WumpusAction.TURN_RIGHT, agent.execute(nothing));
            Assert.True(agent.isSafe((2, 1)) && agent.isSafe((1, 2)));
            Assert.Equal(WumpusAction.FORWARD, agent.execute(nothing));
            Assert.Equal((2, 1), agent.getLocation());
            // a breeze in [2,1]: P(3,1) | P(2,2), lost in 1-CNF
            agent.execute(breeze);
            Assert.False(agent.getBelief().ContainsKey(('P', 3, 1)));
            Assert.False(agent.getBelief().ContainsKey(('P', 2, 2)));
            agent = new OneCNFWumpusAgent(4, true);
            agent.execute(nothing);
            agent.execute(nothing);
            agent.execute(breeze);
            Assert.True(agent.getBelief()[('B', 2, 1)]);
        }

        [Fact]
        public void PlanRouteAndShotWithoutAPath()
        {
            // the goal is cut off from the agent by the rooms not allowed: no
            // route and no shot, the empty plan for both
            HybridWumpusAgent hwa = new HybridWumpusAgent(4, 4, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_EAST));
            LinkedHashSet<Room> allowed = rooms(1, 1, 3, 3);
            Assert.Empty(hwa.planRouteToRooms(rooms(3, 3), allowed));
            // no square in line with the wumpus can be reached either, so
            // there is no shot to plan (a SHOOT from (1, 1) would miss it)
            Assert.Empty(hwa.planShot(rooms(3, 3), allowed));
        }
    }
}
