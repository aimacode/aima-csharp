using System.Collections.Generic;
using System.Linq;
using aima.core.logic.common;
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
    public class PropositionalLogicTest
    {
        private readonly PLParser parser = new PLParser();

        private void assertParsesTo(string expected, string input)
        {
            // the expected pretty print parses and prints the same
            Assert.Equal(expected, parser.parse(expected).ToString());
            Assert.Equal(expected, parser.parse(input).ToString());
        }

        [Fact]
        public void AtomicSentencesParse()
        {
            Assert.True(parser.parse("true").isPropositionSymbol());
            assertParsesTo("True", "true");
            assertParsesTo("True", "((true))");
            assertParsesTo("False", "faLse");
            assertParsesTo("AIMA", "AIMA");
        }

        [Fact]
        public void NegationsParse()
        {
            Sentence sentence = parser.parse("~~AIMA");
            Assert.True(sentence.isNotSentence());
            Assert.True(sentence.getSimplerSentence(0).isNotSentence());
            Assert.True(sentence.getSimplerSentence(0).getSimplerSentence(0).isPropositionSymbol());
            assertParsesTo("~~AIMA", "~~AIMA");
            assertParsesTo("~AIMA", "~ AIMA");
        }

        [Fact]
        public void ComplexSentencesParse()
        {
            Assert.True(parser.parse("PETER  &  NORVIG").isAndSentence());
            assertParsesTo("PETER & NORVIG", "PETER  &  NORVIG");
            assertParsesTo("(NORVIG | AIMA | LISP) & True", "(NORVIG | AIMA | LISP) & TRUE");
            assertParsesTo("(NORVIG | AIMA | LISP) & (LISP => COOL)", "((NORVIG | AIMA | LISP) & (((LISP => COOL))))");
            assertParsesTo("~(P & Q) & ~(R & S)", "((~ (P & Q ))  & ((~ (R & S))))");
            assertParsesTo("P & Q | S & T", "((P & Q) | (S & T))");
            assertParsesTo("~(P & Q => S & T)", "(~ ((P & Q) => (S & T)))");
            assertParsesTo("~(P <=> S & T)", "(~ (P <=> (S & T)))");
            assertParsesTo("P <=> S & T", "(P <=> (S & T))");
            assertParsesTo("P & Q => R", "((P & Q) => R)");
            Assert.True(parser.parse("(P <=> (S & T))").isBiconditionalSentence());
            Assert.True(parser.parse("(P => Q)").isImplicationSentence());
        }

        [Fact]
        public void SquareBracketsParseAsParentheses()
        {
            assertParsesTo("(NORVIG | AIMA | LISP) & True", "[NORVIG | AIMA | LISP] & TRUE");
            assertParsesTo("(A | B | C) & D & (C | D & (F | G | H & (I | J)))",
                    "[A | B | C] & D & [C | D & (F | G | H & [I | J])]");
            assertParsesTo("filter1 & filter2 & filter3 & filter4", "((filter1 & filter2) & (filter3 & filter4))");
        }

        [Fact]
        public void MalformedSentencesRaiseParserExceptions()
        {
            ParserException pex = Assert.Throws<ParserException>(() => parser.parse(""));
            Assert.Empty(pex.getProblematicTokens());

            pex = Assert.Throws<ParserException>(() => parser.parse("A A1.2"));
            Assert.Empty(pex.getProblematicTokens());
            LexerException lex = Assert.IsType<LexerException>(pex.InnerException);
            Assert.Equal(4, lex.getCurrentPositionInInputExceptionThrown());

            pex = Assert.Throws<ParserException>(() => parser.parse("A & & B"));
            Assert.Single(pex.getProblematicTokens());
            Assert.Equal((int)LogicTokenTypes.CONNECTOR, pex.getProblematicTokens()[0].getType());
            Assert.Equal(4, pex.getProblematicTokens()[0].getStartCharPositionInInput());

            pex = Assert.Throws<ParserException>(() => parser.parse("A & (B & C &)"));
            Assert.Single(pex.getProblematicTokens());
            Assert.Equal(11, pex.getProblematicTokens()[0].getStartCharPositionInInput());
        }

        [Theory]
        [InlineData("A", "A")]
        [InlineData("A & B", "A & B")]
        [InlineData("~A | B", "A => B")]
        [InlineData("(~A | B) & (~B | A)", "A <=> B")]
        [InlineData("~A", "~~~A")]
        [InlineData("A", "~~~~A")]
        [InlineData("~A | ~B", "~(A & B)")]
        [InlineData("~A & ~B", "~(A | B)")]
        [InlineData("(A | C) & (B | C)", "A & B | C")]
        [InlineData("(A | B) & (A | C)", "A | B & C")]
        [InlineData("(~B11 | P12 | P21) & (~P12 | B11) & (~P21 | B11)", "B11 <=> P12 | P21")]
        [InlineData("(A | B | C | D) & (A | B | C | E)", "A | (B | (C | (D & E)))")]
        [InlineData("(~P | ~Q | R) & (P | Q | R)", "(((~P | ~Q) => ~(P | Q)) => R)")]
        [InlineData("(P | ~P) & (Q | ~P) & (P | ~Q) & (Q | ~Q) & ~R", "~(((~P | ~Q) => ~(P | Q)) => R)")]
        [InlineData("A & B & C & D & (E | F) & (E | G) & H & I & J & K", "A & B & C & D & (E | (F & G)) & H & I & J & K")]
        public void CnfConversion(string expected, string sentence)
        {
            Assert.Equal(expected, ConvertToCNF.apply(parser.parse(sentence)).ToString());
        }

        [Fact]
        public void ConjunctionOfClausesIsASetOfSetsOfLiterals()
        {
            ConjunctionOfClauses cnf = ConvertToConjunctionOfClauses.apply(parser.parse("(B | A) & (A | B) & ~C"));
            Assert.Equal(2, cnf.getNumberOfClauses());
            Clause ab = new Clause(new Literal(new PropositionSymbol("A")), new Literal(new PropositionSymbol("B")));
            Assert.True(cnf.getClauses().Contains(ab));
            Assert.True(cnf.getClauses().Contains(new Clause(new Literal(new PropositionSymbol("C"), false))));
            Assert.Equal(cnf, ConvertToConjunctionOfClauses.apply(parser.parse("~C & (A | B)")));
            Assert.Equal(cnf.GetHashCode(), ConvertToConjunctionOfClauses.apply(parser.parse("~C & (A | B)")).GetHashCode());
            Assert.True(new Clause(new Literal(new PropositionSymbol("P")), new Literal(new PropositionSymbol("P"), false)).isTautology());
            Assert.True(new Clause(new Literal(PropositionSymbol.FALSE)).isFalse());
        }

        [Fact]
        public void SymbolCollectorKeepsTheOrderOfTheSymbolsAndSkipsTrueAndFalse()
        {
            ISet<PropositionSymbol> symbols = SymbolCollector.getSymbolsFrom(parser.parse("(B => A) & C | True & ~B"));
            Assert.Equal(new[] { "B", "A", "C" }, symbols.Select(s => s.getSymbol()));
        }

        [Fact]
        public void ModelEvaluatesSentencesOverPartialAssignments()
        {
            Model model = new Model().union(new PropositionSymbol("A"), true);
            Assert.True(model.isTrue(parser.parse("A | B")));
            Assert.True(model.isUnknown(parser.parse("A & B")));
            Assert.True(model.isFalse(parser.parse("~A & B")));
            Assert.True(model.isTrue(parser.parse("B => A")));
            Assert.True(model.isUnknown(parser.parse("A <=> B")));
            Assert.True(model.flip(new PropositionSymbol("A")).isFalse(new PropositionSymbol("A")));
        }

        [Fact]
        public void KnowledgeBaseTellsEachSentenceOnce()
        {
            KnowledgeBase kb = new KnowledgeBase();
            Assert.Equal("", kb.ToString());
            kb.tell("(A & B)");
            Assert.Equal(1, kb.size());
            kb.tell("(A & B)");
            Assert.Equal(1, kb.size());
            Assert.Equal("A & B", kb.ToString());
            kb.tell("(C & D)");
            kb.tell("(E & F)");
            Assert.Equal("A & B & C & D & E & F", kb.ToString());
            Assert.Equal(6, kb.asCNF().Count);
            Assert.Equal(6, kb.getSymbols().Count);
        }

        [Fact]
        public void TheConstantsTheEmptyModelAndTheEmptyKnowledgeBase()
        {
            Model empty = new Model();
            Assert.True(empty.isTrue(parser.parse("True")));
            Assert.True(empty.isFalse(parser.parse("False")));
            Assert.True(empty.isUnknown(parser.parse("A")));
            // a known disjunct or conjunct decides the sentence
            Assert.True(empty.isTrue(parser.parse("A | True")));
            Assert.True(empty.isFalse(parser.parse("A & False")));
            // False gives the empty clause, which is false
            Assert.Contains(new Clause(), ConvertToConjunctionOfClauses.apply(parser.parse("False")).getClauses());
            Assert.True(new Clause().isEmpty());
            Assert.True(new Clause().isFalse());
            KnowledgeBase kb = new KnowledgeBase();
            Assert.Equal(0, kb.size());
            Assert.Empty(kb.asCNF());
            Assert.Empty(kb.getSymbols());
            Assert.Equal(PropositionSymbol.TRUE, kb.asSentence());
        }
    }
}
