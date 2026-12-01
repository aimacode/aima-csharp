using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // Resolution, demodulation and paramodulation of section 9.5, after
    // aima-python's test_fol_resolution and test_demodulation_and_paramodulation
    // (with the examples of aima-java's DemodulationTest and ParamodulationTest).
    /**
     * @author Donato Meoli
     */
    public class FOLResolutionExtrasTest
    {
        private static FOLParser parserOf(string[] constants, string[] predicates, string[] functions)
        {
            FOLDomain domain = new FOLDomain();
            foreach (string c in constants)
            {
                domain.addConstant(c);
            }
            foreach (string p in predicates)
            {
                domain.addPredicate(p);
            }
            foreach (string f in functions)
            {
                domain.addFunction(f);
            }
            return new FOLParser(domain);
        }

        private static Clause clauseOf(FOLParser parser, params string[] atoms)
        {
            return new Clause(atoms.Select(a => new Literal((AtomicSentence)parser.parse(a))).ToList());
        }

        private static HashSet<string> literalsOf(Clause c)
        {
            return new HashSet<string>(c.getLiterals().Select(l => l.ToString()));
        }

        // DEMODULATION

        [Fact]
        public void DemodulationRewritesOneSubtermAtATime()
        {
            FOLParser parser = parserOf(new[] { "A", "B", "C", "D", "E" }, new[] { "P" }, new[] { "F", "G", "H", "J" });
            Demodulation demodulation = new Demodulation();
            Predicate expression = (Predicate)parser.parse("P(A,F(B,G(A,H(B)),C),D)");
            TermEquality assertion = (TermEquality)parser.parse("B = E");

            AtomicSentence alt = demodulation.apply(assertion, expression);
            Assert.False(expression.Equals(alt));
            Assert.Equal("P(A,F(E,G(A,H(B)),C),D)", alt.ToString());
            alt = demodulation.apply(assertion, alt);
            Assert.Equal("P(A,F(E,G(A,H(E)),C),D)", alt.ToString());

            assertion = (TermEquality)parser.parse("G(x,y) = J(x)");
            Assert.Equal("P(A,F(B,J(A),C),D)", demodulation.apply(assertion, expression).ToString());
        }

        [Fact]
        public void DemodulationSubstitutesTheVariablesOfTheEquationOnly()
        {
            FOLParser parser = parserOf(new[] { "A", "B", "C" }, new[] { "P" }, new[] { "G", "J" });
            Demodulation demodulation = new Demodulation();
            Predicate expression = (Predicate)parser.parse("P(A,G(x,B),C)");
            TermEquality assertion = (TermEquality)parser.parse("G(A,y) = J(y)");
            Assert.Null(demodulation.apply(assertion, expression));
        }

        [Fact]
        public void DemodulateRewritesUntilNoSubtermMatches()
        {
            // the example of section 9.5.5
            FOLParser parser = parserOf(new[] { "Bella", "1926" }, new[] { "Birthdate" },
                    new[] { "Father", "PaternalGrandfather" });
            TermEquality equation = (TermEquality)parser.parse("Father(Father(x)) = PaternalGrandfather(x)");
            Clause clause = clauseOf(parser, "Birthdate(Father(Father(Bella)),1926)");
            Clause rewritten = new Demodulation().demodulate(equation, clause);
            Assert.Equal(new HashSet<string> { "Birthdate(PaternalGrandfather(Bella),1926)" }, literalsOf(rewritten));

            // twice in a row
            clause = clauseOf(parser, "Birthdate(Father(Father(Father(Father(Bella)))),1926)");
            rewritten = new Demodulation().demodulate(equation, clause);
            Assert.Equal(new HashSet<string> { "Birthdate(PaternalGrandfather(PaternalGrandfather(Bella)),1926)" },
                    literalsOf(rewritten));
        }

        // PARAMODULATION

        [Fact]
        public void ParamodulationOfTheBookExample()
        {
            FOLParser parser = parserOf(new[] { "A", "B" }, new[] { "P", "Q", "R" }, new[] { "F" });
            Clause c1 = clauseOf(parser, "P(F(x,B),x)", "Q(x)");
            Clause c2 = clauseOf(parser, "F(A,y) = y", "R(y)");
            List<Clause> paras = new Paramodulation().apply(c1, c2);
            HashSet<string> expected = new HashSet<string> { "P(B,A)", "Q(A)", "R(B)" };
            Assert.Contains(paras, p => literalsOf(p).SetEquals(expected));
        }

        // RESOLUTION

        public static IEnumerable<object[]> Provers()
        {
            yield return new object[] { "TFM" };
            yield return new object[] { "OTTER" };
        }

        private static InferenceProcedure prover(string name)
        {
            return name == "TFM" ? new FOLTFMResolution(10 * 1000) : new FOLOTTERLikeTheoremProver(10 * 1000, false);
        }

        [Theory]
        [MemberData(nameof(Provers))]
        public void ResolutionProvesWestIsACriminal(string name)
        {
            // Figure 9.11, the query with a variable
            FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createWeaponsKnowledgeBase(prover(name));
            InferenceResult answer = kb.ask(new Predicate("Criminal", new List<Term> { new Variable("x") }));
            Assert.True(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
            Assert.Single(answer.getProofs());
            Assert.Equal(new Constant("West"), answer.getProofs()[0].getAnswerBindings()[new Variable("x")]);
        }

        [Theory]
        [MemberData(nameof(Provers))]
        public void ResolutionProvesCuriosityKilledTheCat(string name)
        {
            // Figure 9.12
            FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createLovesAnimalKnowledgeBase(prover(name));
            InferenceResult answer = kb.ask(new Predicate("Kills",
                    new List<Term> { new Constant("Curiosity"), new Constant("Tuna") }));
            Assert.True(answer.isTrue());
            Assert.Single(answer.getProofs());
        }

        [Fact]
        public void ResolutionWithParamodulationNeedsNoEqualityAxioms()
        {
            // B = A and B = C entail A = C: with paramodulation, without the
            // axioms of equality
            FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createABCEqualityKnowledgeBase(
                    new FOLOTTERLikeTheoremProver(10 * 1000, true), false);
            InferenceResult answer = kb.ask(new TermEquality(new Constant("A"), new Constant("C")));
            Assert.True(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());

            kb = FOLKnowledgeBaseFactory.createABCEqualityKnowledgeBase(new FOLTFMResolution(10 * 1000), false);
            answer = kb.ask(new TermEquality(new Constant("A"), new Constant("C")));
            Assert.False(answer.isTrue());
        }

        [Theory]
        [MemberData(nameof(Provers))]
        public void ResolutionOnAFactAndOnAQueryThatDoesNotFollow(string name)
        {
            FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createKingsKnowledgeBase(prover(name));
            // a fact of the KB
            Assert.True(kb.ask(new Predicate("King", new List<Term> { new Constant("John") })).isTrue());
            // Richard is not greedy, and the search ends without a proof
            InferenceResult answer = kb.ask(new Predicate("Evil", new List<Term> { new Constant("Richard") }));
            Assert.False(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
            Assert.Empty(answer.getProofs());
        }

        [Theory]
        [MemberData(nameof(Provers))]
        public void ResolutionOnAnEmptyKnowledgeBase(string name)
        {
            // nothing is entailed by no sentences, and the search ends
            FOLKnowledgeBase kb = new FOLKnowledgeBase(DomainFactory.kingsDomain(), prover(name));
            InferenceResult answer = kb.ask(new Predicate("King", new List<Term> { new Constant("John") }));
            Assert.False(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
            Assert.Empty(answer.getProofs());
        }

        [Fact]
        public void ResolutionOnAContradictoryKnowledgeBase()
        {
            // King(John) and NOT King(John) resolve to the empty clause, so
            // the KB entails any sentence, even one about Richard (the set of
            // support of the OTTER-like prover, complete only when the KB is
            // satisfiable, is not tried here)
            FOLParser parser = new FOLParser(DomainFactory.kingsDomain());
            FOLKnowledgeBase kb = new FOLKnowledgeBase(DomainFactory.kingsDomain(), prover("TFM"));
            kb.tell(parser.parse("King(John)"));
            kb.tell(parser.parse("NOT(King(John))"));
            InferenceResult answer = kb.ask(new Predicate("Evil", new List<Term> { new Constant("Richard") }));
            Assert.True(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
        }

        [Theory]
        [MemberData(nameof(Provers))]
        public void ResolutionOnAQueryContradictingTheKnowledgeBase(string name)
        {
            // NOT King(John) contradicts the fact King(John): it is not entailed
            FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createKingsKnowledgeBase(prover(name));
            FOLParser parser = new FOLParser(DomainFactory.kingsDomain());
            InferenceResult answer = kb.ask(parser.parse("NOT(King(John))"));
            Assert.False(answer.isTrue());
            Assert.False(answer.isUnknownDueToTimeout());
        }

        [Fact]
        public void ParamodulationFromANegatedEquality()
        {
            // only a positive equality can be used to rewrite: NOT(F(A,y) = y)
            // gives no paramodulant
            FOLParser parser = parserOf(new[] { "A", "B" }, new[] { "P", "Q", "R" }, new[] { "F" });
            Clause c1 = clauseOf(parser, "P(F(x,B),x)", "Q(x)");
            Clause c2 = new Clause(new List<Literal>
            {
                new Literal((AtomicSentence)parser.parse("F(A,y) = y"), true),
                new Literal((AtomicSentence)parser.parse("R(y)"))
            });
            Assert.Empty(new Paramodulation().apply(c1, c2));
        }
    }
}
