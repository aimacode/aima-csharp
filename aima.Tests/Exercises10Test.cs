using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;
using aima.core.logic.planning;
using aima.core.search.framework;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using aima.core.search.uninformed;
using Xunit;

namespace aima.test
{
    // The exercises of chapter 10 (Classical Planning) of aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises10Test
    {
        private static List<Term> vars(params string[] names)
        {
            return names.Select(n => (Term)new Variable(n)).ToList();
        }

        private static List<ActionSchema> forwardPlan(PlanningProblem problem)
        {
            ForwardPlan search = new ForwardPlan(problem);
            return ForwardPlan.toPlan(new AStarSearch(new GraphSearch(), search.getHeuristicFunction()).search(search));
        }

        // a plan of fewest actions
        private static List<ActionSchema> bfsPlan(PlanningProblem problem)
        {
            return ForwardPlan.toPlan(new BreadthFirstSearch().search(new ForwardPlan(problem)));
        }

        private static bool reachesGoal(PlanningProblem problem, List<ActionSchema> plan)
        {
            return Linearize.isExecutable(problem.getInitialState(), plan)
                && problem.getInitialState().result(plan).satisfies(problem.getGoal());
        }

        // 10-Classical-Planning/ex_1
        [Fact]
        public void Ch10Ex01TheRobotHoldsOneObjectAtATime()
        {
            ActionSchema go = new ActionSchema("Go", vars("x", "y"), "At(Robot,x)^Room(y)", "~At(Robot,x)^At(Robot,y)");
            ActionSchema pick = new ActionSchema("Pick", vars("o", "x"), "At(Robot,x)^At(o,x)^Obj(o)^EmptyHand",
                "~At(o,x)^Holding(o)^~EmptyHand");
            ActionSchema drop = new ActionSchema("Drop", vars("o", "x"), "At(Robot,x)^Holding(o)",
                "At(o,x)^~Holding(o)^EmptyHand");
            PlanningProblem problem = new PlanningProblem(
                new State("At(Robot,R1)^At(Box1,R1)^At(Box2,R1)^Obj(Box1)^Obj(Box2)^Room(R1)^Room(R2)^EmptyHand"),
                Utils.parse("At(Box1,R2)^At(Box2,R2)"), go, pick, drop);
            List<ActionSchema> plan = bfsPlan(problem);
            Assert.True(reachesGoal(problem, plan));
            State state = problem.getInitialState();
            foreach (ActionSchema action in plan)
            {
                state = state.result(action);
                Assert.True(state.getFluents().Count(l => l.getAtomicSentence().getSymbolicName() == "Holding") <= 1);
            }
            // two trips, of four actions each but the last return
            Assert.Equal(7, plan.Count);
        }

        // 10-Classical-Planning/ex_3
        [Fact]
        public void Ch10Ex03ApplicableFlyActions()
        {
            PlanningProblem problem = PlanningProblemFactory.airCargoTransportProblem();
            State state = new State("At(P1,JFK)^At(P2,SFO)^Plane(P1)^Plane(P2)^Airport(JFK)^Airport(SFO)");
            HashSet<string> applicable = new HashSet<string>(problem.getPropositionalisedActions()
                .Where(a => a.getName() == "Fly" && state.isApplicable(a)).Select(a => a.getFullName()));
            // from the facts: a plane at an airport flies to another airport
            string[][] at = { new[] { "P1", "JFK" }, new[] { "P2", "SFO" } };
            string[] airports = { "JFK", "SFO" };
            HashSet<string> expected = new HashSet<string>();
            foreach (string[] pa in at)
            {
                foreach (string to in airports.Where(a => a != pa[1]))
                {
                    expected.Add("Fly(" + pa[0] + ", " + pa[1] + ", " + to + ")");
                }
            }
            Assert.Equal(expected, applicable);
            Assert.Equal(2, applicable.Count);
        }

        // 10-Classical-Planning/ex_4
        [Fact]
        public void Ch10Ex04TheMonkeyGetsTheBananas()
        {
            ActionSchema go = new ActionSchema("Go", vars("x", "y"), "At(Monkey,x)^Height(Monkey,Low)^Place(y)",
                "At(Monkey,y)^~At(Monkey,x)");
            ActionSchema push = new ActionSchema("Push", vars("b", "x", "y"),
                "At(Monkey,x)^Height(Monkey,Low)^At(b,x)^Pushable(b)^Place(y)",
                "At(b,y)^At(Monkey,y)^~At(b,x)^~At(Monkey,x)");
            ActionSchema climbUp = new ActionSchema("ClimbUp", vars("b", "x"),
                "At(Monkey,x)^At(b,x)^Climbable(b)^Height(Monkey,Low)",
                "On(Monkey,b)^Height(Monkey,High)^~Height(Monkey,Low)");
            ActionSchema climbDown = new ActionSchema("ClimbDown", vars("b"), "On(Monkey,b)^Height(Monkey,High)",
                "~On(Monkey,b)^Height(Monkey,Low)^~Height(Monkey,High)");
            ActionSchema grasp = new ActionSchema("Grasp", vars("o", "x", "h"),
                "At(Monkey,x)^At(o,x)^Height(Monkey,h)^Height(o,h)^Graspable(o)", "Have(o)");
            ActionSchema ungrasp = new ActionSchema("Ungrasp", vars("o"), "Have(o)", "~Have(o)");
            PlanningProblem problem = new PlanningProblem(new State("At(Monkey,A)^At(Bananas,B)^At(Box,C)"
                    + "^Height(Monkey,Low)^Height(Box,Low)^Height(Bananas,High)^Pushable(Box)^Climbable(Box)"
                    + "^Graspable(Bananas)^Place(A)^Place(B)^Place(C)"),
                Utils.parse("Have(Bananas)"), go, push, climbUp, climbDown, grasp, ungrasp);
            List<ActionSchema> plan = bfsPlan(problem);
            Assert.True(reachesGoal(problem, plan));
            Assert.Equal(new[] { "Go", "Push", "ClimbUp", "Grasp" }, plan.Select(a => a.getName()));
        }

        // 10-Classical-Planning/ex_5
        [Fact]
        public void Ch10Ex05ShakeyPutsBox2InRoom2()
        {
            ActionSchema go = new ActionSchema("Go", vars("x", "y"), "At(Shakey,x)^Connected(x,y)^On(Shakey,Floor)",
                "At(Shakey,y)^~At(Shakey,x)");
            ActionSchema push = new ActionSchema("Push", vars("b", "x", "y"),
                "At(Shakey,x)^At(b,x)^Box(b)^Connected(x,y)^On(Shakey,Floor)",
                "At(b,y)^At(Shakey,y)^~At(b,x)^~At(Shakey,x)");
            ActionSchema climbUp = new ActionSchema("ClimbUp", vars("b", "x"), "At(Shakey,x)^At(b,x)^Box(b)^On(Shakey,Floor)",
                "On(Shakey,b)^~On(Shakey,Floor)");
            ActionSchema climbDown = new ActionSchema("ClimbDown", vars("b"), "On(Shakey,b)^Box(b)",
                "On(Shakey,Floor)^~On(Shakey,b)");
            ActionSchema turnOn = new ActionSchema("TurnOn", vars("s", "b", "x"),
                "On(Shakey,b)^Box(b)^At(b,x)^Switch(s,x)^~LightOn(s)", "LightOn(s)");
            string connections = string.Join("^", new[] { "Room1", "Room2", "Room3", "Room4" }
                .Select(r => "Connected(" + r + ",Corridor)^Connected(Corridor," + r + ")"));
            PlanningProblem problem = new PlanningProblem(new State("At(Shakey,Room3)^On(Shakey,Floor)"
                    + "^At(Box1,Room1)^At(Box2,Room1)^At(Box3,Room4)^Box(Box1)^Box(Box2)^Box(Box3)"
                    + "^Switch(S2,Room2)^" + connections),
                Utils.parse("At(Box2,Room2)"), go, push, climbUp, climbDown, turnOn);
            List<ActionSchema> plan = forwardPlan(problem);
            State state = problem.getInitialState();
            foreach (ActionSchema action in plan)
            {
                Assert.True(state.isApplicable(action), action.getFullName());
                state = state.result(action);
            }
            Assert.True(state.satisfies(Utils.parse("At(Box2,Room2)")));
        }

        // 10-Classical-Planning/ex_8
        [Fact]
        public void Ch10Ex08SussmanAnomalyNeedsInterleaving()
        {
            PlanningProblem problem = PlanningProblemFactory.threeBlockTowerProblem();
            // several planners solve it
            Assert.True(reachesGoal(problem, forwardPlan(problem)));
            Assert.True(reachesGoal(problem, new Linearize(problem).execute()));
            PartialOrderPlanner pop = new PartialOrderPlanner(problem);
            Assert.True(pop.execute());
            Assert.True(reachesGoal(problem, pop.getPlan()));

            // a noninterleaved planner: an optimal plan for one subgoal, then
            // one for the other from where the first left
            string[] subgoals = { "On(A,B)", "On(B,C)" };
            foreach (int first in new[] { 0, 1 })
            {
                State state = problem.getInitialState();
                foreach (int g in new[] { first, 1 - first })
                {
                    PlanningProblem sub = new PlanningProblem(state, Utils.parse(subgoals[g]), problem.getActionSchemas());
                    state = state.result(bfsPlan(sub));
                    Assert.True(state.satisfies(Utils.parse(subgoals[g])));
                }
                // the first subgoal is undone
                Assert.False(state.satisfies(Utils.parse(subgoals[first])));
                Assert.False(state.satisfies(problem.getGoal()));
            }
        }

        // 10-Classical-Planning/ex_10
        [Fact]
        public void Ch10Ex10PlanningGraphOfTheAirCargoProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.airCargoTransportProblem();
            PlanningGraph graph = new PlanningGraph(problem);
            Assert.True(graph.getStateLevel(0).SetEquals(problem.getClosedWorldLiterals(problem.getInitialState())));
            graph.expandGraph();
            graph.expandGraph();
            Assert.Equal(3, graph.numLevels());
            for (int i = 0; i < 2; i++)
            {
                Assert.True(graph.getStateLevel(i).IsSubsetOf(graph.getStateLevel(i + 1)));
                List<ActionSchema> actions = graph.getActionLevel(i);
                foreach (ActionSchema a1 in actions)
                {
                    foreach (ActionSchema a2 in actions)
                    {
                        Assert.Equal(graph.areMutex(i, a1, a2), graph.areMutex(i, a2, a1));
                    }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                List<Literal> literals = graph.getStateLevel(i).ToList();
                foreach (Literal l1 in literals)
                {
                    foreach (Literal l2 in literals)
                    {
                        Assert.Equal(graph.areMutex(i, l1, l2), graph.areMutex(i, l2, l1));
                    }
                }
            }
            // level 1 has a literal that level 0 has not
            Assert.True(graph.getStateLevel(1).Count > graph.getStateLevel(0).Count);
        }

        // 10-Classical-Planning/ex_11
        [Fact]
        public void Ch10Ex11LiteralLevelsBoundThePlanLengths()
        {
            foreach (PlanningProblem problem in new[] { PlanningProblemFactory.haveCakeAndEatCakeTooProblem(),
                PlanningProblemFactory.spareTireProblem() })
            {
                PlanningGraph graph = new PlanningGraph(problem);
                for (int i = 0; i < 20 && !graph.hasLeveledOff(); i++)
                {
                    graph.expandGraph();
                }
                Assert.True(graph.hasLeveledOff());
                IReadOnlySet<Literal> last = graph.getStateLevel(graph.numLevels() - 1);
                foreach (Literal atom in problem.getAtoms())
                {
                    foreach (Literal literal in new[] { atom, atom.getComplementaryLiteral() })
                    {
                        PlanningProblem sub = new PlanningProblem(problem.getInitialState(), new List<Literal> { literal },
                            problem.getActionSchemas());
                        List<aima.core.agent.Action> actions = new BreadthFirstSearch().search(new ForwardPlan(sub));
                        if (!last.Contains(literal))
                        {
                            Assert.True(SearchUtils.isFailure(actions), literal.ToString());
                            continue;
                        }
                        Assert.False(SearchUtils.isFailure(actions), literal.ToString());
                        int level = Enumerable.Range(0, graph.numLevels()).First(i => graph.getStateLevel(i).Contains(literal));
                        Assert.True(level <= ForwardPlan.toPlan(actions).Count, literal.ToString());
                    }
                }
            }
        }
    }
}
