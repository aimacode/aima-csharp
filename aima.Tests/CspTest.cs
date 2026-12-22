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
    /**
     * @author Donato Meoli
     */
    public class CspTest
    {
        private static readonly Variable X = new Variable("x");
        private static readonly Variable Y = new Variable("y");
        private static readonly Variable Z = new Variable("z");
        private static readonly Constraint<Variable, String> C1 = new NotEqualConstraint<Variable, String>(X, Y);
        private static readonly Constraint<Variable, String> C2 = new NotEqualConstraint<Variable, String>(X, Y);

        private readonly Domain<String> colors = new Domain<String>("red", "green", "blue");
        private readonly Domain<String> animals = new Domain<String>("cat", "dog");
        private readonly List<Variable> variables = new List<Variable> { X, Y, Z };

        [Fact]
        public void ConstraintNetwork()
        {
            var csp = new CSP<Variable, String>(variables);
            csp.addConstraint(C1);
            csp.addConstraint(C2);
            Assert.Equal(2, csp.getConstraints().Count);
            Assert.Equal(2, csp.getConstraints(X).Count);
            Assert.Equal(2, csp.getConstraints(Y).Count);
            Assert.Empty(csp.getConstraints(Z));
            Assert.Equal(Y, csp.getNeighbor(X, C1));
        }

        [Fact]
        public void DomainChanges()
        {
            Assert.Equal(colors, new Domain<String>(colors.asList()));
            var csp = new CSP<Variable, String>(variables);
            csp.addConstraint(C1);
            Assert.Equal(0, csp.getDomain(X).size());
            csp.setDomain(X, colors);
            Assert.Equal(colors, csp.getDomain(X));
            Assert.Equal("red", csp.getDomain(X).get(0));

            CSP<Variable, String> cspCopy = csp.copyDomains();
            Assert.Equal(3, cspCopy.getDomain(X).size());
            Assert.Equal(0, cspCopy.getDomain(Y).size());
            Assert.Same(C1, cspCopy.getConstraints(X)[0]);
            cspCopy.removeValueFromDomain(X, "red");
            Assert.Equal(2, cspCopy.getDomain(X).size());
            Assert.Equal("green", cspCopy.getDomain(X).get(0));
            Assert.Equal(3, csp.getDomain(X).size());
            cspCopy.setDomain(X, animals);
            Assert.Equal("cat", cspCopy.getDomain(X).get(0));
            Assert.Equal("red", csp.getDomain(X).get(0));
        }

        [Fact]
        public void AssignmentKeepsTheOrderAndChecksConsistency()
        {
            var assignment = new Assignment<Variable, String>();
            assignment.add(Y, "red");
            assignment.add(X, "red");
            Assert.Equal(new List<Variable> { Y, X }, assignment.getVariables());
            Assert.False(assignment.isConsistent(new List<Constraint<Variable, String>> { C1 }));
            assignment.add(X, "blue");
            Assert.True(assignment.isConsistent(new List<Constraint<Variable, String>> { C1 }));
            Assert.False(assignment.isComplete(variables));
            Assert.Equal("{y=red, x=blue}", assignment.ToString());
            assignment.remove(Y);
            Assert.False(assignment.contains(Y));
            Assert.True(assignment.isConsistent(new List<Constraint<Variable, String>> { C1 }));
        }

        // AIMA4e Figure 6.1: the values follow the domain order
        [Fact]
        public void BacktrackingSearchColorsAustralia()
        {
            var csp = new MapCSP();
            Assignment<Variable, String> result = new FlexibleBacktrackingSolver<Variable, String>().solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
            Assert.Equal(MapCSP.BLUE, result.getValue(MapCSP.WA));
            Assert.Equal(MapCSP.RED, result.getValue(MapCSP.NT));
            Assert.Equal(MapCSP.GREEN, result.getValue(MapCSP.SA));
            Assert.Equal(MapCSP.BLUE, result.getValue(MapCSP.Q));
            Assert.Equal(MapCSP.RED, result.getValue(MapCSP.NSW));
            Assert.Equal(MapCSP.BLUE, result.getValue(MapCSP.V));
            Assert.Equal(MapCSP.RED, result.getValue(MapCSP.T));
        }

        [Fact]
        public void BacktrackingSearchWithHeuristicsAndInference()
        {
            var csp = new MapCSP();
            var solvers = new List<CspSolver<Variable, String>>
            {
                new FlexibleBacktrackingSolver<Variable, String>().setAll(),
                new FlexibleBacktrackingSolver<Variable, String>().set(CspHeuristics.mrv<Variable, String>()),
                new FlexibleBacktrackingSolver<Variable, String>().set(CspHeuristics.lcv<Variable, String>()),
                new FlexibleBacktrackingSolver<Variable, String>().set(new ForwardCheckingStrategy<Variable, String>()),
                new FlexibleBacktrackingSolver<Variable, String>().set(new AC3Strategy<Variable, String>()),
            };
            foreach (var solver in solvers)
            {
                Assignment<Variable, String> result = solver.solve(csp);
                Assert.NotNull(result);
                Assert.True(result.isSolution(csp));
            }
            // the solvers work on copies of the domains
            Assert.Equal(3, csp.getDomain(MapCSP.WA).size());
        }

        [Fact]
        public void BacktrackingSearchPlacesEightQueens()
        {
            var csp = new NQueensCSP(8);
            var counter = new StepCounter<Variable, int>();
            var solver = new FlexibleBacktrackingSolver<Variable, int>()
                .set(CspHeuristics.mrvDeg<Variable, int>())
                .set(new ForwardCheckingStrategy<Variable, int>());
            solver.addCspListener(counter);
            Assignment<Variable, int> result = solver.solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
            Assert.True(counter.getResults().getInt(StepCounter<Variable, int>.ASSIGNMENT_COUNT) >= 8);
        }

        [Fact]
        public void BacktrackingSearchFailsOnThreeQueens()
        {
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().solve(new NQueensCSP(3)));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().setAll().solve(new NQueensCSP(3)));
        }

        [Fact]
        public void AC3ReducesTheDomains()
        {
            var csp = new MapCSP();
            csp.setDomain(MapCSP.WA, new Domain<String>(MapCSP.RED));
            InferenceLog<Variable, String> log = new AC3Strategy<Variable, String>().apply(csp);
            Assert.False(log.isEmpty());
            Assert.False(log.inconsistencyFound());
            Assert.Equal(new Domain<String>(MapCSP.GREEN, MapCSP.BLUE), csp.getDomain(MapCSP.NT));
            Assert.Equal(new Domain<String>(MapCSP.GREEN, MapCSP.BLUE), csp.getDomain(MapCSP.SA));
            Assert.Equal(3, csp.getDomain(MapCSP.Q).size());
            log.undo(csp);
            Assert.Equal(3, csp.getDomain(MapCSP.NT).size());
        }

        [Fact]
        public void AC3FindsAnInconsistency()
        {
            var csp = new CSP<Variable, String>(variables);
            csp.setDomain(X, new Domain<String>("red"));
            csp.setDomain(Y, new Domain<String>("red", "green"));
            csp.setDomain(Z, new Domain<String>("green"));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(X, Y));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(Y, Z));
            Assert.True(new AC3Strategy<Variable, String>().apply(csp).inconsistencyFound());
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().set(new AC3Strategy<Variable, String>()).solve(csp));
        }

        [Fact]
        public void ReviseRemovesTheValuesWithoutSupport()
        {
            var csp = new CSP<Variable, String>(variables);
            csp.setDomain(X, new Domain<String>("red", "green"));
            csp.setDomain(Y, new Domain<String>("red"));
            csp.setDomain(Z, new Domain<String>("red"));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(X, Y));
            var ac3 = new AC3Strategy<Variable, String>();
            Assert.False(ac3.revise(csp, Y, X));
            Assert.True(ac3.revise(csp, X, Y));
            Assert.Equal(new Domain<String>("green"), csp.getDomain(X));
            Assert.Equal(new Domain<String>("red"), csp.getDomain(Y));
            // X and Z share no constraint
            Assert.False(ac3.revise(csp, Z, X));
        }

        [Fact]
        public void MinConflictsCountsTheViolatedConstraints()
        {
            var csp = new MapCSP();
            var current = new Assignment<Variable, String>();
            foreach (Variable var in csp.getVariables())
            {
                current.add(var, MapCSP.RED);
            }
            // SA has 5 neighbors, all red, and T none
            Assert.Equal(5, MinConflictsSolver<Variable, String>.conflicts(csp, MapCSP.SA, MapCSP.RED, current));
            Assert.Equal(0, MinConflictsSolver<Variable, String>.conflicts(csp, MapCSP.SA, MapCSP.GREEN, current));
            Assert.Equal(0, MinConflictsSolver<Variable, String>.conflicts(csp, MapCSP.T, MapCSP.RED, current));
            String value = new MinConflictsSolver<Variable, String>(10, new Random(4)).minConflictsValue(csp, MapCSP.SA,
                current);
            Assert.NotEqual(MapCSP.RED, value);
            // the current assignment is not changed
            Assert.Equal(MapCSP.RED, current.getValue(MapCSP.SA));
        }

        [Fact]
        public void MinConflictsColorsAustralia()
        {
            var csp = new MapCSP();
            Assignment<Variable, String> result = new MinConflictsSolver<Variable, String>(1000, new Random(1)).solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
        }

        [Fact]
        public void MinConflictsPlacesEightQueens()
        {
            var csp = new NQueensCSP(8);
            Assignment<Variable, int> result = new MinConflictsSolver<Variable, int>(10000, new Random(2)).solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
        }

        [Fact]
        public void MinConflictsGivesUp()
        {
            Assert.Null(new MinConflictsSolver<Variable, int>(50, new Random(3)).solve(new NQueensCSP(3)));
        }

        private static CSP<Variable, String> chain(Domain<String> domain)
        {
            Variable wa = new Variable("wa"), nt = new Variable("nt"), q = new Variable("q"),
                nsw = new Variable("nsw"), v = new Variable("v");
            var csp = new CSP<Variable, String>(new List<Variable> { wa, nt, q, nsw, v });
            foreach (Variable var in csp.getVariables())
            {
                csp.setDomain(var, domain);
            }
            csp.addConstraint(new NotEqualConstraint<Variable, String>(wa, nt));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(nt, q));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(q, nsw));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(nsw, v));
            return csp;
        }

        [Fact]
        public void TreeCspSolverColorsAChain()
        {
            CSP<Variable, String> csp = chain(new Domain<String>("red", "green", "blue"));
            Assignment<Variable, String> result = new TreeCspSolver<Variable, String>().solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
            result = new TreeCspSolver<Variable, String>().useRandom(new Random(4)).solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
        }

        [Fact]
        public void TreeCspSolverDetectsAContradiction()
        {
            Assert.Null(new TreeCspSolver<Variable, String>().solve(chain(new Domain<String>("red"))));
        }

        [Fact]
        public void TreeCspSolverRejectsACycle()
        {
            Assert.Throws<ArgumentException>(() => new TreeCspSolver<Variable, String>().solve(new MapCSP()));
        }

        // BACKTRACKING-SEARCH (Figure 5.5) with the plainest choices: the
        // variables in their order, the values in the order of the domain, and
        // no inference
        private class ChronologicalBacktrackingSolver : AbstractBacktrackingSolver<Variable, String>
        {
            protected override Variable selectUnassignedVariable(CSP<Variable, String> csp,
                Assignment<Variable, String> assignment)
            {
                foreach (Variable var in csp.getVariables())
                {
                    if (!assignment.contains(var))
                    {
                        return var;
                    }
                }
                return null;
            }

            protected override IEnumerable<String> orderDomainValues(CSP<Variable, String> csp,
                Assignment<Variable, String> assignment, Variable var)
            {
                return csp.getDomain(var);
            }

            protected override InferenceLog<Variable, String> inference(CSP<Variable, String> csp,
                Assignment<Variable, String> assignment, Variable var)
            {
                return new EmptyInferenceLog<Variable, String>();
            }
        }

        [Fact]
        public void AbstractBacktrackingSolverBacktracksChronologically()
        {
            var csp = new MapCSP();
            AbstractBacktrackingSolver<Variable, String> solver = new ChronologicalBacktrackingSolver();
            var counter = new StepCounter<Variable, String>();
            solver.addCspListener(counter);
            Assignment<Variable, String> solution = solver.solve(csp);
            Assert.True(solution.isSolution(csp));
            // the first solution in the order NT, SA, V, T, NSW, Q, WA and Red,
            // Green, Blue, found after 35 assignments
            Assert.Equal(new[] { MapCSP.RED, MapCSP.GREEN, MapCSP.BLUE, MapCSP.RED, MapCSP.RED, MapCSP.BLUE, MapCSP.BLUE },
                csp.getVariables().Select(v => solution.getValue(v)));
            Assert.Equal(35, counter.getResults().getInt(StepCounter<Variable, String>.ASSIGNMENT_COUNT));

            // Australia cannot be colored with two colors
            var twoColors = new MapCSP();
            foreach (Variable var in twoColors.getVariables())
            {
                twoColors.setDomain(var, new Domain<String>(MapCSP.RED, MapCSP.GREEN));
            }
            Assert.Null(new ChronologicalBacktrackingSolver().solve(twoColors));
        }

        // edge cases

        [Fact]
        public void SolversOnACspWithoutVariables()
        {
            var csp = new CSP<Variable, String>();
            foreach (CspSolver<Variable, String> solver in new List<CspSolver<Variable, String>>
            {
                new FlexibleBacktrackingSolver<Variable, String>(),
                new FlexibleBacktrackingSolver<Variable, String>().setAll(),
                new MinConflictsSolver<Variable, String>(1, new Random(1)),
                new TreeCspSolver<Variable, String>(),
            })
            {
                Assignment<Variable, String> result = solver.solve(csp);
                Assert.NotNull(result);
                Assert.Empty(result.getVariables());
            }
            // with max_steps = 0 the loop of Figure 6.9 never runs: failure
            Assert.Null(new MinConflictsSolver<Variable, String>(0, new Random(1)).solve(csp));
        }

        [Fact]
        public void SolversFailOnAnEmptyDomain()
        {
            var csp = new CSP<Variable, String>(new List<Variable> { X, Y });
            csp.setDomain(X, new Domain<String>(new List<String>()));
            csp.setDomain(Y, colors);
            csp.addConstraint(new NotEqualConstraint<Variable, String>(X, Y));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().solve(csp));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().set(new ForwardCheckingStrategy<Variable, String>())
                .solve(csp));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().setAll().solve(csp));
            Assert.Null(new MinConflictsSolver<Variable, String>(100, new Random(1)).solve(csp));
            Assert.Null(new TreeCspSolver<Variable, String>().solve(csp));
        }

        [Fact]
        public void SolversOnASingleVariable()
        {
            var csp = new CSP<Variable, String>(new List<Variable> { X });
            csp.setDomain(X, colors);
            Assert.Equal("red", new FlexibleBacktrackingSolver<Variable, String>().solve(csp).getValue(X));
            Assert.Equal("red", new TreeCspSolver<Variable, String>().solve(csp).getValue(X));
            // any value is a solution, found at the first step
            Assignment<Variable, String> result = new MinConflictsSolver<Variable, String>(1, new Random(1)).solve(csp);
            Assert.NotNull(result);
            Assert.True(colors.contains(result.getValue(X)));
            // but without steps the solution test never runs, and Figure 6.9
            // returns failure
            Assert.Null(new MinConflictsSolver<Variable, String>(0, new Random(1)).solve(csp));
        }

        [Fact]
        public void TreeCspSolverRejectsADisconnectedGraph()
        {
            var csp = new CSP<Variable, String>(variables);
            foreach (Variable var in variables)
            {
                csp.setDomain(var, colors);
            }
            csp.addConstraint(new NotEqualConstraint<Variable, String>(X, Y));
            Assert.Throws<ArgumentException>(() => new TreeCspSolver<Variable, String>().solve(csp));
        }

        [Fact]
        public void NQueensWithOneAndTwoQueens()
        {
            var one = new NQueensCSP(1);
            Assignment<Variable, int> result = new FlexibleBacktrackingSolver<Variable, int>().solve(one);
            Assert.NotNull(result);
            Assert.True(result.isSolution(one));
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().setAll().solve(new NQueensCSP(2)));
        }

        [Fact]
        public void ForwardCheckingEmptiesTheDomainOfANeighbor()
        {
            var csp = new CSP<Variable, String>(new List<Variable> { X, Y });
            csp.setDomain(X, new Domain<String>("red"));
            csp.setDomain(Y, new Domain<String>("red"));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(X, Y));
            var assignment = new Assignment<Variable, String>();
            assignment.add(X, "red");
            InferenceLog<Variable, String> log = new ForwardCheckingStrategy<Variable, String>().apply(csp, assignment, X);
            Assert.True(log.inconsistencyFound());
            Assert.True(csp.getDomain(Y).isEmpty());
            log.undo(csp);
            Assert.Equal(new Domain<String>("red"), csp.getDomain(Y));
        }

        [Fact]
        public void ForwardCheckingAndMacOnASingleVariable()
        {
            // a single variable has no neighbor to check: the inference prunes
            // nothing, and the unary constraint is left to the consistency test
            var csp = new CSP<Variable, String>(new List<Variable> { X });
            csp.setDomain(X, colors);
            csp.addConstraint(new NaryConstraint<Variable, String>(new List<Variable> { X }, v => v[0] != "red"));
            foreach (InferenceStrategy<Variable, String> inference in new List<InferenceStrategy<Variable, String>>
            {
                new ForwardCheckingStrategy<Variable, String>(), new AC3Strategy<Variable, String>()
            })
            {
                var assignment = new Assignment<Variable, String>();
                assignment.add(X, "blue");
                InferenceLog<Variable, String> log = inference.apply(csp, assignment, X);
                Assert.False(log.inconsistencyFound());
                log.undo(csp);
                Assert.Equal(colors, csp.getDomain(X));
                Assignment<Variable, String> result =
                    new FlexibleBacktrackingSolver<Variable, String>().set(inference).solve(csp);
                Assert.Equal("green", result.getValue(X));
            }
        }
    }
}
