using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.parsing.ast;
using aima.core.logic.planning;
using aima.core.logic.planning.hierarchicalsearch;
using aima.core.search.framework.problem;
using aima.core.search.nondeterministic;
using aima.core.search.uninformed;
using Xunit;
using PLKnowledgeBase = aima.core.logic.propositional.kb.KnowledgeBase;
using PLModel = aima.core.logic.propositional.kb.data.Model;
using PLParser = aima.core.logic.propositional.parsing.PLParser;
using PLSymbol = aima.core.logic.propositional.parsing.ast.PropositionSymbol;
using PLTTEntails = aima.core.logic.propositional.inference.TTEntails;

namespace aima.test
{
    // The exercises of chapter 11 (Planning and Acting in the Real World) of
    // aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises11Test
    {
        // 11-Planning-And-Acting-In-The-Real-World/ex_5
        [Fact]
        public void Ch11Ex05PessimisticReachableSetsAreInTheOptimisticOnes()
        {
            ActionSchema taxi = new ActionSchema("Taxi", null, "At(Home)", "At(SFO)^~At(Home)^~Have(Cash)");
            ActionSchema drive = new ActionSchema("Drive", null, "At(Home)^Have(Car)", "At(SFOLongTermParking)^~At(Home)");
            ActionSchema shuttle = new ActionSchema("Shuttle", null, "At(SFOLongTermParking)", "At(SFO)^~At(SFOLongTermParking)");
            AngelicHighLevelAction go = new AngelicHighLevelAction("Go", null, "At(Home)", "$+At(SFO)^$-At(Home)",
                "At(Home)", "$+At(SFO)^~At(Home)",
                new List<List<ActionSchema>> { new List<ActionSchema> { drive, shuttle }, new List<ActionSchema> { taxi } });
            AngelicHighLevelAction h = new AngelicHighLevelAction("h", null, "", "$+A^$$B", "", "A^~B", null);
            AngelicHighLevelAction g = new AngelicHighLevelAction("g", null, "", "$-A^$+C", "", "$+C", null);
            List<List<ActionSchema>> plans = new List<List<ActionSchema>>
            {
                new List<ActionSchema> { go },
                new List<ActionSchema> { h },
                new List<ActionSchema> { g },
                new List<ActionSchema> { h, g },
                new List<ActionSchema> { g, h },
                new List<ActionSchema> { h, h },
                new List<ActionSchema> { taxi },
                new List<ActionSchema> { drive, shuttle }
            };
            State[] starts = { new State("At(Home)^Have(Cash)^Have(Car)"), new State("B"), new State("A^C"),
                new State(new List<aima.core.logic.fol.kb.data.Literal>()) };
            AngelicSearchAlgorithm search = new AngelicSearchAlgorithm();
            foreach (State s in starts)
            {
                foreach (List<ActionSchema> plan in plans)
                {
                    ISet<State> optimistic = search.reachOptimistic(s, plan);
                    ISet<State> pessimistic = search.reachPessimistic(s, plan);
                    Assert.True(pessimistic.IsSubsetOf(optimistic),
                        s + " " + string.Join(",", plan.Select(a => a.getName())));
                }
            }
            // a primitive plan reaches the same state under both descriptions
            State home = new State("At(Home)^Have(Cash)^Have(Car)");
            Assert.True(search.reachOptimistic(home, plans[7]).SetEquals(search.reachPessimistic(home, plans[7])));
            // as in the community answer: 4 optimistic and 2 pessimistic states after the
            // HLA, and the pessimistic set contains a goal state
            State cash = new State("At(Home)^Have(Cash)");
            List<ActionSchema> goPlan = new List<ActionSchema> { go };
            Assert.Equal(4, search.reachOptimistic(cash, goPlan).Count);
            ISet<State> pessimisticStates = search.reachPessimistic(cash, goPlan);
            Assert.Equal(2, pessimisticStates.Count);
            Assert.Contains(pessimisticStates, st => st.satisfies(Utils.parse("At(SFO)")));
        }

        // 11-Planning-And-Acting-In-The-Real-World/ex_7
        [Fact]
        public void Ch11Ex07ThreeAssignmentsSwapTwoValues()
        {
            List<Term> variables = new[] { "v1", "v2", "a", "b" }.Select(n => (Term)new Variable(n)).ToList();
            // v1 := v2, with a the old value of v1 and b that of v2
            ActionSchema assign = new ActionSchema("Assign", variables, "Value(v1,a)^Value(v2,b)^Var(v1)^Var(v2)",
                "Value(v1,b)^~Value(v1,a)");
            PlanningProblem problem = new PlanningProblem(
                new State("Value(X,A)^Value(Y,B)^Value(T,C)^Var(X)^Var(Y)^Var(T)"),
                Utils.parse("Value(X,B)^Value(Y,A)"), assign);
            List<ActionSchema> plan = ForwardPlan.toPlan(new BreadthFirstSearch().search(new ForwardPlan(problem)));
            Assert.Equal(3, plan.Count);
            Assert.True(Linearize.isExecutable(problem.getInitialState(), plan));
            Assert.True(problem.getInitialState().result(plan).satisfies(problem.getGoal()));
            // the temporary variable is assigned first
            Assert.StartsWith("Assign(T, ", plan[0].getFullName());
            // as in the community answer: no plan with only the two variables, and
            // T = X; X = Y; Y = T works
            PlanningProblem twoVariables = new PlanningProblem(new State("Value(X,A)^Value(Y,B)^Var(X)^Var(Y)"),
                Utils.parse("Value(X,B)^Value(Y,A)"), assign);
            Assert.True(aima.core.search.framework.SearchUtils.isFailure(new BreadthFirstSearch().search(new ForwardPlan(twoVariables))));
            List<ActionSchema> swap = new[] { new[] { "T", "X", "C", "A" }, new[] { "X", "Y", "A", "B" }, new[] { "Y", "T", "B", "A" } }
                .Select(args => assign.getActionBySubstitution(args.Select(c => new Constant(c)).ToList())).ToList();
            Assert.True(Linearize.isExecutable(problem.getInitialState(), swap));
            Assert.True(problem.getInitialState().result(swap).satisfies(problem.getGoal()));
        }

        // 11-Planning-And-Acting-In-The-Real-World/ex_9
        [Fact]
        public void Ch11Ex09FlipKeepsTheBeliefStateInOneCnf()
        {
            // as in the community answer: Flip (when L: ~L, when ~L: L) maps a 1-CNF
            // belief state to a 1-CNF one, with L negated if it is known and the belief
            // state unchanged if it is not
            string flip = "(L1 <=> ~L0) & (M1 <=> M0)";
            Func<bool, bool, string> conjunction = (l, m) => (l ? "" : "~") + "L1 & " + (m ? "" : "~") + "M1";
            foreach (string[] pair in new[]
            {
                new[] { "L0 & M0", "~L1 & M1" }, new[] { "~L0 & M0", "L1 & M1" }, new[] { "M0", "M1" }, new[] { "~M0", "~M1" }
            })
            {
                PLKnowledgeBase kb = new PLKnowledgeBase();
                kb.tell(flip + " & " + pair[0]);
                foreach (bool l in new[] { true, false })
                {
                    foreach (bool m in new[] { true, false })
                    {
                        bool possible = !new PLTTEntails().isEntailed(kb, new PLParser().parse("~(" + conjunction(l, m) + ")"));
                        PLModel model = new PLModel(new Dictionary<PLSymbol, bool> { [new PLSymbol("L1")] = l, [new PLSymbol("M1")] = m });
                        Assert.Equal(model.isTrue(new PLParser().parse(pair[1])), possible);
                    }
                }
            }
        }

        // a ground STRIPS step: preconditions, add list, delete list
        private class Step
        {
            public readonly HashSet<string> Pre, Add, Del;

            public Step(IEnumerable<string> pre, IEnumerable<string> add, IEnumerable<string> del)
            {
                Pre = new HashSet<string>(pre);
                Add = new HashSet<string>(add);
                Del = new HashSet<string>(del);
            }
        }

        // the state after the step, or null if its preconditions do not hold
        private static HashSet<string> apply(HashSet<string> state, Step step)
        {
            if (state == null || !step.Pre.IsSubsetOf(state))
            {
                return null;
            }
            HashSet<string> result = new HashSet<string>(state);
            result.ExceptWith(step.Del);
            result.UnionWith(step.Add);
            return result;
        }

        // the preconditions and effects of a sequence of steps taken as one
        // action: a precondition is needed unless an earlier step provides it
        private static Step summarise(IEnumerable<Step> steps)
        {
            HashSet<string> pre = new HashSet<string>(), add = new HashSet<string>(), del = new HashSet<string>();
            foreach (Step step in steps)
            {
                pre.UnionWith(step.Pre.Except(add));
                add = new HashSet<string>(add.Except(step.Del).Union(step.Add));
                del = new HashSet<string>(del.Except(step.Add).Union(step.Del));
            }
            return new Step(pre, add, del);
        }

        // 11-Planning-And-Acting-In-The-Real-World/ex_3
        [Fact]
        public void Ch11Ex03TheSummaryOfARefinementActsLikeTheRefinement()
        {
            List<Step> steps = new List<Step>
            {
                new Step(new[] { "AtHome", "HaveCar" }, new[] { "AtParking" }, new[] { "AtHome" }),
                new Step(new[] { "AtParking" }, new[] { "AtSFO" }, new[] { "AtParking" }),
                new Step(new[] { "AtSFO", "HaveCash" }, new[] { "HaveTicket" }, new[] { "HaveCash" })
            };
            Step hla = summarise(steps);
            Assert.Equal(new HashSet<string> { "AtHome", "HaveCar", "HaveCash" }, hla.Pre);
            Assert.Equal(new HashSet<string> { "AtSFO", "HaveTicket" }, hla.Add);
            // as in the community answer: Pre collects the preconditions no earlier step
            // supplies, Eff the net effect
            Assert.Equal(new HashSet<string> { "AtHome", "AtParking", "HaveCash" }, hla.Del);
            List<string> fluents = steps.SelectMany(st => st.Pre.Concat(st.Add).Concat(st.Del)).Distinct().OrderBy(f => f).ToList();
            // on every state, the summary gives what the primitive steps give
            for (int mask = 0; mask < 1 << fluents.Count; mask++)
            {
                HashSet<string> state = new HashSet<string>(fluents.Where((f, i) => (mask & (1 << i)) != 0));
                HashSet<string> primitive = state;
                foreach (Step step in steps)
                {
                    primitive = apply(primitive, step);
                }
                HashSet<string> summary = apply(state, hla);
                Assert.Equal(primitive == null, summary == null);
                if (primitive != null)
                {
                    Assert.True(primitive.SetEquals(summary));
                }
            }
        }

        private static HashSet<string> fluentsOf(string conjunction)
        {
            return new HashSet<string>(conjunction.Split('^'));
        }

        // the successors of a blocks-world state under the single schema
        // Move(b,x,y) with conditional effects: Clear(x) when x is not the
        // table, ~Clear(y) when y is not the table
        private static IEnumerable<HashSet<string>> moveWithConditionalEffects(HashSet<string> state, string[] blocks)
        {
            List<string> places = blocks.Concat(new[] { "Table" }).ToList();
            foreach (string b in blocks)
            {
                foreach (string x in places)
                {
                    foreach (string y in places)
                    {
                        if (b == x || b == y || x == y || !state.Contains("On(" + b + "," + x + ")")
                            || !state.Contains("Clear(" + b + ")") || (y != "Table" && !state.Contains("Clear(" + y + ")")))
                        {
                            continue;
                        }
                        HashSet<string> next = new HashSet<string>(state);
                        next.Remove("On(" + b + "," + x + ")");
                        next.Add("On(" + b + "," + y + ")");
                        if (x != "Table")
                        {
                            next.Add("Clear(" + x + ")");
                        }
                        if (y != "Table")
                        {
                            next.Remove("Clear(" + y + ")");
                        }
                        yield return next;
                    }
                }
            }
        }

        private static string key(HashSet<string> state)
        {
            return string.Join("^", state.OrderBy(f => f));
        }

        // the length of a shortest plan with the single conditional schema
        private static int conditionalPlanLength(HashSet<string> initial, HashSet<string> goal, string[] blocks)
        {
            Queue<(HashSet<string>, int)> frontier = new Queue<(HashSet<string>, int)>();
            HashSet<string> seen = new HashSet<string> { key(initial) };
            frontier.Enqueue((initial, 0));
            while (frontier.Count > 0)
            {
                var (state, depth) = frontier.Dequeue();
                if (goal.IsSubsetOf(state))
                {
                    return depth;
                }
                foreach (HashSet<string> child in moveWithConditionalEffects(state, blocks))
                {
                    if (seen.Add(key(child)))
                    {
                        frontier.Enqueue((child, depth + 1));
                    }
                }
            }
            return -1;
        }

        // 11-Planning-And-Acting-In-The-Real-World/ex_10
        [Fact]
        public void Ch11Ex10OneConditionalMoveSchemaReplacesMoveAndMoveToTable()
        {
            string[][] problems =
            {
                new[] { "On(C,A)^On(A,Table)^On(B,Table)^Clear(C)^Clear(B)", "On(A,B)^On(B,C)", "A", "B", "C" },
                new[] { "On(A,B)^On(B,Table)^Clear(A)", "On(B,A)", "A", "B" }
            };
            var lengths = new List<int>();
            foreach (string[] p in problems)
            {
                string[] blocks = p.Skip(2).ToArray();
                PlanningProblem twoSchemas = PlanningProblemFactory.blocksWorldProblem(p[0], p[1], blocks);
                List<ActionSchema> plan = ForwardPlan.toPlan(new BreadthFirstSearch().search(new ForwardPlan(twoSchemas)));
                lengths.Add(plan.Count);
                Assert.True(twoSchemas.getInitialState().result(plan).satisfies(twoSchemas.getGoal()));
                Assert.Equal(plan.Count, conditionalPlanLength(fluentsOf(p[0]), fluentsOf(p[1]), blocks));
            }
            Assert.Equal(new List<int> { 3, 2 }, lengths); // as in the community answer
        }

        // the medication problem: a world is a bit set (1 dehydrated, 2
        // disease, 4 side effect), a belief state a set of worlds
        private static int drink(int world)
        {
            return world & ~1;
        }

        private static int medicate(int world)
        {
            return (world & ~2) | ((world & 1) != 0 ? 4 : 0);
        }

        private static bool cured(IEnumerable<int> belief)
        {
            return belief.All(w => w == 0);
        }

        private static readonly int[] PATIENT = { 1, 2 };

        // 11-Planning-And-Acting-In-The-Real-World/ex_14
        [Fact]
        public void Ch11Ex14DrinkThenMedicateIsTheSensorlessPlan()
        {
            Func<int, int>[] actions = { drink, medicate };
            string[] names = { "Drink", "Medicate" };
            // every sensorless plan of at most two actions, and those that cure
            List<string> cures = new List<string>();
            foreach (int[] plan in new[] { new int[0], new[] { 0 }, new[] { 1 }, new[] { 0, 0 }, new[] { 0, 1 },
                new[] { 1, 0 }, new[] { 1, 1 } })
            {
                IEnumerable<int> belief = PATIENT;
                foreach (int a in plan)
                {
                    belief = belief.Select(actions[a]).Distinct().ToList();
                }
                if (cured(belief))
                {
                    cures.Add(string.Join(",", plan.Select(a => names[a])));
                }
            }
            Assert.Equal(new List<string> { "Drink,Medicate" }, cures);
            // as in the community answer: Drink gives the two worlds (~Dehydrated,
            // ~Disease) and (~Dehydrated, Disease), and neither action alone cures
            Assert.Equal(new HashSet<int> { 0, 2 }, new HashSet<int>(PATIENT.Select(drink)));
            Assert.False(cured(PATIENT.Select(drink)));
            Assert.False(cured(PATIENT.Select(medicate)));
        }

        private class Belief
        {
            public readonly int[] Worlds;

            public Belief(IEnumerable<int> worlds)
            {
                Worlds = worlds.Distinct().OrderBy(w => w).ToArray();
            }

            public override bool Equals(object o)
            {
                return o is Belief b && Worlds.SequenceEqual(b.Worlds);
            }

            public override int GetHashCode()
            {
                return string.Join(",", Worlds).GetHashCode();
            }
        }

        private class MedicationActions : ActionsFunction
        {
            public HashSet<aima.core.agent.Action> actions(object s)
            {
                return new HashSet<aima.core.agent.Action>
                {
                    new aima.core.agent.impl.DynamicAction("Test"),
                    new aima.core.agent.impl.DynamicAction("Medicate"),
                    new aima.core.agent.impl.DynamicAction("Drink")
                };
            }
        }

        // Test splits the belief state by the culture, which grows with the
        // disease
        private class MedicationResults : ResultsFunction
        {
            public List<object> results(object s, aima.core.agent.Action a)
            {
                Belief belief = (Belief)s;
                string name = ((aima.core.agent.impl.DynamicAction)a).getName();
                if (name == "Test")
                {
                    return new[] { belief.Worlds.Where(w => (w & 2) != 0), belief.Worlds.Where(w => (w & 2) == 0) }
                        .Where(ws => ws.Any()).Select(ws => (object)new Belief(ws)).ToList();
                }
                return new List<object> { new Belief(belief.Worlds.Select(name == "Drink" ? (Func<int, int>)drink : medicate)) };
            }
        }

        private class CuredGoal : GoalTest
        {
            public bool isGoalState(object state)
            {
                return cured(((Belief)state).Worlds);
            }
        }

        // the actions along each branch of a conditional plan, with the
        // belief state the branch ends in
        private static void branches(NondeterministicProblem problem, Plan plan, int step, object state,
            List<string> used, List<(Belief, List<string>)> leaves)
        {
            if (step == plan.size())
            {
                leaves.Add(((Belief)state, used));
            }
            else if (plan.isActionStep(step))
            {
                aima.core.agent.Action action = plan.getAction(step);
                foreach (object outcome in problem.getResultsFunction().results(state, action))
                {
                    branches(problem, plan, step + 1, outcome,
                        used.Concat(new[] { ((aima.core.agent.impl.DynamicAction)action).getName() }).ToList(), leaves);
                }
            }
            else
            {
                branches(problem, plan.getPlan(step, state), 0, state, used, leaves);
            }
        }

        // 11-Planning-And-Acting-In-The-Real-World/ex_15
        [Fact]
        public void Ch11Ex15TheConditionalPlanMedicatesOnlyOnTheDiseaseBranch()
        {
            NondeterministicProblem problem = new NondeterministicProblem(new Belief(PATIENT), new MedicationActions(),
                new MedicationResults(), new CuredGoal());
            Plan plan = new AndOrSearch().search(problem);
            Assert.NotNull(plan);
            Assert.Equal("Test", ((aima.core.agent.impl.DynamicAction)plan.getAction(0)).getName());
            List<(Belief, List<string>)> leaves = new List<(Belief, List<string>)>();
            branches(problem, plan, 0, problem.getInitialState(), new List<string>(), leaves);
            Assert.Equal(2, leaves.Count);
            Assert.All(leaves, leaf => Assert.True(cured(leaf.Item1.Worlds)));
            // the disease branch is medicated, the dehydration branch is not
            Assert.Equal(1, leaves.Count(leaf => leaf.Item2.Contains("Medicate")));
            Assert.Equal(1, leaves.Sum(leaf => leaf.Item2.Count(a => a == "Medicate")));
            // as in the community answer: Test, then Medicate or Drink
            Assert.Equal(new List<string> { "Test", "Medicate" }, leaves[0].Item2);
            Assert.Equal(new List<string> { "Test", "Drink" }, leaves[1].Item2);
        }
    }
}
