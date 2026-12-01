using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using aima.core.agent.impl;
using aima.core.environment.eightpuzzle;
using aima.core.environment.grid;
using aima.core.environment.map;
using aima.core.environment.pour;
using aima.core.environment.tsp;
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
            // as in the community answer, on its 5 cities
            var tsp = new TravelingSalesmanProblem(CITIES_26);
            var tspAstar = new AStarSearch(new GraphSearch(), tsp);
            tspAstar.search(tsp);
            var tspRbfs = new RecursiveBestFirstSearch(new AStarEvaluationFunction(tsp));
            tspRbfs.search(tsp);
            Assert.Equal(2.173, Math.Round(pathCost(tspAstar), 3));
            Assert.Equal(pathCost(tspAstar), tspRbfs.getMetrics().getDouble(RecursiveBestFirstSearch.METRIC_PATH_COST), 9);
            // A* expands 42 nodes as in the community answer; RBFS expands 132 against its
            // 136, which comes from aima-python resorting the successors at each step, and
            // so breaking in another order the ties among those that inherit the f of
            // their parent
            Assert.Equal("132 42", tspRbfs.getMetrics().getInt(RecursiveBestFirstSearch.METRIC_NODES_EXPANDED) + " "
                + tspAstar.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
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
            // as in the community answer: the order of expansion (the goal is tested, not
            // expanded), and the cost
            Assert.Equal("Lugoj, Mehadia, Dobreta, Craiova, Timisoara, Pitesti",
                string.Join(", ", recorder.expanded.Select(n => (String)n.State)));
            Assert.Equal(504.0, pathCost(astar));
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
            // the graph of the community answer, where h(A) = 11 is the true cost from A
            var answer = new ExtendableMap();
            answer.addUnidirectionalLink("S", "A", 1.0);
            answer.addUnidirectionalLink("S", "B", 1.0);
            answer.addUnidirectionalLink("A", "C", 1.0);
            answer.addUnidirectionalLink("B", "C", 3.0);
            answer.addUnidirectionalLink("C", "G", 10.0);
            var answerValues = new Dictionary<String, double> { { "S", 0 }, { "A", 11 }, { "B", 0 }, { "C", 0 }, { "G", 0 } };
            var answerH = new FnHeuristic(s => answerValues[(String)s]);
            foreach (String node in answerValues.Keys)
            {
                var ucs = new UniformCostSearch();
                ucs.search(mapProblem(answer, node, "G"));
                Assert.True(answerH.h(node) <= pathCost(ucs));
            }
            Assert.True(answerH.h("A") > answer.getDistance("A", "C").Value + answerH.h("C"));
            // as in the community answer
            var answerOptimal = new UniformCostSearch();
            answerOptimal.search(mapProblem(answer, "S", "G"));
            Assert.Equal(12.0, pathCost(answerOptimal));
            var answerAstar = new AStarSearch(new GraphSearch(), answerH);
            Assert.Equal("B, C, G", locations(answerAstar.search(mapProblem(answer, "S", "G"))));
            Assert.Equal(14.0, pathCost(answerAstar));
        }

        private static readonly AAction ZERO = new DynamicAction("0");
        private static readonly AAction ONE = new DynamicAction("1");

        // 3-Solving-Problems-By-Searching/ex_30
        [Fact]
        public void Ch03Ex30AStarExpandsTheWholeTreeWithAnErrorOfOne()
        {
            // as in the community answer: a binary tree of depth d with steps of cost 2 and
            // every leaf a goal; with h = h* - 1 off the goals, A* expands all the 2^d - 1
            // nodes above them
            for (int d = 1; d < 8; d++)
            {
                int depth = d;
                var problem = new Problem("",
                    new FnActions(s => ((String)s).Length < depth ? new[] { ZERO, ONE } : new AAction[0]),
                    new FnResult((s, a) => (String)s + ((DynamicAction)a).getName()),
                    new FnGoal(s => ((String)s).Length == depth),
                    new FnStepCost((s, a, t) => 2.0));
                // h* - 1 off the goals and 0 on them; the error 1 is within log2 h*
                var h = new FnHeuristic(s => Math.Max(2 * (depth - ((String)s).Length) - 1, 0));
                for (int k = 0; k < depth; k++)
                {
                    Assert.True(Math.Log(2 * (depth - k), 2) >= 1);
                }
                var astar = new AStarSearch(new GraphSearch(), h);
                astar.search(problem);
                Assert.Equal(2.0 * depth, pathCost(astar));
                Assert.Equal((1 << depth) - 1, astar.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
            }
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
            // as in the community answer: graph search still finds the optimal 530
            Assert.Equal(530.0, optimal);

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
            // as in the community answer, on its board 4 3 _ / 5 2 8 / 7 6 1 turned by
            // 180 degrees, with each tile t renamed 9 - t, so that the goal has the blank
            // in the corner as in the library
            var answer = new EightPuzzleBoard(new[] { 8, 3, 2, 1, 7, 4, 0, 6, 5 });
            Assert.Equal(12.0, manhattan(answer));
            Assert.Equal(16, table.distance[answer]);
            var misled = new AStarSearch(new GraphSearch(), twice);
            misled.search(eightPuzzle(answer));
            Assert.Equal(18.0, pathCost(misled));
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
            // 468 states and a 3-action solution, as in the community answer
            Assert.True(reachable(problem, problem.getInitialState()).Count <= 13 * 9 * 4);
            Object jugs = problem.getInitialState();
            var visited = new List<String> { string.Join(",", ((JugLevels)jugs).toArray()) };
            foreach (AAction a in actions)
            {
                jugs = problem.getResultFunction().result(jugs, a);
                visited.Add(string.Join(",", ((JugLevels)jugs).toArray()));
            }
            Assert.Equal(new List<String> { "0,0,0", "12,0,0", "4,8,0", "1,8,3" }, visited);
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
            // as in the community answer: 20 safe states, 16 reachable, and this optimal path
            int safeStates = 0;
            for (int m = 0; m <= 3; m++)
            {
                for (int c = 0; c <= 3; c++)
                {
                    safeStates += safe(m, c) ? 2 : 0;
                }
            }
            Assert.Equal(20, safeStates);
            Assert.Equal(16, reachable(problem, problem.getInitialState()).Count);
            Object crossing = problem.getInitialState();
            var path = new List<Object> { crossing };
            foreach (AAction a in actions)
            {
                crossing = problem.getResultFunction().result(crossing, a);
                path.Add(crossing);
            }
            Assert.Equal("3,3,1 3,1,0 3,2,1 3,0,0 3,1,1 1,1,0 2,2,1 0,2,0 0,3,1 0,1,0 1,1,1 0,0,0", string.Join(" ", path));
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
            // as in the community answer, on its board 1 5 6 / 4 2 3 / 7 _ 8 turned by
            // 180 degrees, with each tile t renamed 9 - t
            var answer = new EightPuzzleBoard(new[] { 1, 0, 2, 6, 7, 5, 3, 4, 8 });
            Assert.Equal("5 5 7 13", misplaced.h(answer) + " " + manhattan(answer) + " "
                + gaschnig(answer.getState()) + " " + table.distance[answer]);
        }

        private class FnStepCost : StepCostFunction
        {
            private readonly Func<Object, AAction, Object, double> f;

            public FnStepCost(Func<Object, AAction, Object, double> f)
            {
                this.f = f;
            }

            public double c(Object s, AAction a, Object sDelta)
            {
                return f(s, a, sDelta);
            }
        }

        /** The integers of a state written as "x,y". */
        private static int[] xy(Object s)
        {
            return ((String)s).Split(',').Select(int.Parse).ToArray();
        }

        /** The states reached by breadth-first expansion from a state, with their depth. */
        private static Dictionary<Object, int> reachable(Problem problem, Object from)
        {
            var depth = new Dictionary<Object, int> { [from] = 0 };
            var queue = new Queue<Object>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                Object s = queue.Dequeue();
                foreach (AAction a in problem.getActionsFunction().actions(s))
                {
                    Object t = problem.getResultFunction().result(s, a);
                    if (!depth.ContainsKey(t))
                    {
                        depth[t] = depth[s] + 1;
                        queue.Enqueue(t);
                    }
                }
            }
            return depth;
        }

        // the sequence-rewriting puzzle: the equalities used left to right, and AB = BC both ways

        private static readonly String[][] REWRITINGS =
        {
            new[] { "AC", "E" }, new[] { "AB", "BC" }, new[] { "BB", "E" }, new[] { "BC", "AB" }
        };

        private static Problem rewriting(String start, bool bothWays = true)
        {
            var actions = new FnActions(s =>
            {
                String str = (String)s;
                var acts = new List<AAction>();
                foreach (String[] rule in REWRITINGS)
                {
                    if (!bothWays && rule[0] == "BC")
                    {
                        continue;
                    }
                    for (int i = str.IndexOf(rule[0], StringComparison.Ordinal); i >= 0;
                        i = str.IndexOf(rule[0], i + 1, StringComparison.Ordinal))
                    {
                        acts.Add(new DynamicAction(i + ":" + rule[0] + ":" + rule[1]));
                    }
                }
                // Ex = x
                for (int i = 0; i + 1 < str.Length; i++)
                {
                    if (str[i] == 'E')
                    {
                        acts.Add(new DynamicAction(i + ":E" + str[i + 1] + ":" + str[i + 1]));
                    }
                }
                return acts;
            });
            var result = new FnResult((s, a) =>
            {
                String[] parts = ((DynamicAction)a).getName().Split(':');
                String str = (String)s;
                int i = int.Parse(parts[0]);
                return str.Substring(0, i) + parts[2] + str.Substring(i + parts[1].Length);
            });
            return new Problem(start, actions, result, new DefaultGoalTest("E"));
        }

        // 3-Solving-Problems-By-Searching/ex_2
        [Fact]
        public void Ch03Ex2SequenceRewritingPuzzle()
        {
            Problem problem = rewriting("ABBC");
            var actions = new BreadthFirstSearch().search(problem);
            var states = new List<Object> { problem.getInitialState() };
            foreach (AAction a in actions)
            {
                Object s = states[states.Count - 1];
                // DynamicAction is compared by reference, so the action is looked up by name
                String name = ((DynamicAction)a).getName();
                Assert.Contains(problem.getActionsFunction().actions(s), b => ((DynamicAction)b).getName() == name);
                states.Add(problem.getResultFunction().result(s, a));
            }
            Assert.Equal(new List<Object> { "ABBC", "AEC", "AC", "E" }, states);
            // the sequences reachable from ABABAECCEC never grow, are finitely many and do not include E
            Problem hard = rewriting("ABABAECCEC");
            Dictionary<Object, int> space = reachable(hard, hard.getInitialState());
            Assert.Equal(64, space.Count);
            Assert.False(space.ContainsKey("E"));
            Assert.Empty(new BreadthFirstSearch().search(hard));
            // as in the community answer, with the equalities used only left to right:
            // 58 strings are reachable, and E is still not among them
            Dictionary<Object, int> leftToRight = reachable(rewriting("ABABAECCEC", false), "ABABAECCEC");
            Assert.Equal(58, leftToRight.Count);
            Assert.False(leftToRight.ContainsKey("E"));
            // painting a row of 3 floor squares: from an end the squares are painted
            // along a Hamiltonian path (2|F| - 1 = 5 actions); from the middle there is
            // none, and the optimal solution enters the middle square twice (6 actions),
            // as in the community answer; a disconnected floor has no solution
            Assert.Equal(5, painting(0, new[] { 0, 1, 2 }));
            Assert.Equal(6, painting(1, new[] { 0, 1, 2 }));
            Assert.Equal(-1, painting(0, new[] { 0, 2 }));
        }

        /**
         * The fewest actions that paint a row of floor squares from the given
         * square, or -1 if there are none: one paints the square under oneself or
         * moves to an adjacent unpainted floor square; the state is "square:painted",
         * the painted squares a bit mask.
         */
        private static int painting(int start, int[] floor)
        {
            int all = floor.Sum(q => 1 << q);
            var paint = new DynamicAction("Paint");
            var problem = new Problem(start + ":0",
                new FnActions(s =>
                {
                    int[] st = ((String)s).Split(':').Select(int.Parse).ToArray();
                    var acts = new List<AAction>();
                    if ((st[1] & (1 << st[0])) == 0)
                    {
                        acts.Add(paint);
                    }
                    foreach (int q in new[] { st[0] - 1, st[0] + 1 })
                    {
                        if (floor.Contains(q) && (st[1] & (1 << q)) == 0)
                        {
                            acts.Add(new DynamicAction(q.ToString()));
                        }
                    }
                    return acts;
                }),
                new FnResult((s, a) =>
                {
                    int[] st = ((String)s).Split(':').Select(int.Parse).ToArray();
                    String name = ((DynamicAction)a).getName();
                    return name == "Paint" ? st[0] + ":" + (st[1] | (1 << st[0])) : name + ":" + st[1];
                }),
                new FnGoal(s => int.Parse(((String)s).Split(':')[1]) == all));
            Dictionary<Object, int> depth = reachable(problem, problem.getInitialState());
            var goals = depth.Where(e => problem.isGoalState(e.Key)).Select(e => e.Value).ToList();
            return goals.Count == 0 ? -1 : goals.Min();
        }

        // a maze, with the exit at (8, 4) on the border

        private static readonly String[] MAZE =
        {
            "#########",
            "#.......#",
            "#.#####.#",
            "#.#...#.#",
            "#.#.#.#..",
            "#...#...#",
            "#########"
        };

        // north, east, south and west
        private static readonly int[][] HEADINGS = { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 } };

        private static bool open(int x, int y)
        {
            return y >= 0 && y < MAZE.Length && x >= 0 && x < MAZE[0].Length && MAZE[y][x] == '.';
        }

        private static List<int> openHeadings(int x, int y)
        {
            return Enumerable.Range(0, 4).Where(i => open(x + HEADINGS[i][0], y + HEADINGS[i][1])).ToList();
        }

        // 3-Solving-Problems-By-Searching/ex_3
        [Fact]
        public void Ch03Ex3MazeCellsAgainstTurningPoints()
        {
            const String start = "3,3", exit = "8,4";
            // the formulation on cells: move one cell north, east, south or west
            var cells = new Problem(start,
                new FnActions(s =>
                {
                    int[] p = xy(s);
                    return openHeadings(p[0], p[1]).Select(i => (AAction)new DynamicAction("NESW".Substring(i, 1)));
                }),
                new FnResult((s, a) =>
                {
                    int[] p = xy(s);
                    int i = "NESW".IndexOf(((DynamicAction)a).getName(), StringComparison.Ordinal);
                    return (p[0] + HEADINGS[i][0]) + "," + (p[1] + HEADINGS[i][1]);
                }),
                new DefaultGoalTest(exit));
            // a turning point is any cell that is not in the middle of a straight corridor
            var all = new List<String>();
            for (int y = 0; y < MAZE.Length; y++)
            {
                for (int x = 0; x < MAZE[y].Length; x++)
                {
                    if (open(x, y))
                    {
                        all.Add(x + "," + y);
                    }
                }
            }
            Func<int, int, bool> isPoint = (x, y) =>
            {
                List<int> h = openHeadings(x, y);
                bool straight = h.Count == 2 && h[1] - h[0] == 2;
                return !straight || x + "," + y == start || x + "," + y == exit;
            };
            var points = all.Where(c => isPoint(xy(c)[0], xy(c)[1])).ToList();
            // the formulation on turning points: move in a direction up to the next one
            var map = new ExtendableMap();
            foreach (String point in points)
            {
                int[] p = xy(point);
                foreach (int i in openHeadings(p[0], p[1]))
                {
                    int x = p[0] + HEADINGS[i][0], y = p[1] + HEADINGS[i][1], d = 1;
                    while (!isPoint(x, y))
                    {
                        x += HEADINGS[i][0];
                        y += HEADINGS[i][1];
                        d++;
                    }
                    map.addUnidirectionalLink(point, x + "," + y, (double)d);
                }
            }
            var full = new UniformCostSearch();
            assertSolves(cells, full.search(cells));
            var reduced = new UniformCostSearch();
            Assert.NotEmpty(reduced.search(mapProblem(map, start, exit)));
            Assert.Equal(8.0, pathCost(full));
            Assert.Equal(pathCost(full), pathCost(reduced));
            Assert.True(points.Count < all.Count);
        }

        /** The 3x3 sub-squares colored all red or all blue, neighbouring sub-squares in different colors. */
        private static bool colored(String s)
        {
            if (s.Length != 9)
            {
                return false;
            }
            for (int i = 0; i < 9; i++)
            {
                foreach (int j in new[] { i - 3, i + 3, i % 3 > 0 ? i - 1 : -1, i % 3 < 2 ? i + 1 : -1 })
                {
                    if (j >= 0 && j < 9 && s[j] == s[i])
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // 3-Solving-Problems-By-Searching/ex_4
        [Fact]
        public void Ch03Ex4UniformlyColoredSubSquaresHaveTwoSolutions()
        {
            // the state is the colors of the sub-squares colored so far, in order
            var red = new DynamicAction("R");
            var blue = new DynamicAction("B");
            var problem = new Problem("",
                new FnActions(s => ((String)s).Length < 9 ? new AAction[] { red, blue } : new AAction[0]),
                new FnResult((s, a) => (String)s + ((DynamicAction)a).getName()),
                new FnGoal(s => colored((String)s)));
            int states = 0;
            var solutions = new List<String>();
            var stack = new Stack<String>();
            stack.Push("");
            while (stack.Count > 0)
            {
                String s = stack.Pop();
                states++;
                if (problem.isGoalState(s))
                {
                    solutions.Add(s);
                }
                foreach (AAction a in problem.getActionsFunction().actions(s))
                {
                    stack.Push((String)problem.getResultFunction().result(s, a));
                }
            }
            Assert.Equal(1023, states);
            solutions.Sort(StringComparer.Ordinal);
            Assert.Equal(new List<String> { "BRBRBRBRB", "RBRBRBRBR" }, solutions);
            // the two checkerboards, with 5 and 4 red sub-squares (45 and 36 recolourings
            // of the all-blue grid), as in the community answer
            Assert.Equal(new List<int> { 36, 45 }, solutions.Select(sol => 9 * sol.Count(ch => ch == 'R')).OrderBy(x => x).ToList());
            var actions = new BreadthFirstSearch(new TreeSearch()).search(problem);
            Assert.Equal(9, actions.Count);
            Assert.True(colored((String)apply(problem, actions)));
        }

        // 3-Solving-Problems-By-Searching/ex_5
        [Fact]
        public void Ch03Ex5TwoFriendsMeetingOnTheRomaniaMap()
        {
            Func<String, String, double> D = (i, j) => romania.getPosition(i).distance(romania.getPosition(j));
            Func<Object, String[]> pair = s => ((String)s).Split('|');
            // the state is where the two friends are; each turn lasts as the longer of the two moves
            Func<String, String, Problem> meeting = (from1, from2) => new Problem(from1 + "|" + from2,
                new FnActions(s =>
                {
                    String[] p = pair(s);
                    return romania.getPossibleNextLocations(p[0]).SelectMany(a =>
                        romania.getPossibleNextLocations(p[1]).Select(b => (AAction)new DynamicAction(a + "|" + b)));
                }),
                new FnResult((s, a) => ((DynamicAction)a).getName()),
                new FnGoal(s => pair(s)[0] == pair(s)[1]),
                new FnStepCost((s, a, t) =>
                {
                    String[] p = pair(s), q = pair(t);
                    return Math.Max(romania.getDistance(p[0], q[0]).Value, romania.getDistance(p[1], q[1]).Value);
                }));
            var half = new FnHeuristic(s => D(pair(s)[0], pair(s)[1]) / 2);
            var pairs = new[] { new[] { R.ARAD, R.BUCHAREST }, new[] { R.ORADEA, R.EFORIE }, new[] { R.TIMISOARA, R.NEAMT } };
            foreach (String[] c in pairs)
            {
                var ucs = new UniformCostSearch();
                assertSolves(meeting(c[0], c[1]), ucs.search(meeting(c[0], c[1])));
                var astar = new AStarSearch(new GraphSearch(), half);
                assertSolves(meeting(c[0], c[1]), astar.search(meeting(c[0], c[1])));
                Assert.Equal(pathCost(ucs), pathCost(astar), 9);
                Assert.True(half.h(c[0] + "|" + c[1]) <= pathCost(ucs));
            }
            var aradBucharest = new UniformCostSearch();
            aradBucharest.search(meeting(R.ARAD, R.BUCHAREST));
            Assert.Equal(237.0, pathCost(aradBucharest), 9);
            // D itself, and so 2D, is not admissible: the friends cover the distance from both ends
            var aradOradea = new UniformCostSearch();
            aradOradea.search(meeting(R.ARAD, R.ORADEA));
            Assert.True(D(R.ARAD, R.ORADEA) > pathCost(aradOradea));
            // a chain A-B-C-D and a triangle D-E-F, friends in D and A: they meet after
            // 3 turns, and only if some friend visits a city twice, as in the community
            // answer; the state is "i|j|cities seen by i|cities seen by j"
            var roads = new Dictionary<char, String>
            {
                ['A'] = "B", ['B'] = "AC", ['C'] = "BD", ['D'] = "CEF", ['E'] = "DF", ['F'] = "DE"
            };
            Func<bool, Problem> chainTriangle = noRevisits => new Problem("D|A|D|A",
                new FnActions(s =>
                {
                    String[] w = ((String)s).Split('|');
                    return roads[w[0][0]].SelectMany(x => roads[w[1][0]]
                        .Where(y => !noRevisits || (!w[2].Contains(x) && !w[3].Contains(y)))
                        .Select(y => (AAction)new DynamicAction(x + "|" + y)));
                }),
                new FnResult((s, a) =>
                {
                    String[] w = ((String)s).Split('|');
                    String[] m = ((DynamicAction)a).getName().Split('|');
                    return m[0] + "|" + m[1] + "|" + String.Concat((w[2] + m[0]).Distinct().OrderBy(ch => ch))
                        + "|" + String.Concat((w[3] + m[1]).Distinct().OrderBy(ch => ch));
                }),
                new FnGoal(s => ((String)s)[0] == ((String)s)[2]));
            Assert.Equal(3, new BreadthFirstSearch().search(chainTriangle(false)).Count);
            Assert.Empty(new BreadthFirstSearch().search(chainTriangle(true)));
        }

        /** The states of the n-queens formulation that adds a queen to the leftmost empty column, in a row not attacked. */
        private static int queenStates(int n, List<int> rows)
        {
            int count = 1;
            if (rows.Count < n)
            {
                for (int row = 0; row < n; row++)
                {
                    int column = rows.Count;
                    if (!rows.Where((r, c) => r == row || Math.Abs(r - row) == column - c).Any())
                    {
                        rows.Add(row);
                        count += queenStates(n, rows);
                        rows.RemoveAt(rows.Count - 1);
                    }
                }
            }
            return count;
        }

        private static BigInteger factorial(int n)
        {
            BigInteger f = 1;
            for (int i = 2; i <= n; i++)
            {
                f *= i;
            }
            return f;
        }

        private static String scientific(double x, String format)
        {
            return x.ToString(format, CultureInfo.InvariantCulture);
        }

        // 3-Solving-Problems-By-Searching/ex_7
        [Fact]
        public void Ch03Ex7StatesOfTheIncrementalNQueensFormulation()
        {
            Assert.Equal(2057, queenStates(8, new List<int>())); // as in the community answer
            Assert.Equal(35539, queenStates(10, new List<int>())); // as in the community answer
            Assert.Equal(34.0, Math.Round(Math.Pow((double)factorial(8), 1.0 / 3))); // as in the community answer
            Assert.Equal(154.0, Math.Round(Math.Pow((double)factorial(10), 1.0 / 3))); // as in the community answer
            // a queen attacks at most 3 squares of the next column, so the product of
            // n - 3i over the queens placed bounds from below the number of states, and its
            // cube is at least n!
            for (int n = 1; n < 40; n++)
            {
                BigInteger bound = 1;
                for (int i = 0; i < (n + 2) / 3; i++)
                {
                    bound *= n - 3 * i;
                }
                Assert.True(BigInteger.Pow(bound, 3) >= factorial(n));
            }
            Assert.Equal("6.7e+09", scientific(Math.Pow((double)factorial(28), 1.0 / 3), "0.0e+00")); // as in the community answer
            Assert.Equal("6.4e+10", scientific(Math.Pow((double)factorial(30), 1.0 / 3), "0.0e+00")); // as in the community answer
            Assert.Equal("6.4e+11", scientific(Math.Pow((double)factorial(32), 1.0 / 3), "0.0e+00")); // as in the community answer
        }

        // 3-Solving-Problems-By-Searching/ex_19
        [Fact]
        public void Ch03Ex19WoodenRailwayPiecesAndTheSizeOfTheStateSpace()
        {
            // the count, the pegs and the holes of the straight pieces, the curved
            // pieces, and the forks with two pegs and with two holes
            int[][] pieces = { new[] { 12, 1, 1 }, new[] { 16, 1, 1 }, new[] { 2, 2, 1 }, new[] { 2, 1, 2 } };
            int pegs = pieces.Sum(p => p[0] * p[1]);
            int holes = pieces.Sum(p => p[0] * p[2]);
            Assert.Equal((34, 34), (pegs, holes)); // as in the community answer
            Assert.Equal((32, 33), (pegs - 2, holes - 1)); // as in the community answer
            Assert.Equal((33, 32), (pegs - 1, holes - 2)); // as in the community answer
            int openConnectors = 2 + pieces[2][0] + pieces[3][0];
            Assert.Equal(6, openConnectors); // as in the community answer
            BigInteger bound = 1;
            for (int k = 1; k < 32; k++)
            {
                bound *= openConnectors * 4 * (32 - k);
            }
            Assert.Equal(BigInteger.Pow(24, 31) * factorial(31), bound);
            Assert.Equal("5e+76", scientific((double)bound, "0e+00")); // as in the community answer
            BigInteger identical = factorial(12) * factorial(16) * 2 * 2;
            Assert.Equal("4e+22", scientific((double)identical, "0e+00")); // as in the community answer
            Assert.Equal("1e+54", scientific((double)bound / (double)identical, "0e+00")); // as in the community answer
        }

        // convex polygonal obstacles, counterclockwise

        private static readonly double[][][] POLYGONS =
        {
            new[] { new double[] { 2, 1 }, new double[] { 5, 1 }, new double[] { 5, 4 }, new double[] { 2, 4 } },
            new[] { new double[] { 6, 3 }, new double[] { 9, 2 }, new double[] { 8, 6 } },
            new[] { new double[] { 3, 6 }, new double[] { 6, 7 }, new double[] { 4, 9 } }
        };

        private static double cross(double[] o, double[] a, double[] b)
        {
            return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
        }

        private static bool properCross(double[] p, double[] q, double[] r, double[] s)
        {
            return cross(p, q, r) * cross(p, q, s) < 0 && cross(r, s, p) * cross(r, s, q) < 0;
        }

        private static bool inside(double[] pt, double[][] polygon)
        {
            return Enumerable.Range(0, polygon.Length).All(i => cross(polygon[i], polygon[(i + 1) % polygon.Length], pt) > 0);
        }

        private static bool visible(double[] a, double[] b)
        {
            double[] mid = { (a[0] + b[0]) / 2, (a[1] + b[1]) / 2 };
            return POLYGONS.All(polygon => !inside(mid, polygon) && Enumerable.Range(0, polygon.Length)
                .All(i => !properCross(a, b, polygon[i], polygon[(i + 1) % polygon.Length])));
        }

        private static double distance(double[] a, double[] b)
        {
            return Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]));
        }

        // 3-Solving-Problems-By-Searching/ex_9
        [Fact]
        public void Ch03Ex9ShortestPathAmongPolygonsOnTheVisibilityGraph()
        {
            // the states are the start (0), the goal (1) and the vertices of the polygons
            var vertices = new List<double[]> { new double[] { 0, 0 }, new double[] { 10, 8 } };
            vertices.AddRange(POLYGONS.SelectMany(p => p));
            Func<Problem> problem = () => new Problem(0,
                new FnActions(s => Enumerable.Range(0, vertices.Count)
                    .Where(w => w != (int)s && visible(vertices[(int)s], vertices[w]))
                    .Select(w => (AAction)new DynamicAction(w.ToString()))),
                new FnResult((s, a) => int.Parse(((DynamicAction)a).getName())),
                new DefaultGoalTest(1),
                new FnStepCost((s, a, t) => distance(vertices[(int)s], vertices[(int)t])));
            Assert.True(POLYGONS.All(p => !inside(p[0], p)));
            Assert.True(inside(new double[] { 3, 2 }, POLYGONS[0]));
            var astar = new AStarSearch(new GraphSearch(), new FnHeuristic(s => distance(vertices[(int)s], vertices[1])));
            var actions = astar.search(problem());
            assertSolves(problem(), actions);
            var ucs = new UniformCostSearch();
            ucs.search(problem());
            Assert.Equal(pathCost(ucs), pathCost(astar), 9);
            Assert.True(pathCost(astar) > distance(vertices[0], vertices[1]));
            // every segment of the path is clear of the obstacles
            int at = 0;
            foreach (AAction a in actions)
            {
                int next = int.Parse(((DynamicAction)a).getName());
                Assert.True(visible(vertices[at], vertices[next]));
                at = next;
            }
            Assert.Equal(1, at);
        }

        /** Iterative deepening on the 8-puzzle that modifies the state in place and undoes each move. */
        private static int inPlaceIterativeDeepening(int[] state)
        {
            int[] s = (int[])state.Clone();
            for (int limit = 0; ; limit++)
            {
                int found = inPlaceDepthLimited(s, limit);
                if (found >= 0)
                {
                    Assert.Equal(state, s);
                    return found;
                }
            }
        }

        private static int inPlaceDepthLimited(int[] s, int limit)
        {
            if (s.SequenceEqual(GOAL))
            {
                return 0;
            }
            if (limit == 0)
            {
                return -1;
            }
            int blank = Array.IndexOf(s, 0);
            foreach (int n in new[] { blank - 3, blank + 3, blank % 3 > 0 ? blank - 1 : -1, blank % 3 < 2 ? blank + 1 : -1 })
            {
                if (n < 0 || n >= 9)
                {
                    continue;
                }
                s[blank] = s[n];
                s[n] = 0;
                int found = inPlaceDepthLimited(s, limit - 1);
                s[n] = s[blank];
                s[blank] = 0;
                if (found >= 0)
                {
                    return found + 1;
                }
            }
            return -1;
        }

        // 3-Solving-Problems-By-Searching/ex_20
        [Fact]
        public void Ch03Ex20IterativeDeepeningWithInPlaceResultAndUndo()
        {
            EightPuzzleTable table = TABLE.Value;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 6).Take(4))
            {
                // the library copies the board at each RESULT
                var actions = new IterativeDeepeningSearch().search(eightPuzzle(board));
                Assert.Equal(6, actions.Count);
                Assert.Equal(6, inPlaceIterativeDeepening(board.getState()));
            }
        }

        /**
         * Iterative lengthening: depth-first search bounded by the path cost, the
         * bound raised each time to the lowest cost that exceeded it.
         */
        private static double iterativeLengthening(Problem p)
        {
            return iterativeLengthening(p, out int iterations);
        }

        private static double iterativeLengthening(Problem p, out int iterations)
        {
            double limit = 0;
            iterations = 0;
            while (true)
            {
                iterations++;
                double next = double.PositiveInfinity;
                double found = costLimited(p, p.getInitialState(), 0, limit, ref next, new List<Object>());
                if (!double.IsNaN(found))
                {
                    return found;
                }
                Assert.True(next < double.PositiveInfinity);
                limit = next;
            }
        }

        private static double costLimited(Problem p, Object s, double g, double limit, ref double next, List<Object> path)
        {
            if (g > limit + 1e-9)
            {
                next = Math.Min(next, g);
                return double.NaN;
            }
            if (p.isGoalState(s))
            {
                return g;
            }
            path.Add(s);
            double result = double.NaN;
            foreach (AAction a in p.getActionsFunction().actions(s))
            {
                Object t = p.getResultFunction().result(s, a);
                if (!path.Contains(t))
                {
                    result = costLimited(p, t, g + p.getStepCostFunction().c(s, a, t), limit, ref next, path);
                    if (!double.IsNaN(result))
                    {
                        break;
                    }
                }
            }
            path.RemoveAt(path.Count - 1);
            return result;
        }

        // 3-Solving-Problems-By-Searching/ex_21
        [Fact]
        public void Ch03Ex21IterativeLengtheningIsOptimalLikeUniformCostSearch()
        {
            var ucs = new UniformCostSearch();
            ucs.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal(pathCost(ucs), iterativeLengthening(mapProblem(romania, R.ARAD, R.BUCHAREST)), 9);
            EightPuzzleTable table = TABLE.Value;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 8).Take(2))
            {
                Assert.Equal(8.0, iterativeLengthening(eightPuzzle(board)), 9);
            }
            var tsp = new TravelingSalesmanProblem(new double[,] { { 0, 0 }, { 4, 0 }, { 4, 3 }, { 1, 5 }, { 2, 2 } });
            var tspUcs = new UniformCostSearch();
            assertSolves(tsp, tspUcs.search(tsp));
            Assert.Equal(pathCost(tspUcs), iterativeLengthening(tsp), 9);
            // as in the community answer: d + 1 iterations with unit costs, and about one
            // iteration per node with real-valued costs, on the 5 cities of the answer
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 8).Take(2))
            {
                iterativeLengthening(eightPuzzle(board), out int unitIterations);
                Assert.Equal(9, unitIterations);
            }
            var answer = new TravelingSalesmanProblem(CITIES_21);
            var answerUcs = new UniformCostSearch();
            answerUcs.search(answer);
            Assert.Equal(1.788, Math.Round(pathCost(answerUcs), 3));
            Assert.Equal(pathCost(answerUcs), iterativeLengthening(answer, out int realIterations), 9);
            Assert.Equal("49 48", realIterations + " " + answerUcs.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
        }

        // the cities of the community answers of exercises 3.21 and 3.26
        private static readonly double[,] CITIES_21 =
        {
            { 0.16494947983319797, 0.6897669242175674 }, { 0.6349999404047206, 0.4791004720574512 },
            { 0.21601434789390284, 0.7926333582002464 }, { 0.8078543019534277, 0.5124562396375931 },
            { 0.5050841534700117, 0.2360563634962105 }
        };

        private static readonly double[,] CITIES_26 =
        {
            { 0.7472912662232836, 0.20275263234590968 }, { 0.20515865409715361, 0.6007571260930179 },
            { 0.056757287143710644, 0.7763286005792798 }, { 0.7644111475143869, 0.04173628039785637 },
            { 0.6833949433521145, 0.5027374637992491 }
        };

        // 3-Solving-Problems-By-Searching/ex_24
        [Fact]
        public void Ch03Ex24VacuumWorldThreeByThreeWithDirtInTheTopRow()
        {
            // the state is "x,y,dirt", dirt a bit mask of the squares y * 3 + x, y = 0 the top row
            var moves = new Dictionary<String, int[]>
            {
                ["Up"] = new[] { 0, -1 }, ["Down"] = new[] { 0, 1 }, ["Left"] = new[] { -1, 0 }, ["Right"] = new[] { 1, 0 }
            };
            var suck = new DynamicAction("Suck");
            // the states generated, counted by the result function
            var generated = new int[1];
            var problem = new Problem("1,1,7",
                new FnActions(s =>
                {
                    int[] st = xy(s);
                    var acts = new List<AAction>();
                    if ((st[2] & (1 << (st[1] * 3 + st[0]))) != 0)
                    {
                        acts.Add(suck);
                    }
                    acts.AddRange(moves.Where(m => st[0] + m.Value[0] >= 0 && st[0] + m.Value[0] < 3
                            && st[1] + m.Value[1] >= 0 && st[1] + m.Value[1] < 3)
                        .Select(m => (AAction)new DynamicAction(m.Key)));
                    return acts;
                }),
                new FnResult((s, a) =>
                {
                    generated[0]++;
                    int[] st = xy(s);
                    String name = ((DynamicAction)a).getName();
                    if (name == "Suck")
                    {
                        return st[0] + "," + st[1] + "," + (st[2] & ~(1 << (st[1] * 3 + st[0])));
                    }
                    return (st[0] + moves[name][0]) + "," + (st[1] + moves[name][1]) + "," + st[2];
                }),
                new FnGoal(s => xy(s)[2] == 0));
            var ucs = new UniformCostSearch();
            assertSolves(problem, ucs.search(problem));
            // the number of dirty squares, each needing a Suck, plus the distance to the
            // farthest of them is admissible
            var h = new FnHeuristic(s =>
            {
                int[] st = xy(s);
                int count = 0, farthest = 0;
                for (int square = 0; square < 9; square++)
                {
                    if ((st[2] & (1 << square)) != 0)
                    {
                        count++;
                        farthest = Math.Max(farthest, Math.Abs(square % 3 - st[0]) + Math.Abs(square / 3 - st[1]));
                    }
                }
                return count + farthest;
            });
            var astar = new AStarSearch(new GraphSearch(), h);
            var plan = astar.search(problem);
            assertSolves(problem, plan);
            Assert.Equal(7.0, pathCost(ucs));
            Assert.Equal(7.0, pathCost(astar));
            // as in the community answer: the plan, and the states generated by each search
            var counts = new List<int>();
            foreach (Search search in new Search[] { new AStarSearch(new GraphSearch(), h), new BreadthFirstSearch(), new UniformCostSearch() })
            {
                generated[0] = 0;
                search.search(problem);
                counts.Add(generated[0]);
            }
            Assert.Equal("Up, Suck, Left, Suck, Right, Right, Suck | 64 114 145", names(plan) + " | " + string.Join(" ", counts));
        }

        // n vehicles on an n x n grid: the state is "x,y;x,y;...", vehicle i in position i

        private static readonly int[][] VEHICLE_STEPS =
        {
            new[] { 0, 0 }, new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 }
        };

        private static int[][] positions(Object s)
        {
            return ((String)s).Split(';').Select(p => p.Split(',').Select(int.Parse).ToArray()).ToArray();
        }

        /**
         * The joint moves: each vehicle moves one square or stays, or hops over an
         * adjacent vehicle that stays (at most one hop over each), with no two
         * vehicles on the same square and no two vehicles swapping squares.
         */
        private static List<String> vehicleMoves(int n, int[][] state)
        {
            Func<int, int, bool> within = (x, y) => x >= 0 && x < n && y >= 0 && y < n;
            // each option is (x, y, the vehicle hopped over or -1)
            var options = new List<List<int[]>>();
            foreach (int[] v in state)
            {
                var opts = VEHICLE_STEPS.Where(d => within(v[0] + d[0], v[1] + d[1]))
                    .Select(d => new[] { v[0] + d[0], v[1] + d[1], -1 }).ToList();
                foreach (int[] d in VEHICLE_STEPS.Skip(1))
                {
                    int j = Array.FindIndex(state, w => w[0] == v[0] + d[0] && w[1] == v[1] + d[1]);
                    if (j >= 0 && within(v[0] + 2 * d[0], v[1] + 2 * d[1]))
                    {
                        opts.Add(new[] { v[0] + 2 * d[0], v[1] + 2 * d[1], j });
                    }
                }
                options.Add(opts);
            }
            var moves = new List<String>();
            chooseMoves(state, options, new List<int[]>(), moves);
            return moves;
        }

        private static void chooseMoves(int[][] state, List<List<int[]>> options, List<int[]> chosen, List<String> moves)
        {
            int k = state.Length;
            if (chosen.Count == k)
            {
                if (chosen.Select(c => c[0] + "," + c[1]).Distinct().Count() < k)
                {
                    return;
                }
                var hopped = chosen.Where(c => c[2] >= 0).Select(c => c[2]).ToList();
                if (hopped.Distinct().Count() < hopped.Count
                    || hopped.Any(j => chosen[j][0] != state[j][0] || chosen[j][1] != state[j][1]))
                {
                    return;
                }
                for (int a = 0; a < k; a++)
                {
                    for (int b = a + 1; b < k; b++)
                    {
                        if (chosen[a][0] == state[b][0] && chosen[a][1] == state[b][1]
                            && chosen[b][0] == state[a][0] && chosen[b][1] == state[a][1])
                        {
                            return;
                        }
                    }
                }
                moves.Add(string.Join(";", chosen.Select(c => c[0] + "," + c[1])));
                return;
            }
            foreach (int[] option in options[chosen.Count])
            {
                chosen.Add(option);
                chooseMoves(state, options, chosen, moves);
                chosen.RemoveAt(chosen.Count - 1);
            }
        }

        // 3-Solving-Problems-By-Searching/ex_33
        [Fact]
        public void Ch03Ex33VehiclesAndTheAdmissibleCombinationsOfSingleVehicleDistances()
        {
            foreach (int n in new[] { 2, 3 })
            {
                String start = string.Join(";", Enumerable.Range(0, n).Select(i => i + ",0"));
                int[][] goal = Enumerable.Range(0, n).Select(i => new[] { n - 1 - i, n - 1 }).ToArray();
                var problem = new Problem(start,
                    new FnActions(s => vehicleMoves(n, positions(s)).Select(m => (AAction)new DynamicAction(m))),
                    new FnResult((s, a) => ((DynamicAction)a).getName()),
                    new DefaultGoalTest(string.Join(";", goal.Select(g => g[0] + "," + g[1]))));
                // the Manhattan distance of each vehicle alone
                Func<Object, List<int>> single = s => positions(s)
                    .Select((p, i) => Math.Abs(p[0] - goal[i][0]) + Math.Abs(p[1] - goal[i][1])).ToList();
                // a hop covers two squares, so only half the distance is admissible together with the hops
                var halfMax = new FnHeuristic(s => single(s).Max(h => (h + 1) / 2));
                var bfs = new BreadthFirstSearch().search(problem);
                assertSolves(problem, bfs);
                var astar = new AStarSearch(new GraphSearch(), halfMax);
                assertSolves(problem, astar.search(problem));
                Assert.Equal((double)bfs.Count, pathCost(astar));
                if (n == 3)
                {
                    Assert.Equal(4, bfs.Count);
                    // the moves can be undone, so the depth from the goal is the true cost of every state
                    Dictionary<Object, int> cost = reachable(problem, string.Join(";", goal.Select(g => g[0] + "," + g[1])));
                    Assert.Equal(504, cost.Count);
                    Assert.True(cost.All(e => single(e.Key).Min() <= e.Value));
                    Assert.True(cost.All(e => halfMax.h(e.Key) <= e.Value));
                    // the sum, and with hops even the maximum, overestimate some states
                    Assert.True(cost.Any(e => single(e.Key).Sum() > e.Value));
                    Assert.True(cost.Any(e => single(e.Key).Max() > e.Value));
                    // the maximum overestimates 126 states; the community answer counts
                    // 130, as it lets two adjacent vehicles swap squares
                    Assert.Equal(126, cost.Count(e => single(e.Key).Max() > e.Value));
                    // as in the community answer: with vehicle 2 on its goal, vehicle 1
                    // hops over it while vehicle 3 moves up, so the true cost 1 is below
                    // the maximum 2 of the single distances
                    Assert.Contains(string.Join(";", goal.Select(g => g[0] + "," + g[1])), vehicleMoves(n, positions("0,2;1,2;0,1")));
                    Assert.Equal(new List<int> { 2, 0, 1 }, single("0,2;1,2;0,1"));
                }
            }
        }

        private static readonly int[][] KNIGHT =
        {
            new[] { 1, 2 }, new[] { 2, 1 }, new[] { -1, 2 }, new[] { -2, 1 },
            new[] { 1, -2 }, new[] { 2, -1 }, new[] { -1, -2 }, new[] { -2, -1 }
        };

        // 3-Solving-Problems-By-Searching/ex_34
        [Fact]
        public void Ch03Ex34TwoKnightsAndTheCombinationsOfSingleKnightDistances()
        {
            const int size = 5;
            Func<int, int, bool> within = (x, y) => x >= 0 && x < size && y >= 0 && y < size;
            // the distance of one knight alone, by breadth-first search on the board
            var knight = new Problem("0,0",
                new FnActions(s => KNIGHT.Where(m => within(xy(s)[0] + m[0], xy(s)[1] + m[1]))
                    .Select(m => (AAction)new DynamicAction(m[0] + "," + m[1]))),
                new FnResult((s, a) => (xy(s)[0] + xy(((DynamicAction)a).getName())[0]) + ","
                    + (xy(s)[1] + xy(((DynamicAction)a).getName())[1])),
                new DefaultGoalTest("-1,-1"));
            var distances = new Dictionary<String, Dictionary<Object, int>>();
            Func<String, String, int> single = (from, to) =>
            {
                if (!distances.ContainsKey(to))
                {
                    distances[to] = reachable(knight, to);
                }
                return distances[to][from];
            };
            // the state is "x,y;x,y"; both knights may move at once, or only one at a time
            Func<String, String, bool, Problem> knights = (start, target, together) => new Problem(start,
                new FnActions(s =>
                {
                    int[][] p = positions(s);
                    var jumps = KNIGHT.Concat(new[] { new[] { 0, 0 } }).ToArray();
                    var acts = new List<AAction>();
                    foreach (int[] ja in jumps)
                    {
                        foreach (int[] jb in jumps)
                        {
                            bool movesA = ja[0] != 0 || ja[1] != 0, movesB = jb[0] != 0 || jb[1] != 0;
                            int ax = p[0][0] + ja[0], ay = p[0][1] + ja[1], bx = p[1][0] + jb[0], by = p[1][1] + jb[1];
                            if ((movesA || movesB) && (together || !(movesA && movesB)) && within(ax, ay)
                                && within(bx, by) && (ax != bx || ay != by))
                            {
                                acts.Add(new DynamicAction(ax + "," + ay + ";" + bx + "," + by));
                            }
                        }
                    }
                    return acts;
                }),
                new FnResult((s, a) => ((DynamicAction)a).getName()),
                new DefaultGoalTest(target));
            var cases = new[] { new[] { "0,0;4,4", "4,4;0,0" }, new[] { "0,0;1,0", "2,2;3,3" } };
            foreach (String[] c in cases)
            {
                String[] goals = c[1].Split(';');
                Func<Object, int[]> h = s =>
                {
                    String[] p = ((String)s).Split(';');
                    return new[] { single(p[0], goals[0]), single(p[1], goals[1]) };
                };
                // moving both at once the maximum is admissible, and the sum overestimates
                var both = new BreadthFirstSearch().search(knights(c[0], c[1], true));
                assertSolves(knights(c[0], c[1], true), both);
                var maxSearch = new AStarSearch(new GraphSearch(), new FnHeuristic(s => h(s).Max()));
                assertSolves(knights(c[0], c[1], true), maxSearch.search(knights(c[0], c[1], true)));
                Assert.Equal((double)both.Count, pathCost(maxSearch));
                Assert.True(h(c[0]).Sum() > both.Count);
                // moving one at a time even the sum is admissible
                var apart = new BreadthFirstSearch().search(knights(c[0], c[1], false));
                var sumSearch = new AStarSearch(new GraphSearch(), new FnHeuristic(s => h(s).Sum()));
                assertSolves(knights(c[0], c[1], false), sumSearch.search(knights(c[0], c[1], false)));
                Assert.Equal((double)apart.Count, pathCost(sumSearch));
                Assert.Equal(h(c[0]).Sum(), apart.Count);
            }
            // as in the community answer: both take 4 actions, and the sum of the
            // single-knight costs overestimates
            Assert.Equal(4, new BreadthFirstSearch().search(knights("0,0;1,0", "4,4;3,4", true)).Count);
            Assert.Equal(4, new BreadthFirstSearch().search(knights("0,0;4,4", "4,4;0,0", true)).Count);
            Assert.Equal(6, single("0,0", "4,4") + single("1,0", "3,4"));
        }

        // 3-Solving-Problems-By-Searching/ex_38
        [Fact]
        public void Ch03Ex38AStarWithTheMinimumSpanningTreeHeuristicOnRandomTsps()
        {
            var random = new Random(38);
            for (int k = 0; k < 3; k++)
            {
                var coordinates = new double[6, 2];
                for (int i = 0; i < 6; i++)
                {
                    coordinates[i, 0] = random.NextDouble() * 10;
                    coordinates[i, 1] = random.NextDouble() * 10;
                }
                var tsp = new TravelingSalesmanProblem(coordinates);
                // the best completion of a partial tour, by enumerating the orders of the cities left
                Func<Tour, double> bestCompletion = null;
                bestCompletion = tour =>
                {
                    int last = tour.getCity(tour.getCount() - 1);
                    var left = Enumerable.Range(0, 6).Where(c => !tour.contains(c)).ToList();
                    if (left.Count == 0)
                    {
                        return tsp.getDistance(last, 0);
                    }
                    return left.Min(c => tsp.getDistance(last, c) + bestCompletion(tour.extend(c)));
                };
                var astar = new AStarSearch(new GraphSearch(), tsp);
                var tour0 = (Tour)apply(tsp, astar.search(tsp));
                Assert.True(tsp.isGoalState(tour0));
                Assert.Equal(bestCompletion(new Tour(0)), tsp.length(tour0), 9);
                // the heuristic never exceeds the cost of completing the tour
                var partial = new List<Tour> { new Tour(0) };
                for (int depth = 0; depth < 3; depth++)
                {
                    partial = partial.SelectMany(t => Enumerable.Range(1, 5).Where(c => !t.contains(c))
                        .Select(c => t.extend(c))).ToList();
                    Assert.All(partial, t => Assert.True(tsp.h(t) <= bestCompletion(t) + 1e-9));
                }
            }
        }

        /** The Manhattan distance plus two moves for each tile to take out of a row or column in conflict. */
        private static int linearConflict(int[] s)
        {
            int extra = 0;
            for (int line = 0; line < 3; line++)
            {
                foreach (bool row in new[] { true, false })
                {
                    // the goal positions along the line of the tiles that belong to it, in order
                    var goals = new List<int>();
                    for (int k = 0; k < 3; k++)
                    {
                        int t = s[row ? line * 3 + k : k * 3 + line];
                        if (t != 0 && (row ? t / 3 == line : t % 3 == line))
                        {
                            goals.Add(row ? t % 3 : t / 3);
                        }
                    }
                    int conflicts = 0;
                    if (goals.Count == 2 && goals[0] > goals[1])
                    {
                        conflicts = 1;
                    }
                    if (goals.Count == 3)
                    {
                        int inv = (goals[0] > goals[1] ? 1 : 0) + (goals[0] > goals[2] ? 1 : 0) + (goals[1] > goals[2] ? 1 : 0);
                        conflicts = inv == 0 ? 0 : inv == 3 ? 2 : 1;
                    }
                    extra += 2 * conflicts;
                }
            }
            return (int)manhattan(new EightPuzzleBoard(s)) + extra;
        }

        // 3-Solving-Problems-By-Searching/ex_40
        [Fact]
        public void Ch03Ex40BetterInformedEightPuzzleHeuristicsExpandFewerNodes()
        {
            var heuristics = new Dictionary<String, HeuristicFunction>
            {
                ["misplaced"] = new MisplacedTilleHeuristicFunction(),
                ["gaschnig"] = new FnHeuristic(s => gaschnig(((EightPuzzleBoard)s).getState())),
                ["manhattan"] = new ManhattanHeuristicFunction(),
                ["linearConflict"] = new FnHeuristic(s => linearConflict(((EightPuzzleBoard)s).getState()))
            };
            var total = heuristics.Keys.ToDictionary(k => k, k => 0);
            EightPuzzleTable table = TABLE.Value;
            foreach (EightPuzzleBoard board in table.order.Where(b => table.distance[b] == 18).Take(4))
            {
                foreach (var entry in heuristics)
                {
                    var astar = new AStarSearch(new GraphSearch(), entry.Value);
                    assertSolves(eightPuzzle(board), astar.search(eightPuzzle(board)));
                    // all four are consistent, so A* graph search is optimal with each
                    Assert.Equal(18.0, pathCost(astar));
                    total[entry.Key] += astar.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED);
                }
            }
            Assert.True(total["linearConflict"] <= total["manhattan"]);
            Assert.True(total["manhattan"] <= total["misplaced"]);
            Assert.True(total["gaschnig"] <= total["misplaced"]);
            // with the goal of Nilsson's sequence score (blank in the centre), 181440
            // states are reachable and the farthest are 30 moves away, as in the
            // community answer
            var centre = new EightPuzzleBoard(new[] { 1, 2, 3, 8, 0, 4, 7, 6, 5 });
            Dictionary<Object, int> fromCentre = reachable(eightPuzzle(centre), centre);
            Assert.Equal(181440, fromCentre.Count);
            Assert.Equal(30, fromCentre.Values.Max());
        }
    }
}
