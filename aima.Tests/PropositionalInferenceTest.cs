using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent.impl;
using aima.core.environment.vacuum;
using aima.core.logic.propositional.agent;
using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class PropositionalInferenceTest
    {
        private readonly PLParser parser = new PLParser();

        private static KnowledgeBase kbOf(params string[] sentences)
        {
            KnowledgeBase kb = new KnowledgeBase();
            foreach (string s in sentences)
            {
                kb.tell(s);
            }
            return kb;
        }

        // the knowledge base of the bug report of Chad Carff in aima-java
        private static KnowledgeBase chadCarffKB()
        {
            return kbOf("B12 <=> P11 | P13 | P22 | P02", "B21 <=> P20 | P22 | P31 | P11",
                    "B01 <=> P00 | P02 | P11", "B10 <=> P11 | P20 | P00",
                    "~B21", "~B12", "B10", "B01");
        }

        // the wumpus world knowledge base of section 7.4.3
        private static KnowledgeBase wumpusKB()
        {
            return kbOf("~P11", "B11 <=> P12 | P21", "B21 <=> P11 | P22 | P31", "~B11", "B21");
        }

        private Clause clauseOf(string s)
        {
            return ConvertToConjunctionOfClauses.apply(parser.parse(s)).getClauses().First();
        }

        // TT-ENTAILS (Figure 7.10)

        [Theory]
        [InlineData("A & B", "A", true)]
        [InlineData("A | B", "A", false)]
        [InlineData("(A => B) & A", "B", true)]
        [InlineData("(A => B) & B", "A", false)]
        [InlineData("A", "~A", false)]
        [InlineData("(A => B) & B", "X", false)]
        [InlineData("~A", "A", false)]
        [InlineData("A", "B", false)]
        [InlineData("A", "~B", false)]
        public void TTEntailsSimpleSentences(string kb, string query, bool expected)
        {
            Assert.Equal(expected, kbOf(kb).askWithTTEntails(query));
        }

        [Fact]
        public void TTEntailsTheWumpusWorldExample()
        {
            KnowledgeBase kb = wumpusKB();
            Assert.True(kb.askWithTTEntails("~P12"));
            Assert.False(kb.askWithTTEntails("P22"));
            Assert.True(chadCarffKB().askWithTTEntails("P00"));
            Assert.False(chadCarffKB().askWithTTEntails("~P00"));
            Assert.False(new KnowledgeBase().askWithTTEntails("((A | (~ A)) & (A | B))"));
            Assert.True(new KnowledgeBase().askWithTTEntails("A | ~A"));
        }

        [Fact]
        public void ModelOfTheWumpusWorldExampleSatisfiesItsKB()
        {
            Model model = new Model();
            model = model.union(new PropositionSymbol("B11"), false).union(new PropositionSymbol("B21"), true)
                    .union(new PropositionSymbol("P11"), false).union(new PropositionSymbol("P12"), false)
                    .union(new PropositionSymbol("P21"), false).union(new PropositionSymbol("P22"), false)
                    .union(new PropositionSymbol("P31"), true);
            Assert.True(model.isTrue(wumpusKB().asSentence()));
        }

        // PL-RESOLUTION (Figure 7.13)

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void PLResolveResolvesComplementaryLiterals(bool discardTautologies)
        {
            PLResolution resolution = new PLResolution(discardTautologies);
            ISet<Clause> resolvents = resolution.plResolve(clauseOf("A | B"), clauseOf("~B | C"));
            Assert.Single(resolvents);
            Assert.Equal(clauseOf("A | C"), resolvents.First());

            Assert.Empty(resolution.plResolve(clauseOf("A | B"), clauseOf("C | D")));

            resolvents = resolution.plResolve(clauseOf("A"), clauseOf("~A"));
            Assert.Single(resolvents);
            Assert.True(resolvents.First().isEmpty());

            // two pairs of complementary literals give two tautologies
            resolvents = resolution.plResolve(clauseOf("~P21 | B11"), clauseOf("~B11 | P21 | P12"));
            Assert.Equal(discardTautologies ? 0 : 2, resolvents.Count);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void PLResolutionDecidesEntailment(bool discardTautologies)
        {
            PLResolution resolution = new PLResolution(discardTautologies);
            Assert.False(resolution.isEntailed(kbOf("(B11 => ~P11) & B11"), parser.parse("P11")));
            Assert.True(resolution.isEntailed(kbOf("A & B"), parser.parse("B")));
            Assert.True(resolution.isEntailed(kbOf("(B11 => ~P11) & B11"), parser.parse("~P11")));
            Assert.False(resolution.isEntailed(kbOf("A | B"), parser.parse("B")));
            Assert.False(resolution.isEntailed(kbOf("(B11 => ~P11) & B11"), parser.parse("~B11")));
            Assert.True(resolution.isEntailed(kbOf("(B11 <=> P12 | P21) & ~B11"), parser.parse("~P21")));
            // false as KB says nothing about B
            Assert.False(resolution.isEntailed(kbOf("(B11 <=> P12 | P21) & ~B11"), parser.parse("B")));
        }

        [Fact]
        public void PLResolutionSolvesTheChadCarffBugReport()
        {
            Assert.True(new PLResolution().isEntailed(chadCarffKB(), parser.parse("P00")));
        }

        // PL-FC-ENTAILS? (Figure 7.15)

        [Fact]
        public void PLFCEntailsTheExampleOfFigure7_16()
        {
            KnowledgeBase kb = kbOf("P => Q", "L & M => P", "B & L => M", "A & P => L", "A & B => L", "A", "B");
            Assert.True(new PLFCEntails().isEntailed(kb, new PropositionSymbol("Q")));
            Assert.False(new PLFCEntails().isEntailed(kbOf("P => Q", "A"), new PropositionSymbol("Q")));
        }

        [Fact]
        public void PLFCEntailsRejectsNonDefiniteClauses()
        {
            KnowledgeBase kb = kbOf("P => Q", "L & M => P", "B & L => M", "~A & P => L", "A & B => L", "A", "B");
            Assert.Throws<ArgumentException>(() => new PLFCEntails().isEntailed(kb, new PropositionSymbol("Q")));
        }

        // DPLL-SATISFIABLE? (Figure 7.17)

        private static DPLL newDPLL(bool optimized)
        {
            return optimized ? new OptimizedDPLL() : new DPLL();
        }

        private bool dpllOn(DPLL dpll, string sentence, Model model)
        {
            Sentence s = parser.parse(sentence);
            return dpll.dpll(ConvertToConjunctionOfClauses.apply(s).getClauses(),
                    new List<PropositionSymbol>(SymbolCollector.getSymbolsFrom(s)), model);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DPLLChecksSatisfiability(bool optimized)
        {
            DPLL dpll = newDPLL(optimized);
            PropositionSymbol a = new PropositionSymbol("A");
            PropositionSymbol b = new PropositionSymbol("B");
            PropositionSymbol c = new PropositionSymbol("C");
            Assert.True(dpllOn(dpll, "A & B & (A | B)", new Model().union(a, true).union(b, true)));
            Assert.False(dpllOn(dpll, "(A | B) & (A => B)", new Model().union(a, true).union(b, false)));
            // aima-java issue 66
            Assert.True(dpllOn(dpll, "((A | B) | C)", new Model().union(a, false).union(b, false).union(c, true)));
            Assert.False(dpll.isSatisfiable(parser.parse("A & ~A")));
            Assert.True(dpll.isSatisfiable(parser.parse("(A | ~A) & (A | B)")));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DPLLDecidesEntailment(bool optimized)
        {
            DPLL dpll = newDPLL(optimized);
            Assert.True(dpll.isEntailed(chadCarffKB(), parser.parse("P00")));
            Assert.False(dpll.isEntailed(chadCarffKB(), parser.parse("~P00")));
            Assert.False(dpll.isEntailed(kbOf("A"), parser.parse("B")));
            Assert.False(dpll.isEntailed(kbOf("A"), parser.parse("~B")));
            Assert.True(dpll.isEntailed(wumpusKB(), parser.parse("~P12")));
            Assert.False(dpll.isEntailed(wumpusKB(), parser.parse("P22")));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DPLLSolvesWithAModel(bool optimized)
        {
            IReadOnlySet<Clause> clauses = ConvertToConjunctionOfClauses
                    .apply(parser.parse("(A | B) & (~A | C) & (~B | ~C) & (A | ~C)")).getClauses();
            Model model = newDPLL(optimized).solve(clauses);
            Assert.NotNull(model);
            Assert.True(model.satisfies(clauses));
            Assert.Null(newDPLL(optimized).solve(ConvertToConjunctionOfClauses.apply(parser.parse("A & ~A")).getClauses()));
        }

        // WALKSAT (Figure 7.18)

        [Fact]
        public void WalkSATFindsAModelOfASatisfiableSentence()
        {
            IReadOnlySet<Clause> clauses = ConvertToConjunctionOfClauses
                    .apply(parser.parse("(A | B) & (~A | C) & (~B | ~C) & (A | ~C)")).getClauses();
            Model model = new WalkSAT(new Random(1)).walkSAT(clauses, 0.5, 10000);
            Assert.NotNull(model);
            Assert.True(model.satisfies(clauses));
        }

        [Fact]
        public void WalkSATFailsOnAnUnsatisfiableSentence()
        {
            IReadOnlySet<Clause> clauses = ConvertToConjunctionOfClauses
                    .apply(parser.parse("(A | B) & (A | ~B) & (~A | B) & (~A | ~B)")).getClauses();
            Assert.Null(new WalkSAT(new Random(1)).walkSAT(clauses, 0.5, 100));
            Assert.Throws<ArgumentException>(() => new WalkSAT(new Random(1)).walkSAT(clauses, 1.5, 100));
        }

        // SATPLAN (Figure 7.22)

        private class Describe : SATPlan.Describe
        {
            private readonly Func<int, Sentence> assertionsFunction;

            public Describe(Func<int, Sentence> assertionsFunction)
            {
                this.assertionsFunction = assertionsFunction;
            }

            public Sentence assertions(int t)
            {
                return assertionsFunction(t);
            }
        }

        // the actions are the true symbols Move<from><to>_<t>, in the order of t
        private class MoveExtractor : SATPlan.SolutionExtractor
        {
            public List<aima.core.agent.Action> extractSolution(Model model)
            {
                return model.getAssignedSymbols()
                        .Where(s => s.getSymbol().StartsWith("Move") && model.isTrue(s))
                        .OrderBy(s => int.Parse(s.getSymbol().Split('_')[1]))
                        .Select(s => (aima.core.agent.Action)new DynamicAction(s.getSymbol().Split('_')[0]))
                        .ToList();
            }
        }

        [Fact]
        public void SATPlanFindsTheShortestPlan()
        {
            // a robot moves along the line A - B - C, from A to C
            string[] moves = { "MoveAB", "MoveBA", "MoveBC", "MoveCB" };
            Describe init = new Describe(t => parser.parse("At_A_0 & ~At_B_0 & ~At_C_0"));
            Describe transition = new Describe(t =>
            {
                List<Sentence> axioms = new List<Sentence>();
                for (int i = 0; i < t; i++)
                {
                    int j = i + 1;
                    // the successor-state axioms
                    axioms.Add(parser.parse($"At_A_{j} <=> MoveBA_{i} | At_A_{i} & ~MoveAB_{i}"));
                    axioms.Add(parser.parse($"At_B_{j} <=> MoveAB_{i} | MoveCB_{i} | At_B_{i} & ~MoveBA_{i} & ~MoveBC_{i}"));
                    axioms.Add(parser.parse($"At_C_{j} <=> MoveBC_{i} | At_C_{i} & ~MoveCB_{i}"));
                    // the preconditions
                    axioms.Add(parser.parse($"(MoveAB_{i} => At_A_{i}) & (MoveBA_{i} => At_B_{i})"));
                    axioms.Add(parser.parse($"(MoveBC_{i} => At_B_{i}) & (MoveCB_{i} => At_C_{i})"));
                    // one action at a time
                    for (int k = 0; k < moves.Length; k++)
                    {
                        for (int l = k + 1; l < moves.Length; l++)
                        {
                            axioms.Add(parser.parse($"~({moves[k]}_{i} & {moves[l]}_{i})"));
                        }
                    }
                }
                return Sentence.newConjunction(axioms);
            });
            Describe goal = new Describe(t => parser.parse($"At_C_{t}"));

            SATPlan satPlan = new SATPlan(new DPLL(), new MoveExtractor());
            List<aima.core.agent.Action> plan = satPlan.satPlan(init, transition, goal, 3);
            Assert.NotNull(plan);
            Assert.Equal(new[] { "MoveAB", "MoveBC" }, plan.Select(a => ((DynamicAction)a).getName()));
            Assert.Null(satPlan.satPlan(init, transition, goal, 1));
        }

        // KB-AGENT (Figure 7.1): a vacuum agent that tells its knowledge base what
        // it perceives and what it does, and asks it whether its location is dirty
        private class VacuumKBAgent : KBAgent
        {
            private int queryTime;

            public VacuumKBAgent() : base(new KnowledgeBase())
            {

            }

            public KnowledgeBase getKB()
            {
                return KB;
            }

            public override Sentence makePerceptSentence(aima.core.agent.Percept percept, int t)
            {
                var vp = (VacuumPercept)percept;
                string at = (vp.getCurrLocation() == VacuumEnvironment.LOCATION_A ? "" : "~") + "AtA" + t;
                string dirty = (vp.getCurrState() == VacuumEnvironment.LocationState.Dirty ? "" : "~") + "Dirty" + t;
                return new PLParser().parse(at + " & " + dirty);
            }

            public override Sentence makeActionQuery(int t)
            {
                queryTime = t;
                return new PropositionSymbol("Dirty" + t);
            }

            public override Sentence makeActionSentence(aima.core.agent.Action action, int t)
            {
                return new PropositionSymbol(((DynamicAction)action).getName() + t);
            }

            public override aima.core.agent.Action ask(KnowledgeBase KB, Sentence actionQuery)
            {
                if (new TTEntails().isEntailed(KB, actionQuery))
                {
                    return VacuumEnvironment.ACTION_SUCK;
                }
                return KB.askWithTTEntails("AtA" + queryTime) ? VacuumEnvironment.ACTION_MOVE_RIGHT
                    : VacuumEnvironment.ACTION_MOVE_LEFT;
            }
        }

        [Fact]
        public void KBAgentTellsPerceptsAndActionsAndAsksForTheAction()
        {
            var agent = new VacuumKBAgent();
            var env = new VacuumEnvironment(VacuumEnvironment.LocationState.Dirty, VacuumEnvironment.LocationState.Dirty);
            env.addAgent(agent, VacuumEnvironment.LOCATION_A);
            env.step(4);
            // Suck, Right, Suck, Left
            Assert.Equal(18.0, env.getPerformanceMeasure(agent));
            Assert.Equal(VacuumEnvironment.LocationState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_A));
            Assert.Equal(VacuumEnvironment.LocationState.Clean, env.getLocationState(VacuumEnvironment.LOCATION_B));
            // a percept sentence and an action sentence for each time step
            KnowledgeBase kb = agent.getKB();
            Assert.Equal(8, kb.size());
            Assert.True(kb.askWithTTEntails("Suck0 & Right1 & Suck2 & Left3"));
            Assert.True(kb.askWithTTEntails("~Dirty1 & AtA1 & ~AtA3"));
            Assert.False(kb.askWithTTEntails("Dirty1"));
        }

        // Edge cases

        [Fact]
        public void EntailmentEdgeCasesAgreeAcrossTheProcedures()
        {
            EntailmentChecker[] checkers = { new TTEntails(), new PLResolution(), new PLResolution(false), new DPLL() };
            foreach (EntailmentChecker checker in checkers)
            {
                // the empty KB entails the valid sentences only
                Assert.True(checker.isEntailed(new KnowledgeBase(), parser.parse("A | ~A")));
                Assert.False(checker.isEntailed(new KnowledgeBase(), parser.parse("A")));
                // an unsatisfiable KB entails anything, also when it is False itself
                Assert.True(checker.isEntailed(kbOf("A", "~A"), parser.parse("B")));
                Assert.True(checker.isEntailed(kbOf("False"), parser.parse("B")));
                Assert.True(checker.isEntailed(kbOf("False"), parser.parse("True")));
                Assert.False(checker.isEntailed(kbOf("True"), parser.parse("False")));
                // a KB entails its own sentences
                Assert.True(checker.isEntailed(kbOf("A => B"), parser.parse("A => B")));
            }
        }

        [Fact]
        public void PLFCEntailsEdgeCases()
        {
            // a fact entails itself, the empty KB nothing
            Assert.True(new PLFCEntails().isEntailed(kbOf("A"), new PropositionSymbol("A")));
            Assert.False(new PLFCEntails().isEntailed(new KnowledgeBase(), new PropositionSymbol("A")));
            // a rule whose premise is unknown
            Assert.False(new PLFCEntails().isEntailed(kbOf("A => B"), new PropositionSymbol("B")));
            // a cycle of rules terminates
            Assert.False(new PLFCEntails().isEntailed(kbOf("A => B", "B => A"), new PropositionSymbol("A")));
            Assert.True(new PLFCEntails().isEntailed(kbOf("A => B", "B => A", "B"), new PropositionSymbol("A")));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DPLLEdgeCases(bool optimized)
        {
            // no clauses: satisfiable; the empty clause: unsatisfiable
            Model none = newDPLL(optimized).solve(new HashSet<Clause>());
            Assert.NotNull(none);
            Assert.Empty(none.getAssignedSymbols());
            Assert.Null(newDPLL(optimized).solve(ConvertToConjunctionOfClauses.apply(parser.parse("False")).getClauses()));
            Assert.True(newDPLL(optimized).isSatisfiable(parser.parse("True")));
            Assert.False(newDPLL(optimized).isSatisfiable(parser.parse("False")));
            // a single variable
            Model model = newDPLL(optimized).solve(ConvertToConjunctionOfClauses.apply(parser.parse("~A")).getClauses());
            Assert.Equal((bool?)false, model.getValue(new PropositionSymbol("A")));
        }

        [Fact]
        public void WalkSATEdgeCases()
        {
            // no clauses are satisfied by any model at the first check
            Model empty = new WalkSAT(new Random(1)).walkSAT(new HashSet<Clause>(), 0.5, 1);
            Assert.NotNull(empty);
            Assert.Empty(empty.getAssignedSymbols());
            // with no flips allowed it fails, even on a satisfiable sentence
            Assert.Null(new WalkSAT(new Random(1)).walkSAT(
                ConvertToConjunctionOfClauses.apply(parser.parse("A")).getClauses(), 0.5, 0));
            // probabilities 0 and 1 are legal
            IReadOnlySet<Clause> single = ConvertToConjunctionOfClauses.apply(parser.parse("A")).getClauses();
            // and both reach the only model of A
            foreach (double p in new[] { 0.0, 1.0 })
            {
                for (int seed = 0; seed < 5; seed++)
                {
                    Model model = new WalkSAT(new Random(seed)).walkSAT(single, p, 10);
                    Assert.NotNull(model);
                    Assert.Equal((bool?)true, model.getValue(new PropositionSymbol("A")));
                }
            }
        }

        [Theory]
        [InlineData("False", false)]
        [InlineData("True", true)]
        [InlineData("A & False", false)]
        [InlineData("A | False", true)]
        [InlineData("A | True", true)]
        [InlineData("~False", true)]
        public void TheConstantsTrueAndFalseInsideASentence(string sentence, bool satisfiable)
        {
            IReadOnlySet<Clause> clauses = ConvertToConjunctionOfClauses.apply(parser.parse(sentence)).getClauses();
            // False drops out of a clause and True makes it a tautology, so the
            // CNF has the empty clause exactly when the sentence is unsatisfiable
            Assert.Equal(!satisfiable, clauses.Any(c => c.isFalse()));
            foreach (bool optimized in new[] { false, true })
            {
                Assert.Equal(satisfiable, newDPLL(optimized).solve(clauses) != null);
            }
            Assert.Equal(satisfiable, new CDCL().solve(clauses) != null);
            foreach (double p in new[] { 0.0, 0.5, 1.0 })
            {
                Assert.Equal(satisfiable, new WalkSAT(new Random(1)).walkSAT(clauses, p, 100) != null);
            }
            // a sentence is unsatisfiable when it entails False
            Assert.Equal(!satisfiable, new PLResolution().isEntailed(kbOf(sentence), PropositionSymbol.FALSE));
        }

        [Fact]
        public void SATPlanReturnsTheEmptyPlanWhenTheGoalHoldsInitially()
        {
            Describe init = new Describe(t => parser.parse("At_A_0"));
            Describe transition = new Describe(t => PropositionSymbol.TRUE);
            Describe goal = new Describe(t => parser.parse($"At_A_{t}"));
            List<aima.core.agent.Action> plan = new SATPlan(new DPLL(), new MoveExtractor()).satPlan(init, transition, goal, 0);
            Assert.NotNull(plan);
            Assert.Empty(plan);
            // a goal contradicting the initial state with no time to change it
            Assert.Null(new SATPlan(new DPLL(), new MoveExtractor()).satPlan(init, transition,
                new Describe(t => parser.parse($"~At_A_{t}")), 0));
        }

        // a KB-AGENT whose action query is never entailed: ASK finds no action,
        // and the agent does nothing
        private class IdleKBAgent : KBAgent
        {
            public IdleKBAgent() : base(new KnowledgeBase())
            {

            }

            public KnowledgeBase getKB()
            {
                return KB;
            }

            public override Sentence makePerceptSentence(aima.core.agent.Percept percept, int t)
            {
                return new PropositionSymbol("Percept" + t);
            }

            public override Sentence makeActionQuery(int t)
            {
                return new PropositionSymbol("Go" + t);
            }

            public override Sentence makeActionSentence(aima.core.agent.Action action, int t)
            {
                return new PropositionSymbol((action.isNoOp() ? "NoOp" : "Go") + t);
            }

            public override aima.core.agent.Action ask(KnowledgeBase KB, Sentence actionQuery)
            {
                return KB.askWithTTEntails(actionQuery.ToString()) ? new DynamicAction("Go") : NoOpAction.NO_OP;
            }
        }

        [Fact]
        public void KBAgentWithoutAnEntailedAction()
        {
            var agent = new IdleKBAgent();
            var percept = new VacuumPercept(VacuumEnvironment.LOCATION_A, VacuumEnvironment.LocationState.Clean);
            Assert.True(agent.execute(percept).isNoOp());
            Assert.True(agent.execute(percept).isNoOp());
            // the percepts and the NoOps are told all the same, one per step
            KnowledgeBase kb = agent.getKB();
            Assert.Equal(4, kb.size());
            Assert.True(kb.askWithTTEntails("Percept0 & NoOp0 & Percept1 & NoOp1"));
            Assert.False(kb.askWithTTEntails("Go0"));
        }
    }
}
