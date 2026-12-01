using System;
using System.Collections.Generic;
using aima.core.environment.eightpuzzle;
using aima.core.environment.map;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using Xunit;
using static aima.test.SearchTestUtil;
using R = aima.core.environment.map.SimplifiedRoadMapOfPartOfRomania;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class InformedSearchTest
    {
        private readonly Map romania = new R();

        private HeuristicFunction toBucharest()
        {
            return new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania);
        }

        private static Problem eightPuzzle(int[] board)
        {
            return new Problem(new EightPuzzleBoard(board), EightPuzzleFunctionFactory.getActionsFunction(),
                EightPuzzleFunctionFactory.getResultFunction(), new EightPuzzleGoalTest());
        }

        [Fact]
        public void AStarSearchFindsTheCheapestPath()
        {
            var search = new AStarSearch(new GraphSearch(), toBucharest());
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
            Assert.Equal(418.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void AStarSearchSolvesTheEightPuzzle()
        {
            Problem problem = eightPuzzle(new[] { 1, 4, 2, 7, 5, 8, 3, 0, 6 });
            var actions = new AStarSearch(new GraphSearch(), new ManhattanHeuristicFunction()).search(problem);
            Assert.Equal(9, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void GreedyBestFirstSearchFollowsTheHeuristic()
        {
            var search = new GreedyBestFirstSearch(new GraphSearch(), toBucharest());
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(actions));
            Assert.Equal(450.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void RecursiveBestFirstSearchStartingAtTheGoal()
        {
            var search = new RecursiveBestFirstSearch(new AStarEvaluationFunction(toBucharest()));
            var actions = search.search(mapProblem(romania, R.BUCHAREST, R.BUCHAREST));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(0, search.getMetrics().getInt(RecursiveBestFirstSearch.METRIC_NODES_EXPANDED));
        }

        // AIMA3e Figure 3.27, AIMA4e Figure 3.23
        [Fact]
        public void RecursiveBestFirstSearchFromAradToBucharest()
        {
            var search = new RecursiveBestFirstSearch(new AStarEvaluationFunction(toBucharest()));
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
            Assert.Equal(418.0, search.getMetrics().getDouble(RecursiveBestFirstSearch.METRIC_PATH_COST));
            Assert.Equal(6, search.getMetrics().getInt(RecursiveBestFirstSearch.METRIC_NODES_EXPANDED));
            Assert.Equal(4, search.getMetrics().getInt(RecursiveBestFirstSearch.METRIC_MAX_RECURSIVE_DEPTH));
        }

        [Fact]
        public void RecursiveBestFirstSearchAvoidingLoops()
        {
            // as in aima-java, the heuristic still estimates the distance to Bucharest
            var search = new RecursiveBestFirstSearch(new AStarEvaluationFunction(toBucharest()), true);
            var actions = search.search(mapProblem(romania, R.ARAD, R.NEAMT));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest, Urziceni, Vaslui, Iasi, Neamt", locations(actions));
            Assert.Equal(824.0, search.getMetrics().getDouble(RecursiveBestFirstSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void SMAStarSearchFindsTheBestSolutionWithinTheMemory()
        {
            Problem problem = mapProblem(romania, R.ARAD, R.BUCHAREST);
            // the solutions need at least four nodes, Arad and three more
            Assert.Empty(new SMAStarSearch(toBucharest(), 3).search(problem));
            // with four nodes only the path through Fagaras fits
            var four = new SMAStarSearch(toBucharest(), 4);
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(four.search(problem)));
            Assert.Equal(450.0, four.getMetrics().getDouble(SMAStarSearch.METRIC_PATH_COST));
            // with five nodes the optimal one does
            var five = new SMAStarSearch(toBucharest(), 5);
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(five.search(problem)));
            Assert.Equal(418.0, five.getMetrics().getDouble(SMAStarSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void SMAStarSearchWithAmpleMemoryIsAStar()
        {
            var search = new SMAStarSearch(toBucharest(), 100);
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
        }

        [Fact]
        public void SMAStarSearchSolvesTheEightPuzzle()
        {
            Problem problem = eightPuzzle(new[] { 1, 4, 2, 7, 5, 8, 3, 0, 6 });
            var actions = new SMAStarSearch(new ManhattanHeuristicFunction(), 1000).search(problem);
            Assert.Equal(9, actions.Count);
            assertSolves(problem, actions);
        }

        private class ZeroHeuristic : HeuristicFunction
        {
            public double h(Object state)
            {
                return 0.0;
            }
        }

        // a map whose goal D cannot be reached from A, without loops
        private static Map deadEnds()
        {
            var map = new ExtendableMap();
            map.addUnidirectionalLink("A", "B", 1.0);
            map.addUnidirectionalLink("A", "C", 1.0);
            map.addUnidirectionalLink("D", "A", 1.0);
            return map;
        }

        [Fact]
        public void InformedSearchesFailWhenTheGoalIsUnreachable()
        {
            Problem problem = mapProblem(deadEnds(), "A", "D");
            Assert.Empty(new AStarSearch(new GraphSearch(), new ZeroHeuristic()).search(problem));
            Assert.Empty(new GreedyBestFirstSearch(new GraphSearch(), new ZeroHeuristic()).search(problem));
            // every successor fails with an infinite f, which used to loop forever
            var rbfs = new RecursiveBestFirstSearch(new AStarEvaluationFunction(new ZeroHeuristic()));
            Assert.Empty(rbfs.search(problem));
            Assert.Empty(new SMAStarSearch(new ZeroHeuristic(), 10).search(problem));
        }

        [Fact]
        public void AStarAndGreedySearchStartingAtTheGoal()
        {
            Problem problem = mapProblem(romania, R.BUCHAREST, R.BUCHAREST);
            var astar = new AStarSearch(new GraphSearch(), toBucharest()).search(problem);
            Assert.Single(astar);
            Assert.True(astar[0].isNoOp());
            var greedy = new GreedyBestFirstSearch(new GraphSearch(), toBucharest()).search(problem);
            Assert.Single(greedy);
            Assert.True(greedy[0].isNoOp());
        }

        [Fact]
        public void EightPuzzleHeuristicsNearTheGoal()
        {
            var goal = new EightPuzzleBoard(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            Assert.Equal(0.0, new MisplacedTilleHeuristicFunction().h(goal));
            Assert.Equal(0.0, new ManhattanHeuristicFunction().h(goal));
            // one move from the goal: the blank is not counted as a misplaced tile
            var oneMove = new EightPuzzleBoard(new[] { 1, 0, 2, 3, 4, 5, 6, 7, 8 });
            Assert.Equal(1.0, new MisplacedTilleHeuristicFunction().h(oneMove));
            Assert.Equal(1.0, new ManhattanHeuristicFunction().h(oneMove));
        }

        [Fact]
        public void SMAStarSearchStartingAtTheGoal()
        {
            // the root is a goal: the empty path, even with room for one node
            foreach (int memory in new[] { 1, 10 })
            {
                var search = new SMAStarSearch(toBucharest(), memory);
                var actions = search.search(mapProblem(romania, R.BUCHAREST, R.BUCHAREST));
                Assert.Single(actions);
                Assert.True(actions[0].isNoOp());
            }
        }

        private class ZeroEvaluation : EvaluationFunction
        {
            public double f(Node n)
            {
                return 0;
            }
        }

        [Fact]
        public void BestFirstSearchBreaksTiesInTheOrderOfInsertion()
        {
            // with f = 0 everywhere every node ties, and the frontier gives
            // them back in the order of insertion: D is reached through the
            // first neighbor of A
            var map = new ExtendableMap();
            map.addBidirectionalLink("A", "B", 1.0);
            map.addBidirectionalLink("A", "C", 1.0);
            map.addBidirectionalLink("B", "D", 1.0);
            map.addBidirectionalLink("C", "D", 1.0);
            String first = map.getPossibleNextLocations("A")[0];
            var actions = new BestFirstSearch(new GraphSearch(), new ZeroEvaluation()).search(mapProblem(map, "A", "D"));
            Assert.Equal(first + ", D", locations(actions));
        }
    }
}
