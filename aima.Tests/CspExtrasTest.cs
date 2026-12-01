using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.search.csp;
using aima.core.search.csp.examples;
using aima.core.search.csp.solver;
using aima.core.search.csp.solver.inference;
using Xunit;

namespace aima.test
{
    // ported from aima-python's tests/test_csp.py
    /**
     * @author Donato Meoli
     */
    public class CspExtrasTest
    {
        private static readonly Variable A = new Variable("A");
        private static readonly Variable B = new Variable("B");

        // a CSP over A and B with the given domains and one binary constraint
        private static CSP<Variable, int> twoVariables(int[] domainA, int[] domainB, Func<int, int, bool> condition)
        {
            var csp = new CSP<Variable, int>(new List<Variable> { A, B });
            csp.setDomain(A, new Domain<int>(domainA));
            csp.setDomain(B, new Domain<int>(domainB));
            csp.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { A, B }, v => condition(v[0], v[1])));
            return csp;
        }

        private static List<InferenceStrategy<Variable, int>> arcConsistencyStrategies()
        {
            return new List<InferenceStrategy<Variable, int>>
            {
                new AC3Strategy<Variable, int>(),
                new AC3Strategy<Variable, int>(ArcHeuristics.domJUp<Variable, int>()),
                new AC3bStrategy<Variable, int>(),
                new AC3bStrategy<Variable, int>(ArcHeuristics.noArcHeuristic<Variable, int>()),
                new AC4Strategy<Variable, int>(),
                new AC4Strategy<Variable, int>(ArcHeuristics.noArcHeuristic<Variable, int>()),
            };
        }

        private static readonly int[] ZERO_TO_FOUR = { 0, 1, 2, 3, 4 };

        [Fact]
        public void ArcConsistencyFindsAnInconsistency()
        {
            foreach (var strategy in arcConsistencyStrategies())
            {
                // A even, B odd and A + B = 4
                var csp = twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a % 2 == 0 && a + b == 4 && b % 2 != 0);
                Assert.True(strategy.apply(csp).inconsistencyFound());
            }
        }

        [Fact]
        public void ArcConsistencyReducesTheDomains()
        {
            foreach (var strategy in arcConsistencyStrategies())
            {
                var csp = twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a % 2 == 0 && b % 2 == 0 && a + b == 4);
                InferenceLog<Variable, int> log = strategy.apply(csp);
                Assert.False(log.inconsistencyFound());
                Assert.Equal(new Domain<int>(0, 2, 4), csp.getDomain(A));
                Assert.Equal(new Domain<int>(0, 2, 4), csp.getDomain(B));
                log.undo(csp);
                Assert.Equal(new Domain<int>(ZERO_TO_FOUR), csp.getDomain(A));

                csp = twoVariables(new[] { 2, 4 }, new[] { 3, 5 }, (a, b) => b > a);
                Assert.False(strategy.apply(csp).inconsistencyFound());
                Assert.Equal(new Domain<int>(2, 4), csp.getDomain(A));
                Assert.Equal(new Domain<int>(3, 5), csp.getDomain(B));
            }
        }

        [Fact]
        public void ArcConsistencyCountsTheChecks()
        {
            var ac3 = new AC3Strategy<Variable, int>();
            var ac3b = new AC3bStrategy<Variable, int>();
            var ac4 = new AC4Strategy<Variable, int>();
            ac3.apply(twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a + b == 4));
            ac3b.apply(twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a + b == 4));
            ac4.apply(twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a + b == 4));
            Assert.True(ac3.getChecks() > 0);
            Assert.True(ac3b.getChecks() > 0);
            // AC-4 checks every pair of values of each arc once
            Assert.Equal(50, ac4.getChecks());
        }

        [Fact]
        public void DomJUpPopsTheArcWithTheSmallestDomainFirst()
        {
            var csp = twoVariables(ZERO_TO_FOUR, new[] { 1 }, (a, b) => true);
            var queue = new List<Variable> { A, B, A };
            Assert.Equal(1, ArcHeuristics.domJUp<Variable, int>().select(csp, queue));
            Assert.Equal(0, ArcHeuristics.noArcHeuristic<Variable, int>().select(csp, queue));
        }

        // mac in aima-python's tests
        [Fact]
        public void MaintainingArcConsistency()
        {
            foreach (var strategy in new List<InferenceStrategy<Variable, int>>
            {
                new AC3Strategy<Variable, int>(), new AC3bStrategy<Variable, int>(), new AC4Strategy<Variable, int>()
            })
            {
                var assignment = new Assignment<Variable, int>();
                var csp = twoVariables(new[] { 0 }, new[] { 0 }, (a, b) => a % 2 == 0 && b % 2 == 0);
                assignment.add(A, 0);
                assignment.add(B, 0);
                Assert.False(strategy.apply(csp, assignment, B).inconsistencyFound());

                csp = twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a % 2 == 0 && a + b == 4 && b % 2 != 0);
                assignment = new Assignment<Variable, int>();
                assignment.add(B, 3);
                Assert.True(strategy.apply(csp, assignment, B).inconsistencyFound());

                csp = twoVariables(ZERO_TO_FOUR, ZERO_TO_FOUR, (a, b) => a % 2 != 0 && a + b == 6 && b % 2 != 0);
                InferenceLog<Variable, int> log = strategy.apply(csp, assignment, B);
                Assert.False(log.inconsistencyFound());
                Assert.Equal(new Domain<int>(3), csp.getDomain(A));
                log.undo(csp);
                Assert.Equal(new Domain<int>(ZERO_TO_FOUR), csp.getDomain(B));
            }
        }

        [Fact]
        public void ParseNeighborsMakesTheMapSymmetric()
        {
            Dictionary<String, List<String>> neighbors = MapColoringCSP.parseNeighbors("X: Y Z; Y: Z");
            Assert.Equal(3, neighbors.Count);
            Assert.Equal(new List<String> { "Y", "Z" }, neighbors["X"]);
            Assert.Equal(new List<String> { "X", "Z" }, neighbors["Y"]);
            Assert.Equal(new List<String> { "X", "Y" }, neighbors["Z"]);
        }

        [Fact]
        public void MapColoringCSPConnectsTheNeighbors()
        {
            var csp = new MapColoringCSP(new[] { "R", "G", "B" }, "A: B C; B: C; C: ");
            Assert.Equal(new List<Variable> { new Variable("A"), new Variable("B"), new Variable("C") }, csp.getVariables());
            Assert.Equal(3, csp.getConstraints().Count);
            Assert.Equal(new Domain<String>("R", "G", "B"), csp.getDomain(new Variable("C")));
            var australia = new MapColoringCSP(new[] { "R", "G", "B" }, MapColoringCSP.AUSTRALIA);
            Assert.Equal(7, australia.getVariables().Count);
            Assert.Empty(australia.getConstraints(new Variable("T")));
        }

        [Fact]
        public void BacktrackingSearchWithMac()
        {
            var australia = new MapColoringCSP(new[] { "R", "G", "B" }, MapColoringCSP.AUSTRALIA);
            var usa = new MapColoringCSP(new[] { "R", "G", "B", "Y" }, MapColoringCSP.USA);
            foreach (var csp in new[] { australia, usa })
            {
                foreach (InferenceStrategy<Variable, String> inference in new List<InferenceStrategy<Variable, String>>
                {
                    new AC3bStrategy<Variable, String>(), new AC4Strategy<Variable, String>()
                })
                {
                    Assignment<Variable, String> result = new FlexibleBacktrackingSolver<Variable, String>()
                        .set(CspHeuristics.mrv<Variable, String>()).set(CspHeuristics.lcv<Variable, String>())
                        .set(inference).solve(csp);
                    Assert.NotNull(result);
                    Assert.True(result.isSolution(csp));
                }
            }
        }

        [Fact]
        public void MinConflictsColorsMaps()
        {
            var australia = new MapColoringCSP(new[] { "R", "G", "B" }, MapColoringCSP.AUSTRALIA);
            var france = new MapColoringCSP(new[] { "R", "G", "B", "Y" }, MapColoringCSP.FRANCE);
            foreach (var csp in new[] { australia, france })
            {
                Assignment<Variable, String> result = new MinConflictsSolver<Variable, String>(100000, new Random(7))
                    .solve(csp);
                Assert.NotNull(result);
                Assert.True(result.isSolution(csp));
            }
            var impossible = new MapColoringCSP(new[] { "R", "G" }, "SA: WA NT Q NSW V; NT: WA Q; NSW: Q V; T: ");
            Assert.Null(new MinConflictsSolver<Variable, String>(1000, new Random(7)).solve(impossible));
        }

        [Fact]
        public void ArcConsistencySolvesAnEasySudoku()
        {
            String expected = "4 8 3 | 9 2 1 | 6 5 7\n"
                + "9 6 7 | 3 4 5 | 8 2 1\n"
                + "2 5 1 | 8 7 6 | 4 9 3\n"
                + "------+-------+------\n"
                + "5 4 8 | 1 3 2 | 9 7 6\n"
                + "7 2 9 | 5 6 4 | 1 3 8\n"
                + "1 3 6 | 7 9 8 | 2 4 5\n"
                + "------+-------+------\n"
                + "3 7 2 | 6 8 9 | 5 1 4\n"
                + "8 1 4 | 2 5 3 | 7 6 9\n"
                + "6 9 5 | 4 1 7 | 3 8 2\n";
            foreach (InferenceStrategy<Variable, int> strategy in new List<InferenceStrategy<Variable, int>>
            {
                new AC3Strategy<Variable, int>(), new AC3bStrategy<Variable, int>(), new AC4Strategy<Variable, int>()
            })
            {
                var sudoku = new SudokuCSP(SudokuCSP.EASY1);
                Assert.StartsWith(". . 3 | . 2 . | 6 . .\n9 . . | 3 . 5 | . . 1\n", sudoku.display(sudoku.inferAssignment()));
                Assert.False(strategy.apply(sudoku).inconsistencyFound());
                Assert.Equal(expected, sudoku.display(sudoku.inferAssignment()));
            }
        }

        [Fact]
        public void BacktrackingSearchSolvesSudokus()
        {
            foreach (String grid in new[] { SudokuCSP.EASY1, SudokuCSP.HARDER1 })
            {
                var sudoku = new SudokuCSP(grid);
                Assert.Equal(81, sudoku.getVariables().Count);
                Assert.Equal(810, sudoku.getConstraints().Count);
                Assignment<Variable, int> result = new FlexibleBacktrackingSolver<Variable, int>()
                    .set(CspHeuristics.mrv<Variable, int>()).set(new ForwardCheckingStrategy<Variable, int>())
                    .solve(sudoku);
                Assert.NotNull(result);
                Assert.True(result.isSolution(sudoku));
                Assert.Equal(4, result.getValue(SudokuCSP.cell(0, 0)));
            }
        }

        [Fact]
        public void SudokuRejectsAGridOfTheWrongSize()
        {
            Assert.Throws<ArgumentException>(() => new SudokuCSP("123"));
        }

        [Fact]
        public void BacktrackingSearchSolvesTheZebraPuzzle()
        {
            var expected = new Dictionary<String, int>
            {
                { "Red", 3 }, { "Yellow", 1 }, { "Blue", 2 }, { "Green", 5 }, { "Ivory", 4 }, { "Dog", 4 },
                { "Fox", 1 }, { "Snails", 3 }, { "Horse", 2 }, { "Zebra", 5 }, { "OJ", 4 }, { "Tea", 2 },
                { "Coffee", 5 }, { "Milk", 3 }, { "Water", 1 }, { "Englishman", 3 }, { "Spaniard", 4 },
                { "Norwegian", 1 }, { "Ukrainian", 2 }, { "Japanese", 5 }, { "Kools", 1 }, { "Chesterfields", 2 },
                { "Winston", 3 }, { "LuckyStrike", 4 }, { "Parliaments", 5 }
            };
            var zebra = new ZebraCSP();
            Assert.Equal(25, zebra.getVariables().Count);
            foreach (InferenceStrategy<Variable, int> inference in new List<InferenceStrategy<Variable, int>>
            {
                new ForwardCheckingStrategy<Variable, int>(), new AC3Strategy<Variable, int>(),
                new AC3bStrategy<Variable, int>(), new AC4Strategy<Variable, int>()
            })
            {
                Assignment<Variable, int> result = new FlexibleBacktrackingSolver<Variable, int>()
                    .set(CspHeuristics.mrv<Variable, int>()).set(inference).solve(zebra);
                Assert.NotNull(result);
                Assert.True(result.isSolution(zebra));
                foreach (var entry in expected)
                {
                    Assert.Equal(entry.Value, result.getValue(new Variable(entry.Key)));
                }
            }
        }

        [Fact]
        public void InferAssignmentKeepsTheSingletonDomains()
        {
            var csp = twoVariables(new[] { 2 }, ZERO_TO_FOUR, (a, b) => true);
            Assignment<Variable, int> inferred = csp.inferAssignment();
            Assert.Equal(new List<Variable> { A }, inferred.getVariables());
            Assert.Equal(2, inferred.getValue(A));
        }

        // edge cases

        [Fact]
        public void ArcConsistencyWithoutConstraintsChangesNothing()
        {
            foreach (var strategy in arcConsistencyStrategies())
            {
                var csp = new CSP<Variable, int>(new List<Variable> { A, B });
                csp.setDomain(A, new Domain<int>(ZERO_TO_FOUR));
                csp.setDomain(B, new Domain<int>(1));
                InferenceLog<Variable, int> log = strategy.apply(csp);
                Assert.False(log.inconsistencyFound());
                Assert.True(log.isEmpty());
                Assert.Equal(new Domain<int>(ZERO_TO_FOUR), csp.getDomain(A));
            }
        }

        [Fact]
        public void ArcConsistencyDetectsAnEmptyDomain()
        {
            foreach (var strategy in arcConsistencyStrategies())
            {
                var csp = twoVariables(new int[0], ZERO_TO_FOUR, (a, b) => true);
                Assert.True(strategy.apply(csp).inconsistencyFound());
            }
        }

        [Fact]
        public void MapColoringWithASingleColor()
        {
            var edge = new MapColoringCSP(new[] { "R" }, "A: B");
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().solve(edge));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().set(new AC3Strategy<Variable, String>())
                .solve(edge));
            var island = new MapColoringCSP(new[] { "R" }, "T: ");
            Assignment<Variable, String> result = new FlexibleBacktrackingSolver<Variable, String>().solve(island);
            Assert.NotNull(result);
            Assert.Equal("R", result.getValue(new Variable("T")));
        }

        [Fact]
        public void SolversKeepAnAlreadySolvedSudoku()
        {
            const String solved = "483921657967345821251876493548132976729564138136798245372689514814253769695417382";
            var sudoku = new SudokuCSP(solved);
            Assert.True(sudoku.inferAssignment().isSolution(sudoku));
            foreach (CspSolver<Variable, int> solver in new List<CspSolver<Variable, int>>
            {
                new FlexibleBacktrackingSolver<Variable, int>(),
                new FlexibleBacktrackingSolver<Variable, int>().set(new AC3Strategy<Variable, int>()),
                new MinConflictsSolver<Variable, int>(1, new Random(1)),
            })
            {
                Assignment<Variable, int> result = solver.solve(sudoku);
                Assert.NotNull(result);
                Assert.Equal(solved, String.Concat(Enumerable.Range(0, 81)
                    .Select(i => result.getValue(SudokuCSP.cell(i / 9, i % 9)))));
            }
            // MIN-CONFLICTS with max_steps = 0 fails even on a solved start
            Assert.Null(new MinConflictsSolver<Variable, int>(0, new Random(1)).solve(sudoku));
        }

        [Fact]
        public void HeuristicsKeepTheOrderOnTies()
        {
            var csp = twoVariables(new[] { 1, 2 }, new[] { 3, 4 }, (a, b) => true);
            var vars = new List<Variable> { A, B };
            Assert.Equal(vars, CspHeuristics.mrv<Variable, int>().apply(csp, vars));
            Assert.Equal(vars, CspHeuristics.deg<Variable, int>().apply(csp, vars));
            Assert.Equal(vars, CspHeuristics.mrvDeg<Variable, int>().apply(csp, vars));
            // no value of A rules out a value of B
            Assert.Equal(new List<int> { 1, 2 },
                CspHeuristics.lcv<Variable, int>().apply(csp, new Assignment<Variable, int>(), A));
        }

        [Fact]
        public void ArcConsistencyOnASingleVariable()
        {
            // there are no arcs: the domain is left as it is, also under a
            // unary constraint, which is a matter of node consistency
            foreach (var strategy in arcConsistencyStrategies())
            {
                var csp = new CSP<Variable, int>(new List<Variable> { A });
                csp.setDomain(A, new Domain<int>(ZERO_TO_FOUR));
                csp.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { A }, v => v[0] % 2 == 0));
                InferenceLog<Variable, int> log = strategy.apply(csp);
                Assert.False(log.inconsistencyFound());
                Assert.Equal(new Domain<int>(ZERO_TO_FOUR), csp.getDomain(A));
                var assignment = new Assignment<Variable, int>();
                assignment.add(A, 2);
                Assert.False(strategy.apply(csp, assignment, A).inconsistencyFound());
            }
        }

        [Fact]
        public void OrderingASingleVariableAndASingleValue()
        {
            var csp = twoVariables(new[] { 7 }, new[] { 3, 4 }, (a, b) => true);
            var single = new List<Variable> { B };
            Assert.Equal(single, CspHeuristics.mrv<Variable, int>().apply(csp, single));
            Assert.Equal(single, CspHeuristics.deg<Variable, int>().apply(csp, single));
            Assert.Equal(single, CspHeuristics.mrvDeg<Variable, int>().apply(csp, single));
            Assert.Equal(new List<int> { 7 },
                CspHeuristics.lcv<Variable, int>().apply(csp, new Assignment<Variable, int>(), A));
        }

        [Fact]
        public void DomJUpBreaksTiesInFavourOfTheFirstArc()
        {
            // A and B have domains of the same size: the first in the queue wins
            var csp = twoVariables(new[] { 1, 2 }, new[] { 3, 4 }, (a, b) => true);
            Assert.Equal(0, ArcHeuristics.domJUp<Variable, int>().select(csp, new List<Variable> { A, B }));
            Assert.Equal(0, ArcHeuristics.domJUp<Variable, int>().select(csp, new List<Variable> { B, A }));
        }

        [Fact]
        public void ASudokuWithTwoEqualDigitsInARowHasNoSolution()
        {
            var sudoku = new SudokuCSP("11" + new String('.', 79));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().solve(sudoku));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().set(new AC3Strategy<Variable, int>()).solve(sudoku));
            Assert.True(new AC3Strategy<Variable, int>().apply(new SudokuCSP("11" + new String('.', 79))).inconsistencyFound());
        }
    }
}
