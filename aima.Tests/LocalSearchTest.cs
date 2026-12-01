using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent.impl;
using aima.core.environment.nqueens;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.local;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class LocalSearchTest
    {
        // A line of positions 0..10, whose single peak is at 7.
        private static readonly aima.core.agent.Action INC = new DynamicAction("Inc");
        private static readonly aima.core.agent.Action DEC = new DynamicAction("Dec");

        private class LineActions : ActionsFunction
        {
            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                int x = (int)s;
                var result = new HashSet<aima.core.agent.Action>();
                if (x < 10)
                {
                    result.Add(INC);
                }
                if (x > 0)
                {
                    result.Add(DEC);
                }
                return result;
            }
        }

        private class LineResult : ResultFunction
        {
            public Object result(Object s, aima.core.agent.Action a)
            {
                return a == INC ? (int)s + 1 : (int)s - 1;
            }
        }

        private class DistanceToPeak : HeuristicFunction
        {
            public double h(Object state)
            {
                return Math.Abs((int)state - 7);
            }
        }

        private static Problem line(int start)
        {
            return new Problem(start, new LineActions(), new LineResult(), new DefaultGoalTest(7));
        }

        private static NQueensBoard randomBoard(int seed)
        {
            return new NQueensBoard(8, NQueensBoard.Config.QUEEN_IN_EVERY_COL, new Random(seed));
        }

        [Fact]
        public void HillClimbingReachesTheSinglePeak()
        {
            var search = new HillClimbingSearch(new DistanceToPeak());
            var actions = search.search(line(2));
            Assert.Equal(5, actions.Count);
            Assert.All(actions, a => Assert.Same(INC, a));
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(7, search.getLastSearchState());
        }

        [Fact]
        public void HillClimbingStopsAtALocalMaximumOfTheQueens()
        {
            var h = new AttackingPairsHeuristic();
            for (int seed = 0; seed < 10; seed++)
            {
                NQueensBoard board = randomBoard(seed);
                Problem problem = NQueensFunctionFactory.createCompleteStateFormulationProblem(board);
                var search = new HillClimbingSearch(h);
                var actions = search.search(problem);
                var last = (NQueensBoard)search.getLastSearchState();
                // no neighbour is better than the state where the search stopped
                foreach (var a in problem.getActionsFunction().actions(last))
                {
                    Assert.True(h.h(problem.getResultFunction().result(last, a)) >= h.h(last));
                }
                Assert.True(h.h(last) <= h.h(board));
                Assert.Equal(8, last.getNumberOfQueensOnBoard());
                Assert.Equal(search.getOutcome() == HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, actions.Count > 0);
                Assert.Equal(h.h(last) == 0, actions.Count > 0);
            }
        }

        [Fact]
        public void SimulatedAnnealingSettlesOnThePeakWhenTheTemperatureFalls()
        {
            var search = new SimulatedAnnealingSearch(new DistanceToPeak(), new Scheduler(1, 0.5, 1000), new Random(42));
            search.search(line(0));
            Assert.Equal(SimulatedAnnealingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(7, search.getLastSearchState());
        }

        [Fact]
        public void SimulatedAnnealingIsReproducibleWithASeed()
        {
            Problem problem = NQueensFunctionFactory.createCompleteStateFormulationProblem(randomBoard(3));
            var h = new AttackingPairsHeuristic();
            var first = new SimulatedAnnealingSearch(h, new Scheduler(20, 0.045, 100), new Random(7));
            var second = new SimulatedAnnealingSearch(h, new Scheduler(20, 0.045, 100), new Random(7));
            first.search(problem);
            second.search(problem);
            Assert.Equal(first.getLastSearchState(), second.getLastSearchState());
        }

        [Fact]
        public void SimulatedAnnealingAcceptanceProbability()
        {
            var search = new SimulatedAnnealingSearch(new DistanceToPeak());
            Assert.Equal(Math.Exp(-1.0 / 2.0), search.probabilityOfAcceptance(2.0, 1.0), 12);
            Assert.True(search.probabilityOfAcceptance(1.0, 1.0) > search.probabilityOfAcceptance(0.5, 1.0));
        }

        [Fact]
        public void QueensFitnessCountsTheNonAttackingPairs()
        {
            FitnessFunction<int> fitness = NQueensGenAlgoUtil.getFitnessFunction();
            Assert.Equal(0.0, fitness.apply(new Individual<int>(new List<int> { 0, 0, 0, 0, 0, 0, 0, 0 })));
            Assert.Equal(0.0, fitness.apply(new Individual<int>(new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 })));
            Assert.Equal(0.0, fitness.apply(new Individual<int>(new List<int> { 7, 6, 5, 4, 3, 2, 1, 0 })));
            Assert.Equal(23.0, fitness.apply(new Individual<int>(new List<int> { 5, 6, 1, 3, 6, 4, 7, 7 })));
            Assert.Equal(28.0, fitness.apply(new Individual<int>(new List<int> { 0, 4, 7, 5, 2, 6, 1, 3 })));
        }

        [Fact]
        public void QueensGoalTestAndBoard()
        {
            Predicate<Individual<int>> goal = NQueensGenAlgoUtil.getGoalTest();
            Assert.True(goal(new Individual<int>(new List<int> { 0, 4, 7, 5, 2, 6, 1, 3 })));
            Assert.False(goal(new Individual<int>(new List<int> { 0, 0, 0, 0, 0, 0, 0, 0 })));
            Assert.False(goal(new Individual<int>(new List<int> { 5, 6, 1, 3, 6, 4, 7, 7 })));
            NQueensBoard board = NQueensGenAlgoUtil.getBoardForIndividual(
                new Individual<int>(new List<int> { 5, 6, 1, 3, 6, 4, 7, 7 }));
            Assert.Equal("--------\n" + "--Q-----\n" + "--------\n" + "---Q----\n" + "-----Q--\n" + "Q-------\n"
                + "-Q--Q---\n" + "------QQ\n", board.ToString());
            Assert.Equal(8, NQueensGenAlgoUtil.generateRandomIndividual(8, new Random(1)).length());
            Assert.Equal(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8).Count);
        }

        [Fact]
        public void GeneticAlgorithmSolvesFourQueens()
        {
            var random = new Random(11);
            var population = new List<Individual<int>>();
            for (int i = 0; i < 20; i++)
            {
                population.Add(NQueensGenAlgoUtil.generateRandomIndividual(4, random));
            }
            var ga = new GeneticAlgorithm<int>(4, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(4), 0.2, random);
            Predicate<Individual<int>> goal = NQueensGenAlgoUtil.getGoalTest();
            Individual<int> best = ga.geneticAlgorithm(population, NQueensGenAlgoUtil.getFitnessFunction(),
                individual => goal(individual) || ga.getIterations() >= 10000, 0L);
            Assert.True(goal(best));
            Assert.Equal(20, ga.getPopulationSize());
        }

        [Fact]
        public void GeneticAlgorithmReturnsTheFittestOfTheLastPopulation()
        {
            var random = new Random(5);
            var population = new List<Individual<int>>();
            for (int i = 0; i < 50; i++)
            {
                population.Add(NQueensGenAlgoUtil.generateRandomIndividual(8, random));
            }
            FitnessFunction<int> fitness = NQueensGenAlgoUtil.getFitnessFunction();
            var ga = new GeneticAlgorithm<int>(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8), 0.15, random);
            Individual<int> best = ga.geneticAlgorithm(population, fitness, 100);
            Assert.Equal(100, ga.getIterations());
            Assert.Equal(8, best.length());
            Assert.InRange(fitness.apply(best), 0.0, 28.0);
        }

        [Fact]
        public void GeneticAlgorithmKeepsAPopulationOfOneSolution()
        {
            var solution = new Individual<int>(new List<int> { 0, 4, 7, 5, 2, 6, 1, 3 });
            var population = Enumerable.Repeat(solution, 10).ToList();
            var ga = new GeneticAlgorithm<int>(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8), 0.0, new Random(1));
            Individual<int> best = ga.geneticAlgorithm(population, NQueensGenAlgoUtil.getFitnessFunction(), 5);
            Assert.Equal(solution.getRepresentation(), best.getRepresentation());
        }

        [Fact]
        public void GeneticAlgorithmRejectsIndividualsOfTheWrongLength()
        {
            var ga = new GeneticAlgorithm<int>(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8), 0.1, new Random(1));
            var population = new List<Individual<int>> { new Individual<int>(new List<int> { 0, 1 }) };
            Assert.Throws<ArgumentException>(() => ga.geneticAlgorithm(population, NQueensGenAlgoUtil.getFitnessFunction(), 1));
        }

        [Fact]
        public void HillClimbingStartingAtThePeakMakesNoMove()
        {
            var search = new HillClimbingSearch(new DistanceToPeak());
            var actions = search.search(line(7));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(HillClimbingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
            Assert.Equal(7, search.getLastSearchState());
        }

        [Fact]
        public void SimulatedAnnealingWithAZeroTemperatureStaysAtTheStart()
        {
            var search = new SimulatedAnnealingSearch(new DistanceToPeak(), new Scheduler(0, 0.0, 100), new Random(1));
            // Figure 4.4 returns current at T = 0 without a goal test: the
            // start, reached by the empty sequence of actions
            Node node = search.findNode(line(2));
            Assert.NotNull(node);
            Assert.Equal(2, node.State);
            var actions = search.search(line(2));
            Assert.Single(actions);
            Assert.True(actions[0].isNoOp());
            Assert.Equal(SimulatedAnnealingSearch.SearchOutcome.FAILURE, search.getOutcome());
            Assert.Equal(2, search.getLastSearchState());
            // at the goal it is a solution
            Assert.Single(search.search(line(7)));
            Assert.Equal(SimulatedAnnealingSearch.SearchOutcome.SOLUTION_FOUND, search.getOutcome());
        }

        private class NoActions : ActionsFunction
        {
            public HashSet<aima.core.agent.Action> actions(Object s)
            {
                return new HashSet<aima.core.agent.Action>();
            }
        }

        [Fact]
        public void SimulatedAnnealingWithoutSuccessorsStaysAtTheStart()
        {
            // no move is ever possible, so current is the start when T = 0
            var problem = new Problem(3, new NoActions(), new LineResult(), new DefaultGoalTest(7));
            var search = new SimulatedAnnealingSearch(new DistanceToPeak(), new Scheduler(1, 0.5, 50), new Random(1));
            Node node = search.findNode(problem);
            Assert.Equal(3, node.State);
            Assert.True(node.IsRoot());
            Assert.Equal(SimulatedAnnealingSearch.SearchOutcome.FAILURE, search.getOutcome());
        }

        [Fact]
        public void GeneticAlgorithmWithASolutionInTheInitialPopulation()
        {
            // the loop of Figure 4.8 runs at least once, and the goal test
            // holds after the first generation of a population of solutions
            var solution = new Individual<int>(new List<int> { 0, 4, 7, 5, 2, 6, 1, 3 });
            var population = Enumerable.Repeat(solution, 6).ToList();
            var ga = new GeneticAlgorithm<int>(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8), 0.0, new Random(2));
            Predicate<Individual<int>> goal = NQueensGenAlgoUtil.getGoalTest();
            Individual<int> best = ga.geneticAlgorithm(population, NQueensGenAlgoUtil.getFitnessFunction(), goal, 0L);
            Assert.True(goal(best));
            Assert.Equal(1, ga.getIterations());
        }

        [Fact]
        public void GeneticAlgorithmWithZeroIterationsMakesOneGeneration()
        {
            // repeat ... until runs its body once before the test, so a limit
            // of 0 iterations still makes one new generation
            var random = new Random(9);
            var population = new List<Individual<int>>();
            for (int i = 0; i < 8; i++)
            {
                population.Add(NQueensGenAlgoUtil.generateRandomIndividual(8, random));
            }
            var ga = new GeneticAlgorithm<int>(8, NQueensGenAlgoUtil.getFiniteAlphabetForBoardOfSize(8), 0.1, random);
            Individual<int> best = ga.geneticAlgorithm(population, NQueensGenAlgoUtil.getFitnessFunction(), 0);
            Assert.Equal(1, ga.getIterations());
            Assert.Equal(8, best.length());
            Assert.Equal(8, ga.getPopulationSize());
        }
    }
}
