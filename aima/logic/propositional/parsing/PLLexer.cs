using System.Text;
using aima.core.logic.common;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.parsing
{
    /**
     * A concrete implementation of a lexical analyzer for the propositional
     * language.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class PLLexer : Lexer
    {
        /**
         * Default Constructor.
         */
        public PLLexer()
        {

        }

        /**
         * Constructs a propositional expression lexer with the specified
         * character stream.
         *
         * @param inputString
         *            a sequence of characters to be converted into a sequence of
         *            tokens.
         */
        public PLLexer(String inputString)
        {
            setInput(inputString);
        }

        /**
         * Returns the next propositional token from the character stream.
         *
         * @return the next propositional token from the character stream.
         */
        public override Token nextToken()
        {
            int startPosition = getCurrentPositionInInput();
            if (lookAhead(1) == '(')
            {
                consume();
                return new Token((int)LogicTokenTypes.LPAREN, "(", startPosition);
            }
            else if (lookAhead(1) == '[')
            {
                consume();
                return new Token((int)LogicTokenTypes.LSQRBRACKET, "[", startPosition);
            }
            else if (lookAhead(1) == ')')
            {
                consume();
                return new Token((int)LogicTokenTypes.RPAREN, ")", startPosition);
            }
            else if (lookAhead(1) == ']')
            {
                consume();
                return new Token((int)LogicTokenTypes.RSQRBRACKET, "]", startPosition);
            }
            else if (char.IsWhiteSpace(lookAhead(1)))
            {
                consume();
                return nextToken();
            }
            else if (lookAhead(1) == END_OF_INPUT_CHAR)
            {
                return new Token((int)LogicTokenTypes.EOI, "EOI", startPosition);
            }
            else if (connectiveDetected(lookAhead(1)))
            {
                return connective();
            }
            else if (symbolDetected(lookAhead(1)))
            {
                return symbol();
            }
            else
            {
                throw new LexerException("Lexing error on character " + lookAhead(1) + " at position "
                        + getCurrentPositionInInput(), getCurrentPositionInInput());
            }
        }

        // PRIVATE

        // The end of input (-1) as it is read back from the look ahead buffer.
        private const char END_OF_INPUT_CHAR = '\uffff';

        private bool connectiveDetected(char leadingChar)
        {
            return Connective.isConnectiveIdentifierStart(leadingChar);
        }

        private bool symbolDetected(char leadingChar)
        {
            return PropositionSymbol.isPropositionSymbolIdentifierStart(leadingChar);
        }

        private Token connective()
        {
            int startPosition = getCurrentPositionInInput();
            StringBuilder sbuf = new StringBuilder();
            // Ensure pull out just one connective at a time, the isConnective(...)
            // test ensures we handle chained expressions like the following:
            // ~~P
            while (Connective.isConnectiveIdentifierPart(lookAhead(1)) && !isConnective(sbuf.ToString()))
            {
                sbuf.Append(lookAhead(1));
                consume();
            }

            String symbol = sbuf.ToString();
            if (isConnective(symbol))
            {
                return new Token((int)LogicTokenTypes.CONNECTOR, symbol, startPosition);
            }

            throw new LexerException("Lexing error on connective " + symbol + " at position "
                    + getCurrentPositionInInput(), getCurrentPositionInInput());
        }

        private Token symbol()
        {
            int startPosition = getCurrentPositionInInput();
            StringBuilder sbuf = new StringBuilder();
            while (PropositionSymbol.isPropositionSymbolIdentifierPart(lookAhead(1)))
            {
                sbuf.Append(lookAhead(1));
                consume();
            }
            String symbol = sbuf.ToString();
            if (PropositionSymbol.isAlwaysTrueSymbol(symbol))
            {
                return new Token((int)LogicTokenTypes.TRUE, PropositionSymbol.TRUE_SYMBOL, startPosition);
            }
            else if (PropositionSymbol.isAlwaysFalseSymbol(symbol))
            {
                return new Token((int)LogicTokenTypes.FALSE, PropositionSymbol.FALSE_SYMBOL, startPosition);
            }
            else if (PropositionSymbol.isPropositionSymbol(symbol))
            {
                return new Token((int)LogicTokenTypes.SYMBOL, symbol, startPosition);
            }

            throw new LexerException("Lexing error on symbol " + symbol + " at position "
                    + getCurrentPositionInInput(), getCurrentPositionInInput());
        }

        private bool isConnective(String aSymbol)
        {
            return Connective.isConnective(aSymbol);
        }
    }
}
