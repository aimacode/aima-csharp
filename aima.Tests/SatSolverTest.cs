using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using Xunit;

namespace aima.test
{
    // The branching heuristics of DPLL and the CDCL solver, ported from
    // aima-python's tests/test_logic.py.
    /**
     * @author Donato Meoli
     */
    public class SatSolverTest
    {
        private readonly PLParser parser = new PLParser();

        private const string UNIQUE = "A & ~B & C & (A | ~D) & (~E | ~D) & (C | ~D) & (~A | ~F) & (E | ~F) & (~D | ~F)"
                + " & (B | ~C | D) & (A | ~E | F) & (~A | E | D)";

        private IReadOnlySet<Clause> cnf(string sentence)
        {
            return ConvertToConjunctionOfClauses.apply(parser.parse(sentence)).getClauses();
        }

        private static void assertValues(Model model, string expected)
        {
            // expected as "A=true B=false ..."
            foreach (string pair in expected.Split(' '))
            {
                string[] kv = pair.Split('=');
                Assert.Equal((bool?)bool.Parse(kv[1]), model.getValue(new PropositionSymbol(kv[0])));
            }
        }

        // the n + 1 pigeons in n holes, in DIMACS: X(p n + h + 1) says pigeon p is in hole h
        private static string pigeonhole(int holes)
        {
            StringBuilder sb = new StringBuilder("c pigeonhole\np cnf 0 0\n");
            int pigeons = holes + 1;
            for (int p = 0; p < pigeons; p++)
            {
                for (int h = 0; h < holes; h++)
                {
                    sb.Append(p * holes + h + 1).Append(' ');
                }
                sb.Append("0\n");
            }
            for (int h = 0; h < holes; h++)
            {
                for (int p = 0; p < pigeons; p++)
                {
                    for (int q = p + 1; q < pigeons; q++)
                    {
                        sb.Append(-(p * holes + h + 1)).Append(' ').Append(-(q * holes + h + 1)).Append(" 0\n");
                    }
                }
            }
            return sb.ToString();
        }

        public static IEnumerable<object[]> Heuristics()
        {
            return BranchingHeuristics.all().Select(h => new object[] { h });
        }

        // DPLL WITH BRANCHING HEURISTICS

        [Theory]
        [MemberData(nameof(Heuristics))]
        public void DPLLWithEveryBranchingHeuristicIsCorrect(BranchingHeuristic heuristic)
        {
            foreach (DPLL dpll in new DPLL[] { new DPLL(heuristic), new OptimizedDPLL(heuristic) })
            {
                IReadOnlySet<Clause> sat = cnf("(A | B | C) & (~A | ~B) & (~B | ~C) & (A | C)");
                Model model = dpll.solve(sat);
                Assert.NotNull(model);
                Assert.True(model.satisfies(sat));
                Assert.False(dpll.isSatisfiable(parser.parse("P & ~P")));
                Model unique = dpll.solve(cnf(UNIQUE));
                Assert.NotNull(unique);
                assertValues(unique, "A=true B=false C=true D=true E=false F=false");
                Assert.True(dpll.isSatisfiable(parser.parse("(A | (B & C)) <=> ((A | B) & (A | C))")));
                Assert.Null(dpll.solve(DimacsParser.parse(pigeonhole(2))));
            }
        }

        [Fact]
        public void TheDefaultBranchingRuleIsTheFirstSymbolTriedTrue()
        {
            List<PropositionSymbol> symbols = new List<PropositionSymbol>
            {
                new PropositionSymbol("B"), new PropositionSymbol("A")
            };
            List<Clause> clauses = cnf("(A | B) & (~A | ~B)").ToList();
            var choice = BranchingHeuristics.NO_BRANCHING.choose(symbols, clauses);
            Assert.Equal(new PropositionSymbol("B"), choice.getFirst());
            Assert.True(choice.getSecond());
        }

        [Fact]
        public void TheLiteralCountingHeuristicsPickTheMostFrequentSymbol()
        {
            // C occurs in every clause, twice negated
            List<Clause> clauses = cnf("(A | ~C) & (B | ~C) & (C | D)").ToList();
            List<PropositionSymbol> symbols = new List<PropositionSymbol>
            {
                new PropositionSymbol("A"), new PropositionSymbol("B"),
                new PropositionSymbol("C"), new PropositionSymbol("D")
            };
            foreach (BranchingHeuristic h in new[] { BranchingHeuristics.MOMS, BranchingHeuristics.POSIT,
                    BranchingHeuristics.DLCS, BranchingHeuristics.JW, BranchingHeuristics.JW2,
                    BranchingHeuristics.ZM, BranchingHeuristics.MOMSF })
            {
                Assert.Equal(new PropositionSymbol("C"), h.choose(symbols, clauses).getFirst());
            }
            // the two-sided rules try the more frequent sign first
            Assert.False(BranchingHeuristics.POSIT.choose(symbols, clauses).getSecond());
            Assert.False(BranchingHeuristics.DLCS.choose(symbols, clauses).getSecond());
            Assert.False(BranchingHeuristics.JW2.choose(symbols, clauses).getSecond());
            // DLIS counts the positive literal only: all of them occur once
            Assert.Equal(new PropositionSymbol("A"), BranchingHeuristics.DLIS.choose(symbols, clauses).getFirst());
        }

        [Fact]
        public void TheClausesOfMinimumSizeCountAUnitClauseAsOfSize2()
        {
            List<Clause> clauses = cnf("A & (A | B) & (B | C | D)").ToList();
            List<Clause> min = BranchingHeuristics.minClauses(clauses);
            Assert.Single(min);
            Assert.Equal(2, min[0].getNumberLiterals());
        }

        // CDCL

        [Fact]
        public void CDCLSatisfiable()
        {
            CDCL cdcl = new CDCL();
            assertValues(cdcl.solve(cnf(UNIQUE)), "A=true B=false C=true D=true E=false F=false");
            assertValues(cdcl.solve(cnf("A & B & ~C & D")), "A=true B=true C=false D=true");
            assertValues(cdcl.solve(cnf("A <=> B")), "A=true B=true");
            assertValues(cdcl.solve(cnf("A & ~B")), "A=true B=false");
            Model m = cdcl.solve(cnf("(A | (B & C)) <=> ((A | B) & (A | C))"));
            Assert.NotNull(m);
            Assert.Null(cdcl.solve(cnf("P & ~P")));
            Assert.False(cdcl.isSatisfiable(parser.parse("P & ~P")));
            Assert.True(cdcl.isSatisfiable(parser.parse("(A | ~A) & (A | B)")));
        }

        [Fact]
        public void CDCLWithRepeatedLiteralsAndTautologies()
        {
            // test_cdcl_repeated_literals_and_tautologies of aima-python: a
            // repeated literal would take both watches of its clause, and a
            // tautology would watch the two literals of one symbol
            PropositionSymbol a = new PropositionSymbol("A");
            PropositionSymbol b = new PropositionSymbol("B");
            Clause aab = new Clause(new Literal(a), new Literal(a), new Literal(b));
            Assert.Equal(2, aab.getNumberLiterals());
            Assert.True(new Clause(new Literal(a), new Literal(a, false)).isTautology());
            CDCL cdcl = new CDCL();
            Assert.Null(cdcl.solve(new HashSet<Clause> { new Clause(new Literal(a), new Literal(a)),
                new Clause(new Literal(a, false)) }));
            Model model = cdcl.solve(new HashSet<Clause> { new Clause(new Literal(a), new Literal(a, false)) });
            Assert.NotNull(model);
            Assert.Equal(new[] { a }, model.getAssignedSymbols());
            model = cdcl.solve(new HashSet<Clause> { aab, new Clause(new Literal(a, false), new Literal(a, false)),
                new Clause(new Literal(b, false), new Literal(new PropositionSymbol("C")), new Literal(b, false)),
                new Clause(new Literal(a), new Literal(a, false), new Literal(new PropositionSymbol("C"))) });
            Assert.NotNull(model);
            Assert.True(model.satisfies(cnf("(A | B) & ~A & (~B | C)")));
        }

        public static IEnumerable<object[]> Restarts()
        {
            yield return new object[] { RestartStrategies.NO_RESTART };
            yield return new object[] { RestartStrategies.LUBY };
            yield return new object[] { RestartStrategies.GLUCOSE };
            // aggressive variants, which do restart on these small problems
            yield return new object[] { new RestartStrategies.LubyRestart(1) };
            yield return new object[] { new RestartStrategies.GlucoseRestart(1, 10.0) };
        }

        [Theory]
        [MemberData(nameof(Restarts))]
        public void CDCLWithEveryRestartStrategyIsCorrect(RestartStrategy restart)
        {
            CDCL cdcl = new CDCL(restart);
            IReadOnlySet<Clause> sat = cnf("(A | B | C) & (~A | ~B) & (~B | ~C) & (A | C) & (D | ~A) & (~D | B)");
            Model model = cdcl.solve(sat);
            Assert.NotNull(model);
            Assert.True(model.satisfies(sat));
            Assert.Null(cdcl.solve(cnf("P & ~P")));
            // unsatisfiable problems that need conflict analysis
            Assert.Null(cdcl.solve(DimacsParser.parse(pigeonhole(3))));
            Assert.True(cdcl.getConflicts() > 0);
            Assert.Null(cdcl.solve(DimacsParser.parse(pigeonhole(4))));
        }

        [Fact]
        public void AggressiveRestartsDoRestart()
        {
            CDCL cdcl = new CDCL(new RestartStrategies.LubyRestart(1));
            Assert.Null(cdcl.solve(DimacsParser.parse(pigeonhole(4))));
            Assert.True(cdcl.getRestarts() > 0);
            CDCL none = new CDCL();
            Assert.Null(none.solve(DimacsParser.parse(pigeonhole(4))));
            Assert.Equal(0, none.getRestarts());
        }

        [Fact]
        public void CDCLColorsTheMaps()
        {
            CDCL cdcl = new CDCL();
            IReadOnlySet<Clause> australia = MapColoringSAT.australia();
            Model model = cdcl.solve(australia);
            Assert.NotNull(model);
            Assert.True(model.satisfies(australia));
            foreach (string c in new[] { "R", "G", "B" })
            {
                Assert.False(model.isTrue(new PropositionSymbol("SA_" + c)) && model.isTrue(new PropositionSymbol("WA_" + c)));
            }
            IReadOnlySet<Clause> france = MapColoringSAT.france();
            Model fm = new CDCL(RestartStrategies.GLUCOSE).solve(france);
            Assert.NotNull(fm);
            Assert.True(fm.satisfies(france));
            // two colors are not enough for the triangle SA, WA, NT
            Assert.Null(cdcl.solve(MapColoringSAT.create(new[] { "R", "G" },
                    "SA: WA NT Q NSW V; NT: WA Q; NSW: Q V; T: ")));
            Assert.NotNull(new DPLL(BranchingHeuristics.JW2).solve(australia));
        }

        [Fact]
        public void LubySequence()
        {
            int[] expected = { 1, 1, 2, 1, 1, 2, 4, 1, 1, 2, 1, 1, 2, 4, 8 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], RestartStrategies.luby(i + 1));
            }
        }

        [Fact]
        public void GlucoseRestartsWhenTheRecentLBDIsHigh()
        {
            RestartStrategy glucose = new RestartStrategies.GlucoseRestart(2, 0.7);
            Assert.False(glucose.restart(2, 1, new List<int> { 5 }, 10));
            Assert.True(glucose.restart(10, 1, new List<int> { 5, 5 }, 20));
            Assert.False(glucose.restart(10, 1, new List<int> { 2, 2 }, 30));
        }

        [Fact]
        public void TheDimacsParserReadsClauses()
        {
            IReadOnlySet<Clause> clauses = DimacsParser.parse("c a comment\np cnf 3 2\n1 -3 0\n2 3 -1 0\n");
            Assert.Equal(2, clauses.Count);
            Clause first = clauses.First(c => c.getNumberLiterals() == 2);
            Assert.True(first.hasPositiveSymbol(new PropositionSymbol("X1")));
            Assert.True(first.hasNegativeSymbol(new PropositionSymbol("X3")));
        }

        [Fact]
        public void TwoWatchedLiteralsFindUnitClausesAndConflicts()
        {
            // the clause X0 | X1 | X2, with X0 and X1 watched
            TwoWLClauseDatabase db = new TwoWLClauseDatabase(3);
            int a = TwoWLClauseDatabase.literal(0, true);
            int b = TwoWLClauseDatabase.literal(1, true);
            int c = TwoWLClauseDatabase.literal(2, true);
            int ci = db.add(new[] { a, b, c });
            int[] values = { -1, -1, -1 };
            Func<int, int> value = l => values[TwoWLClauseDatabase.variable(l)] == -1 ? -1
                    : (TwoWLClauseDatabase.isPositive(l) ? values[TwoWLClauseDatabase.variable(l)]
                        : 1 - values[TwoWLClauseDatabase.variable(l)]);
            List<int> assigned = new List<int>();
            Action<int, int> assign = (l, reason) =>
            {
                assigned.Add(l);
                values[TwoWLClauseDatabase.variable(l)] = TwoWLClauseDatabase.isPositive(l) ? 1 : 0;
            };
            Assert.Contains(ci, db.getWatching(a));
            Assert.DoesNotContain(ci, db.getWatching(c));
            // X0 false: the clause watches X2 instead
            values[0] = 0;
            Assert.Equal(-1, db.propagate(a, value, assign));
            Assert.DoesNotContain(ci, db.getWatching(a));
            Assert.Contains(ci, db.getWatching(c));
            Assert.Empty(assigned);
            // X2 false too: X1 is forced
            values[2] = 0;
            Assert.Equal(-1, db.propagate(c, value, assign));
            Assert.Equal(new List<int> { b }, assigned);
            // and with X1 false the clause is in conflict
            values[1] = 0;
            Assert.Equal(ci, db.propagate(b, value, assign));
        }

        [Fact]
        public void SolversOnNoClausesTheEmptyClauseAndASingleVariable()
        {
            IReadOnlySet<Clause> none = new HashSet<Clause>();
            IReadOnlySet<Clause> empty = cnf("False");
            // the only model of no clauses is the empty one, and no symbol is
            // left for a branching heuristic to pick
            Model model = new CDCL().solve(none);
            Assert.NotNull(model);
            Assert.Empty(model.getAssignedSymbols());
            Assert.Null(new CDCL().solve(empty));
            assertValues(new CDCL().solve(cnf("~A")), "A=false");
            foreach (BranchingHeuristic h in BranchingHeuristics.all())
            {
                model = new DPLL(h).solve(none);
                Assert.NotNull(model);
                Assert.Empty(model.getAssignedSymbols());
                Assert.Null(new DPLL(h).solve(empty));
                assertValues(new DPLL(h).solve(cnf("~A")), "A=false");
                // a single symbol is the one to branch on
                var choice = h.choose(new List<PropositionSymbol> { new PropositionSymbol("A") }, cnf("A").ToList());
                Assert.Equal(new PropositionSymbol("A"), choice.getFirst());
            }
            // one color is enough for a single region, not for two neighbors
            model = new CDCL().solve(MapColoringSAT.create(new[] { "R" }, "T: "));
            Assert.NotNull(model);
            assertValues(model, "T_R=true");
            Assert.Single(model.getAssignedSymbols());
            Assert.Null(new CDCL().solve(MapColoringSAT.create(new[] { "R" }, "SA: WA")));
            Assert.NotNull(new CDCL().solve(MapColoringSAT.create(new[] { "R", "G" }, "SA: WA")));
        }

        [Fact]
        public void MapColoringWithoutRegions()
        {
            // no regions give no clauses, satisfied by the empty model
            IReadOnlySet<Clause> clauses = MapColoringSAT.create(new[] { "R", "G" }, "");
            Assert.Empty(clauses);
            Model model = new CDCL().solve(clauses);
            Assert.NotNull(model);
            Assert.Empty(model.getAssignedSymbols());
        }
    }
}
