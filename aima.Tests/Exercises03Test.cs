using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent.impl;
using aima.core.environment.eightpuzzle;
using aima.core.environment.grid;
using aima.core.environment.map;
using aima.core.environment.pour;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using aima.core.search.uninformed;
using aima.core.util;
using Xunit;
using static aima.test.SearchTestUtil;
using AAction = aima.core.agent.Action;
using R = aima.core.environment.map.SimplifiedRoadMapOfPartOfRomania;

namespace aima.test
{
    /**
     * Tests for the exercises of chapter 3 (Solving Problems by Searching).
     *
     * @author Donato Meoli
     */
    public class Exercises03Test
    {
        private readonly Map romania = new R();

        // problems and functions given by delegates

        private class FnActions : ActionsFunction
        {
            private readonly Func<Object, IEnumerable<AAction>> f;

            public FnActions(Func<Object, IEnumerable<AAction>> f)
            {
                this.f = f;
            }

            public HashSet<AAction> actions(Object s)
            {
                return new HashSet<AAction>(f(s));
            }
        }

        private class FnResult : ResultFunction
        {
            private readonly Func<Object, AAction, Object> f;

            public FnResult(Func<Object, AAction, Object> f)
            {
                this.f = f;
            }

            public Object result(Object s, AAction a)
            {
                return f(s, a);
            }
        }

        private class FnGoal : GoalTest
        {
            private readonly Func<Object, bool> f;

            public FnGoal(Func<Object, bool> f)
            {
                this.f = f;
            }

            public bool isGoalState(Object state)
            {
                return f(state);
            }
        }

        private class FnHeuristic : HeuristicFunction
        {
            private readonly Func<Object, double> f;

            public FnHeuristic(Func<Object, double> f)
            {
                this.f = f;
            }

            public double h(Object state)
            {
                return f(state);
            }
        }

        private class FnEvaluation : EvaluationFunction
        {
            private readonly Func<Node, double> fn;

            public FnEvaluation(Func<Node, double> fn)
            {
                this.fn = fn;
            }

            public double f(Node n)
            {
                return fn(n);
            }
        }

        /** Records the nodes in the order in which they are expanded. */
        private class Recorder : NodeExpander.NodeListener
        {
            public readonly List<Node> expanded = new List<Node>();

            public void onNodeExpanded(Node node)
            {
                expanded.Add(node);
            }
        }

        private static NodeExpander recording(Recorder recorder)
        {
            var expander = new NodeExpander();
            expander.addNodeListener(recorder);
            return expander;
        }

        // the 8-puzzle

        private static readonly int[] GOAL = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };

        private static Problem eightPuzzle(EightPuzzleBoard board)
        {
            return new Problem(new EightPuzzleBoard(board), EightPuzzleFunctionFactory.getActionsFunction(),
                EightPuzzleFunctionFactory.getResultFunction(), new EightPuzzleGoalTest());
        }

        /**
         * The distance from the goal of every state reachable from it, found by
         * breadth-first search, and the states in the order of the search.
         */
        private class EightPuzzleTable
        {
            public readonly Dictionary<EightPuzzleBoard, int> distance = new Dictionary<EightPuzzleBoard, int>();
            public readonly List<EightPuzzleBoard> order = new List<EightPuzzleBoard>();

            public EightPuzzleTable()
            {
                ActionsFunction actions = EightPuzzleFunctionFactory.getActionsFunction();
                ResultFunction result = EightPuzzleFunctionFactory.getResultFunction();
                var goal = new EightPuzzleBoard(GOAL);
                distance[goal] = 0;
                order.Add(goal);
                var queue = new Queue<EightPuzzleBoard>();
                queue.Enqueue(goal);
                while (queue.Count > 0)
                {
                    EightPuzzleBoard board = queue.Dequeue();
                    int d = distance[board];
                    foreach (AAction a in actions.actions(board))
                    {
                        var next = (EightPuzzleBoard)result.result(board, a);
                        if (!distance.ContainsKey(next))
                        {
                            distance[next] = d + 1;
                            order.Add(next);
                            queue.Enqueue(next);
                        }
                    }
                }
            }
        }

        private static readonly Lazy<EightPuzzleTable> TABLE = new Lazy<EightPuzzleTable>(() => new EightPuzzleTable());

        private static int inversions(int[] tiles)
        {
            int count = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                for (int j = i + 1; j < tiles.Length; j++)
                {
                    if (tiles[i] != 0 && tiles[j] != 0 && tiles[i] > tiles[j])
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static double manhattan(Object state)
        {
            return new ManhattanHeuristicFunction().h(state);
        }

        private static double pathCost(Search search)
        {
            return search.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST);
        }

        // 3-Solving-Problems-By-Searching/ex_6
        [Fact]
        public void Ch03Ex6EightPuzzleStatesSplitByInversionParity()
        {
            EightPuzzleTable table = TABLE.Value;
            // 9!/2 states are reachable from the goal, all of even parity
            Assert.Equal(181440, table.distance.Count);
            Assert.All(table.order, b => Assert.Equal(0, inversions(b.getState()) % 2));
            // on random permutations, parity decides reachability
            var random = new Random(6);
            int reachable = 0;
            for (int n = 0; n < 2000; n++)
            {
                int[] tiles = Enumerable.Range(0, 9).ToArray();
                for (int i = tiles.Length - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    int t = tiles[i];
                    tiles[i] = tiles[j];
                    tiles[j] = t;
                }
                bool even = inversions(tiles) % 2 == 0;
                Assert.Equal(even, table.distance.ContainsKey(new EightPuzzleBoard(tiles)));
                if (even)
                {
                    reachable++;
                }
            }
            Assert.InRange(reachable, 1, 1999);
        }

        // the state space where state k has the successors 2k and 2k+1

        private static readonly AAction LEFT = new DynamicAction("Left");
        private static readonly AAction RIGHT = new DynamicAction("Right");
        private static readonly AAction UP = new DynamicAction("Up");

        private static ActionsFunction binaryActions()
        {
            return new FnActions(s => new[] { LEFT, RIGHT });
        }

        private static ResultFunction binaryResult()
        {
            return new FnResult((s, a) => a == LEFT ? 2 * (int)s : 2 * (int)s + 1);
        }

        private class BinaryProblem : Problem, BidirectionalProblem
        {
            private readonly Problem reverse;

            public BinaryProblem(int goal)
            {
                initialState = 1;
                actionsFunction = binaryActions();
                resultFunction = binaryResult();
                goalTest = new DefaultGoalTest(goal);
                stepCostFunction = new DefaultStepCostFunction();
                reverse = new Problem(goal,
                    new FnActions(s => (int)s > 1 ? new[] { UP } : new AAction[0]),
                    new FnResult((s, a) => (int)s / 2), new DefaultGoalTest(1));
            }

            public Problem getOriginalProblem()
            {
                return this;
            }

            public Problem getReverseProblem()
            {
                return reverse;
            }
        }

        private static String names(List<AAction> actions)
        {
            return string.Join(", ", actions.Select(a => ((DynamicAction)a).getName()));
        }

        // 3-Solving-Problems-By-Searching/ex_18
        [Fact]
        public void Ch03Ex18BinarySuccessorSpaceWithGoalEleven()
        {
            // 1 -> 2 -> 5 -> 11
            const String path = "Left, Right, Right";
            var recorder = new Recorder();
            var bfs = new BreadthFirstSearch(new GraphSearchBFS(recording(recorder)));
            Assert.Equal(path, names(bfs.search(new BinaryProblem(11))));
            // breadth-first search expands the states in level order, up to the parent of the goal
            var levelOrder = Enumerable.Range(1, 11 / 2).ToList();
            Assert.Equal(levelOrder, recorder.expanded.Select(n => (int)n.State).ToList());
            Assert.Equal(path, names(new DepthLimitedSearch(3).search(new BinaryProblem(11))));
            Assert.Empty(new DepthLimitedSearch(2).search(new BinaryProblem(11)));
            Assert.Equal(path, names(new IterativeDeepeningSearch().search(new BinaryProblem(11))));
            // backwards, each state has a single predecessor
            var bidirectional = new BidirectionalSearch();
            Assert.Equal(path, names(bidirectional.search(new BinaryProblem(11))));
            Assert.True(bidirectional.getMetrics().getInt(BidirectionalSearch.METRIC_NODES_EXPANDED)
                < recorder.expanded.Count);
        }

        // 3-Solving-Problems-By-Searching/ex_26
        [Fact]
        public void Ch03Ex26RecursiveBestFirstAndAStarAgreeOnTheEightPuzzle()
        {
            EightPuzzleTable table = TABLE.Value;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 12).Take(5))
            {
                var astar = new AStarSearch(new GraphSearch(), new ManhattanHeuristicFunction());
                var astarActions = astar.search(eightPuzzle(board));
                var rbfs = new RecursiveBestFirstSearch(new AStarEvaluationFunction(new ManhattanHeuristicFunction()));
                var rbfsActions = rbfs.search(eightPuzzle(board));
                Assert.Equal(12, astarActions.Count);
                Assert.Equal(astarActions.Count, rbfsActions.Count);
                Assert.Equal(pathCost(astar), rbfs.getMetrics().getDouble(RecursiveBestFirstSearch.METRIC_PATH_COST));
                assertSolves(eightPuzzle(board), rbfsActions);
            }
        }

        // 3-Solving-Problems-By-Searching/ex_27
        [Fact]
        public void Ch03Ex27AStarFromLugojToBucharest()
        {
            var h = new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania);
            var recorder = new Recorder();
            var astar = new AStarSearch(new GraphSearch(recording(recorder)), h);
            var actions = astar.search(mapProblem(romania, R.LUGOJ, R.BUCHAREST));
            var ucs = new UniformCostSearch();
            ucs.search(mapProblem(romania, R.LUGOJ, R.BUCHAREST));
            Assert.Equal(pathCost(ucs), pathCost(astar));
            Assert.Equal("Mehadia, Dobreta, Craiova, Pitesti, Bucharest", locations(actions));
            // with a consistent heuristic, f never decreases along the expansions
            var f = recorder.expanded.Select(n => n.PathCost + h.h(n.State)).ToList();
            for (int i = 1; i < f.Count; i++)
            {
                Assert.True(f[i] >= f[i - 1] - 1e-9);
            }
        }

        // 3-Solving-Problems-By-Searching/ex_29
        [Fact]
        public void Ch03Ex29InconsistentHeuristicMakesAStarGraphSearchSuboptimal()
        {
            var map = new ExtendableMap();
            map.addUnidirectionalLink("S", "A", 1.0);
            map.addUnidirectionalLink("S", "B", 2.0);
            map.addUnidirectionalLink("A", "C", 2.0);
            map.addUnidirectionalLink("B", "C", 2.0);
            map.addUnidirectionalLink("C", "G", 3.0);
            var values = new Dictionary<String, double> { { "S", 0 }, { "A", 5 }, { "B", 0 }, { "C", 0 }, { "G", 0 } };
            var h = new FnHeuristic(s => values[(String)s]);
            // h is admissible: it never exceeds the cost of the cheapest path to G
            foreach (String node in values.Keys)
            {
                var ucs = new UniformCostSearch();
                ucs.search(mapProblem(map, node, "G"));
                Assert.True(h.h(node) <= pathCost(ucs));
            }
            // but not consistent on the edge from A to C
            Assert.True(h.h("A") > map.getDistance("A", "C").Value + h.h("C"));
            var optimal = new UniformCostSearch();
            optimal.search(mapProblem(map, "S", "G"));
            Assert.Equal(6.0, pathCost(optimal));
            var astar = new AStarSearch(new GraphSearch(), h);
            Assert.Equal("B, C, G", locations(astar.search(mapProblem(map, "S", "G"))));
            Assert.Equal(7.0, pathCost(astar));
        }

        // 3-Solving-Problems-By-Searching/ex_32
        [Fact]
        public void Ch03Ex32AStarOnTheGridStaysInTheBoundingRectangle()
        {
            // a grid large enough to be unbounded for the search
            var start = new XYLocation(100, 100);
            var goal = new XYLocation(103, 96);
            var problem = new GridProblem(start, goal, 200, 200, new XYLocation[0]);
            var recorder = new Recorder();
            var astar = new AStarSearch(new GraphSearch(recording(recorder)), problem);
            var actions = astar.search(problem);
            Assert.Equal(7, actions.Count);
            Assert.Equal(7.0, pathCost(astar));
            Assert.Equal(7, new BreadthFirstSearch().search(problem).Count);
            Assert.NotEmpty(recorder.expanded);
            foreach (Node n in recorder.expanded)
            {
                var cell = (XYLocation)n.State;
                Assert.InRange(cell.getXCoOrdinate(), 100, 103);
                Assert.InRange(cell.getYCoOrdinate(), 96, 100);
            }
        }

        // 3-Solving-Problems-By-Searching/ex_35
        [Fact]
        public void Ch03Ex35GreedyBestFirstSearchInBothDirections()
        {
            var toFagaras = new StraightLineDistanceHeuristicFunction(R.FAGARAS, romania);
            var toIasi = new StraightLineDistanceHeuristicFunction(R.IASI, romania);
            var ucs = new UniformCostSearch();
            ucs.search(mapProblem(romania, R.IASI, R.FAGARAS));
            double optimal = pathCost(ucs);

            // from Iasi the heuristic leads first to the dead end of Neamt
            var forward = new Recorder();
            var greedy = new GreedyBestFirstSearch(new GraphSearch(recording(forward)), toFagaras);
            greedy.search(mapProblem(romania, R.IASI, R.FAGARAS));
            Assert.Contains(R.NEAMT, forward.expanded.Select(n => (String)n.State));
            Assert.Equal(optimal, pathCost(greedy));

            // from Fagaras it expands only the states on the path
            var backward = new Recorder();
            var greedyBack = new GreedyBestFirstSearch(new GraphSearch(recording(backward)), toIasi);
            var actions = greedyBack.search(mapProblem(romania, R.FAGARAS, R.IASI));
            Assert.Equal(actions.Count, backward.expanded.Count);
            Assert.Equal(optimal, pathCost(greedyBack));

            // between Arad and Bucharest the heuristic misleads in both directions
            var aradToBucharest = new GreedyBestFirstSearch(new GraphSearch(),
                new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania));
            aradToBucharest.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            var bucharestToArad = new GreedyBestFirstSearch(new GraphSearch(),
                new StraightLineDistanceHeuristicFunction(R.ARAD, romania));
            bucharestToArad.search(mapProblem(romania, R.BUCHAREST, R.ARAD));
            var best = new UniformCostSearch();
            best.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.True(pathCost(aradToBucharest) > pathCost(best));
            Assert.True(pathCost(bucharestToArad) > pathCost(best));
        }

        // 3-Solving-Problems-By-Searching/ex_36
        [Fact]
        public void Ch03Ex36OverestimatingHeuristicBoundsTheExtraCost()
        {
            EightPuzzleTable table = TABLE.Value;
            var twice = new FnHeuristic(s => 2 * manhattan(s));
            // the largest overestimate of twice the Manhattan distance
            double c = table.order.Max(b => twice.h(b) - table.distance[b]);
            Assert.True(c > 0);
            int suboptimal = 0;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] >= 20).Take(20))
            {
                var astar = new AStarSearch(new GraphSearch(), twice);
                var actions = astar.search(eightPuzzle(board));
                assertSolves(eightPuzzle(board), actions);
                int optimal = table.distance[board];
                Assert.True(actions.Count <= optimal + c);
                if (actions.Count > optimal)
                {
                    suboptimal++;
                }
            }
            Assert.True(suboptimal > 0);
        }

        // 3-Solving-Problems-By-Searching/ex_37
        [Fact]
        public void Ch03Ex37StraightLineDistanceIsConsistentAndAdmissible()
        {
            var h = new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania);
            var distance = new Dictionary<String, double>();
            foreach (String city in romania.getLocations())
            {
                var ucs = new UniformCostSearch();
                ucs.search(mapProblem(romania, city, R.BUCHAREST));
                distance[city] = pathCost(ucs);
                Assert.True(h.h(city) <= distance[city] + 1e-9);
                foreach (String to in romania.getPossibleNextLocations(city))
                {
                    Assert.True(h.h(city) <= romania.getDistance(city, to).Value + h.h(to) + 1e-9);
                }
            }
            // the true distance at Sibiu and zero elsewhere is admissible but not consistent
            var inconsistent = new FnHeuristic(s => (String)s == R.SIBIU ? distance[R.SIBIU] : 0.0);
            foreach (String city in romania.getLocations())
            {
                Assert.True(inconsistent.h(city) <= distance[city]);
            }
            Assert.True(inconsistent.h(R.SIBIU)
                > romania.getDistance(R.SIBIU, R.RIMNICU_VILCEA).Value + inconsistent.h(R.RIMNICU_VILCEA));
        }

        // 3-Solving-Problems-By-Searching/ex_8
        [Fact]
        public void Ch03Ex8PourProblemMeasuresOneGallon()
        {
            var problem = new PourProblem(new[] { 0, 0, 0 }, new[] { 12, 8, 3 }, new[] { 1 });
            var actions = new BreadthFirstSearch().search(problem);
            // fill the 12, pour into the 8 and then into the 3
            Assert.Equal(3, actions.Count);
            var levels = (JugLevels)apply(problem, actions);
            Assert.Contains(1, levels.toArray());
        }

        // missionaries and cannibals: the state is (missionaries, cannibals, boat) on the starting bank

        private static bool safe(int m, int c)
        {
            return m >= 0 && c >= 0 && m <= 3 && c <= 3 && (m == 0 || m >= c) && (m == 3 || 3 - m >= 3 - c);
        }

        private static readonly int[][] LOADS = { new[] { 1, 0 }, new[] { 2, 0 }, new[] { 0, 1 }, new[] { 0, 2 }, new[] { 1, 1 } };

        private static Problem missionariesAndCannibals()
        {
            var actions = new FnActions(s =>
            {
                int[] st = ((String)s).Split(',').Select(int.Parse).ToArray();
                int sign = st[2] == 1 ? -1 : 1;
                return LOADS.Where(l => safe(st[0] + sign * l[0], st[1] + sign * l[1]))
                    .Select(l => (AAction)new DynamicAction(l[0] + "M" + l[1] + "C")).ToList();
            });
            var result = new FnResult((s, a) =>
            {
                int[] st = ((String)s).Split(',').Select(int.Parse).ToArray();
                String name = ((DynamicAction)a).getName();
                int m = name[0] - '0';
                int c = name[2] - '0';
                int sign = st[2] == 1 ? -1 : 1;
                return (st[0] + sign * m) + "," + (st[1] + sign * c) + "," + (1 - st[2]);
            });
            return new Problem("3,3,1", actions, result, new DefaultGoalTest("0,0,0"));
        }

        // 3-Solving-Problems-By-Searching/ex_11
        [Fact]
        public void Ch03Ex11MissionariesAndCannibalsInElevenCrossings()
        {
            Problem problem = missionariesAndCannibals();
            var actions = new BreadthFirstSearch().search(problem);
            Assert.Equal(11, actions.Count);
            Object state = problem.getInitialState();
            foreach (AAction a in actions)
            {
                state = problem.getResultFunction().result(state, a);
                int[] st = ((String)state).Split(',').Select(int.Parse).ToArray();
                Assert.True(safe(st[0], st[1]));
            }
            Assert.Equal("0,0,0", state);
            Assert.Equal(11, new UniformCostSearch().search(problem).Count);
        }

        // 3-Solving-Problems-By-Searching/ex_17
        [Fact]
        public void Ch03Ex17DepthFirstCanExpandFewerNodesThanAStar()
        {
            // a direct but costly road to the goal Z, and a cheap dead end
            var map = new ExtendableMap();
            map.addUnidirectionalLink("S", "A", 1.0);
            map.addUnidirectionalLink("S", "Z", 10.0);
            map.addUnidirectionalLink("A", "B", 1.0);
            map.addUnidirectionalLink("B", "C", 1.0);
            map.addUnidirectionalLink("C", "D", 1.0);
            var dfs = new DepthFirstSearch(new GraphSearch());
            dfs.search(mapProblem(map, "S", "Z"));
            var astar = new AStarSearch(new GraphSearch(), new FnHeuristic(s => 0.0));
            astar.search(mapProblem(map, "S", "Z"));
            Assert.True(dfs.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED)
                < astar.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
            // on the 8-puzzle, A* with h = 0 is optimal as with the Manhattan distance
            EightPuzzleTable table = TABLE.Value;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 10).Take(3))
            {
                var blind = new AStarSearch(new GraphSearch(), new FnHeuristic(s => 0.0));
                var informed = new AStarSearch(new GraphSearch(), new ManhattanHeuristicFunction());
                Assert.Equal(informed.search(eightPuzzle(board)).Count, blind.search(eightPuzzle(board)).Count);
                Assert.Equal(10.0, pathCost(blind));
            }
        }

        // 3-Solving-Problems-By-Searching/ex_22
        [Fact]
        public void Ch03Ex22IterativeDeepeningIsQuadraticOnAChain()
        {
            const int n = 30;
            var next = new DynamicAction("Next");
            var problem = new Problem(0, new FnActions(s => (int)s < n ? new AAction[] { next } : new AAction[0]),
                new FnResult((s, a) => (int)s + 1), new DefaultGoalTest(n));
            var dfs = new DepthFirstSearch(new GraphSearch());
            Assert.Equal(n, dfs.search(problem).Count);
            Assert.Equal(n, dfs.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
            var ids = new IterativeDeepeningSearch();
            Assert.Equal(n, ids.search(problem).Count);
            // the depth-limited search of limit d expands d nodes, for d = 0, ..., n
            Assert.Equal(n * (n + 1) / 2, ids.getMetrics().getInt(IterativeDeepeningSearch.METRIC_NODES_EXPANDED));
        }

        // 3-Solving-Problems-By-Searching/ex_31
        [Fact]
        public void Ch03Ex31HeuristicPathAlgorithm()
        {
            var h = new StraightLineDistanceHeuristicFunction(R.BUCHAREST, romania);
            Func<double, BestFirstSearch> weighted = w =>
                new BestFirstSearch(new GraphSearch(), new FnEvaluation(n => (2 - w) * n.PathCost + w * h.h(n.State)));
            var ucs = new UniformCostSearch();
            var astar = new AStarSearch(new GraphSearch(), h);
            var greedy = new GreedyBestFirstSearch(new GraphSearch(), h);
            Assert.Equal(locations(ucs.search(mapProblem(romania, R.ARAD, R.BUCHAREST))),
                locations(weighted(0).search(mapProblem(romania, R.ARAD, R.BUCHAREST))));
            Assert.Equal(locations(astar.search(mapProblem(romania, R.ARAD, R.BUCHAREST))),
                locations(weighted(1).search(mapProblem(romania, R.ARAD, R.BUCHAREST))));
            Assert.Equal(locations(greedy.search(mapProblem(romania, R.ARAD, R.BUCHAREST))),
                locations(weighted(2).search(mapProblem(romania, R.ARAD, R.BUCHAREST))));
        }

        /**
         * Gaschnig's heuristic: the number of moves that solve the relaxed
         * puzzle in which a tile can move to the blank from any square.
         */
        private static int gaschnig(int[] state)
        {
            int[] s = (int[])state.Clone();
            int moves = 0;
            while (!s.SequenceEqual(GOAL))
            {
                int blank = Array.IndexOf(s, 0);
                int source = blank != 0 ? Array.IndexOf(s, blank) : Enumerable.Range(0, 9).First(i => s[i] != i);
                s[blank] = s[source];
                s[source] = 0;
                moves++;
            }
            return moves;
        }

        // 3-Solving-Problems-By-Searching/ex_39
        [Fact]
        public void Ch03Ex39GaschnigHeuristicLiesBetweenMisplacedTilesAndTheTrueCost()
        {
            EightPuzzleTable table = TABLE.Value;
            var misplaced = new MisplacedTilleHeuristicFunction();
            int better = 0;
            for (int i = 0; i < table.order.Count; i += 97)
            {
                EightPuzzleBoard board = table.order[i];
                int g = gaschnig(board.getState());
                Assert.True(misplaced.h(board) <= g);
                Assert.True(g <= table.distance[board]);
                if (g > Math.Max(misplaced.h(board), manhattan(board)))
                {
                    better++;
                }
            }
            Assert.True(better > 0);
        }
    }
}
