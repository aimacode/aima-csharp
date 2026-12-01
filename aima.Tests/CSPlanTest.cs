using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.planning;
using aima.core.search.csp;
using aima.core.search.csp.solver;
using Xunit;

namespace aima.test
{
    // ported from test_CSPlan of aima-python's tests/test_planning.py
    /**
     * @author Donato Meoli
     */
    public class CSPlanTest
    {
        private static List<String> names(List<ActionSchema> plan)
        {
            return plan.Select(a => a.getFullName()).ToList();
        }

        // the plan is executable from the initial state and reaches the goal
        private static void assertSolves(PlanningProblem problem, List<ActionSchema> plan)
        {
            Assert.NotNull(plan);
            State state = problem.getInitialState();
            foreach (ActionSchema action in plan)
            {
                Assert.True(state.isApplicable(action), action.getFullName());
                state = state.result(action);
            }
            Assert.True(state.satisfies(problem.getGoal()));
        }

        // Figure 10.7, built here as in aima-python
        private static PlanningProblem haveCakeAndEatCakeToo()
        {
            return new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)^Eaten(Cake)"),
                new ActionSchema("Eat", null, "Have(Cake)", "Eaten(Cake)^~Have(Cake)"),
                new ActionSchema("Bake", null, "~Have(Cake)", "Have(Cake)"));
        }

        [Fact]
        public void SpareTireProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.spareTireProblem();
            List<ActionSchema> plan = CSPlan.csPlan(problem, 3);
            assertSolves(problem, plan);
            Assert.Equal(3, plan.Count);
            Assert.Contains("Remove(Flat, Axle)", names(plan));
            Assert.Contains("Remove(Spare, Trunk)", names(plan));
            Assert.Equal("PutOn(Spare)", names(plan)[2]);
        }

        [Fact]
        public void HaveCakeAndEatCakeTooProblem()
        {
            PlanningProblem problem = haveCakeAndEatCakeToo();
            foreach (var solver in new List<Func<CSP<Variable, int>, Assignment<Variable, int>>>
            {
                csp => ACSearchSolver<Variable, int>.acSearchSolver(csp),
                new ACSolver<Variable, int>().solve,
                new ACSolver<Variable, int>(GacHeuristics.noHeuristic<Variable, int>()).solve,
            })
            {
                List<ActionSchema> plan = CSPlan.csPlan(problem, 2, solver);
                assertSolves(problem, plan);
                Assert.Equal(new List<String> { "Eat()", "Bake()" }, names(plan));
            }
        }

        [Fact]
        public void TooShortAPlanIsNotFound()
        {
            Assert.Null(CSPlan.csPlan(haveCakeAndEatCakeToo(), 1));
        }

        [Fact]
        public void SussmanAnomaly()
        {
            PlanningProblem problem = PlanningProblemFactory.threeBlockTowerProblem();
            List<ActionSchema> plan = CSPlan.csPlan(problem, 3);
            assertSolves(problem, plan);
            Assert.Equal(new List<String> { "MoveToTable(C, A)", "Move(B, Table, C)", "Move(A, Table, B)" }, names(plan));
        }

        [Fact]
        public void AirCargoTransportProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.airCargoTransportProblem();
            List<ActionSchema> plan = CSPlan.csPlan(problem, 6);
            assertSolves(problem, plan);
            Assert.Equal(6, plan.Count);
        }

        [Fact]
        public void NoPlanWithinZeroStepsOrForAnUnreachableStaticGoal()
        {
            Assert.Null(CSPlan.csPlan(haveCakeAndEatCakeToo(), 0));
            // Tire(Axle) is static and false in the initial state
            PlanningProblem spareTire = PlanningProblemFactory.spareTireProblem();
            PlanningProblem impossible = new PlanningProblem(spareTire.getInitialState(), Utils.parse("Tire(Axle)"),
                spareTire.getActionSchemas());
            Assert.Null(CSPlan.csPlan(impossible, 3));
        }

        [Fact]
        public void AGoalWhichAlreadyHoldsGivesTheEmptyPlan()
        {
            PlanningProblem cake = haveCakeAndEatCakeToo();
            PlanningProblem solved = new PlanningProblem(cake.getInitialState(), Utils.parse("Have(Cake)"),
                cake.getActionSchemas());
            // the empty plan, distinct from failure, also when no action is allowed
            foreach (int length in new[] { 0, 1, 3 })
            {
                List<ActionSchema> plan = CSPlan.csPlan(solved, length);
                Assert.NotNull(plan);
                Assert.Empty(plan);
            }
        }
    }
}
