using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.search.csp;
using aima.core.search.csp.examples;
using aima.core.search.csp.solver;
using Xunit;

namespace aima.test
{
    // ported from aima-python's tests/test_csp.py
    /**
     * @author Donato Meoli
     */
    public class NaryCspTest
    {
        private static Dictionary<String, String> values(Assignment<Variable, String> assignment)
        {
            return assignment.getVariables().ToDictionary(v => v.getName(), v => assignment.getValue(v));
        }

        private static readonly Dictionary<String, String> CROSSWORD_SOLUTION1 = new Dictionary<String, String>
        {
            { "one_across", "has" }, { "one_down", "hold" }, { "two_down", "syntax" },
            { "three_across", "land" }, { "four_across", "ant" }
        };

        private static readonly Dictionary<String, String> CROSSWORD_SOLUTION2 = new Dictionary<String, String>
        {
            { "one_across", "bus" }, { "one_down", "buys" }, { "two_down", "search" },
            { "three_across", "year" }, { "four_across", "car" }
        };

        private static readonly Dictionary<String, int> SEND_MORE_MONEY = new Dictionary<String, int>
        {
            { "S", 9 }, { "M", 1 }, { "E", 5 }, { "N", 6 }, { "D", 7 }, { "O", 0 }, { "R", 8 }, { "Y", 2 },
            { "C1", 1 }, { "C2", 1 }, { "C3", 0 }, { "C4", 1 }
        };

        private static List<Func<CSP<Variable, String>, Assignment<Variable, String>>> stringSolvers()
        {
            return new List<Func<CSP<Variable, String>, Assignment<Variable, String>>>
            {
                new ACSolver<Variable, String>().solve,
                new ACSolver<Variable, String>(GacHeuristics.noHeuristic<Variable, String>()).solve,
                csp => ACSearchSolver<Variable, String>.acSearchSolver(csp),
                csp => ACSearchSolver<Variable, String>.acSearchSolver(csp, GacHeuristics.noHeuristic<Variable, String>()),
            };
        }

        private static List<Func<CSP<Variable, int>, Assignment<Variable, int>>> intSolvers()
        {
            return new List<Func<CSP<Variable, int>, Assignment<Variable, int>>>
            {
                new ACSolver<Variable, int>().solve,
                new ACSolver<Variable, int>(GacHeuristics.noHeuristic<Variable, int>()).solve,
                csp => ACSearchSolver<Variable, int>.acSearchSolver(csp),
                csp => ACSearchSolver<Variable, int>.acSearchSolver(csp, GacHeuristics.noHeuristic<Variable, int>()),
            };
        }

        [Fact]
        public void NaryCSPLinksTheVariablesToTheConstraints()
        {
            var csp = new NaryCSP<int>();
            csp.addVariable("a", 1, 2, 3);
            csp.addVariable("b", 1, 2, 3);
            var a = new Variable("a");
            var b = new Variable("b");
            csp.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { a, b }, NaryConstraints.allDiff<int>,
                "allDiff"));
            Assert.Equal(new List<Variable> { a, b }, csp.getVariables());
            var assignment = new Assignment<Variable, int>();
            assignment.add(a, 1);
            Assert.True(csp.consistent(assignment));
            assignment.add(b, 2);
            Assert.True(csp.consistent(assignment));
            assignment.add(b, 1);
            Assert.False(csp.consistent(assignment));
            // each variable is linked back to the constraint over its scope
            Assert.Single(csp.getConstraints(a));
            Assert.Single(csp.getConstraints(b));
            Assert.Equal("allDiff(a, b)", csp.getConstraints()[0].ToString());
        }

        [Fact]
        public void NaryConstraintHoldsOnlyForCompleteScopes()
        {
            var a = new Variable("a");
            var b = new Variable("b");
            var constraint = new NaryConstraint<Variable, int>(new List<Variable> { a, b }, NaryConstraints.sum(5));
            var assignment = new Assignment<Variable, int>();
            assignment.add(a, 4);
            Assert.True(constraint.isSatisfiedWith(assignment));
            Assert.Throws<ArgumentException>(() => constraint.holds(assignment));
            assignment.add(b, 1);
            Assert.True(constraint.holds(assignment));
            assignment.add(b, 2);
            Assert.False(constraint.isSatisfiedWith(assignment));
        }

        [Fact]
        public void ConstraintConditions()
        {
            Assert.True(NaryConstraints.allDiff(new[] { 1, 2, 3 }));
            Assert.False(NaryConstraints.allDiff(new[] { 1, 2, 1 }));
            Assert.True(NaryConstraints.isWord(new HashSet<String> { "ant" })(new[] { "a", "n", "t" }));
            Assert.False(NaryConstraints.isWord(new HashSet<String> { "ant" })(new[] { "a", "n" }));
            Assert.True(NaryConstraints.meetAt(2, 0)(new[] { "has", "syntax" }));
            Assert.False(NaryConstraints.meetAt(0, 0)(new[] { "has", "syntax" }));
            Assert.True(NaryConstraints.adjacent(new[] { 3, 2 }));
            Assert.False(NaryConstraints.adjacent(new[] { 3, 5 }));
            Assert.True(NaryConstraints.sum(6)(new[] { 1, 2, 3 }));
            Assert.True(NaryConstraints.equalTo(3)(new[] { 3 }));
            Assert.False(NaryConstraints.notEqualTo(3)(new[] { 3 }));
        }

        [Fact]
        public void GacReducesTheDomainsWithoutChangingTheCSP()
        {
            NaryCSP<int> csp = NaryCSPExamples.sendMoreMoney();
            var solver = new ACSolver<Variable, int>();
            Assert.True(solver.gac(csp, null, null, out Dictionary<Variable, Domain<int>> domains, out int checks));
            Assert.True(checks > 0);
            // M = C4, a carry
            Assert.Equal(new Domain<int>(1), domains[new Variable("M")]);
            Assert.Equal(9, csp.getDomain(new Variable("M")).size());
        }

        [Fact]
        public void PartitionDomain()
        {
            (Domain<int> first, Domain<int> second) = ACSolver<Variable, int>.partitionDomain(new Domain<int>(1, 2, 3, 4, 5));
            Assert.Equal(new Domain<int>(1, 2), first);
            Assert.Equal(new Domain<int>(3, 4, 5), second);
        }

        [Fact]
        public void ArcConsistencySolvesTheCrosswordOfWords()
        {
            foreach (var solver in stringSolvers())
            {
                NaryCSP<String> csp = NaryCSPExamples.crossword();
                Assignment<Variable, String> result = solver(csp);
                Assert.NotNull(result);
                Assert.True(result.isSolution(csp));
                Dictionary<String, String> words = values(result);
                Assert.True(words.OrderBy(e => e.Key).SequenceEqual(CROSSWORD_SOLUTION1.OrderBy(e => e.Key))
                    || words.OrderBy(e => e.Key).SequenceEqual(CROSSWORD_SOLUTION2.OrderBy(e => e.Key)));
            }
        }

        [Fact]
        public void ArcConsistencySolvesCryptarithmetic()
        {
            foreach (var solver in intSolvers())
            {
                NaryCSP<int> twoTwoFour = NaryCSPExamples.twoTwoFour();
                Assignment<Variable, int> result = solver(twoTwoFour);
                Assert.NotNull(result);
                Assert.True(result.isSolution(twoTwoFour));
                Assert.Equal(1, result.getValue(new Variable("F")));

                NaryCSP<int> sendMoreMoney = NaryCSPExamples.sendMoreMoney();
                result = solver(sendMoreMoney);
                Assert.NotNull(result);
                foreach (var entry in SEND_MORE_MONEY)
                {
                    Assert.Equal(entry.Value, result.getValue(new Variable(entry.Key)));
                }
            }
        }

        [Fact]
        public void ArcConsistencyDetectsAnInconsistentCSP()
        {
            var csp = new NaryCSP<int>();
            csp.addVariable("a", 1, 2);
            csp.addVariable("b", 1, 2);
            csp.addVariable("c", 1, 2);
            var scope = new List<Variable> { new Variable("a"), new Variable("b"), new Variable("c") };
            csp.addConstraint(new NaryConstraint<Variable, int>(scope, NaryConstraints.allDiff<int>, "allDiff"));
            foreach (var solver in intSolvers())
            {
                Assert.Null(solver(csp));
            }
            Assert.Throws<ArgumentException>(() => new ACSearchSolver<Variable, int>(csp));
        }

        [Fact]
        public void ACSearchSolverSplitsTheDomains()
        {
            NaryCSP<String> csp = NaryCSPExamples.crossword();
            var problem = new ACSearchSolver<Variable, String>(csp);
            var domains = (Dictionary<Variable, Domain<String>>)problem.getInitialState();
            Assert.False(problem.isGoalState(domains));
            List<Dictionary<Variable, Domain<String>>> successors = problem.successors(domains);
            Assert.NotEmpty(successors);
            foreach (var successor in successors)
            {
                Assert.True(successor.Values.Sum(d => d.size()) < domains.Values.Sum(d => d.size()));
            }
        }

        [Fact]
        public void ArcConsistencySolvesACrossword()
        {
            var crossword = new CrosswordCSP(CrosswordCSP.CROSSWORD1, CrosswordCSP.WORDS1);
            Assert.Equal(15, crossword.getVariables().Count);
            Assert.Equal(5, crossword.getConstraints().Count);
            Assignment<Variable, String> result = new ACSolver<Variable, String>().solve(crossword);
            Assert.NotNull(result);
            Assert.True(result.isSolution(crossword));
            Assert.DoesNotContain("_", crossword.display(result));
        }

        [Fact]
        public void CrosswordCellNamesStayDistinctOnLargeGrids()
        {
            String[] puzzle = Enumerable.Repeat(new String('_', 12), 12).ToArray();
            var crossword = new CrosswordCSP(puzzle, new[] { new String('a', 12) });
            Assert.Equal(144, crossword.getVariables().Count);
            Assert.Equal(24, crossword.getConstraints().Count);
            Assert.NotEqual(CrosswordCSP.cell(1, 11), CrosswordCSP.cell(11, 1));
        }

        [Fact]
        public void ArcConsistencySolvesKakuros()
        {
            foreach (String[][] puzzle in new[] { KakuroCSP.KAKURO1, KakuroCSP.KAKURO2 })
            {
                var kakuro = new KakuroCSP(puzzle);
                Assignment<Variable, int> result = new ACSolver<Variable, int>().solve(kakuro);
                Assert.NotNull(result);
                Assert.True(result.isSolution(kakuro));
                Assert.DoesNotContain("[_]", kakuro.display(result));
            }
            Assert.Equal(8, new KakuroCSP(KakuroCSP.KAKURO2).getVariables().Count);
            Assert.Equal(new Variable("X0102"), KakuroCSP.cell(1, 2));
        }

        [Fact]
        public void GacHeuristicOrdersThePairsByTheScopeOfTheirConstraint()
        {
            var a = new Variable("a");
            var b = new Variable("b");
            var c = new Variable("c");
            var binary = new NaryConstraint<Variable, int>(new List<Variable> { a, b }, NaryConstraints.allDiff<int>);
            var ternary = new NaryConstraint<Variable, int>(new List<Variable> { a, b, c }, NaryConstraints.sum(6));
            GacHeuristic<Variable, int> satUp = GacHeuristics.satUp<Variable, int>();
            GacHeuristic<Variable, int> none = GacHeuristics.noHeuristic<Variable, int>();
            // sat_up pops first the pairs of the constraints with the smallest scope
            Assert.Equal(2, satUp.priority(a, binary));
            Assert.Equal(3, satUp.priority(c, ternary));
            Assert.True(satUp.priority(a, binary) < satUp.priority(a, ternary));
            // no_heuristic keeps the order in which the pairs were added
            Assert.Equal(none.priority(a, binary), none.priority(a, ternary));
            Assert.Equal("sat_up", satUp.ToString());
            Assert.Equal("no_heuristic", none.ToString());
            // both orders reach the same arc-consistent domains
            foreach (GacHeuristic<Variable, int> heuristic in new[] { satUp, none })
            {
                var solver = new ACSolver<Variable, int>(heuristic);
                Assert.Same(heuristic, solver.getHeuristic());
                Assert.True(solver.gac(NaryCSPExamples.sendMoreMoney(), null, null,
                    out Dictionary<Variable, Domain<int>> domains, out _));
                Assert.Equal(new Domain<int>(1), domains[new Variable("M")]);
            }
        }

        // edge cases

        [Fact]
        public void ArcConsistencySolversOnTrivialCSPs()
        {
            foreach (var solver in intSolvers())
            {
                Assignment<Variable, int> empty = solver(new NaryCSP<int>());
                Assert.NotNull(empty);
                Assert.Empty(empty.getVariables());

                var single = new NaryCSP<int>();
                single.addVariable("a", 7);
                Assert.Equal(7, solver(single).getValue(new Variable("a")));

                // a variable without values, outside every constraint
                var noValues = new NaryCSP<int>();
                noValues.addVariable("a", 1, 2);
                noValues.addVariable("b");
                Assert.Null(solver(noValues));
            }
        }

        [Fact]
        public void PartitionDomainOfOneAndNoValues()
        {
            (Domain<int> first, Domain<int> second) = ACSolver<Variable, int>.partitionDomain(new Domain<int>(1));
            Assert.True(first.isEmpty());
            Assert.Equal(new Domain<int>(1), second);
            (first, second) = ACSolver<Variable, int>.partitionDomain(new Domain<int>(new List<int>()));
            Assert.True(first.isEmpty());
            Assert.True(second.isEmpty());
        }

        [Fact]
        public void NaryConstraintOverASingleVariable()
        {
            var csp = new NaryCSP<int>();
            csp.addVariable("a", 1, 2, 3);
            csp.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { new Variable("a") },
                NaryConstraints.equalTo(2)));
            foreach (var solver in intSolvers())
            {
                Assert.Equal(2, solver(csp).getValue(new Variable("a")));
            }
        }

        [Fact]
        public void CryptarithmeticWithoutASolution()
        {
            // X + X = Y with digits X in 5..9 and no carry: X + X is at least 10
            var csp = new NaryCSP<int>();
            csp.addVariable("X", 5, 6, 7, 8, 9);
            csp.addVariable("Y", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9);
            csp.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { new Variable("X"), new Variable("Y") },
                v => v[0] + v[0] == v[1], "X+X=Y"));
            foreach (var solver in intSolvers())
            {
                Assert.Null(solver(csp));
            }
        }

        [Fact]
        public void KakuroOfASingleCellAndWithoutASolution()
        {
            var single = new KakuroCSP(new[] { new String[] { "\\5", "_" } });
            Assignment<Variable, int> result = new ACSolver<Variable, int>().solve(single);
            Assert.NotNull(result);
            Assert.Equal(5, result.getValue(KakuroCSP.cell(0, 1)));
            // two different digits from 1 to 9 cannot add up to 2
            var impossible = new KakuroCSP(new[] { new String[] { "\\2", "_", "_" } });
            Assert.Null(new ACSolver<Variable, int>().solve(impossible));
        }

        [Fact]
        public void CrosswordOfASingleWordAndWithoutASolution()
        {
            var single = new CrosswordCSP(new[] { "___" }, new[] { "cat" });
            Assignment<Variable, String> result = new ACSolver<Variable, String>().solve(single);
            Assert.NotNull(result);
            Assert.Equal("cat", String.Concat(Enumerable.Range(0, 3).Select(j => result.getValue(CrosswordCSP.cell(0, j)))));
            // no word fits a run of two cells
            var impossible = new CrosswordCSP(new[] { "__" }, new[] { "cat" });
            Assert.Null(new ACSolver<Variable, String>().solve(impossible));
        }
    }
}
