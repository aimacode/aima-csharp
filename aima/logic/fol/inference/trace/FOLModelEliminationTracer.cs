namespace aima.core.logic.fol.inference.trace
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public interface FOLModelEliminationTracer
    {
        void reset();

        void increment(int depth, int noFarParents);
    }
}
