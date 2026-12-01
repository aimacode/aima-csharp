using aima.core.logic.common;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (4th and 3rd Edition): Figure 7.7
     * (3rd Edition: page 244).<br>
     * <br>
     * Implementation of a propositional logic parser based on:
     *
     * <pre>
     * Sentence        -> AtomicSentence : ComplexStence
     * AtomicSentence  -> True : False : P : Q : R : ... // (1)
     * ComplexSentence -> (Sentence) | [Sentence]
     *                 :  ~Sentence
     *                 :  Sentence & Sentence
     *                 :  Sentence | Sentence
     *                 :  Sentence => Sentence
     *                 :  Sentence <=> Sentence
     *
     * OPERATOR PRECEDENCE: ~, &, |, =>, <=> // (2)
     * </pre>
     *
     * Figure 7.7 A BNF (Backus-Naur Form) grammar of sentences in propositional
     * logic, along with operator precedences, from highest to lowest.<br>
     * <br>
     * Note (1): While the book states 'We use symbols that start with an upper
     * case letter and may contain other letters or subscripts' in this
     * implementation we allow any identifier made of letters, digits and
     * underscores to stand in for a proposition symbol.<br>
     * <br>
     * Note (2): This implementation is right associative (tends to be more
     * intuitive for this language), for example:<br>
     *
     * <pre>
     * A & B & C & D
     *
     * will be parsed as:
     *
     * (A & (B & (C & D)))
     *
     * </pre>
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class PLParser : Parser<Sentence>
    {
        private PLLexer lexer = new PLLexer();

        /**
         * Default Constructor.
         */
        public PLParser()
        {

        }

        public override Lexer getLexer()
        {
            return lexer;
        }

        // PROTECTED

        protected override Sentence parse()
        {
            Sentence result = null;

            ParseNode root = parseSentence(0);
            if (root != null && root.node is Sentence)
            {
                result = (Sentence)root.node;
            }

            return result;
        }

        // PRIVATE

        private ParseNode parseSentence(int level)
        {
            List<ParseNode> levelParseNodes = parseLevel(level);

            ParseNode result = null;

            // Now group up the tokens based on precedence order from highest to
            // lowest.
            levelParseNodes = groupSimplerSentencesByConnective(Connective.NOT, levelParseNodes);
            levelParseNodes = groupSimplerSentencesByConnective(Connective.AND, levelParseNodes);
            levelParseNodes = groupSimplerSentencesByConnective(Connective.OR, levelParseNodes);
            levelParseNodes = groupSimplerSentencesByConnective(Connective.IMPLICATION, levelParseNodes);
            levelParseNodes = groupSimplerSentencesByConnective(Connective.BICONDITIONAL, levelParseNodes);

            // At this point there should just be the root formula
            // for this level.
            if (levelParseNodes.Count == 1 && levelParseNodes[0].node is Sentence)
            {
                result = levelParseNodes[0];
            }
            else
            {
                // Did not identify a root sentence for this level,
                // therefore throw an exception indicating the problem.
                throw new ParserException("Unable to correctly parse sentence: "
                        + String.Join(", ", levelParseNodes), getTokens(levelParseNodes));
            }

            return result;
        }

        private List<ParseNode> groupSimplerSentencesByConnective(Connective connectiveToConstruct,
                List<ParseNode> parseNodes)
        {
            List<ParseNode> newParseNodes = new List<ParseNode>();
            int numSentencesMade = 0;
            // Go right to left in order to make right associative,
            // which is a natural default for propositional logic
            for (int i = parseNodes.Count - 1; i >= 0; i--)
            {
                ParseNode parseNode = parseNodes[i];
                if (parseNode != null && parseNode.node is Connective)
                {
                    Connective tokenConnective = (Connective)parseNode.node;
                    if (tokenConnective == Connective.NOT)
                    {
                        // A unary connective
                        if (isSentenceAt(parseNodes, i + 1))
                        {
                            if (tokenConnective == connectiveToConstruct)
                            {
                                ComplexSentence newSentence = new ComplexSentence(connectiveToConstruct,
                                        (Sentence)parseNodes[i + 1].node);
                                parseNodes[i] = new ParseNode(newSentence, parseNode.token);
                                parseNodes[i + 1] = null;
                                numSentencesMade++;
                            }
                        }
                        else
                        {
                            throw new ParserException("Unary connective argurment is not a sentence at input position "
                                    + parseNode.token.getStartCharPositionInInput(), parseNode.token);
                        }
                    }
                    else
                    {
                        // A Binary connective
                        if (isSentenceAt(parseNodes, i - 1) && isSentenceAt(parseNodes, i + 1))
                        {
                            // A binary connective
                            if (tokenConnective == connectiveToConstruct)
                            {
                                ComplexSentence newSentence = new ComplexSentence(connectiveToConstruct,
                                        (Sentence)parseNodes[i - 1].node, (Sentence)parseNodes[i + 1].node);
                                parseNodes[i - 1] = new ParseNode(newSentence, parseNode.token);
                                parseNodes[i] = null;
                                parseNodes[i + 1] = null;
                                numSentencesMade++;
                            }
                        }
                        else
                        {
                            throw new ParserException("Binary connective argurments are not sentences at input position "
                                    + parseNode.token.getStartCharPositionInInput(), parseNode.token);
                        }
                    }
                }
            }

            for (int i = 0; i < parseNodes.Count; i++)
            {
                ParseNode parseNode = parseNodes[i];
                if (parseNode != null)
                {
                    newParseNodes.Add(parseNode);
                }
            }

            // Ensure no tokens left unaccounted for in this pass.
            int toSubtract = 0;
            if (connectiveToConstruct == Connective.NOT)
            {
                toSubtract = (numSentencesMade * 2) - numSentencesMade;
            }
            else
            {
                toSubtract = (numSentencesMade * 3) - numSentencesMade;
            }

            if (parseNodes.Count - toSubtract != newParseNodes.Count)
            {
                throw new ParserException("Unable to construct sentence for connective: "
                        + connectiveToConstruct + " from: " + String.Join(", ", parseNodes),
                        getTokens(newParseNodes));
            }

            return newParseNodes;
        }

        private bool isSentenceAt(List<ParseNode> parseNodes, int i)
        {
            return i >= 0 && i < parseNodes.Count && parseNodes[i] != null && parseNodes[i].node is Sentence;
        }

        private List<ParseNode> parseLevel(int level)
        {
            List<ParseNode> tokens = new List<ParseNode>();
            while (lookAhead(1).getType() != (int)LogicTokenTypes.EOI
                    && lookAhead(1).getType() != (int)LogicTokenTypes.RPAREN
                    && lookAhead(1).getType() != (int)LogicTokenTypes.RSQRBRACKET)
            {
                if (detectConnective())
                {
                    tokens.Add(parseConnective());
                }
                else if (detectAtomicSentence())
                {
                    tokens.Add(parseAtomicSentence());
                }
                else if (detectBracket())
                {
                    tokens.Add(parseBracketedSentence(level));
                }
            }

            if (level > 0 && lookAhead(1).getType() == (int)LogicTokenTypes.EOI)
            {
                throw new ParserException("Parser Error: end of input not expected at level " + level,
                        lookAhead(1));
            }

            return tokens;
        }

        private bool detectConnective()
        {
            return lookAhead(1).getType() == (int)LogicTokenTypes.CONNECTOR;
        }

        private ParseNode parseConnective()
        {
            Token token = lookAhead(1);
            Connective connective = Connective.get(token.getText());
            consume();
            return new ParseNode(connective, token);
        }

        private bool detectAtomicSentence()
        {
            int type = lookAhead(1).getType();
            return type == (int)LogicTokenTypes.TRUE || type == (int)LogicTokenTypes.FALSE
                    || type == (int)LogicTokenTypes.SYMBOL;
        }

        private ParseNode parseAtomicSentence()
        {
            Token t = lookAhead(1);
            if (t.getType() == (int)LogicTokenTypes.TRUE)
            {
                return parseTrue();
            }
            else if (t.getType() == (int)LogicTokenTypes.FALSE)
            {
                return parseFalse();
            }
            else if (t.getType() == (int)LogicTokenTypes.SYMBOL)
            {
                return parseSymbol();
            }
            else
            {
                throw new ParserException("Error parsing atomic sentence at position "
                        + t.getStartCharPositionInInput(), t);
            }
        }

        private ParseNode parseTrue()
        {
            Token token = lookAhead(1);
            consume();
            return new ParseNode(new PropositionSymbol(PropositionSymbol.TRUE_SYMBOL), token);
        }

        private ParseNode parseFalse()
        {
            Token token = lookAhead(1);
            consume();
            return new ParseNode(new PropositionSymbol(PropositionSymbol.FALSE_SYMBOL), token);
        }

        private ParseNode parseSymbol()
        {
            Token token = lookAhead(1);
            String sym = token.getText();
            consume();
            return new ParseNode(new PropositionSymbol(sym), token);
        }

        private bool detectBracket()
        {
            return lookAhead(1).getType() == (int)LogicTokenTypes.LPAREN
                    || lookAhead(1).getType() == (int)LogicTokenTypes.LSQRBRACKET;
        }

        private ParseNode parseBracketedSentence(int level)
        {
            Token startToken = lookAhead(1);

            String start = "(";
            String end = ")";
            if (startToken.getType() == (int)LogicTokenTypes.LSQRBRACKET)
            {
                start = "[";
                end = "]";
            }

            match(start);
            ParseNode bracketedSentence = parseSentence(level + 1);
            match(end);

            return bracketedSentence;
        }

        private Token[] getTokens(List<ParseNode> parseNodes)
        {
            Token[] result = new Token[parseNodes.Count];

            for (int i = 0; i < parseNodes.Count; i++)
            {
                result[i] = parseNodes[i].token;
            }

            return result;
        }

        private class ParseNode
        {
            public Object node = null;
            public Token token = null;

            public ParseNode(Object node, Token token)
            {
                this.node = node;
                this.token = token;
            }

            public override String ToString()
            {
                return node.ToString() + " at " + token.getStartCharPositionInInput();
            }
        }
    }
}
