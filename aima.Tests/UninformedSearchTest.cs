using System;
using System.Collections.Generic;
using aima.core.environment.eightpuzzle;
using aima.core.environment.map;
using aima.core.environment.nqueens;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.uninformed;
using Xunit;
using static aima.test.SearchTestUtil;
using R = aima.core.environment.map.SimplifiedRoadMapOfPartOfRomania;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class UninformedSearchTest
    {
        private readonly Map romania = new R();

        [Fact]
        public void BreadthFirstTreeSearchPlacesEightQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var search = new BreadthFirstSearch(new TreeSearch());
            var actions = search.search(problem);
            Assert.Equal(8, actions.Count);
            assertSolves(problem, actions);
            Assert.Equal(8.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void BreadthFirstSearchFailsOnThreeQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(3);
            var search = new BreadthFirstSearch(new TreeSearch());
            var agent = new SearchAgent(problem, search);
            Assert.Empty(agent.getActions());
            Assert.Equal("6", agent.getInstrumentation()[QueueSearch.METRIC_NODES_EXPANDED]);
            Assert.Equal(0.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void BreadthFirstSearchFindsTheShallowestPath()
        {
            var search = new BreadthFirstSearch();
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(actions));
            Assert.Equal(450.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void BreadthFirstSearchAtTheGoalReturnsNoOp()
        {
            var actions = new BreadthFirstSearch().search(mapProblem(romania, R.ARAD, R.ARAD));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
        }

        [Fact]
        public void UniformCostSearchPlacesEightQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var search = new UniformCostSearch();
            var actions = search.search(problem);
            Assert.Equal(8, actions.Count);
            assertSolves(problem, actions);
            Assert.Equal(8.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void UniformCostSearchFailsOnThreeQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(3);
            var search = new UniformCostSearch();
            Assert.Empty(search.search(problem));
            Assert.Equal(6, search.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
        }

        // AIMA3e Figure 3.15, AIMA4e Figure 3.10
        [Fact]
        public void UniformCostSearchFromSibiuToBucharest()
        {
            var search = new UniformCostSearch();
            var actions = search.search(mapProblem(romania, R.SIBIU, R.BUCHAREST));
            Assert.Equal("RimnicuVilcea, Pitesti, Bucharest", locations(actions));
            Assert.Equal(278.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void UniformCostSearchReplacesCostlierFrontierPaths()
        {
            var map = new ExtendableMap();
            map.addBidirectionalLink("start", "b", 2.5);
            map.addBidirectionalLink("start", "c", 1.0);
            map.addBidirectionalLink("b", "d", 2.0);
            map.addBidirectionalLink("c", "d", 4.0);
            map.addBidirectionalLink("c", "e", 1.0);
            map.addBidirectionalLink("d", "goal", 1.0);
            map.addBidirectionalLink("e", "goal", 5.0);
            var search = new UniformCostSearch();
            var actions = search.search(mapProblem(map, "start", "goal"));
            Assert.Equal("b, d, goal", locations(actions));
            Assert.Equal(5.5, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void DepthFirstTreeSearchPlacesEightQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var actions = new DepthFirstSearch(new TreeSearch()).search(problem);
            Assert.Equal(8, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void DepthLimitedSearchPlacesEightQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var search = new DepthLimitedSearch(8);
            var actions = search.search(problem);
            Assert.Equal(8, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void DepthLimitedSearchCutsOff()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var search = new DepthLimitedSearch(1);
            Assert.True(search.isCutoffResult(search.findNode(problem)));
            Assert.Empty(search.search(problem));
        }

        [Fact]
        public void DepthLimitedSearchFails()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(3);
            var search = new DepthLimitedSearch(5);
            Assert.Null(search.findNode(problem));
        }

        [Fact]
        public void DepthLimitedSearchOnTheRomaniaMap()
        {
            Problem problem = mapProblem(romania, R.ARAD, R.BUCHAREST);
            var shallow = new DepthLimitedSearch(2);
            Assert.True(shallow.isCutoffResult(shallow.findNode(problem)));
            // the only path of three steps goes through Fagaras
            var search = new DepthLimitedSearch(3);
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(search.search(problem)));
            Assert.Equal(450.0, search.getMetrics().getDouble(DepthLimitedSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void IterativeDeepeningSearchPlacesEightQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(8);
            var actions = new IterativeDeepeningSearch().search(problem);
            Assert.Equal(8, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void IterativeDeepeningSearchFindsTheShallowestPath()
        {
            var search = new IterativeDeepeningSearch();
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(actions));
            Assert.Equal(450.0, search.getMetrics().getDouble(IterativeDeepeningSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void IterativeDeepeningSearchFailsOnThreeQueens()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(3);
            Assert.Empty(new IterativeDeepeningSearch().search(problem));
        }

        [Fact]
        public void BidirectionalBreadthFirstSearchFindsTheShallowestPath()
        {
            var search = new BidirectionalSearch();
            var actions = search.search(new BidirectionalMapProblem(romania, R.ARAD, R.BUCHAREST));
            // the same path as breadth-first search
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(actions));
            Assert.Equal(450.0, search.getMetrics().getDouble(BidirectionalSearch.METRIC_PATH_COST));
            // Arad, then Bucharest, then the level of Zerind, Sibiu and Timisoara,
            // where Fagaras is met
            Assert.Equal(5, search.getMetrics().getInt(BidirectionalSearch.METRIC_NODES_EXPANDED));
            // from Bucharest to Arad, the reverse path
            Assert.Equal("Fagaras, Sibiu, Arad",
                locations(search.search(new BidirectionalMapProblem(romania, R.BUCHAREST, R.ARAD))));
        }

        [Fact]
        public void BidirectionalBreadthFirstSearchSolvesTheEightPuzzle()
        {
            var board = new EightPuzzleBoard(new[] { 1, 4, 2, 7, 5, 8, 3, 0, 6 });
            var problem = new BidirectionalEightPuzzleProblem(board);
            var actions = new BidirectionalSearch().search(problem);
            // the shortest solution has 9 moves, as bidirectional best-first search finds
            Assert.Equal(9, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void BidirectionalBreadthFirstSearchAtTheGoalAndOnFailure()
        {
            var actions = new BidirectionalSearch().search(new BidirectionalMapProblem(romania, R.ARAD, R.ARAD));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            var map = new ExtendableMap();
            map.addBidirectionalLink("A", "B", 1.0);
            map.addBidirectionalLink("C", "D", 1.0);
            Assert.Empty(new BidirectionalSearch().search(new BidirectionalMapProblem(map, "A", "D")));
        }

        [Fact]
        public void BidirectionalSearchFindsTheCheapestPath()
        {
            var search = new BidirectionalBestFirstSearch();
            var problem = new BidirectionalMapProblem(romania, R.ARAD, R.BUCHAREST);
            var actions = search.search(problem);
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
            Assert.Equal(418.0, search.getMetrics().getDouble(BidirectionalBestFirstSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void BidirectionalSearchWithAForwardHeuristic()
        {
            var h = new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania);
            var search = new BidirectionalBestFirstSearch(new AStarLike(h),
                new BidirectionalBestFirstSearch.PathCostEvaluationFunction());
            var actions = search.search(new BidirectionalMapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
        }

        [Fact]
        public void BidirectionalSearchSolvesTheEightPuzzle()
        {
            var board = new EightPuzzleBoard(new[] { 1, 4, 2, 7, 5, 8, 3, 0, 6 });
            var problem = new BidirectionalEightPuzzleProblem(board);
            var actions = new BidirectionalBestFirstSearch().search(problem);
            Assert.Equal(9, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void BidirectionalSearchAtTheGoal()
        {
            var actions = new BidirectionalBestFirstSearch().search(new BidirectionalMapProblem(romania, R.ARAD, R.ARAD));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
        }

        private class AStarLike : EvaluationFunction
        {
            private readonly HeuristicFunction h;

            public AStarLike(HeuristicFunction h)
            {
                this.h = h;
            }

            public double f(Node n)
            {
                return n.PathCost + h.h(n.State);
            }
        }

        private static Map disconnected()
        {
            var map = new ExtendableMap();
            map.addBidirectionalLink("A", "B", 1.0);
            map.addBidirectionalLink("C", "D", 1.0);
            return map;
        }

        [Fact]
        public void DepthLimitedSearchWithLimitZero()
        {
            // at the goal the root is the solution, otherwise the root is cut off
            var search = new DepthLimitedSearch(0);
            var actions = search.search(mapProblem(romania, R.ARAD, R.ARAD));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.True(search.isCutoffResult(search.findNode(mapProblem(romania, R.ARAD, R.BUCHAREST))));
            Assert.Equal(0, search.getMetrics().getInt(DepthLimitedSearch.METRIC_NODES_EXPANDED));
        }

        [Fact]
        public void UninformedSearchesFailOnADisconnectedMap()
        {
            Problem problem = mapProblem(disconnected(), "A", "D");
            Assert.Empty(new BreadthFirstSearch().search(problem));
            Assert.Empty(new UniformCostSearch().search(problem));
            Assert.Empty(new DepthFirstSearch(new GraphSearch()).search(problem));
            // the whole component of A is explored: failure, not cutoff
            Assert.Null(new DepthLimitedSearch(5).findNode(problem));
            Assert.Empty(new IterativeDeepeningSearch().search(problem));
        }

        [Fact]
        public void UninformedSearchesStartingAtTheGoal()
        {
            Problem problem = mapProblem(romania, R.BUCHAREST, R.BUCHAREST);
            foreach (var actions in new[]
            {
                new UniformCostSearch().search(problem),
                new DepthFirstSearch(new GraphSearch()).search(problem),
                new IterativeDeepeningSearch().search(problem),
            })
            {
                Assert.Single(actions);
                Assert.True(actions[0].isNoOp());
            }
        }

        // edge cases

        // a square A-B-D, A-C-D whose two paths from A to D cost the same
        private static Map square()
        {
            var map = new ExtendableMap();
            map.addBidirectionalLink("A", "B", 1.0);
            map.addBidirectionalLink("A", "C", 1.0);
            map.addBidirectionalLink("B", "D", 1.0);
            map.addBidirectionalLink("C", "D", 1.0);
            return map;
        }

        [Fact]
        public void UniformCostSearchBreaksTiesInTheOrderOfGeneration()
        {
            // both paths cost 2: the frontier keeps the order of insertion
            // among equal costs, so D is reached through the first neighbor
            // of A that was expanded
            Map map = square();
            String first = map.getPossibleNextLocations("A")[0];
            var search = new UniformCostSearch();
            var actions = search.search(mapProblem(map, "A", "D"));
            Assert.Equal(first + ", D", locations(actions));
            Assert.Equal(2.0, search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
            Assert.Equal(locations(actions), locations(new UniformCostSearch().search(mapProblem(map, "A", "D"))));
        }

        [Fact]
        public void BidirectionalBestFirstSearchFailsWhenTheGoalIsUnreachable()
        {
            var search = new BidirectionalBestFirstSearch();
            var problem = new BidirectionalMapProblem(disconnected(), "A", "D");
            Assert.Empty(search.search(problem));
            Assert.Null(search.findNode(problem));
        }

        [Fact]
        public void TreeSearchStartingAtTheGoal()
        {
            Problem problem = mapProblem(romania, R.ARAD, R.ARAD);
            foreach (var actions in new[]
            {
                new BreadthFirstSearch(new TreeSearch()).search(problem),
                new UniformCostSearch(new TreeSearch()).search(problem),
                new DepthFirstSearch(new TreeSearch()).search(problem),
            })
            {
                Assert.Single(actions);
                Assert.True(actions[0].isNoOp());
            }
        }

        [Fact]
        public void OneQueenOnAOneSquareBoard()
        {
            Problem problem = NQueensFunctionFactory.createIncrementalFormulationProblem(1);
            var actions = new BreadthFirstSearch(new TreeSearch()).search(problem);
            Assert.Single(actions);
            assertSolves(problem, actions);
            var board = (NQueensBoard)apply(problem, actions);
            Assert.Equal(1, board.getNumberOfQueensOnBoard());
            Assert.Equal(0, board.getNumberOfAttackingPairs());
        }

        [Fact]
        public void TheRootNode()
        {
            var root = new Node(R.ARAD);
            Assert.True(root.IsRoot());
            Assert.Null(root.Parent);
            Assert.Null(root.Action);
            Assert.Equal(0.0, root.PathCost);
            Assert.Single(root.GetPathFromRoot());
            Assert.Same(root, root.GetPathFromRoot()[0]);
        }
    }
}
