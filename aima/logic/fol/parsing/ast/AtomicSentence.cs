namespace aima.core.logic.fol.parsing.ast
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public interface AtomicSentence : Sentence
    {
        new List<Term> getArgs();

        new AtomicSentence copy();
    }
}
