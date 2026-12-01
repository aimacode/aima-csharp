using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.environment.grid;
using aima.core.environment.nqueens;
using aima.core.environment.polygon;
using aima.core.environment.vacuum;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using aima.core.search.local;
using aima.core.search.nondeterministic;
using aima.core.search.online;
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

        // the functions of a problem given by delegates, so that small problems
        // can be written inside the tests
        private class FuncProblem : ActionsFunction, ResultFunction, GoalTest, HeuristicFunction
        {
            private readonly Func<Object, IEnumerable<AAction>> actionsOf;
            private readonly Func<Object, AAction, Object> resultOf;
            private readonly Func<Object, bool> goal;
            private readonly Func<Object, double> heuristic;

            public FuncProblem(Func<Object, IEnumerable<AAction>> actionsOf, Func<Object, AAction, Object> resultOf,
                Func<Object, bool> goal, Func<Object, double> heuristic)
            {
                this.actionsOf = actionsOf;
                this.resultOf = resultOf;
                this.goal = goal;
                this.heuristic = heuristic;
            }

            public HashSet<AAction> actions(Object s)
            {
                // a HashSet without removals enumerates in insertion order
                return new HashSet<AAction>(actionsOf(s));
            }

            public Object result(Object s, AAction a)
            {
                return resultOf(s, a);
            }

            public bool isGoalState(Object s)
            {
                return goal(s);
            }

            public double h(Object s)
            {
                return heuristic(s);
            }

            public Problem problem(Object initial)
            {
                return new Problem(initial, this, this, this);
            }
        }

        // one shared action per name, since actions are compared by reference
        private static readonly Dictionary<String, AAction> NAMED = new Dictionary<String, AAction>();

        private static AAction named(String name)
        {
            lock (NAMED)
            {
                if (!NAMED.TryGetValue(name, out AAction action))
                {
                    action = new aima.core.agent.impl.DynamicAction(name);
                    NAMED[name] = action;
                }
                return action;
            }
        }

        private static String nameOf(AAction action)
        {
            return ((aima.core.agent.impl.DynamicAction)action).getName();
        }

        private static double tourLength(double[,] cities, IList<int> tour)
        {
            double length = 0;
            for (int i = 0; i < tour.Count; i++)
            {
                int a = tour[i], b = tour[(i + 1) % tour.Count];
                double dx = cities[a, 0] - cities[b, 0], dy = cities[a, 1] - cities[b, 1];
                length += Math.Sqrt(dx * dx + dy * dy);
            }
            return length;
        }

        // the shortest closed tour, by enumerating the orders of the cities after the first
        private static double optimalTour(double[,] cities, List<int> fixedPart, List<int> rest)
        {
            if (rest.Count == 0)
            {
                return tourLength(cities, fixedPart);
            }
            double best = double.PositiveInfinity;
            foreach (int c in rest.ToList())
            {
                fixedPart.Add(c);
                rest.Remove(c);
                best = Math.Min(best, optimalTour(cities, fixedPart, rest));
                rest.Add(c);
                fixedPart.RemoveAt(fixedPart.Count - 1);
            }
            return best;
        }

        // the ordinal encoding of a tour: gene i picks (gene mod remaining) among
        // the cities not yet visited, so crossover and mutation keep tours valid
        private static List<int> decodeTour(IList<int> genes)
        {
            List<int> rest = Enumerable.Range(0, genes.Count).ToList();
            var tour = new List<int>();
            foreach (int g in genes)
            {
                int i = g % rest.Count;
                tour.Add(rest[i]);
                rest.RemoveAt(i);
            }
            return tour;
        }

        private class TourFitness : FitnessFunction<int>
        {
            private readonly double[,] cities;

            public TourFitness(double[,] cities)
            {
                this.cities = cities;
            }

            public double apply(Individual<int> individual)
            {
                return 100 - tourLength(cities, decodeTour(individual.getRepresentation()));
            }
        }

        private static bool isTour(IList<int> tour, int n)
        {
            return tour.Count == n && tour.Distinct().Count() == n && tour.All(c => c >= 0 && c < n);
        }

        // 4-Beyond-Classical-Search/ex_3
        [Fact]
        public void Ch04Ex3HillClimbingAndGeneticAlgorithmOnSmallTsps()
        {
            var random = new Random(3);
            const int n = 7;
            for (int k = 0; k < 2; k++)
            {
                double[,] cities = new double[n, 2];
                for (int i = 0; i < n; i++)
                {
                    cities[i, 0] = 10 * random.NextDouble();
                    cities[i, 1] = 10 * random.NextDouble();
                }
                double optimal = optimalTour(cities, new List<int> { 0 }, Enumerable.Range(1, n - 1).ToList());

                // hill climbing on complete tours, whose neighbours swap two cities
                var swaps = new List<AAction>();
                for (int i = 0; i < n; i++)
                {
                    for (int j = i + 1; j < n; j++)
                    {
                        swaps.Add(named(i + "," + j));
                    }
                }
                var functions = new FuncProblem(s => swaps, (s, a) =>
                {
                    int[] tour = ((int[])s).ToArray();
                    String[] ij = nameOf(a).Split(',');
                    int i = int.Parse(ij[0]), j = int.Parse(ij[1]);
                    int t = tour[i];
                    tour[i] = tour[j];
                    tour[j] = t;
                    return tour;
                }, s => false, s => tourLength(cities, (int[])s));
                var climbing = new HillClimbingSearch(functions);
                climbing.search(functions.problem(Enumerable.Range(0, n).ToArray()));
                int[] climbed = (int[])climbing.getLastSearchState();
                Assert.True(isTour(climbed, n));
                Assert.True(tourLength(cities, climbed) >= optimal - 1e-9);
                Assert.True(tourLength(cities, climbed) <= tourLength(cities, Enumerable.Range(0, n).ToList()) + 1e-9);
                // no swap improves the tour hill climbing stops at
                foreach (AAction a in swaps)
                {
                    double swapped = tourLength(cities, (int[])functions.result(climbed, a));
                    Assert.True(swapped >= tourLength(cities, climbed) - 1e-9);
                }

                // the genetic algorithm on the ordinal encoding
                var ga = new GeneticAlgorithm<int>(n, Enumerable.Range(0, n), 0.2, new Random(3 + k));
                var population = new List<Individual<int>>();
                for (int i = 0; i < 30; i++)
                {
                    population.Add(new Individual<int>(Enumerable.Range(0, n).Select(g => random.Next(n)).ToList()));
                }
                var fitness = new TourFitness(cities);
                List<int> best = decodeTour(ga.geneticAlgorithm(population, fitness, 30).getRepresentation());
                Assert.True(isTour(best, n));
                Assert.True(tourLength(cities, best) >= optimal - 1e-9);
            }
        }

        // a conditional plan: an action and the plan for each of its outcomes, or
        // the empty plan (no action) at a goal
        private class CondPlan
        {
            public AAction action;
            public readonly Dictionary<Object, CondPlan> next = new Dictionary<Object, CondPlan>();
        }

        // whether the plan reaches a goal from the state along every outcome
        private static bool planWorks(NondeterministicProblem problem, Object state, CondPlan plan, int depth)
        {
            if (plan == null || depth > 50)
            {
                return false;
            }
            if (plan.action == null)
            {
                return problem.isGoalState(state);
            }
            foreach (Object outcome in problem.getResultsFunction().results(state, plan.action))
            {
                if (!plan.next.TryGetValue(outcome, out CondPlan sub) || !planWorks(problem, outcome, sub, depth + 1))
                {
                    return false;
                }
            }
            return true;
        }

        // AND-OR search which remembers the plan of every state it solved and
        // reuses it when it meets the state again
        private class TabledAndOrSearch
        {
            public readonly Dictionary<Object, CondPlan> solved = new Dictionary<Object, CondPlan>();
            private readonly NondeterministicProblem problem;

            public TabledAndOrSearch(NondeterministicProblem problem)
            {
                this.problem = problem;
            }

            public CondPlan orSearch(Object state, List<Object> path)
            {
                if (problem.isGoalState(state))
                {
                    return new CondPlan();
                }
                if (solved.TryGetValue(state, out CondPlan known))
                {
                    return known;
                }
                if (path.Contains(state))
                {
                    return null;
                }
                foreach (AAction action in problem.getActionsFunction().actions(state))
                {
                    var longer = new List<Object>(path) { state };
                    var plan = new CondPlan { action = action };
                    bool ok = true;
                    foreach (Object outcome in problem.getResultsFunction().results(state, action))
                    {
                        CondPlan sub = orSearch(outcome, longer);
                        if (sub == null)
                        {
                            ok = false;
                            break;
                        }
                        plan.next[outcome] = sub;
                    }
                    if (ok)
                    {
                        solved[state] = plan;
                        return plan;
                    }
                }
                return null;
            }
        }

        // follows a plan of the library along every outcome of its actions
        private static bool libraryPlanWorks(NondeterministicProblem problem, Plan plan, int step, Object state,
            int depth)
        {
            if (plan == null || depth > 50)
            {
                return false;
            }
            if (step == plan.size())
            {
                return problem.isGoalState(state);
            }
            if (plan.isActionStep(step))
            {
                return problem.getResultsFunction().results(state, plan.getAction(step))
                    .All(outcome => libraryPlanWorks(problem, plan, step + 1, outcome, depth + 1));
            }
            return libraryPlanWorks(problem, plan.getPlan(step, state), 0, state, depth + 1);
        }

        // 4-Beyond-Classical-Search/ex_5
        [Fact]
        public void Ch04Ex5AndOrSearchWithATableOfSolvedStates()
        {
            foreach (String location in new[] { VacuumEnvironment.LOCATION_A, VacuumEnvironment.LOCATION_B })
            {
                foreach (LocState a in new[] { LocState.Clean, LocState.Dirty })
                {
                    foreach (LocState b in new[] { LocState.Clean, LocState.Dirty })
                    {
                        var initial = new VacuumEnvironmentState();
                        initial.setLocationState(VacuumEnvironment.LOCATION_A, a);
                        initial.setLocationState(VacuumEnvironment.LOCATION_B, b);
                        initial.setAgentLocation(AGENT, location);
                        var problem = new NondeterministicProblem(initial, VacuumWorldFunctions.getActionsFunction(),
                            VacuumWorldFunctions.createResultsFunctionFor(AGENT), VacuumWorldFunctions.getGoalTest());
                        var tabled = new TabledAndOrSearch(problem);
                        CondPlan plan = tabled.orSearch(initial, new List<Object>());
                        Assert.True(planWorks(problem, initial, plan, 0));
                        Assert.True(libraryPlanWorks(problem, new AndOrSearch().search(problem), 0, initial, 0));
                        // every remembered plan works from its own state
                        foreach (KeyValuePair<Object, CondPlan> entry in tabled.solved)
                        {
                            Assert.True(planWorks(problem, entry.Key, entry.Value, 0));
                        }
                    }
                }
            }
        }

        // the slippery vacuum world: (location, dirt in A, dirt in B), Left and
        // Right may fail and leave the agent where it is
        private static readonly AAction SUCK = named("Suck");
        private static readonly AAction LEFT = named("Left");
        private static readonly AAction RIGHT = named("Right");

        private static List<Object> slippery(Object st, AAction action)
        {
            var s = ((char loc, bool a, bool b))st;
            if (action == SUCK)
            {
                return new List<Object> { s.loc == 'A' ? (s.loc, false, s.b) : (s.loc, s.a, false) };
            }
            char to = action == LEFT ? 'A' : 'B';
            return to == s.loc
                ? new List<Object> { s }
                : new List<Object> { (to, s.a, s.b), s };
        }

        private class SlipperyResults : ResultsFunction
        {
            public List<Object> results(Object s, AAction a)
            {
                return slippery(s, a);
            }
        }

        private static bool slipperyGoal(Object st)
        {
            var s = ((char loc, bool a, bool b))st;
            return !s.a && !s.b;
        }

        // 4-Beyond-Classical-Search/ex_6
        [Fact]
        public void Ch04Ex6ACyclicPlanForTheSlipperyVacuumWorld()
        {
            Object initial = ('A', true, true);
            var functions = new FuncProblem(s => new[] { SUCK, LEFT, RIGHT }, (s, a) => s, slipperyGoal, s => 0);
            var problem = new NondeterministicProblem(initial, functions, new SlipperyResults(), functions);
            // there is no acyclic plan
            Assert.Null(new AndOrSearch().search(problem));

            // strong cyclic planning: keep the states from which every outcome
            // stays in the set and some outcome gets closer to the goal
            var states = new List<Object>();
            foreach (char loc in new[] { 'A', 'B' })
            {
                foreach (bool a in new[] { false, true })
                {
                    foreach (bool b in new[] { false, true })
                    {
                        states.Add((loc, a, b));
                    }
                }
            }
            var policy = new Dictionary<Object, AAction>();
            var distance = new Dictionary<Object, int>();
            foreach (Object s in states.Where(x => slipperyGoal(x)))
            {
                distance[s] = 0;
            }
            for (bool changed = true; changed;)
            {
                changed = false;
                foreach (Object s in states)
                {
                    if (distance.ContainsKey(s))
                    {
                        continue;
                    }
                    foreach (AAction a in new[] { SUCK, LEFT, RIGHT })
                    {
                        List<Object> outs = slippery(s, a);
                        List<Object> known = outs.Where(o => distance.ContainsKey(o)).ToList();
                        if (known.Count > 0 && outs.All(o => o.Equals(s) || distance.ContainsKey(o)))
                        {
                            distance[s] = 1 + known.Min(o => distance[o]);
                            policy[s] = a;
                            changed = true;
                            break;
                        }
                    }
                }
            }
            Assert.Equal(states.Count, distance.Count);
            // every state reachable under the plan has an action
            var reached = new HashSet<Object> { initial };
            var queue = new Queue<Object>();
            queue.Enqueue(initial);
            while (queue.Count > 0)
            {
                Object s = queue.Dequeue();
                if (slipperyGoal(s))
                {
                    continue;
                }
                Assert.True(policy.ContainsKey(s));
                foreach (Object o in slippery(s, policy[s]))
                {
                    if (reached.Add(o))
                    {
                        queue.Enqueue(o);
                    }
                }
            }
            // a run where the moves slip still ends clean
            var random = new Random(6);
            Object state = initial;
            int steps = 0;
            while (!slipperyGoal(state) && steps < 1000)
            {
                List<Object> outs = slippery(state, policy[state]);
                state = outs[random.Next(outs.Count)];
                steps++;
            }
            Assert.True(slipperyGoal(state));
            Assert.True(steps >= 3);
        }

        // the deterministic two-square vacuum world: 'L' or 'R', then the dirt
        // (1) or not (0) in A and in B
        private static String vacuumStep(String s, String action)
        {
            if (action == "Left")
            {
                return "L" + s.Substring(1);
            }
            if (action == "Right")
            {
                return "R" + s.Substring(1);
            }
            return s[0] == 'L' ? "L0" + s[2] : s.Substring(0, 2) + "0";
        }

        private static readonly String[] VACUUM_ACTIONS = { "Left", "Right", "Suck" };

        // the optimal cost of a physical state, by breadth-first search
        private static int physicalCost(String start)
        {
            var depth = new Dictionary<String, int> { [start] = 0 };
            var queue = new Queue<String>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                String s = queue.Dequeue();
                if (s.EndsWith("00"))
                {
                    return depth[s];
                }
                foreach (String a in VACUUM_ACTIONS)
                {
                    String next = vacuumStep(s, a);
                    if (!depth.ContainsKey(next))
                    {
                        depth[next] = depth[s] + 1;
                        queue.Enqueue(next);
                    }
                }
            }
            return int.MaxValue;
        }

        private static String beliefOf(IEnumerable<String> states)
        {
            return string.Join(",", states.Distinct().OrderBy(x => x, StringComparer.Ordinal));
        }

        // 4-Beyond-Classical-Search/ex_7
        [Fact]
        public void Ch04Ex7SensorlessVacuumWithTheMaximumOfThePhysicalCosts()
        {
            var all = new List<String>();
            foreach (char l in "LR")
            {
                foreach (char a in "01")
                {
                    foreach (char b in "01")
                    {
                        all.Add("" + l + a + b);
                    }
                }
            }
            Dictionary<String, int> hStar = all.ToDictionary(s => s, s => physicalCost(s));
            Func<Object, double> h = b => ((String)b).Split(',').Max(s => hStar[s]);
            var functions = new FuncProblem(b => VACUUM_ACTIONS.Select(x => named(x)),
                (b, a) => beliefOf(((String)b).Split(',').Select(s => vacuumStep(s, nameOf(a)))),
                b => ((String)b).Split(',').All(s => s.EndsWith("00")), h);
            foreach (String[] init in new[] { all.ToArray(), new[] { "L11", "R11" }, new[] { "L10", "R01", "L00" } })
            {
                String belief = beliefOf(init);
                int cost = new BreadthFirstSearch().search(functions.problem(belief)).Count;
                // the heuristic is admissible and A* with it finds an optimal plan
                Assert.True(h(belief) <= cost);
                List<AAction> plan = new AStarSearch(new GraphSearch(), functions).search(functions.problem(belief));
                Assert.Equal(cost, plan.Count);
                Object b = belief;
                foreach (AAction a in plan)
                {
                    b = functions.result(b, a);
                }
                Assert.True(functions.isGoalState(b));
            }
            Assert.Equal(4, new BreadthFirstSearch().search(functions.problem(beliefOf(all))).Count);
        }

        private class StatePercept : aima.core.agent.Percept
        {
            public readonly Object state;

            public StatePercept(Object state)
            {
                this.state = state;
            }
        }

        private class StateOfPercept : PerceptToStateFunction
        {
            public Object getState(aima.core.agent.Percept p)
            {
                return ((StatePercept)p).state;
            }
        }

        // 4-Beyond-Classical-Search/ex_15
        [Fact]
        public void Ch04Ex15HillClimbingStopsInAPocketAndLrtaStarGetsOut()
        {
            // a U-shaped obstacle opening towards the start: P is the bottom of the pocket
            var at = new Dictionary<String, (double x, double y)>
            {
                ["S"] = (0, 0), ["P"] = (5, 0), ["A"] = (2, 5), ["B"] = (8, 5), ["G"] = (10, 0)
            };
            var edges = new Dictionary<String, String[]>
            {
                ["S"] = new[] { "P", "A" }, ["P"] = new[] { "S" }, ["A"] = new[] { "S", "B" },
                ["B"] = new[] { "A", "G" }, ["G"] = new[] { "B" }
            };
            Func<Object, double> toGoal = v => Math.Sqrt(Math.Pow(at[(String)v].x - at["G"].x, 2)
                + Math.Pow(at[(String)v].y - at["G"].y, 2));
            var scene = new FuncProblem(v => edges[(String)v].Select(x => named(x)), (v, a) => nameOf(a),
                v => (String)v == "G", toGoal);
            var climbing = new HillClimbingSearch(scene);
            climbing.search(scene.problem("S"));
            Assert.Equal("P", climbing.getLastSearchState());

            var rounded = new FuncProblem(v => edges[(String)v].Select(x => named(x)), (v, a) => nameOf(a),
                v => (String)v == "G", v => Math.Round(toGoal(v)));
            var agent = new LRTAStarAgent(new OnlineSearchProblem(rounded, rounded), new StateOfPercept(), rounded);
            Object state = "S";
            int steps = 0;
            for (AAction a = agent.execute(new StatePercept(state)); !a.isNoOp() && steps < 50;
                a = agent.execute(new StatePercept(state)), steps++)
            {
                Assert.Contains(nameOf(a), edges[(String)state]);
                state = nameOf(a);
            }
            Assert.Equal("G", state);
            Assert.True(steps < 50);
        }

        private static readonly String[] GRID_MOVES = { "right", "up", "left", "down" };

        private static (int x, int y) gridStep((int x, int y) p, String move)
        {
            switch (move)
            {
                case "right": return (p.x + 1, p.y);
                case "up": return (p.x, p.y + 1);
                case "left": return (p.x - 1, p.y);
                default: return (p.x, p.y - 1);
            }
        }

        private static readonly Dictionary<String, String> BACK = new Dictionary<String, String>
        {
            ["right"] = "left", ["left"] = "right", ["up"] = "down", ["down"] = "up"
        };

        // depth-bounded DFS from pos which walks back after each branch, recording
        // every move the agent makes
        private static bool walkDepthLimited((int x, int y) pos, int depth, HashSet<(int, int)> onPath,
            (int x, int y) goal, List<String> moves)
        {
            if (pos.Equals(goal))
            {
                return true;
            }
            if (depth == 0)
            {
                return false;
            }
            foreach (String move in GRID_MOVES)
            {
                (int x, int y) next = gridStep(pos, move);
                if (onPath.Contains(next))
                {
                    continue;
                }
                moves.Add(move);
                onPath.Add(next);
                if (walkDepthLimited(next, depth - 1, onPath, goal, moves))
                {
                    return true;
                }
                onPath.Remove(next);
                moves.Add(BACK[move]);
            }
            return false;
        }

        // 4-Beyond-Classical-Search/ex_16
        [Fact]
        public void Ch04Ex16OnlineDfsOnTheInfiniteGridAndACompleteVariant()
        {
            const int N = 200;
            (int x, int y) goal = (1, -1);
            // actions tried in the order right, up, left, down
            var plane = new FuncProblem(s => GRID_MOVES.Select(x => named(x)), (s, a) => gridStep(((int, int))s, nameOf(a)),
                s => ((int, int))s == goal, s => 0);
            var dfs = new OnlineDFSAgent(new OnlineSearchProblem(plane, plane), new StateOfPercept());
            (int x, int y) position = (0, 0);
            for (int i = 0; i < N; i++)
            {
                AAction a = dfs.execute(new StatePercept(position));
                if (a.isNoOp())
                {
                    break;
                }
                position = gridStep(position, nameOf(a));
            }
            // online DFS keeps going right and never reaches (1, -1)
            Assert.Equal((N, 0), position);

            // online iterative deepening walks only between neighbours and reaches it
            var moves = new List<String>();
            int d = 0;
            while (!walkDepthLimited((0, 0), d, new HashSet<(int, int)> { (0, 0) }, goal, moves))
            {
                d++;
            }
            position = (0, 0);
            foreach (String move in moves)
            {
                position = gridStep(position, move);
            }
            Assert.Equal(goal, position);
            Assert.Equal(2, d);
            Assert.True(moves.Count <= N);
        }
            // the world of exercise 3.9, with the goal in the top right corner
        private static readonly (double, double)[][] NAVIGATION_POLYGONS =
        {
            new[] { (2.0, 1.0), (4.0, 1.0), (4.0, 4.0), (2.0, 4.0) },
            new[] { (5.0, 2.0), (7.0, 3.0), (6.0, 6.0) },
            new[] { (1.0, 5.0), (3.0, 5.0), (3.0, 7.0), (1.0, 7.0) }
        };

        private static readonly (double, double) NAVIGATION_GOAL = (8.0, 7.0);

        private class ProgramAgent : AbstractAgent
        {
            public ProgramAgent(AgentProgram program) : base(program)
            {
            }
        }

        /**
         * Runs the agent until it has reached the goal the given number of times;
         * returns, per episode, the start and the distance travelled.
         */
        private static List<((double, double), double)> navigate(double error,
            PolygonNavigationAgentProgram.Recovery recovery, int seed, out PolygonWorld world, out Agent agent,
            out PolygonNavigationAgentProgram program, int episodes = 20, int maxSteps = 1000)
        {
            world = new PolygonWorld(NAVIGATION_POLYGONS, NAVIGATION_GOAL, new Random(seed), error);
            program = new PolygonNavigationAgentProgram(world.getObstacles(), NAVIGATION_GOAL, recovery);
            agent = new ProgramAgent(program);
            world.addAgent(agent, null);
            List<((double, double), double)> runs = new List<((double, double), double)>();
            (double, double) start = world.getLocation(agent);
            double travelled = 0.0;
            for (int step = 0; step < maxSteps && world.getGoalsReached() < episodes; step++)
            {
                int goals = world.getGoalsReached();
                world.step();
                if (world.getGoalsReached() > goals)
                {
                    runs.Add((start, world.getDistance() - travelled));
                    start = world.getLocation(agent);
                    travelled = world.getDistance();
                }
            }
            return runs;
        }

        // 4-Beyond-Classical-Search/ex_12
        [Fact]
        public void Ch04Ex12NavigationAgentWithMotionErrors()
        {
            List<((double, double), double)> runs = navigate(0.0, PolygonNavigationAgentProgram.Recovery.REPLAN, 12,
                out PolygonWorld world, out Agent agent, out PolygonNavigationAgentProgram program);
            Assert.Equal(20, world.getGoalsReached());
            Assert.Equal(20, runs.Count);
            Assert.Equal(1000 * 20 - world.getDistance(), world.getPerformanceMeasure(agent), 6);
            // each run is a shortest path from where the agent landed
            foreach (((double, double) start, double travelled) in runs)
            {
                List<(double, double)> best = PolygonNavigation.shortestPath(start, NAVIGATION_GOAL,
                    world.getObstacles());
                Assert.Equal(PolygonNavigation.length(start, best), travelled, 6);
                Assert.True(travelled >= PolygonObstacle.distance(start, NAVIGATION_GOAL) - 1e-9);
            }
            // with motion errors every recovery scheme still reaches the goal every time
            Dictionary<PolygonNavigationAgentProgram.Recovery, double> totals =
                new Dictionary<PolygonNavigationAgentProgram.Recovery, double>();
            foreach (PolygonNavigationAgentProgram.Recovery recovery in new[] { PolygonNavigationAgentProgram.Recovery.BACK,
                PolygonNavigationAgentProgram.Recovery.ROUTE, PolygonNavigationAgentProgram.Recovery.REPLAN })
            {
                totals[recovery] = 0.0;
                int runsWithTwoErrors = 0;
                for (int seed = 0; seed < 10; seed++)
                {
                    navigate(0.3, recovery, seed, out world, out agent, out program);
                    Assert.Equal(20, world.getGoalsReached());
                    Assert.Equal(1000 * 20 - world.getDistance(), world.getPerformanceMeasure(agent), 6);
                    totals[recovery] += world.getDistance();
                    string[] episodes = string.Join(" ", program.getLog()).Split("at the goal");
                    runsWithTwoErrors += episodes.Count(e => e.Split("motion error").Length - 1 >= 2);
                }
                // the agent overcomes two motion errors in a run
                Assert.True(runsWithTwoErrors > 0);
            }
            // going back to where the error happened costs more than replanning from where one is
            Assert.True(totals[PolygonNavigationAgentProgram.Recovery.REPLAN]
                < totals[PolygonNavigationAgentProgram.Recovery.BACK]);
        }
    }
}
