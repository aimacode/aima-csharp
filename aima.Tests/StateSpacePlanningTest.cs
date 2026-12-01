using System.Collections.Generic;
using System.Linq;
using aima.core.logic.planning;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using Xunit;

namespace aima.test
{
    // Ported from aima-python's tests/test_planning.py: the planning problems,
    // ForwardPlan, BackwardPlan and SATPlan.
    /**
     * @author Donato Meoli
     */
    public class StateSpacePlanningTest
    {
        private static List<ActionSchema> ground(PlanningProblem problem, params string[] fullNames)
        {
            return fullNames.Select(n => problem.getPropositionalisedActions().Single(a => a.getFullName() == n)).ToList();
        }

        private static List<string> names(List<ActionSchema> plan)
        {
            return plan.Select(a => a.getFullName()).ToList();
        }

        private static bool reachesGoal(PlanningProblem problem, List<ActionSchema> plan)
        {
            return Linearize.isExecutable(problem.getInitialState(), plan)
                    && problem.getInitialState().result(plan).satisfies(problem.getGoal());
        }

        private static List<ActionSchema> forwardPlan(PlanningProblem problem)
        {
            ForwardPlan search = new ForwardPlan(problem);
            return ForwardPlan.toPlan(new AStarSearch(new GraphSearch(), search.getHeuristicFunction()).search(search));
        }

        private static List<ActionSchema> backwardPlan(PlanningProblem problem)
        {
            BackwardPlan search = new BackwardPlan(problem);
            return BackwardPlan.toPlan(new AStarSearch(new GraphSearch(), search.getHeuristicFunction()).search(search));
        }

        // The max-level heuristic of the planning graph (section 11.3)

        [Fact]
        public void MaxLevelHeuristicOfTheSocksAndShoesProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.socksAndShoesProblem();
            var levels = MaxLevelHeuristic.literalLevels(problem.getClosedWorldLiterals(problem.getInitialState()),
                problem.getReachableActions());
            // the socks at level 1, the shoes, which need them, at level 2
            Assert.Equal(1, levels[Utils.parse("RightSockOn")[0]]);
            Assert.Equal(1, levels[Utils.parse("LeftSockOn")[0]]);
            Assert.Equal(2, levels[Utils.parse("RightShoeOn")[0]]);
            Assert.Equal(2, levels[Utils.parse("LeftShoeOn")[0]]);
            Assert.Equal(2.0, MaxLevelHeuristic.maxLevel(levels, problem.getGoal()));
            Assert.Equal(1.0, MaxLevelHeuristic.maxLevel(levels, Utils.parse("RightSockOn^LeftSockOn")));
            Assert.Equal(0.0, MaxLevelHeuristic.maxLevel(levels, Utils.parse("")));
            // a literal that never appears
            Assert.Equal(double.PositiveInfinity, MaxLevelHeuristic.maxLevel(levels, Utils.parse("RightShoeOn^Barefoot")));
            // in the goal state the heuristic is 0, and it never overestimates
            // the 4 steps of the optimal plan
            Assert.Equal(0.0, ForwardPlanHeuristic(problem, problem.getInitialState().result(
                ground(problem, "RightSock()", "RightShoe()", "LeftSock()", "LeftShoe()"))));
            Assert.True(ForwardPlanHeuristic(problem, problem.getInitialState()) <= 4);
        }

        private static double ForwardPlanHeuristic(PlanningProblem problem, State state)
        {
            return new ForwardPlan(problem).getHeuristicFunction().h(state);
        }

        // The planning problems

        [Fact]
        public void HaveCakeAndEatCakeTooProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            Assert.False(problem.getInitialState().satisfies(problem.getGoal()));
            Assert.False(reachesGoal(problem, ground(problem, "Eat(Cake)")));
            Assert.True(reachesGoal(problem, ground(problem, "Eat(Cake)", "Bake(Cake)")));
            // Bake needs the cake to be eaten first
            Assert.False(reachesGoal(problem, ground(problem, "Bake(Cake)", "Eat(Cake)")));
        }

        [Fact]
        public void SimpleBlocksWorldProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.simpleBlocksWorldProblem();
            Assert.False(reachesGoal(problem, ground(problem, "ToTable(A, B)", "FromTable(B, A)")));
            Assert.True(reachesGoal(problem, ground(problem, "ToTable(A, B)", "FromTable(B, A)", "FromTable(C, B)")));
        }

        [Fact]
        public void ShoppingProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.shoppingProblem();
            Assert.False(reachesGoal(problem, ground(problem,
                    "Go(Home, HW)", "Buy(Drill, HW)", "Go(HW, SM)", "Buy(Banana, SM)")));
            Assert.True(reachesGoal(problem, ground(problem,
                    "Go(Home, SM)", "Buy(Banana, SM)", "Buy(Milk, SM)", "Go(SM, HW)", "Buy(Drill, HW)")));
            Assert.True(reachesGoal(problem, ground(problem,
                    "Go(Home, HW)", "Buy(Drill, HW)", "Go(HW, SM)", "Buy(Banana, SM)", "Buy(Milk, SM)")));
        }

        [Fact]
        public void SocksAndShoesProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.socksAndShoesProblem();
            Assert.False(reachesGoal(problem, ground(problem, "RightSock()", "RightShoe()", "LeftSock()")));
            Assert.True(reachesGoal(problem, ground(problem, "RightSock()", "RightShoe()", "LeftSock()", "LeftShoe()")));
            // a shoe cannot go on before its sock
            Assert.False(Linearize.isExecutable(problem.getInitialState(), ground(problem, "LeftShoe()")));
        }

        [Fact]
        public void LogisticsProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.logisticsProblem("In(C2,D3)^In(C3,D3)");
            Assert.False(reachesGoal(problem, ground(problem, "PutDown(R1, C1, D1)", "PickUp(R1, C2, D1)",
                    "Move(R1, D1, D3)", "PutDown(R1, C2, D3)", "Move(R1, D3, D2)", "PickUp(R1, C3, D2)",
                    "Move(R1, D2, D3)")));
            Assert.True(reachesGoal(problem, ground(problem, "PutDown(R1, C1, D1)", "PickUp(R1, C2, D1)",
                    "Move(R1, D1, D3)", "PutDown(R1, C2, D3)", "Move(R1, D3, D2)", "PickUp(R1, C3, D2)",
                    "Move(R1, D2, D3)", "PutDown(R1, C3, D3)")));
        }

        [Fact]
        public void SussmanAnomalyFromTheBlocksWorldGenerator()
        {
            PlanningProblem problem = PlanningProblemFactory.blocksWorldProblem(
                    "On(C,A)^On(A,Table)^On(B,Table)^Clear(C)^Clear(B)", "On(A,B)^On(B,C)", "A", "B", "C");
            Assert.True(reachesGoal(problem, ground(problem, "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)")));
        }

        [Fact]
        public void ReachableActions()
        {
            Assert.Equal(8, PlanningProblemFactory.spareTireProblem().getReachableActions().Count);
            Assert.Equal(20, PlanningProblemFactory.airCargoTransportProblem().getReachableActions().Count);
            Assert.Equal(2, PlanningProblemFactory.haveCakeAndEatCakeTooProblem().getReachableActions().Count);
            Assert.Equal(4, PlanningProblemFactory.socksAndShoesProblem().getReachableActions().Count);
            Assert.Equal(12, PlanningProblemFactory.simpleBlocksWorldProblem().getReachableActions().Count);
            Assert.Equal(18, PlanningProblemFactory.threeBlockTowerProblem().getReachableActions().Count);
            Assert.Equal(9, PlanningProblemFactory.shoppingProblem().getReachableActions().Count);
        }

        // FORWARD-PLAN (section 10.2.1)

        [Fact]
        public void ForwardPlanSolvesTheSpareTireProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.spareTireProblem();
            List<ActionSchema> plan = forwardPlan(problem);
            Assert.Equal(3, plan.Count);
            Assert.Contains("Remove(Flat, Axle)", names(plan));
            Assert.Contains("Remove(Spare, Trunk)", names(plan));
            Assert.Equal("PutOn(Spare)", plan[2].getFullName());
            Assert.True(reachesGoal(problem, plan));
        }

        [Fact]
        public void ForwardPlanSolvesTheStandardProblems()
        {
            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" },
                    names(forwardPlan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem())));
            Assert.Equal(new List<string> { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" },
                    names(forwardPlan(PlanningProblemFactory.threeBlockTowerProblem())));
            Assert.Equal(new List<string> { "ToTable(A, B)", "FromTable(B, A)", "FromTable(C, B)" },
                    names(forwardPlan(PlanningProblemFactory.simpleBlocksWorldProblem())));

            PlanningProblem airCargo = PlanningProblemFactory.airCargoTransportProblem();
            List<ActionSchema> airCargoPlan = forwardPlan(airCargo);
            Assert.Equal(6, airCargoPlan.Count);
            Assert.True(reachesGoal(airCargo, airCargoPlan));

            PlanningProblem shopping = PlanningProblemFactory.shoppingProblem();
            List<ActionSchema> shoppingPlan = forwardPlan(shopping);
            Assert.Equal(5, shoppingPlan.Count);
            Assert.Contains("Buy(Banana, SM)", names(shoppingPlan));
            Assert.Contains("Buy(Milk, SM)", names(shoppingPlan));
            Assert.Contains("Buy(Drill, HW)", names(shoppingPlan));
            Assert.True(reachesGoal(shopping, shoppingPlan));
        }

        // BACKWARD-PLAN (section 10.2.2)

        [Fact]
        public void BackwardPlanRegressesTheGoal()
        {
            PlanningProblem problem = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            State goal = new State(problem.getGoal());
            ActionSchema eat = ground(problem, "Eat(Cake)")[0];
            ActionSchema bake = ground(problem, "Bake(Cake)")[0];
            // Eat achieves Eaten(Cake) but deletes Have(Cake)
            Assert.False(BackwardPlan.isRelevant(eat, goal));
            Assert.True(BackwardPlan.isRelevant(bake, goal));
            Assert.Equal(new State("Eaten(Cake)^~Have(Cake)"), BackwardPlan.regress(goal, bake));
        }

        [Fact]
        public void BackwardPlanSolvesTheStandardProblems()
        {
            PlanningProblem spareTire = PlanningProblemFactory.spareTireProblem();
            List<ActionSchema> spareTirePlan = backwardPlan(spareTire);
            Assert.Equal(3, spareTirePlan.Count);
            Assert.Contains("Remove(Flat, Axle)", names(spareTirePlan));
            Assert.Contains("Remove(Spare, Trunk)", names(spareTirePlan));
            Assert.True(reachesGoal(spareTire, spareTirePlan));

            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" },
                    names(backwardPlan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem())));
            Assert.Equal(new List<string> { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" },
                    names(backwardPlan(PlanningProblemFactory.threeBlockTowerProblem())));
            Assert.Equal(new List<string> { "ToTable(A, B)", "FromTable(B, A)", "FromTable(C, B)" },
                    names(backwardPlan(PlanningProblemFactory.simpleBlocksWorldProblem())));

            PlanningProblem airCargo = PlanningProblemFactory.airCargoTransportProblem();
            List<ActionSchema> airCargoPlan = backwardPlan(airCargo);
            Assert.Equal(6, airCargoPlan.Count);
            Assert.True(reachesGoal(airCargo, airCargoPlan));

            PlanningProblem shopping = PlanningProblemFactory.shoppingProblem();
            List<ActionSchema> shoppingPlan = backwardPlan(shopping);
            Assert.Equal(5, shoppingPlan.Count);
            Assert.True(reachesGoal(shopping, shoppingPlan));
        }

        // SATPLAN (section 10.4.1)

        [Fact]
        public void SATPlanSolvesTheStandardProblems()
        {
            SATPlanner planner = new SATPlanner();

            PlanningProblem spareTire = PlanningProblemFactory.spareTireProblem();
            List<ActionSchema> spareTirePlan = planner.plan(spareTire, 3);
            Assert.Equal(3, spareTirePlan.Count);
            Assert.Contains("Remove(Flat, Axle)", names(spareTirePlan));
            Assert.Contains("Remove(Spare, Trunk)", names(spareTirePlan));
            Assert.True(reachesGoal(spareTire, spareTirePlan));

            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" },
                    names(planner.plan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem(), 2)));
            Assert.Equal(new List<string> { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" },
                    names(planner.plan(PlanningProblemFactory.threeBlockTowerProblem(), 3)));
            Assert.Equal(new List<string> { "ToTable(A, B)", "FromTable(B, A)", "FromTable(C, B)" },
                    names(planner.plan(PlanningProblemFactory.simpleBlocksWorldProblem(), 3)));
        }

        [Fact]
        public void SATPlanWithTheCDCLSolver()
        {
            SATPlanner planner = new SATPlanner(new aima.core.logic.propositional.inference.CDCL());
            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" },
                    names(planner.plan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem(), 2)));
            PlanningProblem spareTire = PlanningProblemFactory.spareTireProblem();
            List<ActionSchema> spareTirePlan = planner.plan(spareTire, 3);
            Assert.Equal(3, spareTirePlan.Count);
            Assert.True(reachesGoal(spareTire, spareTirePlan));
            Assert.Null(planner.plan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem(), 1));
        }

        [Fact]
        public void SATPlanFailsWithTooFewSteps()
        {
            Assert.Null(new SATPlanner().plan(PlanningProblemFactory.haveCakeAndEatCakeTooProblem(), 1));
            // the empty plan when the initial state satisfies the goal
            PlanningProblem problem = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)"),
                    PlanningProblemFactory.haveCakeAndEatCakeTooProblem().getActionSchemas());
            Assert.Empty(new SATPlanner().plan(problem, 2));
        }

        [Fact]
        public void PlannersReturnTheEmptyPlanWhenTheGoalHoldsInitially()
        {
            PlanningProblem cake = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            PlanningProblem solved = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)"), cake.getActionSchemas());
            Assert.Empty(forwardPlan(solved));
            Assert.Empty(backwardPlan(solved));
            // the empty goal holds everywhere
            Assert.Empty(forwardPlan(new PlanningProblem(new State("Have(Cake)"), Utils.parse(""), cake.getActionSchemas())));
        }

        [Fact]
        public void ForwardPlanFailsOnAnUnsolvableProblem()
        {
            // eating without baking cannot give both
            PlanningProblem problem = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)^Eaten(Cake)"),
                new ActionSchema("Eat", null, "Have(Cake)", "Eaten(Cake)^~Have(Cake)"));
            Assert.True(aima.core.search.framework.SearchUtils.isFailure(
                new aima.core.search.uninformed.BreadthFirstSearch().search(new ForwardPlan(problem))));
        }

        // edge cases of the problems of chapter 11

        private static bool unsolvable(PlanningProblem problem)
        {
            return aima.core.search.framework.SearchUtils.isFailure(
                new aima.core.search.uninformed.BreadthFirstSearch().search(new ForwardPlan(problem)));
        }

        [Fact]
        public void AirCargoTransportProblemAlreadySolvedOrUnsolvable()
        {
            PlanningProblem cargo = PlanningProblemFactory.airCargoTransportProblem();
            PlanningProblem solved = new PlanningProblem(cargo.getInitialState(), Utils.parse("At(C1,SFO)^At(C2,JFK)"),
                cargo.getActionSchemas());
            Assert.Empty(forwardPlan(solved));
            Assert.Empty(backwardPlan(solved));
            // a cargo is loaded only into a plane
            Assert.True(unsolvable(new PlanningProblem(cargo.getInitialState(), Utils.parse("In(C1,C2)"),
                cargo.getActionSchemas())));
        }

        [Fact]
        public void SpareTireProblemAlreadySolved()
        {
            PlanningProblem tire = PlanningProblemFactory.spareTireProblem();
            PlanningProblem solved = new PlanningProblem(tire.getInitialState(), Utils.parse("At(Flat,Axle)"),
                tire.getActionSchemas());
            Assert.Empty(forwardPlan(solved));
            Assert.Empty(backwardPlan(solved));
            Assert.Empty(new SATPlanner().plan(solved, 0));
        }

        [Fact]
        public void BlocksWorldAlreadySolvedOrUnsolvable()
        {
            const string initial = "On(A,Table)^On(B,Table)^Clear(A)^Clear(B)";
            Assert.Empty(forwardPlan(PlanningProblemFactory.blocksWorldProblem(initial, "On(A,Table)", "A", "B")));
            // C is not a block: nothing can be put on it
            Assert.True(unsolvable(PlanningProblemFactory.blocksWorldProblem(initial, "On(A,C)", "A", "B")));
        }

        [Fact]
        public void BackwardPlanFailsOnAnUnsolvableProblem()
        {
            // eating without baking cannot give both: the search fails, which is
            // distinct from the empty plan
            PlanningProblem problem = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)^Eaten(Cake)"),
                new ActionSchema("Eat", null, "Have(Cake)", "Eaten(Cake)^~Have(Cake)"));
            BackwardPlan search = new BackwardPlan(problem);
            Assert.True(aima.core.search.framework.SearchUtils.isFailure(
                new AStarSearch(new GraphSearch(), search.getHeuristicFunction()).search(search)));
        }

        [Fact]
        public void SATPlanWithAHorizonOfZero()
        {
            // T_max = 0 admits only the empty plan
            PlanningProblem cake = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            Assert.Null(new SATPlanner().plan(cake, 0));
            PlanningProblem solved = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)"),
                cake.getActionSchemas());
            List<ActionSchema> plan = new SATPlanner().plan(solved, 0);
            Assert.NotNull(plan);
            Assert.Empty(plan);
        }
    }
}
