using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.parsing.ast;
using aima.core.logic.planning;
using aima.core.logic.planning.hierarchicalsearch;
using aima.core.search.uninformed;
using Xunit;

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
        }
    }
}
