using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.environment.eightpuzzle;
using aima.core.environment.grid;
using aima.core.environment.map;
using aima.core.environment.onedim;
using aima.core.environment.pour;
using aima.core.environment.tsp;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using aima.core.search.local;
using aima.core.search.online;
using aima.core.search.uninformed;
using aima.core.util;
using Xunit;
using static aima.test.SearchTestUtil;
using R = aima.core.environment.map.SimplifiedRoadMapOfPartOfRomania;

namespace aima.test
{
    /**
     * The search algorithms and problems of aima-python's search module missing before.
     *
     * @author Donato Meoli
     */
    public class SearchExtrasTest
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

        private static XYLocation at(int x, int y)
        {
            return new XYLocation(x, y);
        }

        // IDA*

        [Fact]
        public void IterativeDeepeningAStarSearchFindsTheCheapestPath()
        {
            var search = new IterativeDeepeningAStarSearch(toBucharest());
            var actions = search.search(mapProblem(romania, R.ARAD, R.BUCHAREST));
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(actions));
            Assert.Equal(418.0, search.getMetrics().getDouble(IterativeDeepeningAStarSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void IterativeDeepeningAStarSearchIsOptimalOnTheEightPuzzle()
        {
            Problem problem = eightPuzzle(new[] { 1, 4, 2, 7, 5, 8, 3, 0, 6 });
            var actions = new IterativeDeepeningAStarSearch(new ManhattanHeuristicFunction()).search(problem);
            var astar = new AStarSearch(new GraphSearch(), new ManhattanHeuristicFunction()).search(problem);
            Assert.Equal(astar.Count, actions.Count);
            assertSolves(problem, actions);
        }

        [Fact]
        public void IterativeDeepeningAStarSearchFailsWithoutASolution()
        {
            // the goal is walled off, so the search ends when no bound is left
            var boxed = new GridProblem(at(0, 0), at(2, 2), 3, 3, new[] { at(1, 2), at(2, 1) });
            var search = new IterativeDeepeningAStarSearch(boxed);
            Assert.Empty(search.search(boxed));
            Assert.Null(search.findNode(boxed));
        }

        // tree variants of the best-first searches

        [Fact]
        public void TreeSearchVariantsMatchTheGraphSearchOnes()
        {
            Problem problem = mapProblem(romania, R.ARAD, R.BUCHAREST);
            var astar = new AStarSearch(new TreeSearch(), toBucharest());
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(astar.search(problem)));
            Assert.Equal(418.0, astar.getMetrics().getDouble(QueueSearch.METRIC_PATH_COST));
            var ucs = new UniformCostSearch(new TreeSearch());
            Assert.Equal("Sibiu, RimnicuVilcea, Pitesti, Bucharest", locations(ucs.search(problem)));
        }

        // local search variants on PeakFindingProblem

        private static readonly double[,] TWO_ROWS = { { 0, 5, 10, 20 }, { -3, 7, 11, 5 } };
        private static readonly double[,] THREE_ROWS = { { 0, 5, 10, 8 }, { -3, 7, 9, 999 }, { 1, 2, 5, 11 } };
        private static readonly double[,] UNIMODAL = { { 1, 2, 3 }, { 2, 3, 4 }, { 3, 4, 5 } };

        private static Object climb(XYLocation initial, double[,] grid)
        {
            var problem = new PeakFindingProblem(initial, grid);
            var search = new HillClimbingSearch(problem);
            Assert.Empty(search.search(problem));
            return search.getLastSearchState();
        }

        [Fact]
        public void HillClimbingOnPeakFindingProblems()
        {
            Assert.Equal(at(0, 3), climb(at(0, 0), TWO_ROWS));
            Assert.Equal(at(0, 2), climb(at(0, 0), THREE_ROWS));
            Assert.Equal(at(1, 3), climb(at(2, 0), THREE_ROWS));
        }

        [Fact]
        public void PeakFindingProblemStaysWithinTheGrid()
        {
            var problem = new PeakFindingProblem(at(0, 0), TWO_ROWS);
            var corner = problem.getActionsFunction().actions(at(0, 0));
            Assert.Equal(2, corner.Count);
            Assert.Contains(GridDirection.N, corner);
            Assert.Contains(GridDirection.E, corner);
            Assert.Equal(8, new PeakFindingProblem(at(1, 1), THREE_ROWS, GridDirection.EIGHT)
                .getActionsFunction().actions(at(1, 1)).Count);
            Assert.Equal(5.0, problem.value(at(1, 3)));
            Assert.Equal(-20.0, problem.h(at(0, 3)));
        }

        [Fact]
        public void LocalSearchVariantsClimbTheSinglePeak()
        {
            var random = new Random(0);
            var problem = new PeakFindingProblem(at(0, 0), UNIMODAL);

            var stochastic = new StochasticHillClimbingSearch(problem, random);
            stochastic.search(problem);
            Assert.Equal(at(2, 2), stochastic.getLastSearchState());

            var firstChoice = new FirstChoiceHillClimbingSearch(problem, random);
            firstChoice.search(problem);
            Assert.Equal(at(2, 2), firstChoice.getLastSearchState());

            var beam = new LocalBeamSearch(problem, 3);
            beam.search(problem);
            Assert.Equal(at(2, 2), beam.getLastSearchState());

            var restarts = new RandomRestartHillClimbingSearch(problem, () => at(random.Next(3), random.Next(3)), 5);
            restarts.search(problem);
            Assert.Equal(at(2, 2), restarts.getLastSearchState());
            Assert.Equal(5, restarts.getMetrics().getInt(RandomRestartHillClimbingSearch.METRIC_RESTARTS));
        }

        [Fact]
        public void RandomRestartHillClimbingStopsAtTheFirstGoal()
        {
            // on an open grid every hill-climbing search reaches the goal
            var problem = new GridProblem(at(0, 0), at(4, 4), 5, 5, new XYLocation[0]);
            var random = new Random(3);
            var search = new RandomRestartHillClimbingSearch(problem, () => at(random.Next(5), random.Next(5)), 10);
            var actions = search.search(problem);
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(1, search.getMetrics().getInt(RandomRestartHillClimbingSearch.METRIC_RESTARTS));
            Assert.Equal(at(4, 4), search.getLastSearchState());
            var fromStart = new Problem(search.getLastInitialState(), problem.getActionsFunction(),
                problem.getResultFunction(), problem.getGoalTest());
            Assert.Equal(at(4, 4), apply(fromStart, actions));
        }

        [Fact]
        public void LocalBeamSearchHaltsOnAGoal()
        {
            var problem = new GridProblem(at(0, 0), at(3, 2), 4, 4, new XYLocation[0]);
            var search = new LocalBeamSearch(problem, 2);
            var actions = search.search(problem);
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(5, actions.Count);
            assertSolves(problem, actions);
        }

        // GridProblem, PourProblem, TravelingSalesmanProblem

        [Fact]
        public void GridProblemGoesAroundTheWall()
        {
            var walls = Enumerable.Range(0, 4).Select(y => at(2, y)).ToList();
            var problem = new GridProblem(at(0, 0), at(4, 0), 5, 5, walls);
            var astar = new AStarSearch(new GraphSearch(), problem).search(problem);
            var bfs = new BreadthFirstSearch().search(problem);
            Assert.Equal(12, astar.Count);
            Assert.Equal(12, bfs.Count);
            assertSolves(problem, astar);
            Object state = problem.getInitialState();
            foreach (var a in astar)
            {
                state = problem.getResultFunction().result(state, a);
                Assert.True(problem.isPassable((XYLocation)state));
            }
            var boxed = new GridProblem(at(0, 0), at(4, 4), 5, 5, new[] { at(3, 4), at(4, 3) });
            Assert.Empty(new AStarSearch(new GraphSearch(), boxed).search(boxed));
        }

        [Fact]
        public void PourProblemMeasuresFourWithJugsOfThreeAndFive()
        {
            var problem = new PourProblem(new[] { 0, 0 }, new[] { 3, 5 }, new[] { 4 });
            var actions = new BreadthFirstSearch().search(problem);
            Assert.Equal(6, actions.Count);
            var last = (JugLevels)apply(problem, actions);
            Assert.Contains(4, last.toArray());
            Assert.Equal(new JugLevels(3, 0), problem.getResultFunction().result(new JugLevels(0, 0),
                new PourAction(PourAction.FILL, 0, 0)));
            Assert.Equal(new JugLevels(0, 3), problem.getResultFunction().result(new JugLevels(3, 0),
                new PourAction(PourAction.POUR, 0, 1)));
            Assert.Equal(new JugLevels(1, 5), problem.getResultFunction().result(new JugLevels(3, 3),
                new PourAction(PourAction.POUR, 0, 1)));
        }

        [Fact]
        public void TravelingSalesmanFindsTheShortestTour()
        {
            var tsp = new TravelingSalesmanProblem(new double[,] { { 0, 0 }, { 0, 1 }, { 1, 1 }, { 1, 0 }, { 0.5, 2 } });
            var actions = new AStarSearch(new GraphSearch(), tsp).search(tsp);
            var tour = (Tour)apply(tsp, actions);
            Assert.True(tsp.isGoalState(tour));
            Assert.Equal(0, tour.getCity(0));
            Assert.Equal(0, tour.getCity(tour.getCount() - 1));
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, tour.getCities().Distinct().OrderBy(c => c));
            Assert.Equal(3 + Math.Sqrt(5), tsp.length(tour), 9);
            // the heuristic is the weight of the spanning tree of the unvisited cities
            Assert.Equal(2.0, tsp.h(new Tour(0, 4)), 9);
            Assert.Equal(0.0, tsp.h(new Tour(0, 1, 2, 3, 4)), 9);
        }

        // online search on the one-dimensional state space of Figure 4.23

        private class StatePercept : Percept
        {
            public readonly Object state;

            public StatePercept(Object state)
            {
                this.state = state;
            }
        }

        private class StateOfPercept : PerceptToStateFunction
        {
            public Object getState(Percept p)
            {
                return ((StatePercept)p).state;
            }
        }

        private static Object drive(AbstractAgent agent, String start, int maxSteps)
        {
            ResultFunction result = OneDimStateSpace.getResultFunction();
            Object state = start;
            for (int i = 0; i < maxSteps; i++)
            {
                aima.core.agent.Action a = agent.execute(new StatePercept(state));
                if (a.isNoOp())
                {
                    return state;
                }
                Assert.Contains(a, OneDimStateSpace.getActionsFunction().actions(state));
                state = result.result(state, a);
            }
            return null;
        }

        [Fact]
        public void OnlineDfsAgentReachesTheGoal()
        {
            OnlineSearchProblem problem = OneDimStateSpace.createOnlineSearchProblem(OneDimStateSpace.STATE_5);
            var agent = new OnlineDFSAgent(problem, new StateOfPercept());
            Assert.Equal(OneDimStateSpace.STATE_5, drive(agent, OneDimStateSpace.STATE_3, 40));
            Assert.False(agent.isAlive());
            var atGoal = new OnlineDFSAgent(problem, new StateOfPercept());
            Assert.True(atGoal.execute(new StatePercept(OneDimStateSpace.STATE_5)).isNoOp());
        }

        [Fact]
        public void OnlineDfsAgentExploresEveryStateWhenTheGoalIsMissing()
        {
            // with an unreachable goal the agent backtracks to the start and stops
            OnlineSearchProblem problem = OneDimStateSpace.createOnlineSearchProblem("State_7");
            var agent = new OnlineDFSAgent(problem, new StateOfPercept());
            Assert.Equal(OneDimStateSpace.STATE_3, drive(agent, OneDimStateSpace.STATE_3, 100));
        }

        [Fact]
        public void LrtaStarAgentReachesTheGoal()
        {
            OnlineSearchProblem problem = OneDimStateSpace.createOnlineSearchProblem(OneDimStateSpace.STATE_5);
            var agent = new LRTAStarAgent(problem, new StateOfPercept(), OneDimStateSpace.getHeuristicFunction());
            Assert.Equal(OneDimStateSpace.STATE_5, drive(agent, OneDimStateSpace.STATE_3, 40));
            var atGoal = new LRTAStarAgent(problem, new StateOfPercept(), OneDimStateSpace.getHeuristicFunction());
            Assert.True(atGoal.execute(new StatePercept(OneDimStateSpace.STATE_5)).isNoOp());
        }

        [Fact]
        public void OneDimStateSpaceOfFigure4_23()
        {
            Assert.Equal(6, OneDimStateSpace.getStates().Count);
            Assert.Equal(new[] { 8.0, 9.0, 2.0, 2.0, 4.0, 3.0 },
                OneDimStateSpace.getStates().Select(s => OneDimStateSpace.getHeuristicFunction().h(s)));
            Problem problem = OneDimStateSpace.createProblem(OneDimStateSpace.STATE_1, OneDimStateSpace.STATE_6);
            var actions = new BreadthFirstSearch().search(problem);
            Assert.Equal(5, actions.Count);
            Assert.All(actions, a => Assert.Same(OneDimStateSpace.RIGHT, a));
        }

        // SIMPLE-PROBLEM-SOLVING-AGENT (Figure 3.1): a traveller in Romania, who
        // formulates the goal of reaching Bucharest, searches for a route and
        // follows it

        private class RomaniaTraveller : SimpleProblemSolvingAgent
        {
            private readonly Map map;
            private String location;
            public int metricsNotified = 0;

            public RomaniaTraveller(Map map, int maxGoalsToFormulate) : base(maxGoalsToFormulate)
            {
                this.map = map;
            }

            protected override State updateState(Percept p)
            {
                location = (String)((StatePercept)p).state;
                var state = new DynamicState();
                state.setAttribute("location", location);
                return state;
            }

            protected override Object formulateGoal()
            {
                return R.BUCHAREST;
            }

            protected override Problem formulateProblem(Object goal)
            {
                return mapProblem(map, location, (String)goal);
            }

            protected override List<aima.core.agent.Action> search(Problem problem)
            {
                return new BreadthFirstSearch().search(problem);
            }

            protected override void notifyViewOfMetrics()
            {
                metricsNotified++;
            }
        }

        [Fact]
        public void SimpleProblemSolvingAgentFollowsTheSolutionOfItsProblem()
        {
            var agent = new RomaniaTraveller(romania, 1);
            var route = new List<aima.core.agent.Action>();
            String at = R.ARAD;
            for (int i = 0; i < 3; i++)
            {
                aima.core.agent.Action a = agent.execute(new StatePercept(at));
                route.Add(a);
                at = ((MoveToAction)a).getToLocation();
            }
            Assert.Equal("Sibiu, Fagaras, Bucharest", locations(route));
            Assert.True(agent.isAlive());
            // the action sequence is over and no more goals are formulated
            Assert.True(agent.execute(new StatePercept(R.BUCHAREST)).isNoOp());
            Assert.False(agent.isAlive());
            Assert.Equal(1, agent.metricsNotified);

            // a second goal, formulated at Bucharest, is already achieved
            var twice = new RomaniaTraveller(romania, 2);
            Assert.Equal(R.SIBIU, ((MoveToAction)twice.execute(new StatePercept(R.ARAD))).getToLocation());
            Assert.Equal(R.FAGARAS, ((MoveToAction)twice.execute(new StatePercept(R.SIBIU))).getToLocation());
            Assert.Equal(R.BUCHAREST, ((MoveToAction)twice.execute(new StatePercept(R.FAGARAS))).getToLocation());
            Assert.True(twice.execute(new StatePercept(R.BUCHAREST)).isNoOp());
            Assert.True(twice.isAlive());
            Assert.True(twice.execute(new StatePercept(R.BUCHAREST)).isNoOp());
            Assert.False(twice.isAlive());
        }

        // The frontiers of QueueFactory

        [Fact]
        public void QueueFactoryCreatesFifoLifoAndPriorityQueues()
        {
            var nodes = new[] { new Node("a"), new Node("b"), new Node("c"), new Node("d") };
            Frontier fifo = QueueFactory.createFifoQueue();
            Frontier lifo = QueueFactory.createLifoQueue();
            // b and c have the same priority
            var priorities = new Dictionary<Object, double> { { "a", 1 }, { "b", 2 }, { "c", 2 }, { "d", 3 } };
            Frontier priority = QueueFactory.createPriorityQueue(n => priorities[n.State]);
            foreach (Frontier f in new[] { fifo, lifo, priority })
            {
                Assert.True(f.isEmpty());
                foreach (Node n in new[] { nodes[2], nodes[0], nodes[3], nodes[1] })
                {
                    f.add(n);
                }
                Assert.Equal(4, f.size());
            }
            Assert.Equal("c a d b", string.Join(" ", drain(fifo)));
            Assert.Equal("b d a c", string.Join(" ", drain(lifo)));
            // the smallest priority first, the ties in the order of insertion
            Assert.Same(nodes[0], priority.peek());
            Assert.Equal("a c b d", string.Join(" ", drain(priority)));
        }

        private static List<Object> drain(Frontier frontier)
        {
            var states = new List<Object>();
            while (!frontier.isEmpty())
            {
                states.Add(frontier.remove().State);
            }
            return states;
        }

        // POWERS-OF-2

        [Fact]
        public void PowersOfTwoGenerator()
        {
            Assert.Equal("1, 2, 4, 8, 16, 32", string.Join(", ", aima.core.util.PowersOfTwo.generate().Take(6)));
            Assert.Equal("1267650600228229401496703205376", aima.core.util.PowersOfTwo.generate().ElementAt(100).ToString());
        }

        [Fact]
        public void PourProblemAlreadySolvedOrUnsolvable()
        {
            var solved = new PourProblem(new[] { 0, 4 }, new[] { 3, 5 }, new[] { 4 });
            var actions = new BreadthFirstSearch().search(solved);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            // jugs of 2 and 4 only ever hold even amounts
            var odd = new PourProblem(new[] { 0, 0 }, new[] { 2, 4 }, new[] { 3 });
            Assert.Empty(new BreadthFirstSearch().search(odd));
        }

        [Fact]
        public void TravelingSalesmanWithASingleCity()
        {
            var tsp = new TravelingSalesmanProblem(new double[,] { { 3, 4 } });
            var actions = new AStarSearch(new GraphSearch(), tsp).search(tsp);
            var tour = (Tour)apply(tsp, actions);
            Assert.True(tsp.isGoalState(tour));
            Assert.Equal(new List<int> { 0, 0 }, tour.getCities());
            Assert.Equal(0.0, tsp.length(tour));
            Assert.Equal(0.0, tsp.h(tsp.getInitialState()));
        }

        [Fact]
        public void LocalBeamSearchStartingAtAGoal()
        {
            var problem = new GridProblem(at(2, 2), at(2, 2), 4, 4, new XYLocation[0]);
            var search = new LocalBeamSearch(problem, 3);
            var actions = search.search(problem);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(at(2, 2), search.getLastSearchState());
        }
    

        [Fact]
        public void PolygonNavigation()
        {
            var square = new aima.core.environment.polygon.PolygonObstacle(
                new[] { (1.0, 1.0), (3.0, 1.0), (3.0, 3.0), (1.0, 3.0) });
            var obstacles = new List<aima.core.environment.polygon.PolygonObstacle> { square };
            Problem problem = aima.core.environment.polygon.PolygonNavigation.createProblem((0, 2), (4, 2), obstacles);
            var targets = problem.getActionsFunction().actions((0.0, 2.0))
                .Select(a => ((aima.core.environment.polygon.PolygonNavigation.GoToPointAction)a).point).ToList();
            Assert.DoesNotContain((4.0, 2.0), targets);
            Assert.Contains((1.0, 1.0), targets);
            var path = aima.core.environment.polygon.PolygonNavigation.shortestPath((0, 2), (4, 2), obstacles);
            Assert.Equal(2 * Math.Sqrt(2) + 2, aima.core.environment.polygon.PolygonNavigation.length((0, 2), path), 9);
            Assert.Equal((4.0, 2.0), path[path.Count - 1]);
            // from (0, 2) the agent sees the two near vertices; it localises and heads for one
            var program = new aima.core.environment.polygon.PolygonNavigationAgentProgram(obstacles, (4, 2));
            var move = (aima.core.environment.polygon.PolygonWorld.MoveByAction)program.execute(
                new aima.core.environment.polygon.PolygonWorld.VisibleVerticesPercept(
                    new List<(double, double)> { (1, -1), (1, 1) }));
            Assert.Equal((0.0, 2.0), program.getState().Value);
            Assert.Contains((move.dx, move.dy), new[] { (1.0, -1.0), (1.0, 1.0) });
        }

        // edge cases

        [Fact]
        public void IterativeDeepeningAStarSearchStartingAtTheGoal()
        {
            var search = new IterativeDeepeningAStarSearch(toBucharest());
            var actions = search.search(mapProblem(romania, R.BUCHAREST, R.BUCHAREST));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(0.0, search.getMetrics().getDouble(IterativeDeepeningAStarSearch.METRIC_PATH_COST));
        }

        [Fact]
        public void GridProblemStartingAtTheGoal()
        {
            var problem = new GridProblem(at(2, 3), at(2, 3), 4, 4, new XYLocation[0]);
            Assert.Equal(0.0, problem.h(at(2, 3)));
            var actions = new AStarSearch(new GraphSearch(), problem).search(problem);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
        }

        [Fact]
        public void EightPuzzleWithTwoTilesSwappedHasNoSolution()
        {
            // swapping two tiles changes the parity of the permutation, which
            // no move changes: the goal is not reachable
            Problem problem = eightPuzzle(new[] { 0, 2, 1, 3, 4, 5, 6, 7, 8 });
            Assert.Empty(new AStarSearch(new GraphSearch(), new ManhattanHeuristicFunction()).search(problem));
        }

        [Fact]
        public void SimpleProblemSolvingAgentWithoutASolution()
        {
            // Bucharest is not on the map: SEARCH fails, the agent does
            // nothing, and having no more goals to formulate it stops
            var map = new ExtendableMap();
            map.addBidirectionalLink(R.ARAD, R.SIBIU, 140.0);
            var agent = new RomaniaTraveller(map, 1);
            Assert.True(agent.execute(new StatePercept(R.ARAD)).isNoOp());
            Assert.True(agent.isAlive());
            Assert.True(agent.execute(new StatePercept(R.ARAD)).isNoOp());
            Assert.False(agent.isAlive());
        }

        [Fact]
        public void HillClimbingStopsOnAPlateauAndOnASingleCell()
        {
            // no neighbor is strictly higher on a flat grid, nor is there one
            // on a grid of one cell
            double[,] flat = { { 4, 4, 4 }, { 4, 4, 4 } };
            Assert.Equal(at(1, 1), climb(at(1, 1), flat));
            Assert.Equal(at(0, 0), climb(at(0, 0), new double[,] { { 7 } }));
        }

        [Fact]
        public void PeakFindingEdgeCases()
        {
            // starting at the peak, a single cell, a plateau and an empty grid
            Assert.Equal(at(0, 3), climb(at(0, 3), TWO_ROWS));
            var single = new PeakFindingProblem(at(0, 0), new double[,] { { 7 } });
            Assert.Empty(single.getActionsFunction().actions(at(0, 0)));
            Assert.Equal(7.0, single.value(at(0, 0)));
            var flat = new PeakFindingProblem(at(0, 1), new double[,] { { 4, 4, 4 } });
            Assert.Equal(2, flat.getActionsFunction().actions(at(0, 1)).Count);
            Assert.Equal(at(0, 1), climb(at(0, 1), new double[,] { { 4, 4, 4 } }));
            Assert.Throws<ArgumentException>(() => new PeakFindingProblem(at(0, 0), new double[0, 0]));
            Assert.Throws<ArgumentException>(() => new PeakFindingProblem(at(0, 0), new double[2, 0]));
        }

        [Fact]
        public void StochasticAndFirstChoiceHillClimbingAtTheGoalAndWithoutNeighbors()
        {
            var atGoal = new GridProblem(at(1, 1), at(1, 1), 3, 3, new XYLocation[0]);
            var single = new PeakFindingProblem(at(0, 0), new double[,] { { 7 } });
            var stochastic = new StochasticHillClimbingSearch(atGoal, new Random(1));
            var actions = stochastic.search(atGoal);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, stochastic.getOutcome());
            stochastic = new StochasticHillClimbingSearch(single, new Random(1));
            Assert.Empty(stochastic.search(single));
            Assert.Equal(at(0, 0), stochastic.getLastSearchState());

            var firstChoice = new FirstChoiceHillClimbingSearch(atGoal, new Random(1));
            actions = firstChoice.search(atGoal);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, firstChoice.getOutcome());
            firstChoice = new FirstChoiceHillClimbingSearch(single, new Random(1));
            Assert.Empty(firstChoice.search(single));
            Assert.Equal(at(0, 0), firstChoice.getLastSearchState());
        }

        [Fact]
        public void RandomRestartHillClimbingAtTheGoalAndWithoutRestarts()
        {
            var problem = new GridProblem(at(1, 1), at(1, 1), 3, 3, new XYLocation[0]);
            var search = new RandomRestartHillClimbingSearch(problem, () => at(1, 1), 5);
            var actions = search.search(problem);
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(1, search.getMetrics().getInt(RandomRestartHillClimbingSearch.METRIC_RESTARTS));
            // no restarts: no hill climbing is run, and the search fails
            var none = new RandomRestartHillClimbingSearch(problem, () => at(1, 1), 0);
            Assert.Empty(none.search(problem));
            Assert.Equal(HillClimbingSearch.SearchOutcome.FAILURE, none.getOutcome());
            Assert.Null(none.getLastSearchState());
            Assert.Equal(0, none.getMetrics().getInt(RandomRestartHillClimbingSearch.METRIC_RESTARTS));
        }

        [Fact]
        public void LocalBeamSearchWithASingleBeamIsHillClimbing()
        {
            foreach (XYLocation start in new[] { at(0, 0), at(2, 0), at(1, 3) })
            {
                var problem = new PeakFindingProblem(start, THREE_ROWS);
                var beam = new LocalBeamSearch(problem, 1);
                beam.search(problem);
                var hill = new HillClimbingSearch(problem);
                hill.search(problem);
                Assert.Equal(hill.getLastSearchState(), beam.getLastSearchState());
            }
        }

        [Fact]
        public void OneDimStateSpaceAtItsBoundaries()
        {
            ActionsFunction actions = OneDimStateSpace.getActionsFunction();
            ResultFunction result = OneDimStateSpace.getResultFunction();
            Assert.Equal(new[] { OneDimStateSpace.RIGHT }, actions.actions(OneDimStateSpace.STATE_1));
            Assert.Equal(new[] { OneDimStateSpace.LEFT }, actions.actions(OneDimStateSpace.STATE_6));
            // a move off the line leaves the state as it is
            Assert.Equal(OneDimStateSpace.STATE_1, result.result(OneDimStateSpace.STATE_1, OneDimStateSpace.LEFT));
            Assert.Equal(OneDimStateSpace.STATE_6, result.result(OneDimStateSpace.STATE_6, OneDimStateSpace.RIGHT));
        }

        [Fact]
        public void LrtaStarAgentBreaksTheFirstTieToTheRight()
        {
            // at State_3 both neighbors are unexplored and cost h(State_3) = 2:
            // the tie goes Right, as in Figure 4.23; at State_4 the unexplored
            // Right costs h(State_4) = 2, less than 1 + H[State_3] = 3
            OnlineSearchProblem problem = OneDimStateSpace.createOnlineSearchProblem(OneDimStateSpace.STATE_5);
            var agent = new LRTAStarAgent(problem, new StateOfPercept(), OneDimStateSpace.getHeuristicFunction());
            ResultFunction result = OneDimStateSpace.getResultFunction();
            Object state = OneDimStateSpace.STATE_3;
            var moves = new List<aima.core.agent.Action>();
            for (aima.core.agent.Action a = agent.execute(new StatePercept(state)); !a.isNoOp();
                 a = agent.execute(new StatePercept(state)))
            {
                moves.Add(a);
                state = result.result(state, a);
                Assert.True(moves.Count < 20);
            }
            Assert.Equal(new[] { OneDimStateSpace.RIGHT, OneDimStateSpace.RIGHT }, moves);
            Assert.Equal(OneDimStateSpace.STATE_5, state);
        }

        [Fact]
        public void QueuesOfASingleNode()
        {
            var node = new Node("a");
            foreach (Frontier f in new[]
            {
                QueueFactory.createFifoQueue(), QueueFactory.createLifoQueue(),
                QueueFactory.createPriorityQueue(n => 1.0)
            })
            {
                f.add(node);
                Assert.Equal(1, f.size());
                Assert.Same(node, f.peek());
                Assert.Same(node, f.remove());
                Assert.True(f.isEmpty());
            }
        }
    }
}
