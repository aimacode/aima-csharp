using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.grid;
using aima.core.environment.nqueens;
using aima.core.environment.vacuum;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.local;
using aima.core.search.nondeterministic;
using aima.core.search.uninformed;
using aima.core.util;
using Xunit;
using AAction = aima.core.agent.Action;
using LocState = aima.core.environment.vacuum.VacuumEnvironment.LocationState;

namespace aima.test
{
    /**
     * Tests for the exercises of chapter 4 (Beyond Classical Search).
     *
     * @author Donato Meoli
     */
    public class Exercises04Test
    {
        // a landscape with a local maximum (5 at (1, 1)) and the global one (9 at (4, 4))
        private static readonly double[,] LANDSCAPE =
        {
            { 1, 2, 3, 2, 1 },
            { 2, 5, 4, 3, 2 },
            { 3, 4, 2, 6, 3 },
            { 2, 3, 4, 7, 8 },
            { 1, 2, 3, 4, 9 },
        };

        private class Recorder : NodeExpander.NodeListener
        {
            public readonly List<Node> expanded = new List<Node>();

            public void onNodeExpanded(Node node)
            {
                expanded.Add(node);
            }
        }

        private class ScaledEnergy : HeuristicFunction
        {
            private readonly HeuristicFunction inner;
            private readonly double factor;

            public ScaledEnergy(HeuristicFunction inner, double factor)
            {
                this.inner = inner;
                this.factor = factor;
            }

            public double h(Object state)
            {
                return factor * inner.h(state);
            }
        }

        // 4-Beyond-Classical-Search/ex_1
        [Fact]
        public void Ch04Ex1SpecialCasesOfLocalBeamSearchAndSimulatedAnnealing()
        {
            for (int x = 0; x < 5; x++)
            {
                for (int y = 0; y < 5; y++)
                {
                    var problem = new PeakFindingProblem(new XYLocation(x, y), LANDSCAPE);
                    // local beam search with k = 1 is steepest-ascent hill climbing
                    var hill = new HillClimbingSearch(problem);
                    hill.search(problem);
                    var beam = new LocalBeamSearch(problem, 1);
                    beam.search(problem);
                    Assert.Equal(hill.getLastSearchState(), beam.getLastSearchState());
                }
            }
            // both stop at the local maximum from its neighbourhood
            var near = new PeakFindingProblem(new XYLocation(0, 0), LANDSCAPE);
            var climb = new HillClimbingSearch(near);
            climb.search(near);
            Assert.Equal(new XYLocation(1, 1), climb.getLastSearchState());

            // with a zero temperature, simulated annealing stops where it starts
            var start = new PeakFindingProblem(new XYLocation(2, 2), LANDSCAPE);
            var frozen = new SimulatedAnnealingSearch(start, new Scheduler(0, 0.0, 100), new Random(1));
            frozen.search(start);
            Assert.Equal(new XYLocation(2, 2), frozen.getLastSearchState());

            // with a temperature negligible against the energy differences, it
            // never accepts a downhill move
            var cold = new SimulatedAnnealingSearch(new ScaledEnergy(start, 1e6), new Scheduler(1, 0.0, 200),
                new Random(4));
            var recorder = new Recorder();
            cold.getNodeExpander().addNodeListener(recorder);
            cold.search(start);
            Assert.Equal(200, recorder.expanded.Count);
            for (int i = 1; i < recorder.expanded.Count; i++)
            {
                Assert.True(start.value(recorder.expanded[i].State) >= start.value(recorder.expanded[i - 1].State));
            }
        }

        // 4-Beyond-Classical-Search/ex_4
        [Fact]
        public void Ch04Ex4HillClimbingAndRandomRestartsOnEightQueens()
        {
            var h = new AttackingPairsHeuristic();
            for (int seed = 0; seed < 10; seed++)
            {
                var board = new NQueensBoard(8, NQueensBoard.Config.QUEEN_IN_EVERY_COL, new Random(seed));
                Problem problem = NQueensFunctionFactory.createCompleteStateFormulationProblem(board);
                var search = new HillClimbingSearch(h);
                search.search(problem);
                var last = (NQueensBoard)search.getLastSearchState();
                // steepest ascent stops where no neighbour is strictly better
                foreach (AAction a in problem.getActionsFunction().actions(last))
                {
                    Assert.False(h.h(problem.getResultFunction().result(last, a)) < h.h(last));
                }
            }
            var random = new Random(4);
            Problem queens = NQueensFunctionFactory.createCompleteStateFormulationProblem(
                new NQueensBoard(8, NQueensBoard.Config.QUEEN_IN_EVERY_COL, random));
            var restarts = new RandomRestartHillClimbingSearch(h,
                () => new NQueensBoard(8, NQueensBoard.Config.QUEEN_IN_EVERY_COL, random), 200);
            restarts.search(queens);
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, restarts.getOutcome());
            Assert.Equal(0, ((NQueensBoard)restarts.getLastSearchState()).getNumberOfAttackingPairs());
        }

        // the sensorless erratic vacuum world, whose states are sets of physical states

        private static readonly ReflexVacuumAgent AGENT = new ReflexVacuumAgent();

        private static String key(VacuumEnvironmentState s)
        {
            return s.getAgentLocation(AGENT)
                + (s.getLocationState(VacuumEnvironment.LOCATION_A) == LocState.Dirty ? "d" : "c")
                + (s.getLocationState(VacuumEnvironment.LOCATION_B) == LocState.Dirty ? "d" : "c");
        }

        private class Belief
        {
            public readonly List<VacuumEnvironmentState> states;
            private readonly String id;

            public Belief(IEnumerable<VacuumEnvironmentState> states)
            {
                var unique = new Dictionary<String, VacuumEnvironmentState>();
                foreach (VacuumEnvironmentState s in states)
                {
                    unique[key(s)] = s;
                }
                this.states = unique.Values.ToList();
                id = string.Join(" ", unique.Keys.OrderBy(k => k, StringComparer.Ordinal));
            }

            public override bool Equals(Object obj)
            {
                return obj is Belief other && other.id == id;
            }

            public override int GetHashCode()
            {
                return id.GetHashCode();
            }

            public override String ToString()
            {
                return id;
            }
        }

        private class BeliefActions : ActionsFunction
        {
            public HashSet<AAction> actions(Object s)
            {
                return VacuumWorldFunctions.getActionsFunction().actions(null);
            }
        }

        private class BeliefResult : ResultFunction
        {
            private readonly ResultsFunction results = VacuumWorldFunctions.createResultsFunctionFor(AGENT);

            public Object result(Object s, AAction a)
            {
                return new Belief(((Belief)s).states.SelectMany(x => results.results(x, a))
                    .Cast<VacuumEnvironmentState>());
            }
        }

        private class BeliefGoal : GoalTest
        {
            public bool isGoalState(Object s)
            {
                return ((Belief)s).states.All(x => VacuumWorldFunctions.getGoalTest().isGoalState(x));
            }
        }

        private static Belief initialBelief(String[] locations)
        {
            var states = new List<VacuumEnvironmentState>();
            foreach (String location in locations)
            {
                foreach (LocState a in new[] { LocState.Clean, LocState.Dirty })
                {
                    foreach (LocState b in new[] { LocState.Clean, LocState.Dirty })
                    {
                        var s = new VacuumEnvironmentState();
                        s.setLocationState(VacuumEnvironment.LOCATION_A, a);
                        s.setLocationState(VacuumEnvironment.LOCATION_B, b);
                        s.setAgentLocation(AGENT, location);
                        states.Add(s);
                    }
                }
            }
            return new Belief(states);
        }

        /** Checks that none of the beliefs reachable from the initial one is a goal. */
        private static void assertSensorlessUnsolvable(Belief initial, int reachable)
        {
            var problem = new Problem(initial, new BeliefActions(), new BeliefResult(), new BeliefGoal());
            var closure = new HashSet<Belief> { initial };
            var queue = new Queue<Belief>();
            queue.Enqueue(initial);
            while (queue.Count > 0)
            {
                Belief b = queue.Dequeue();
                Assert.False(problem.isGoalState(b));
                foreach (AAction a in problem.getActionsFunction().actions(b))
                {
                    var next = (Belief)problem.getResultFunction().result(b, a);
                    if (closure.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
            Assert.Equal(reachable, closure.Count);
            var search = new BreadthFirstSearch();
            Assert.Empty(search.search(problem));
            Assert.Equal(closure.Count, search.getMetrics().getInt(QueueSearch.METRIC_NODES_EXPANDED));
        }

        // 4-Beyond-Classical-Search/ex_10
        [Fact]
        public void Ch04Ex10SensorlessErraticVacuumFromAllStates()
        {
            Belief all = initialBelief(new[] { VacuumEnvironment.LOCATION_A, VacuumEnvironment.LOCATION_B });
            Assert.Equal(8, all.states.Count);
            assertSensorlessUnsolvable(all, 3);
        }

        // 4-Beyond-Classical-Search/ex_11
        [Fact]
        public void Ch04Ex11SensorlessErraticVacuumFromTheLeftSquare()
        {
            Belief left = initialBelief(new[] { VacuumEnvironment.LOCATION_A });
            Assert.Equal(4, left.states.Count);
            assertSensorlessUnsolvable(left, 2);
        }
    }
}
