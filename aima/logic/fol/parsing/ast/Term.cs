namespace aima.core.logic.fol.parsing.ast
{
    /**
     * @author Shobhit Lamba
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     */
    public interface Term : FOLNode
    {
        new List<Term> getArgs();

        new Term copy();
    }
}
