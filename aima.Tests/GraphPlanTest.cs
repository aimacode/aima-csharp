using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.kb.data;
using aima.core.logic.planning;
using Xunit;

namespace aima.test
{
    // Ported from aima-python's tests/test_planning.py: the planning graph,
    // GraphPlan and Linearize.
    /**
     * @author Donato Meoli
     */
    public class GraphPlanTest
    {
        private static List<string> names(List<ActionSchema> plan)
        {
            return plan.Select(a => a.getFullName()).ToList();
        }

        private static Literal literal(string s)
        {
            return Utils.parse(s)[0];
        }

        private static List<string> linearizedGraphPlan(PlanningProblem problem)
        {
            List<ActionSchema> plan = new Linearize(problem).execute();
            Assert.NotNull(plan);
            Assert.True(Linearize.isExecutable(problem.getInitialState(), plan));
            Assert.True(problem.getInitialState().result(plan).satisfies(problem.getGoal()));
            return names(plan);
        }

        [Fact]
        public void ExpandGraphAddsALevel()
        {
            PlanningGraph graph = new PlanningGraph(PlanningProblemFactory.spareTireProblem());
            int levels = graph.numLevels();
            graph.expandGraph();
            Assert.Equal(levels + 1, graph.numLevels());
        }

        // AIMA3e Figure 10.8: the planning graph of the have cake and eat cake
        // too problem
        [Fact]
        public void PlanningGraphOfTheCakeProblem()
        {
            PlanningGraph graph = new PlanningGraph(PlanningProblemFactory.haveCakeAndEatCakeTooProblem());
            Literal have = literal("Have(Cake)");
            Literal notHave = literal("~Have(Cake)");
            Literal eaten = literal("Eaten(Cake)");
            Literal notEaten = literal("~Eaten(Cake)");
            Assert.True(graph.getStateLevel(0).SetEquals(new List<Literal> { have, notEaten }));

            graph.expandGraph();
            Assert.True(graph.getStateLevel(1).SetEquals(new List<Literal> { have, notHave, eaten, notEaten }));
            // A0 has Eat(Cake) and the two persistence actions, but not Bake(Cake)
            Assert.Equal(3, graph.getActionLevel(0).Count);
            Assert.Equal(2, graph.getActionLevel(0).Count(a => a.isNoOp()));
            Assert.True(graph.areMutex(1, have, notHave));
            Assert.True(graph.areMutex(1, eaten, notEaten));
            Assert.True(graph.areMutex(1, have, eaten));
            Assert.True(graph.areMutex(1, notHave, notEaten));
            Assert.False(graph.areMutex(1, have, notEaten));
            Assert.False(graph.areMutex(1, notHave, eaten));
            Assert.False(graph.containsNonMutex(1, new List<Literal> { have, eaten }));

            graph.expandGraph();
            // at S2 Have(Cake) and Eaten(Cake) are no longer mutex: Bake(Cake)
            // and the persistence of Eaten(Cake) achieve them together
            Assert.True(graph.containsNonMutex(2, new List<Literal> { have, eaten }));
        }

        [Fact]
        public void GraphPlanSolvesTheCakeProblem()
        {
            List<List<ActionSchema>> solution = new GraphPlan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem()).execute();
            Assert.Equal(2, solution.Count);
            Assert.Equal(new List<string> { "Eat(Cake)" }, names(solution[0]));
            Assert.Equal(new List<string> { "Bake(Cake)" }, names(solution[1]));
        }

        [Fact]
        public void GraphPlanSolvesTheStandardProblems()
        {
            List<string> spareTire = linearizedGraphPlan(PlanningProblemFactory.spareTireProblem());
            Assert.Contains("Remove(Flat, Axle)", spareTire);
            Assert.Contains("Remove(Spare, Trunk)", spareTire);
            Assert.Contains("PutOn(Spare)", spareTire);

            List<string> cake = linearizedGraphPlan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem());
            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" }, cake);

            List<string> airCargo = linearizedGraphPlan(PlanningProblemFactory.airCargoTransportProblem());
            Assert.Contains("Load(C1, P1, SFO)", airCargo);
            Assert.Contains("Load(C2, P2, JFK)", airCargo);
            Assert.Contains("Fly(P1, SFO, JFK)", airCargo);
            Assert.Contains("Fly(P2, JFK, SFO)", airCargo);
            Assert.Contains("Unload(C1, P1, JFK)", airCargo);
            Assert.Contains("Unload(C2, P2, SFO)", airCargo);

            List<string> sussmanAnomaly = linearizedGraphPlan(PlanningProblemFactory.threeBlockTowerProblem());
            Assert.Equal(new List<string> { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" }, sussmanAnomaly);

            List<string> blocksWorld = linearizedGraphPlan(PlanningProblemFactory.simpleBlocksWorldProblem());
            Assert.Equal(new List<string> { "ToTable(A, B)", "FromTable(B, A)", "FromTable(C, B)" }, blocksWorld);

            List<string> shopping = linearizedGraphPlan(PlanningProblemFactory.shoppingProblem());
            Assert.True(shopping.Contains("Go(Home, HW)") || shopping.Contains("Go(SM, HW)"));
            Assert.True(shopping.Contains("Go(Home, SM)") || shopping.Contains("Go(HW, SM)"));
            Assert.Contains("Buy(Drill, HW)", shopping);
            Assert.Contains("Buy(Banana, SM)", shopping);
            Assert.Contains("Buy(Milk, SM)", shopping);
        }

        [Fact]
        public void GraphPlanFailsOnAnUnsolvableProblem()
        {
            // nothing can make the cake eaten without an Eat action
            PlanningProblem cake = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            PlanningProblem problem = new PlanningProblem(cake.getInitialState(), cake.getGoal(),
                    cake.getActionSchemas().Where(a => a.getName() == "Bake"));
            Assert.Null(new GraphPlan(problem).execute());
        }

        // Linearize

        [Fact]
        public void LinearizeTheSpareTireProblem()
        {
            List<string> plan = names(new Linearize(PlanningProblemFactory.spareTireProblem()).execute());
            List<List<string>> possibleSolutions = new List<List<string>>
            {
                new List<string> { "Remove(Spare, Trunk)", "Remove(Flat, Axle)", "PutOn(Spare)" },
                new List<string> { "Remove(Flat, Axle)", "Remove(Spare, Trunk)", "PutOn(Spare)" }
            };
            Assert.Contains(possibleSolutions, s => s.SequenceEqual(plan));
        }

        [Fact]
        public void LinearizeTheAirCargoProblem()
        {
            List<string> plan = names(new Linearize(PlanningProblemFactory.airCargoTransportProblem()).execute());
            Assert.Equal(6, plan.Count);
            // the loads come before the flights, which come before the unloads
            Assert.True(plan.IndexOf("Load(C1, P1, SFO)") < plan.IndexOf("Fly(P1, SFO, JFK)"));
            Assert.True(plan.IndexOf("Fly(P1, SFO, JFK)") < plan.IndexOf("Unload(C1, P1, JFK)"));
            Assert.True(plan.IndexOf("Load(C2, P2, JFK)") < plan.IndexOf("Fly(P2, JFK, SFO)"));
            Assert.True(plan.IndexOf("Fly(P2, JFK, SFO)") < plan.IndexOf("Unload(C2, P2, SFO)"));
        }

        [Fact]
        public void LinearizeTheSocksAndShoesProblem()
        {
            List<string> plan = names(new Linearize(PlanningProblemFactory.socksAndShoesProblem()).execute());
            Assert.Equal(4, plan.Count);
            Assert.True(plan.IndexOf("LeftSock()") < plan.IndexOf("LeftShoe()"));
            Assert.True(plan.IndexOf("RightSock()") < plan.IndexOf("RightShoe()"));
        }

        [Fact]
        public void GraphPlanOfAProblemSolvedInTheInitialState()
        {
            PlanningProblem solved = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)"),
                PlanningProblemFactory.haveCakeAndEatCakeTooProblem().getActionSchemas());
            Assert.Empty(new GraphPlan(solved).execute());
            Assert.Empty(new Linearize(solved).execute());
        }

        [Fact]
        public void ThreeBlockTowerAlreadySolvedOrUnsolvable()
        {
            PlanningProblem tower = PlanningProblemFactory.threeBlockTowerProblem();
            PlanningProblem solved = new PlanningProblem(tower.getInitialState(), Utils.parse("On(C,A)^On(B,Table)"),
                tower.getActionSchemas());
            Assert.Empty(new GraphPlan(solved).execute());
            // the table is not a block, so it is never put on A: the graph
            // levels off without the goal
            PlanningProblem impossible = new PlanningProblem(tower.getInitialState(), Utils.parse("On(Table,A)"),
                tower.getActionSchemas());
            Assert.Null(new GraphPlan(impossible).execute());
            Assert.Null(new Linearize(impossible).execute());
        }

        [Fact]
        public void LinearizeFailsWhenNoOrderOfALevelCanBeExecuted()
        {
            // both actions need P and delete it: whichever goes first, the
            // other cannot follow
            ActionSchema first = new ActionSchema("First", null, "P", "~P^Q");
            ActionSchema second = new ActionSchema("Second", null, "P", "~P^R");
            Assert.Null(Linearize.linearize(new State("P"),
                new List<List<ActionSchema>> { new List<ActionSchema> { first, second } }));
            Assert.Equal(new List<ActionSchema> { first }, Linearize.linearize(new State("P"),
                new List<List<ActionSchema>> { new List<ActionSchema> { first } }));
        }
    }
}
