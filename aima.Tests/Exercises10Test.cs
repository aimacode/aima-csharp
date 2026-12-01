using System;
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
using PLDPLL = aima.core.logic.propositional.inference.DPLL;
using PLKnowledgeBase = aima.core.logic.propositional.kb.KnowledgeBase;
using PLModel = aima.core.logic.propositional.kb.data.Model;
using PLParser = aima.core.logic.propositional.parsing.PLParser;
using PLSymbol = aima.core.logic.propositional.parsing.ast.PropositionSymbol;
using PLTTEntails = aima.core.logic.propositional.inference.TTEntails;
using PLToClauses = aima.core.logic.propositional.transformations.ConvertToConjunctionOfClauses;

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
            // as in the community answer: one object at a time, so three trips
            Assert.Equal(new[] { "Drop", "Drop", "Go", "Go", "Go", "Pick", "Pick" },
                plan.Select(a => a.getName()).OrderBy(n => n, StringComparer.Ordinal));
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
            // as in the community answer: two flights, and two more with from = to, which
            // the ground actions of the library leave out as it never repeats a constant
            ActionSchema fly = problem.getActionSchemas().First(a => a.getName() == "Fly");
            string[] objects = { "P1", "P2", "JFK", "SFO" };
            var withRepetitions = new HashSet<string>();
            foreach (string p in objects)
            {
                foreach (string origin in objects)
                {
                    foreach (string dest in objects)
                    {
                        ActionSchema ground = fly.getActionBySubstitution(new List<Constant>
                        {
                            new Constant(p), new Constant(origin), new Constant(dest)
                        });
                        if (state.isApplicable(ground))
                        {
                            withRepetitions.Add(ground.getFullName());
                        }
                    }
                }
            }
            Assert.Equal(new HashSet<string> { "Fly(P1, JFK, SFO)", "Fly(P2, SFO, JFK)", "Fly(P1, JFK, JFK)", "Fly(P2, SFO, SFO)" },
                withRepetitions);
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
            // as in the community answer: grab the bananas and leave the box where it was
            PlanningProblem putBack = new PlanningProblem(problem.getInitialState(), Utils.parse("Have(Bananas)^At(Box,C)"),
                problem.getActionSchemas());
            Assert.Equal(new[] { "Go(A, C)", "Push(Box, C, B)", "ClimbUp(Box, B)", "Grasp(Bananas, B, High)", "ClimbDown(Box)",
                "Push(Box, B, C)" }, bfsPlan(putBack).Select(a => a.getFullName()));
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
            // as in the community answer, with Shakey next to the box: two pushes
            PlanningProblem nextToTheBox = new PlanningProblem(new State("At(Shakey,Room1)^On(Shakey,Floor)"
                    + "^At(Box1,Room1)^At(Box2,Room1)^At(Box3,Room4)^Box(Box1)^Box(Box2)^Box(Box3)"
                    + "^Switch(S2,Room2)^" + connections),
                Utils.parse("At(Box2,Room2)"), go, push, climbUp, climbDown, turnOn);
            Assert.Equal(new[] { "Push(Box2, Room1, Corridor)", "Push(Box2, Corridor, Room2)" },
                bfsPlan(nextToTheBox).Select(a => a.getFullName()));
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
            // as in the community answer: the three-step plan, and the subplans of the
            // noninterleaved planner
            Assert.Equal(new[] { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" },
                bfsPlan(problem).Select(a => a.getFullName()));
            var subplans = new List<string>();
            foreach (int first in new[] { 0, 1 })
            {
                State state = problem.getInitialState();
                foreach (int g in new[] { first, 1 - first })
                {
                    List<ActionSchema> plan = bfsPlan(new PlanningProblem(state, Utils.parse(subgoals[g]), problem.getActionSchemas()));
                    subplans.Add(string.Join(" ", plan.Select(a => a.getFullName())));
                    state = state.result(plan);
                }
            }
            Assert.Equal(new List<string>
            {
                "MoveToTable(C, A) Move(A, Table, B)", "MoveToTable(A, B) Move(B, Table, C)",
                "Move(B, Table, C)", "MoveToTable(B, C) MoveToTable(C, A) Move(A, Table, B)"
            }, subplans);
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
            // as in the community answer: the positive literals per level (the 18 and 24
            // literals of the answer count also the 4 and 8 negated ones that the actions
            // introduce, while the levels of the library hold the closed world), the
            // actions per level besides the persistence actions, and the goal first in S3
            Assert.Equal(new List<int> { 10, 14, 16 }, Enumerable.Range(0, 3)
                .Select(i => graph.getStateLevel(i).Count(l => l.isPositiveLiteral())).ToList());
            string[] names = { "Load", "Unload", "Fly" };
            Assert.Equal(new List<int> { 4, 10 }, Enumerable.Range(0, 2)
                .Select(i => graph.getActionLevel(i).Count(a => names.Contains(a.getName()))).ToList());
            List<Literal> goal = Utils.parse("At(C1,JFK)^At(C2,SFO)");
            Assert.DoesNotContain(graph.getStateLevel(2), l => goal.Contains(l));
            graph.expandGraph();
            Assert.True(goal.All(l => graph.getStateLevel(3).Contains(l)));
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
            // as in the community answer: the positive literals of the final level, with
            // ~Have(Cake), and Eaten(Cake) one action away
            PlanningProblem cake = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            PlanningGraph cakeGraph = new PlanningGraph(cake);
            for (int i = 0; i < 20 && !cakeGraph.hasLeveledOff(); i++)
            {
                cakeGraph.expandGraph();
            }
            IReadOnlySet<Literal> final = cakeGraph.getStateLevel(cakeGraph.numLevels() - 1);
            Assert.Equal(new HashSet<string> { "Have(Cake)", "Eaten(Cake)" },
                new HashSet<string>(final.Where(l => l.isPositiveLiteral()).Select(l => l.ToString())));
            Assert.Contains(Utils.parse("~Have(Cake)")[0], final);
            Assert.Single(bfsPlan(new PlanningProblem(cake.getInitialState(), Utils.parse("Eaten(Cake)"), cake.getActionSchemas())));
        }

        // 10-Classical-Planning/ex_16
        [Fact]
        public void Ch10Ex16SuccessorStateAxiomsLeaveTheStateUnchangedOnIllegalActions()
        {
            string axioms = "(HaveArrow1 <=> (HaveArrow0 & ~Shoot0)) & "
                + "(WumpusAlive1 <=> (WumpusAlive0 & ~(Shoot0 & HaveArrow0)))";
            // shooting without the arrow: nothing changes
            PLKnowledgeBase kb = new PLKnowledgeBase();
            kb.tell(axioms + " & ~HaveArrow0 & Shoot0 & WumpusAlive0");
            Assert.True(new PLTTEntails().isEntailed(kb, new PLParser().parse("~HaveArrow1 & WumpusAlive1")));
            // a legal shot does kill the wumpus, as in the community answer
            PLKnowledgeBase legal = new PLKnowledgeBase();
            legal.tell(axioms + " & HaveArrow0 & Shoot0 & WumpusAlive0");
            Assert.True(new PLTTEntails().isEntailed(legal, new PLParser().parse("~HaveArrow1 & ~WumpusAlive1")));
        }

        // a single SAT call with the disjunctive goal g^0 | ... | g^tMax, on a
        // deterministic transition system: symbols S_x_t for the states and
        // A_a_t for the actions, exactly one action per step
        private static List<string> satPlanDisjunctive(Dictionary<string, Dictionary<string, string>> transitions,
            string init, string goal, int tMax)
        {
            List<string> states = transitions.Keys.OrderBy(x => x).ToList();
            List<string> actions = transitions.Values.SelectMany(d => d.Keys).Distinct().OrderBy(x => x).ToList();
            Func<string, int, string> s = (x, t) => "S_" + x + "_" + t;
            Func<string, int, string> a = (x, t) => "A_" + x + "_" + t;
            List<string> clauses = new List<string> { s(init, 0) };
            clauses.AddRange(states.Where(x => x != init).Select(x => "~" + s(x, 0)));
            for (int t = 0; t < tMax; t++)
            {
                clauses.Add("(" + string.Join(" | ", actions.Select(x => a(x, t))) + ")");
                for (int i = 0; i < actions.Count; i++)
                {
                    for (int j = i + 1; j < actions.Count; j++)
                    {
                        clauses.Add("(~" + a(actions[i], t) + " | ~" + a(actions[j], t) + ")");
                    }
                }
                foreach (string x in states)
                {
                    foreach (string act in actions)
                    {
                        clauses.Add(transitions[x].ContainsKey(act)
                            ? "(~" + s(x, t) + " | ~" + a(act, t) + " | " + s(transitions[x][act], t + 1) + ")"
                            : "(~" + s(x, t) + " | ~" + a(act, t) + ")");
                    }
                }
                for (int i = 0; i < states.Count; i++)
                {
                    for (int j = i + 1; j < states.Count; j++)
                    {
                        clauses.Add("(~" + s(states[i], t + 1) + " | ~" + s(states[j], t + 1) + ")");
                    }
                }
            }
            clauses.Add("(" + string.Join(" | ", Enumerable.Range(0, tMax + 1).Select(t => s(goal, t))) + ")");
            PLModel model = new PLDPLL().solve(PLToClauses.apply(new PLParser().parse(string.Join(" & ", clauses))).getClauses());
            if (model == null)
            {
                return null;
            }
            return Enumerable.Range(0, tMax)
                .Select(t => actions.First(x => model.getValue(new PLSymbol(a(x, t))) == true)).ToList();
        }

        // 10-Classical-Planning/ex_18
        [Fact]
        public void Ch10Ex18OneSatCallWithADisjunctiveGoalFindsAPlan()
        {
            var transitions = new Dictionary<string, Dictionary<string, string>>
            {
                ["A"] = new Dictionary<string, string> { ["Left"] = "A", ["Right"] = "B" },
                ["B"] = new Dictionary<string, string> { ["Left"] = "A", ["Right"] = "C" },
                ["C"] = new Dictionary<string, string> { ["Left"] = "B", ["Right"] = "C" }
            };
            List<string> plan = satPlanDisjunctive(transitions, "A", "C", 4);
            Assert.NotNull(plan);
            Assert.Equal(4, plan.Count);
            // the plan has all tMax steps, and the goal holds at some step
            List<string> visited = new List<string> { "A" };
            string state = "A";
            foreach (string action in plan)
            {
                state = transitions[state][action];
                visited.Add(state);
            }
            Assert.Contains("C", visited);
            // no plan of at most one step reaches C, so the call fails
            Assert.Null(satPlanDisjunctive(transitions, "A", "C", 1));
            // with tMax 2 the only plan is Right, Right, as in the community answer
            Assert.Equal(new List<string> { "Right", "Right" }, satPlanDisjunctive(transitions, "A", "C", 2));
        }
    }
}
