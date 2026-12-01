using System.Collections.Generic;
using System.Linq;
using aima.core.logic.planning;
using aima.core.logic.planning.hierarchicalsearch;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class MultiagentPlanningTest
    {
        private static ActionSchema ground(PlanningProblem problem, string fullName)
        {
            return problem.getPropositionalisedActions().Single(a => a.getFullName() == fullName);
        }

        // DOUBLES-TENNIS-PROBLEM (Figure 18.1)

        [Fact]
        public void DoublesTennisProblem()
        {
            PlanningProblem problem = PlanningProblemFactory.doublesTennisProblem();
            State initialState = problem.getInitialState();
            Assert.Equal(3, problem.getActionSchemas().Count);
            Assert.False(initialState.satisfies(problem.getGoal()));
            // nobody is where the ball is approaching
            Assert.False(initialState.isApplicable(ground(problem, "Hit(A, RightBaseline)")));
            Assert.False(initialState.isApplicable(ground(problem, "Hit(B, RightBaseline)")));
            // an actor goes only to a location
            Assert.False(initialState.isApplicable(ground(problem, "Go(A, Ball, LeftBaseline)")));

            // the joint plan of the book, its steps interleaved
            List<ActionSchema> jointPlan = new List<ActionSchema>
            {
                ground(problem, "Go(A, RightBaseline, LeftBaseline)"), ground(problem, "NoOp(B)"),
                ground(problem, "Hit(A, RightBaseline)"), ground(problem, "NoOp(B)")
            };
            State state = initialState;
            foreach (ActionSchema action in jointPlan)
            {
                Assert.True(state.isApplicable(action), action.getFullName());
                state = state.result(action);
            }
            Assert.True(state.satisfies(problem.getGoal()));
            Assert.Equal(initialState.result(jointPlan), state);

            // B returns the ball but leaves the net uncovered
            State bHits = initialState.result(new List<ActionSchema>
            {
                ground(problem, "Go(B, RightBaseline, RightNet)"), ground(problem, "Hit(B, RightBaseline)")
            });
            Assert.Contains(Utils.parse("Returned(Ball)")[0], bHits.getFluents());
            Assert.False(bHits.satisfies(problem.getGoal()));

            // the shortest plan is the one of A, without the NoOps of B
            List<ActionSchema> solution = new HierarchicalSearchAlgorithm().hierarchicalSearch(problem);
            Assert.Equal(new List<string> { "Go(A, RightBaseline, LeftBaseline)", "Hit(A, RightBaseline)" },
                    solution.Select(a => a.getFullName()).ToList());
        }

        [Fact]
        public void HierarchicalSearchReturnsTheEmptyPlanWhenTheGoalHoldsInitially()
        {
            PlanningProblem tennis = PlanningProblemFactory.doublesTennisProblem();
            PlanningProblem solved = new PlanningProblem(tennis.getInitialState(), tennis.getInitialState().getFluents(),
                tennis.getActionSchemas());
            List<ActionSchema> solution = new HierarchicalSearchAlgorithm().hierarchicalSearch(solved);
            Assert.NotNull(solution);
            Assert.Empty(solution);
        }

        [Fact]
        public void DoublesTennisProblemWithAnUnreachableGoal()
        {
            // the ball is not a location, so nobody can go there: the search
            // over the joint states fails
            PlanningProblem tennis = PlanningProblemFactory.doublesTennisProblem();
            PlanningProblem problem = new PlanningProblem(tennis.getInitialState(), Utils.parse("At(A,Ball)"),
                tennis.getActionSchemas());
            Assert.True(aima.core.search.framework.SearchUtils.isFailure(
                new aima.core.search.uninformed.BreadthFirstSearch().search(new ForwardPlan(problem))));
        }
    }
}
