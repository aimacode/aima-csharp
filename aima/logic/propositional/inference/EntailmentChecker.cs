using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.inference
{
    /**
     * An algorithm that decides entailment in propositional logic.
     *
     * @author Donato Meoli
     */
    public interface EntailmentChecker
    {
        /**
         * Determine if KB |= &alpha;, i.e. alpha is entailed by KB.
         *
         * @param kb
         *            a Knowledge Base in propositional logic.
         * @param alpha
         *            a propositional sentence.
         * @return true, if &alpha; is entailed by KB, false otherwise.
         */
        bool isEntailed(KnowledgeBase kb, Sentence alpha);
    }
}
