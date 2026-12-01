using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;
using aima.core.logic.planning;
using aima.core.logic.planning.hierarchicalsearch;
using aima.core.logic.planning.scheduling;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class PlanningTest
    {
        private static ActionSchema ground(PlanningProblem problem, string fullName)
        {
            return problem.getPropositionalisedActions().Single(a => a.getFullName() == fullName);
        }

        private static List<string> names(List<ActionSchema> plan)
        {
            return plan.Select(a => a.getFullName()).ToList();
        }

        // States and action schemas

        [Fact]
        public void StatesAreSetsOfFluents()
        {
            State state = new State("At(C1,SFO)^At(C2,JFK)^At(P1,SFO)^At(P2,JFK)"
                    + "^Cargo(C1)^Cargo(C2)^Plane(P1)^Plane(P2)^Airport(JFK)^Airport(SFO)");
            Literal atP1SFO = new Literal(new Predicate("At", new List<Term> { new Constant("P1"), new Constant("SFO") }));
            Literal atP1JFK = new Literal(new Predicate("At", new List<Term> { new Constant("P1"), new Constant("JFK") }));
            Assert.Contains(atP1SFO, state.getFluents());
            Assert.Contains(new Literal(new Predicate("Cargo", new List<Term> { new Constant("C1") })), state.getFluents());
            Assert.DoesNotContain(atP1JFK, state.getFluents());
            Assert.Equal(new State("Airport(SFO)^Airport(JFK)"), new State("Airport(JFK)^Airport(SFO)"));
            Assert.Equal(new State("Airport(SFO)^Airport(JFK)").GetHashCode(), new State("Airport(JFK)^Airport(SFO)").GetHashCode());
        }

        [Fact]
        public void ResultOfApplicableActions()
        {
            State initState = new State("At(C1,SFO)^At(C2,JFK)^At(P1,SFO)^At(P2,JFK)"
                    + "^Cargo(C1)^Cargo(C2)^Plane(P1)^Plane(P2)^Airport(JFK)^Airport(SFO)");
            State finalState = new State("At(C1,SFO)^At(C2,JFK)^At(P1,JFK)^At(P2,JFK)"
                    + "^Cargo(C1)^Cargo(C2)^Plane(P1)^Plane(P2)^Airport(JFK)^Airport(SFO)");
            ActionSchema flyActionOne = new ActionSchema("Fly", null,
                    "At(P1,SFO)^Plane(P1)^Airport(SFO)^Airport(JFK)", "~At(P1,SFO)^At(P1,JFK)");
            ActionSchema flyActionTwo = new ActionSchema("Fly", null,
                    "At(P1,JFK)^Plane(P1)^Airport(SFO)^Airport(JFK)", "~At(P1,JFK)^At(P1,SFO)");
            Assert.True(initState.isApplicable(flyActionOne));
            Assert.False(initState.isApplicable(flyActionTwo));
            // RESULT(s, a) is defined only for an applicable a (section 11.1):
            // an action whose preconditions do not hold is a failure
            Assert.Throws<ArgumentException>(() => initState.result(flyActionTwo));
            Assert.Throws<ArgumentException>(() => initState.result(new List<ActionSchema> { flyActionTwo, flyActionOne }));
            Assert.Equal(finalState, initState.result(flyActionOne));
            Assert.Equal(initState, initState.result(flyActionOne).result(flyActionTwo));
        }

        [Fact]
        public void ActionSchemasCompareTheirConjunctionsAsSets()
        {
            Assert.Equal(new ActionSchema("Taxi", null, "At(Home)^Have(Cash)", "~At(Home)^At(SFO)"),
                    new ActionSchema("Taxi", null, "Have(Cash)^At(Home)", "At(SFO)^~At(Home)"));
            Assert.NotEqual(new ActionSchema("Taxi", null, "At(Home)", "~At(Home)^At(SFO)"),
                    new ActionSchema("Taxi", null, "At(Home)", "At(SFO)"));
        }

        // AIR-CARGO-TRANSPORT-PROBLEM (Figure 11.1)

        [Fact]
        public void AirCargoTransportProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.airCargoTransportProblem();
            Assert.Equal(3, problem.getActionSchemas().Count);
            Assert.Equal(6, problem.getProblemConstants().Count);
            // 3 schemas of 3 variables over 6 constants
            Assert.Equal(3 * 6 * 5 * 4, problem.getPropositionalisedActions().Count);

            List<ActionSchema> plan = new List<ActionSchema>
            {
                ground(problem, "Load(C1, P1, SFO)"), ground(problem, "Fly(P1, SFO, JFK)"),
                ground(problem, "Unload(C1, P1, JFK)"), ground(problem, "Load(C2, P2, JFK)"),
                ground(problem, "Fly(P2, JFK, SFO)"), ground(problem, "Unload(C2, P2, SFO)")
            };
            State state = problem.getInitialState();
            foreach (ActionSchema action in plan)
            {
                Assert.True(state.isApplicable(action), action.getFullName());
                state = state.result(action);
            }
            Assert.True(state.satisfies(problem.getGoal()));
            Assert.False(problem.getInitialState().isApplicable(ground(problem, "Fly(P1, JFK, SFO)")));
        }

        // SPARE-TIRE-PROBLEM (Figure 11.2)

        [Fact]
        public void SpareTireProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.spareTireProblem();
            Assert.Equal(new State("Tire(Flat)^Tire(Spare)^At(Flat,Axle)^At(Spare,Trunk)"), problem.getInitialState());
            Assert.Equal(Utils.parse("At(Spare,Axle)"), problem.getGoal());
            Assert.Equal(3, problem.getActionSchemas().Count);
            Assert.True(problem.getActionSchemas().Contains(new ActionSchema("PutOn",
                    new List<Term> { new Variable("t") }, "Tire(t)^At(t,Ground)^~At(Flat,Axle)^~At(Spare,Axle)",
                    "~At(t,Ground)^At(t,Axle)")));
            List<Constant> constants = problem.getProblemConstants();
            Assert.Equal(5, constants.Count);
            foreach (string constant in new[] { "Spare", "Ground", "Trunk", "Flat", "Axle" })
            {
                Assert.Contains(new Constant(constant), constants);
            }

            // the shortest plans are found by hierarchical search with [Act]
            List<ActionSchema> solution = new HierarchicalSearchAlgorithm().hierarchicalSearch(problem);
            Assert.NotNull(solution);
            Assert.Equal(3, solution.Count);
            Assert.Equal("PutOn(Spare)", solution[2].getFullName());
            Assert.True(problem.getInitialState().result(solution).satisfies(problem.getGoal()));
        }

        // BLOCKS-WORLD (Figure 11.4)

        [Fact]
        public void ThreeBlockTowerProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.threeBlockTowerProblem();
            List<ActionSchema> solution = new List<ActionSchema>
            {
                ground(problem, "MoveToTable(C, A)"), ground(problem, "Move(B, Table, C)"),
                ground(problem, "Move(A, Table, B)")
            };
            State state = problem.getInitialState();
            Assert.False(state.satisfies(problem.getGoal()));
            Assert.True(state.result(solution).satisfies(problem.getGoal()));
            // a block cannot be moved onto the table with Move
            Assert.False(problem.getInitialState().isApplicable(ground(problem, "Move(C, A, Table)")));

            // the solution of the figure is the only one of 3 actions
            Assert.Equal(names(solution), names(new HierarchicalSearchAlgorithm().hierarchicalSearch(problem)));
        }

        // REFINEMENT-HIGH-LEVEL-ACTIONS (Figure 11.7) and HIERARCHICAL-SEARCH (Figure 11.8)

        [Fact]
        public void HierarchicalSearchWithAct()
        {
            ActionSchema taxiAction = new ActionSchema("Taxi", null, "At(Home)", "~At(Home)^At(SFO)");
            List<ActionSchema> solution = new HierarchicalSearchAlgorithm()
                    .hierarchicalSearch(PlanningProblemFactory.goHomeToSFOProblem());
            Assert.Equal(new[] { taxiAction }, solution);
        }

        [Fact]
        public void HierarchicalSearchWithTheRefinementsOfGo()
        {
            PlanningProblem problem = PlanningProblemFactory.goHomeToSFOProblem();
            HighLevelAction go = PlanningProblemFactory.getHlaGoHomeToSFO(problem);
            Assert.Equal("Go(Home, SFO)", go.getFullName());
            Assert.Equal(2, go.getRefinements().Count);

            HierarchicalSearchAlgorithm search = new HierarchicalSearchAlgorithm();
            // both refinements start with an action applicable at home
            Assert.Equal(2, search.refinements(go, problem.getInitialState()).Count);
            Assert.Empty(search.refinements(go, new State("At(SFO)")));
            // the plans are searched breadth first, and the refinements in their order
            List<ActionSchema> solution = search.hierarchicalSearch(problem, new List<ActionSchema> { go });
            Assert.Equal(new[] { "Drive", "Shuttle" }, solution.Select(a => a.getName()));
            Assert.Null(search.hierarchicalSearch(problem, new List<ActionSchema>()));
        }

        // ANGELIC-SEARCH (Figure 11.11)

        private static readonly ActionSchema taxi = new ActionSchema("Taxi", null,
                "At(Home)", "At(SFO)^~At(Home)^~Have(Cash)");
        private static readonly ActionSchema drive = new ActionSchema("Drive", null,
                "At(Home)^Have(Car)", "At(SFOLongTermParking)^~At(Home)");
        private static readonly ActionSchema shuttle = new ActionSchema("Shuttle", null,
                "At(SFOLongTermParking)", "At(SFO)^~At(SFOLongTermParking)");

        // the problem of aima-python: go to SFO, keeping the cash
        private static PlanningProblem keepTheCashProblem()
        {
            return new PlanningProblem(new State("At(Home)^Have(Cash)^Have(Car)"), Utils.parse("At(SFO)^Have(Cash)"),
                    taxi, drive, shuttle);
        }

        private static AngelicHighLevelAction angelicGo(params List<ActionSchema>[] refinements)
        {
            return new AngelicHighLevelAction("Go", null, "At(Home)", "$+At(SFO)^$-At(Home)",
                    "At(Home)", "$+At(SFO)^~At(Home)", refinements.ToList());
        }

        [Fact]
        public void AngelicDescriptionsExpandIntoTheirPossibleEffects()
        {
            AngelicHighLevelAction h = new AngelicHighLevelAction("h", null, "", "$+A^$$B", "", "A^~B", null);
            AngelicSearchAlgorithm search = new AngelicSearchAlgorithm();
            List<ActionSchema> plan = new List<ActionSchema> { h };
            // optimistic: A & B, A & ~B, A, B, ~B, nothing
            ISet<State> reachable = search.reachOptimistic(new State("B"), plan);
            Assert.Equal(4, reachable.Count);
            Assert.True(reachable.Contains(new State("A^B")));
            Assert.True(reachable.Contains(new State("A")));
            Assert.True(reachable.Contains(new State("B")));
            Assert.True(reachable.Contains(new State(new List<Literal>())));
            ISet<State> guaranteed = search.reachPessimistic(new State("B"), plan);
            Assert.Single(guaranteed);
            Assert.True(guaranteed.Contains(new State("A")));
        }

        [Fact]
        public void ReachableSetsApplyEachStepOnce()
        {
            // the drive needs At(Home), which the taxi has left
            AngelicSearchAlgorithm search = new AngelicSearchAlgorithm();
            State home = new State("At(Home)^Have(Cash)^Have(Car)");
            Assert.Single(search.reachOptimistic(home, new List<ActionSchema> { taxi }));
            Assert.Empty(search.reachOptimistic(home, new List<ActionSchema> { taxi, drive }));
            Assert.True(search.isPrimitive(new List<ActionSchema> { taxi, drive }));
            Assert.False(search.isPrimitive(new List<ActionSchema> { taxi, angelicGo() }));
        }

        [Fact]
        public void AngelicSearchRefinesTheHLAThatWorks()
        {
            AngelicHighLevelAction go = angelicGo(new List<ActionSchema> { drive, shuttle },
                    new List<ActionSchema> { taxi });
            List<ActionSchema> initialPlan = new List<ActionSchema> { go };
            AngelicSearchAlgorithm search = new AngelicSearchAlgorithm();
            Assert.False(search.makingProgress(initialPlan, initialPlan));
            // the taxi takes the cash
            List<ActionSchema> solution = search.angelicSearch(keepTheCashProblem(), initialPlan);
            Assert.Equal(new[] { "Drive", "Shuttle" }, solution.Select(a => a.getName()));
        }

        [Fact]
        public void AngelicSearchDecomposesAGuaranteedPlan()
        {
            // Go refines to [Bus, Metro], where Metro is an HLA which refines to
            // Metro1 or Metro2, or to [Taxi]
            ActionSchema bus = new ActionSchema("Bus", null, "At(Home)", "At(MetroStop)^~At(Home)");
            ActionSchema metro1 = new ActionSchema("Metro1", null, "At(MetroStop)", "At(SFO)^~At(MetroStop)");
            ActionSchema metro2 = new ActionSchema("Metro2", null, "At(MetroStop)", "At(SFO)^~At(MetroStop)");
            HighLevelAction metro = new HighLevelAction("Metro", null, "At(MetroStop)", "At(SFO)^~At(MetroStop)",
                    new List<List<ActionSchema>> { new List<ActionSchema> { metro1 }, new List<ActionSchema> { metro2 } });
            ActionSchema taxiWithCash = new ActionSchema("Taxi", null,
                    "At(Home)^Have(Cash)", "At(SFO)^~At(Home)^~Have(Cash)");
            AngelicHighLevelAction go = angelicGo(new List<ActionSchema> { bus, metro },
                    new List<ActionSchema> { taxiWithCash });
            PlanningProblem problem = new PlanningProblem(new State("At(Home)^Have(Cash)^Have(Car)"),
                    Utils.parse("At(SFO)^Have(Cash)"), bus, metro, taxiWithCash);

            List<ActionSchema> solution = new AngelicSearchAlgorithm().angelicSearch(problem, new List<ActionSchema> { go });
            Assert.Equal(new[] { "Bus", "Metro1" }, solution.Select(a => a.getName()));
            Assert.True(problem.getInitialState().result(solution).satisfies(problem.getGoal()));
        }

        [Fact]
        public void AngelicSearchFailsWhenNoRefinementReachesTheGoal()
        {
            AngelicHighLevelAction go = angelicGo(new List<ActionSchema> { taxi });
            Assert.Null(new AngelicSearchAlgorithm().angelicSearch(keepTheCashProblem(), new List<ActionSchema> { go }));
        }

        // JOB-SHOP-SCHEDULING-PROBLEM (Figure 11.13)

        [Fact]
        public void JobShopScheduling()
        {
            JobShopSchedulingProblem problem = JobShopSchedulingProblem.jobShopProblem();
            Assert.Equal(2, problem.getJobs().Count);
            Assert.Equal(new[] { 30, 30, 10 }, problem.getJobs()[0].Select(a => a.getDuration()));
            Assert.Equal(new[] { 60, 15, 10 }, problem.getJobs()[1].Select(a => a.getDuration()));
            Assert.Equal(6, problem.getActionSchemas().Count);

            // the wheels of a car go on after its engine
            Assert.Throws<System.InvalidOperationException>(() => problem.act(problem.getJobs()[0][1]));
            Assert.False(problem.goalTest());
            foreach (ResourceAction action in problem.getJobs()[1].Concat(problem.getJobs()[0]))
            {
                problem.act(action);
            }
            Assert.True(problem.goalTest());
            Assert.Equal(500 - 2 * 20, problem.getResources()["LugNuts"]);
            // an action is not done twice
            Assert.Throws<System.InvalidOperationException>(() => problem.act(problem.getJobs()[0][0]));
        }

        [Fact]
        public void TheEmptyPlanReachesOnlyItsStartState()
        {
            AngelicSearchAlgorithm search = new AngelicSearchAlgorithm();
            State home = new State("At(Home)^Have(Cash)^Have(Car)");
            ISet<State> optimistic = search.reachOptimistic(home, new List<ActionSchema>());
            Assert.Single(optimistic);
            Assert.Contains(home, optimistic);
            Assert.Single(search.reachPessimistic(home, new List<ActionSchema>()));
            Assert.True(search.isPrimitive(new List<ActionSchema>()));
            // an HLA whose precondition fails reaches nothing
            Assert.Empty(search.reachOptimistic(new State("At(SFO)"), new List<ActionSchema> { angelicGo() }));
        }

        // edge cases

        [Fact]
        public void RefinementsOfAnHlaInAStateItDoesNotKnow()
        {
            // no refinement starts with an action applicable At(Moon), and an
            // HLA without refinements has none at all: the search fails
            PlanningProblem problem = PlanningProblemFactory.goHomeToSFOProblem();
            HighLevelAction go = PlanningProblemFactory.getHlaGoHomeToSFO(problem);
            HierarchicalSearchAlgorithm search = new HierarchicalSearchAlgorithm();
            Assert.Empty(search.refinements(go, new State("At(Moon)")));
            HighLevelAction fly = new HighLevelAction("Fly", null, "At(Home)", "At(Moon)", new List<List<ActionSchema>>());
            Assert.Empty(search.refinements(fly, problem.getInitialState()));
            Assert.Null(search.hierarchicalSearch(problem, new List<ActionSchema> { fly }));
        }

        [Fact]
        public void HierarchicalAndAngelicSearchWhenTheGoalHoldsInitially()
        {
            PlanningProblem home = PlanningProblemFactory.goHomeToSFOProblem();
            PlanningProblem solved = new PlanningProblem(home.getInitialState(), Utils.parse("At(Home)"),
                home.getActionSchemas());
            List<ActionSchema> plan = new HierarchicalSearchAlgorithm().hierarchicalSearch(solved);
            Assert.NotNull(plan);
            Assert.Empty(plan);
            // the empty plan is primitive and REACH+ of it is the initial state
            PlanningProblem cash = new PlanningProblem(new State("At(Home)^Have(Cash)^Have(Car)"),
                Utils.parse("Have(Cash)"), taxi, drive, shuttle);
            plan = new AngelicSearchAlgorithm().angelicSearch(cash, new List<ActionSchema>());
            Assert.NotNull(plan);
            Assert.Empty(plan);
        }

        [Fact]
        public void JobShopSchedulingWithoutJobs()
        {
            var problem = new JobShopSchedulingProblem(new State("Car(C1)"), Utils.parse(""),
                new List<List<ResourceAction>>(), new Dictionary<string, int> { ["Inspectors"] = 1 });
            Assert.Empty(problem.getJobs());
            Assert.Empty(problem.getActionSchemas());
            Assert.True(problem.goalTest());
            Assert.Equal(1, problem.getResources()["Inspectors"]);
        }

        [Fact]
        public void JobShopSchedulingOfASingleAction()
        {
            ResourceAction inspect = new ResourceAction("Inspect1", "~Inspected(C1)", "Inspected(C1)", 10,
                new Dictionary<string, int> { ["Inspectors"] = 1 }, new Dictionary<string, int> { ["Forms"] = 1 });
            var problem = new JobShopSchedulingProblem(new State("Car(C1)"), Utils.parse("Inspected(C1)"),
                new List<List<ResourceAction>> { new List<ResourceAction> { inspect } },
                new Dictionary<string, int> { ["Inspectors"] = 1, ["Forms"] = 1 });
            Assert.False(problem.goalTest());
            problem.act(inspect);
            Assert.True(problem.goalTest());
            // a resource used is given back, one consumed is not
            Assert.Equal(1, problem.getResources()["Inspectors"]);
            Assert.Equal(0, problem.getResources()["Forms"]);
        }

        [Fact]
        public void JobShopSchedulingWithoutEnoughResources()
        {
            // the wheels need 20 lug nuts and only 10 are there
            ResourceAction wheels = new ResourceAction("AddWheels1", "~Has(C1,W1)", "Has(C1,W1)", 30,
                new Dictionary<string, int> { ["WheelStations"] = 1 }, new Dictionary<string, int> { ["LugNuts"] = 20 });
            var problem = new JobShopSchedulingProblem(new State("Car(C1)"), Utils.parse("Has(C1,W1)"),
                new List<List<ResourceAction>> { new List<ResourceAction> { wheels } },
                new Dictionary<string, int> { ["WheelStations"] = 1, ["LugNuts"] = 10 });
            Assert.Throws<InvalidOperationException>(() => problem.act(wheels));
            Assert.False(problem.goalTest());
            Assert.Equal(10, problem.getResources()["LugNuts"]);
            // nor is there a station for the wheels
            var noStation = new JobShopSchedulingProblem(new State("Car(C1)"), Utils.parse("Has(C1,W1)"),
                new List<List<ResourceAction>> { new List<ResourceAction> { wheels } },
                new Dictionary<string, int> { ["LugNuts"] = 500 });
            Assert.Throws<InvalidOperationException>(() => noStation.act(wheels));
        }
    }
}
