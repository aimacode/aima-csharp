using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.inference.proof;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // Forward and backward chaining, SUBST, the conversion to CNF and
    // subsumption of chapter 9, after aima-java's FOLFCAskTest, FOLBCAskTest,
    // SubstVisitorTest, CNFConverterTest and SubsumptionEliminationTest.
    /**
     * @author Donato Meoli
     */
    public class FirstOrderLogicTest
    {
        private static Predicate query(String predicate, Term term)
        {
            return new Predicate(predicate, new List<Term> { term });
        }

        private static void assertFalse(InferenceResult answer)
        {
            Assert.NotNull(answer);
            Assert.True(answer.isPossiblyFalse());
            Assert.False(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
            Assert.False(answer.isPartialResultDueToTimeout());
        }

        private static void assertTrue(InferenceResult answer, int proofs)
        {
            Assert.NotNull(answer);
            Assert.False(answer.isPossiblyFalse());
            Assert.True(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
            Assert.False(answer.isPartialResultDueToTimeout());
            Assert.Equal(proofs, answer.getProofs().Count);
        }

        // the queries of the kings and of the weapons (crime) knowledge bases
        // of section 9.3 and 9.4, which have definite clauses only
        private static void definiteClauseQueries(Func<InferenceProcedure> infp)
        {
            FOLKnowledgeBase kings = FOLKnowledgeBaseFactory.createKingsKnowledgeBase(infp());
            assertFalse(kings.ask(query("Criminal", new Variable("x"))));
            assertFalse(kings.ask(query("Evil", new Constant("Richard"))));

            InferenceResult answer = kings.ask(query("Evil", new Constant("John")));
            assertTrue(answer, 1);
            Assert.Empty(answer.getProofs()[0].getAnswerBindings());

            answer = kings.ask(query("Evil", new Variable("x")));
            assertTrue(answer, 1);
            Assert.Single(answer.getProofs()[0].getAnswerBindings());
            Assert.Equal(new Constant("John"), answer.getProofs()[0].getAnswerBindings()[new Variable("x")]);

            answer = kings.ask(query("King", new Variable("x")));
            assertTrue(answer, 2);
            List<String> kingsFound = new List<String>();
            foreach (Proof p in answer.getProofs())
            {
                Assert.Single(p.getAnswerBindings());
                kingsFound.Add(p.getAnswerBindings()[new Variable("x")].ToString());
            }
            Assert.Equal(new[] { "John", "Richard" }, kingsFound.OrderBy(k => k, StringComparer.Ordinal));

            // Colonel West is a criminal
            FOLKnowledgeBase weapons = FOLKnowledgeBaseFactory.createWeaponsKnowledgeBase(infp());
            answer = weapons.ask(query("Criminal", new Variable("x")));
            assertTrue(answer, 1);
            Assert.Single(answer.getProofs()[0].getAnswerBindings());
            Assert.Equal(new Constant("West"), answer.getProofs()[0].getAnswerBindings()[new Variable("x")]);
        }

        // FOL-FC-ASK (Figure 9.3)

        [Fact]
        public void FOLFCAskAnswersTheQueriesOfDefiniteClauses()
        {
            definiteClauseQueries(() => new FOLFCAsk());
        }

        // FOL-BC-ASK (Figure 9.6)

        [Fact]
        public void FOLBCAskAnswersTheQueriesOfDefiniteClauses()
        {
            definiteClauseQueries(() => new FOLBCAsk());
        }

        // SUBST (section 9.1)

        private readonly FOLParser crusades = new FOLParser(DomainFactory.crusadesDomain());

        private Sentence subst(Dictionary<Variable, Term> theta, String sentence)
        {
            Sentence before = crusades.parse(sentence);
            Sentence after = new SubstVisitor().subst(theta, before);
            // the sentence itself is not changed
            Assert.Equal(crusades.parse(sentence), before);
            return after;
        }

        [Fact]
        public void SubstVisitorReplacesTheBoundVariables()
        {
            var john = new Dictionary<Variable, Term> { [new Variable("x")] = new Constant("John") };
            Assert.Equal(crusades.parse("King(John)"), subst(john, "King(x)"));
            Assert.Equal(crusades.parse("King(John)"), subst(john, "((( King(x))))"));
            Assert.Equal(crusades.parse("NOT King(John)"), subst(john, "NOT King(x)"));
            // unbound variables stay as they are
            Assert.Equal(crusades.parse("King(y)"), subst(john, "King(y)"));
            Assert.Equal(crusades.parse("King(John, y)"), subst(john, "King(x, y)"));

            var both = new Dictionary<Variable, Term>
            {
                [new Variable("x")] = new Constant("John"),
                [new Variable("y")] = new Constant("Saladin")
            };
            Assert.Equal(crusades.parse("BrotherOf(John) = EnemyOf(Saladin)"), subst(both, "BrotherOf(x) = EnemyOf(y)"));
            Assert.Equal(crusades.parse("King(John, Saladin)"), subst(both, "King(x, y)"));
        }

        [Fact]
        public void SubstVisitorDropsTheQuantifiersOfTheBoundVariables()
        {
            var john = new Dictionary<Variable, Term> { [new Variable("x")] = new Constant("John") };
            Assert.Equal(crusades.parse("King(John)"), subst(john, "FORALL x King(x)"));
            Assert.Equal(crusades.parse("King(John)"), subst(john, "EXISTS x King(x)"));
            var yJohn = new Dictionary<Variable, Term> { [new Variable("y")] = new Constant("John") };
            Assert.Equal(crusades.parse("FORALL x King(x)"), subst(yJohn, "FORALL x King(x)"));
            Assert.Equal(crusades.parse("FORALL x King(x, John)"), subst(yJohn, "FORALL x,y King(x, y)"));
            var both = new Dictionary<Variable, Term>
            {
                [new Variable("x")] = new Constant("John"),
                [new Variable("y")] = new Constant("Saladin")
            };
            Assert.Equal(crusades.parse("(King(John) AND BrotherOf(John) = EnemyOf(Saladin))"),
                subst(both, "EXISTS x (King(x) AND BrotherOf(x) = EnemyOf(y))"));
        }

        // Conversion to CNF (section 9.5.1)

        [Fact]
        public void CNFConverterConvertsTheCrimeRule()
        {
            FOLParser parser = new FOLParser(DomainFactory.weaponsDomain());
            CNF cnf = new CNFConverter(parser).convertToCNF(parser.parse(
                "FORALL x ((((American(x) AND Weapon(y)) AND Sells(x, y, z)) AND Hostile(z)) => Criminal(x))"));
            Assert.Equal("[~American(x), ~Hostile(z), ~Sells(x,y,z), ~Weapon(y), Criminal(x)]", cnf.ToString());
        }

        [Fact]
        public void CNFConverterConvertsTheSentencesOfTheCuriosityExample()
        {
            FOLParser parser = new FOLParser(DomainFactory.lovesAnimalDomain());
            CNFConverter converter = new CNFConverter(parser);
            Func<String, String> cnf = s => converter.convertToCNF(parser.parse(s)).ToString();
            // the existential quantifiers become Skolem functions
            Assert.Equal("[Animal(SF0(x)), Loves(SF1(x),x)],[~Loves(x,SF0(x)), Loves(SF1(x),x)]",
                cnf("FORALL x (FORALL y (Animal(y) => Loves(x, y)) => EXISTS y Loves(y, x))"));
            Assert.Equal("[~Animal(y), ~Kills(x,y), ~Loves(z,x)]",
                cnf("FORALL x (EXISTS y (Animal(y) AND Kills(x, y)) => FORALL z NOT(Loves(z, x)))"));
            Assert.Equal("[~Animal(x), Loves(Jack,x)]", cnf("FORALL x (Animal(x) => Loves(Jack, x))"));
            Assert.Equal("[Kills(Curiosity,Tuna), Kills(Jack,Tuna)]", cnf("(Kills(Jack, Tuna) OR Kills(Curiosity, Tuna))"));
            Assert.Equal("[Cat(Tuna)]", cnf("Cat(Tuna)"));
            Assert.Equal("[~Cat(x), Animal(x)]", cnf("FORALL x (Cat(x) => Animal(x))"));
            Assert.Equal("[~Kills(Curiosity,Tuna)]", cnf("NOT(Kills(Curiosity, Tuna))"));
        }

        // Subsumption (section 9.5.6)

        [Fact]
        public void SubsumptionEliminationRemovesTheMoreSpecificClauses()
        {
            // the restaurant domain of AIMA2e, page 679
            FOLDomain domain = new FOLDomain();
            foreach (String p in new[] { "patrons", "hungry", "type", "fri_sat", "will_wait" })
            {
                domain.addPredicate(p);
            }
            foreach (String c in new[] { "Some", "Full", "French", "Thai", "Burger" })
            {
                domain.addConstant(c);
            }
            FOLParser parser = new FOLParser(domain);
            String c1 = "patrons(v,Some)";
            String c2 = "patrons(v,Full) AND (hungry(v) AND type(v,French))";
            String c3 = "patrons(v,Full) AND (hungry(v) AND (type(v,Thai) AND fri_sat(v)))";
            String c4 = "patrons(v,Full) AND (hungry(v) AND type(v,Burger))";
            String sh = "FORALL v (will_wait(v) <=> (" + c1 + " OR (" + c2 + " OR (" + c3 + " OR (" + c4 + ")))))";
            CNFConverter converter = new CNFConverter(parser);
            CNF cnf = converter.convertToCNF(parser.parse(sh));
            // 9 duplicates
            Assert.Equal(40, cnf.getNumberOfClauses());
            List<Clause> clauses = cnf.getConjunctionOfClauses().Distinct().ToList();
            Assert.Equal(31, clauses.Count);

            List<Clause> subsumed = SubsumptionElimination.findSubsumedClauses(clauses);
            List<Clause> remaining = clauses.Where(c => !subsumed.Contains(c)).ToList();
            Assert.Equal(8, remaining.Count);
            Func<String, Clause> clause = s => converter.convertToCNF(parser.parse(s)).getConjunctionOfClauses()[0];
            foreach (String expected in new[]
            {
                "(NOT(will_wait(v)) OR (patrons(v,Full) OR patrons(v,Some)))",
                "(NOT(will_wait(v)) OR (hungry(v) OR patrons(v,Some)))",
                "(NOT(will_wait(v)) OR (patrons(v,Some) OR (type(v,Burger) OR (type(v,French) OR type(v,Thai)))))",
                "(NOT(will_wait(v)) OR (fri_sat(v) OR (patrons(v,Some) OR (type(v,Burger) OR type(v,French)))))",
                "(NOT(patrons(v,Some)) OR will_wait(v))",
                "(NOT(hungry(v)) OR (NOT(patrons(v,Full)) OR (NOT(type(v,French)) OR will_wait(v))))",
                "(NOT(fri_sat(v)) OR (NOT(hungry(v)) OR (NOT(patrons(v,Full)) OR (NOT(type(v,Thai)) OR will_wait(v)))))",
                "(NOT(hungry(v)) OR (NOT(patrons(v,Full)) OR (NOT(type(v,Burger)) OR will_wait(v))))"
            })
            {
                Assert.Contains(clause(expected), remaining);
            }
        }

        // Edge cases

        [Fact]
        public void ChainingOnAnEmptyKnowledgeBaseAndOnAFact()
        {
            foreach (Func<InferenceProcedure> infp in new Func<InferenceProcedure>[] { () => new FOLFCAsk(), () => new FOLBCAsk() })
            {
                FOLKnowledgeBase empty = new FOLKnowledgeBase(DomainFactory.kingsDomain(), infp());
                assertFalse(empty.ask(query("King", new Constant("John"))));
                assertFalse(empty.ask(query("King", new Variable("x"))));
                // a ground fact is proved with no bindings
                InferenceResult answer = FOLKnowledgeBaseFactory.createKingsKnowledgeBase(infp())
                    .ask(query("King", new Constant("John")));
                assertTrue(answer, 1);
                Assert.Empty(answer.getProofs()[0].getAnswerBindings());
            }
        }

        [Fact]
        public void SubstAndCNFOfTheSimplestSentences()
        {
            // the empty substitution changes nothing
            Assert.Equal(crusades.parse("King(x)"), subst(new Dictionary<Variable, Term>(), "King(x)"));
            FOLParser parser = new FOLParser(DomainFactory.kingsDomain());
            CNFConverter converter = new CNFConverter(parser);
            // an atom is a single unit clause
            Assert.Equal("[King(John)]", converter.convertToCNF(parser.parse("King(John)")).ToString());
            Assert.Equal(1, converter.convertToCNF(parser.parse("NOT(King(John))")).getNumberOfClauses());
        }

        [Fact]
        public void SubsumptionOfNoClausesAndOfASingleClause()
        {
            Assert.Empty(SubsumptionElimination.findSubsumedClauses(new List<Clause>()));
            FOLParser parser = new FOLParser(DomainFactory.kingsDomain());
            List<Clause> one = new CNFConverter(parser).convertToCNF(parser.parse("(King(x) OR Evil(x))")).getConjunctionOfClauses();
            Assert.Empty(SubsumptionElimination.findSubsumedClauses(one));
            // a unit clause subsumes a longer instance of it
            List<Clause> two = new CNFConverter(parser).convertToCNF(parser.parse("King(x)")).getConjunctionOfClauses();
            two.AddRange(new CNFConverter(parser).convertToCNF(parser.parse("(King(John) OR Evil(John))")).getConjunctionOfClauses());
            List<Clause> subsumed = SubsumptionElimination.findSubsumedClauses(two);
            Assert.Single(subsumed);
            Assert.Equal(two[1], subsumed[0]);
        }

        [Fact]
        public void CNFConverterKeepsASentenceAlreadyInCNF()
        {
            // a disjunction of literals, and a conjunction of them, are
            // already clauses: the conversion leaves them as they are
            FOLParser parser = new FOLParser(DomainFactory.lovesAnimalDomain());
            CNFConverter converter = new CNFConverter(parser);
            Assert.Equal("[~Cat(Tuna), Animal(Tuna)]",
                converter.convertToCNF(parser.parse("(NOT(Cat(Tuna)) OR Animal(Tuna))")).ToString());
            CNF cnf = converter.convertToCNF(parser.parse("(Cat(Tuna) AND (Animal(Tuna) OR Loves(Jack, Tuna)))"));
            Assert.Equal(2, cnf.getNumberOfClauses());
            Assert.Equal("[Cat(Tuna)],[Animal(Tuna), Loves(Jack,Tuna)]", cnf.ToString());
        }

        [Fact]
        public void SubsumptionWithSeveralSubsumers()
        {
            // Cat(x) and Animal(x) both subsume Cat(Tuna) OR Animal(Tuna), which
            // is eliminated once; Cat(x) alone subsumes Cat(Jack) OR Kills(Jack, Tuna)
            FOLParser parser = new FOLParser(DomainFactory.lovesAnimalDomain());
            CNFConverter converter = new CNFConverter(parser);
            Func<String, Clause> clause = s => converter.convertToCNF(parser.parse(s)).getConjunctionOfClauses()[0];
            Clause cat = clause("Cat(x)");
            Clause animal = clause("Animal(y)");
            Clause both = clause("(Cat(Tuna) OR Animal(Tuna))");
            Clause catOrKills = clause("(Cat(Jack) OR Kills(Jack, Tuna))");
            List<Clause> subsumed = SubsumptionElimination.findSubsumedClauses(
                new List<Clause> { cat, animal, both, catOrKills });
            Assert.Equal(2, subsumed.Count);
            Assert.Contains(both, subsumed);
            Assert.Contains(catOrKills, subsumed);
            Assert.DoesNotContain(cat, subsumed);
            Assert.DoesNotContain(animal, subsumed);
        }
    }
}
