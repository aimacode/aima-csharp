using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.transformations
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 253.<br>
     * <br>
     * Eliminate =>, replacing &alpha; => &beta;<br>
     * with ~&alpha; | &beta;
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class EliminateImplications : AbstractPLVisitor<object>
    {
        /**
         * Eliminate the implications from a sentence.
         *
         * @param sentence
         *            a propositional logic sentence.
         * @return an equivalent Sentence to the input with all implications
         *         eliminated.
         */
        public static Sentence apply(Sentence sentence)
        {
            return sentence.accept<object, Sentence>(new EliminateImplications(), null);
        }

        public override Sentence visitBinarySentence(ComplexSentence s, object arg)
        {
            Sentence result;
            if (s.isImplicationSentence())
            {
                // Eliminate =>, replacing &alpha; => &beta;
                // with ~&alpha; | &beta;
                Sentence alpha = s.getSimplerSentence(0).accept(this, arg);
                Sentence beta = s.getSimplerSentence(1).accept(this, arg);
                Sentence notAlpha = new ComplexSentence(Connective.NOT, alpha);
                result = new ComplexSentence(Connective.OR, notAlpha, beta);
            }
            else
            {
                result = base.visitBinarySentence(s, arg);
            }
            return result;
        }
    }
}
