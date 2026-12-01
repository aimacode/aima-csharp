namespace aima.core.search.csp.solver.inference
{
    /**
     * Provides information about (1) whether a domain of a variable has been
     * reduced during inference, (2) whether the inference failed, i.e., an empty
     * domain was found, and (3) how to restore the domains as they were before.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public interface InferenceLog<VAR, VAL> where VAR : Variable
    {
        bool isEmpty();

        bool inconsistencyFound();

        void undo(CSP<VAR, VAL> csp);
    }

    /** The log of an inference which changed nothing. */
    public class EmptyInferenceLog<VAR, VAL> : InferenceLog<VAR, VAL> where VAR : Variable
    {
        public bool isEmpty()
        {
            return true;
        }

        public bool inconsistencyFound()
        {
            return false;
        }

        public void undo(CSP<VAR, VAL> csp)
        {

        }
    }
}
