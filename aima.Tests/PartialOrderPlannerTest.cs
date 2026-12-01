using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.planning;
using Xunit;

namespace aima.test
{
    // Ported from aima-python's tests/test_planning.py: the partial-order
    // planner.
    /**
     * @author Donato Meoli
     */
    public class PartialOrderPlannerTest
    {
        [Fact]
        public void FindOpenPrecondition()
        {
            PartialOrderPlanner pop = new PartialOrderPlanner(PlanningProblemFactory.spareTireProblem());
            var open = pop.findOpenPrecondition().Value;
            Assert.Equal(Utils.parse("At(Spare,Axle)")[0], open.precondition);
            Assert.Equal(pop.getFinish(), open.action);
            Assert.Equal("PutOn", open.achievers[0].getName());

            pop = new PartialOrderPlanner(PlanningProblemFactory.socksAndShoesProblem());
            open = pop.findOpenPrecondition().Value;
            // both shoes have a single achiever, the tie is broken by name
            Assert.Equal(Utils.parse("LeftShoeOn")[0], open.precondition);
            Assert.Equal(pop.getFinish(), open.action);
            Assert.Equal("LeftShoe", open.achievers[0].getName());

            pop = new PartialOrderPlanner(PlanningProblemFactory.haveCakeAndEatCakeTooProblem());
            open = pop.findOpenPrecondition().Value;
            // Eaten(Cake) has one achiever, Have(Cake) two (Start and Bake)
            Assert.Equal(Utils.parse("Eaten(Cake)")[0], open.precondition);
            Assert.Equal(pop.getFinish(), open.action);
            Assert.Equal("Eat", open.achievers[0].getName());
        }

        [Fact]
        public void Cyclic()
        {
            Assert.False(PartialOrderPlanner.cyclic(new List<(string, string)>
            {
                ("a", "b"), ("a", "c"), ("b", "c"), ("b", "d"), ("d", "e"), ("e", "c")
            }));
            Assert.True(PartialOrderPlanner.cyclic(new List<(string, string)>
            {
                ("a", "b"), ("a", "c"), ("b", "c"), ("b", "d"), ("d", "e"), ("e", "c"), ("e", "b")
            }));
            Assert.False(PartialOrderPlanner.cyclic(new List<(string, string)>
            {
                ("a", "b"), ("a", "c"), ("b", "c"), ("b", "d"), ("d", "e"), ("e", "c"), ("b", "e"), ("a", "e")
            }));
            Assert.True(PartialOrderPlanner.cyclic(new List<(string, string)>
            {
                ("a", "b"), ("a", "c"), ("b", "c"), ("b", "d"), ("d", "e"), ("e", "c"), ("e", "b"), ("b", "e"), ("a", "e")
            }));
        }

        // AIMA3e Figure 10.13: the partial-order plan for putting on shoes
        // and socks
        [Fact]
        public void PartialOrderPlanOfSocksAndShoes()
        {
            PartialOrderPlanner pop = new PartialOrderPlanner(PlanningProblemFactory.socksAndShoesProblem());
            Assert.True(pop.execute());
            List<List<string>> levels = pop.toposort().Select(level => level.Select(a => a.getName()).ToList()).ToList();
            Assert.Equal(4, levels.Count);
            Assert.Equal(new List<string> { "Start" }, levels[0]);
            Assert.Equal(new List<string> { "LeftSock", "RightSock" }, levels[1]);
            Assert.Equal(new List<string> { "LeftShoe", "RightShoe" }, levels[2]);
            Assert.Equal(new List<string> { "Finish" }, levels[3]);
            // each shoe achieves a goal and each sock the precondition of its shoe
            Assert.Equal(4, pop.getCausalLinks().Count);
        }

        [Fact]
        public void PartialOrderPlannerSolvesTheStandardProblems()
        {
            Func<PlanningProblem>[] factories =
            {
                PlanningProblemFactory.spareTireProblem,
                PlanningProblemFactory.socksAndShoesProblem,
                PlanningProblemFactory.haveCakeAndEatCakeTooProblem,
                PlanningProblemFactory.threeBlockTowerProblem,
                PlanningProblemFactory.airCargoTransportProblem,
                PlanningProblemFactory.shoppingProblem,
                PlanningProblemFactory.simpleBlocksWorldProblem
            };
            foreach (Func<PlanningProblem> factory in factories)
            {
                PlanningProblem problem = factory();
                PartialOrderPlanner pop = new PartialOrderPlanner(problem);
                Assert.True(pop.execute());
                List<ActionSchema> plan = pop.getPlan();
                Assert.NotEmpty(plan);
                Assert.True(Linearize.isExecutable(problem.getInitialState(), plan));
                Assert.True(problem.getInitialState().result(plan).satisfies(problem.getGoal()));
            }
        }

        [Fact]
        public void PartialOrderPlanOfTheCakeProblem()
        {
            PartialOrderPlanner pop = new PartialOrderPlanner(PlanningProblemFactory.haveCakeAndEatCakeTooProblem());
            Assert.True(pop.execute());
            Assert.Equal(new List<string> { "Eat(Cake)", "Bake(Cake)" }, pop.getPlan().Select(a => a.getFullName()).ToList());
        }

        [Fact]
        public void PartialOrderPlanOfAProblemSolvedInTheInitialState()
        {
            PlanningProblem solved = new PlanningProblem(new State("Have(Cake)"), Utils.parse("Have(Cake)"),
                PlanningProblemFactory.haveCakeAndEatCakeTooProblem().getActionSchemas());
            PartialOrderPlanner pop = new PartialOrderPlanner(solved);
            Assert.True(pop.execute());
            Assert.Empty(pop.getPlan());
        }

        [Fact]
        public void PartialOrderPlannerFailsWhenAPreconditionHasNoAchiever()
        {
            // no action, nor the start, makes the cake baked
            PlanningProblem cake = PlanningProblemFactory.haveCakeAndEatCakeTooProblem();
            PlanningProblem problem = new PlanningProblem(cake.getInitialState(), Utils.parse("Baked(Cake)"),
                cake.getActionSchemas());
            PartialOrderPlanner pop = new PartialOrderPlanner(problem);
            Assert.False(pop.execute());
        }
    }
}
