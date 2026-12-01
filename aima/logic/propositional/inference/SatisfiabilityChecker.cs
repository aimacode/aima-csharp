using aima.core.logic.propositional.parsing.ast;

namespace aima.core.logic.propositional.inference
{
    /**
     * An algorithm that decides the satisfiability of a sentence in
     * propositional logic.
     *
     * @author Donato Meoli
     */
    public interface SatisfiabilityChecker
    {
        /**
         * Checks the satisfiability of a sentence in propositional logic.
         *
         * @param s
         *            a sentence in propositional logic.
         * @return true if the sentence is satisfiable, false otherwise.
         */
        bool isSatisfiable(Sentence s);
    }
}
