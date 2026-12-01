using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.transformations
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 253.<br>
     * <br>
     * Eliminate <=>, replacing &alpha; <=> &beta;<br>
     * with (&alpha; => &beta;) & (&beta; => &alpha;)
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class EliminateBiconditionals : AbstractPLVisitor<object>
    {
        /**
         * Eliminate the biconditionals from a sentence.
         *
         * @param sentence
         *            a propositional logic sentence.
         * @return an equivalent Sentence to the input with all biconditionals
         *         eliminated.
         */
        public static Sentence apply(Sentence sentence)
        {
            return sentence.accept<object, Sentence>(new EliminateBiconditionals(), null);
        }

        public override Sentence visitBinarySentence(ComplexSentence s, object arg)
        {
            Sentence result;
            if (s.isBiconditionalSentence())
            {
                // Eliminate <=>, replace &alpha; <=> &beta;
                // with (&alpha; => &beta;) & (&beta; => &alpha;)
                Sentence alpha = s.getSimplerSentence(0).accept(this, arg);
                Sentence beta = s.getSimplerSentence(1).accept(this, arg);
                Sentence alphaImpliesBeta = new ComplexSentence(Connective.IMPLICATION, alpha, beta);
                Sentence betaImpliesAlpha = new ComplexSentence(Connective.IMPLICATION, beta, alpha);
                result = new ComplexSentence(Connective.AND, alphaImpliesBeta, betaImpliesAlpha);
            }
            else
            {
                result = base.visitBinarySentence(s, arg);
            }
            return result;
        }
    }
}
