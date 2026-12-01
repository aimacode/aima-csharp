using aima.core.search.framework;

namespace aima.core.search.csp.solver
{
    /**
     * Interface which allows interested clients to register at a CSP solver and
     * follow its progress step by step.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public interface CspListener<VAR, VAL> where VAR : Variable
    {
        /**
         * Informs about changed assignments and inference steps.
         * 
         * @param csp
         *            a CSP, possibly changed by an inference step.
         * @param assignment
         *            a new assignment or null if the last processing step was an
         *            inference step.
         * @param variable
         *            a variable, whose domain or assignment value has been changed
         *            (may be null).
         */
        void stateChanged(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR variable);
    }

    /** A simple CSP listener implementation which counts assignment changes and changes caused by inference steps. */
    public class StepCounter<VAR, VAL> : CspListener<VAR, VAL> where VAR : Variable
    {
        public const String ASSIGNMENT_COUNT = "assignmentCount";
        public const String INFERENCE_COUNT = "inferenceCount";

        private int assignmentCount = 0;
        private int inferenceCount = 0;

        public void stateChanged(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR variable)
        {
            if (assignment != null)
            {
                ++assignmentCount;
            }
            else
            {
                ++inferenceCount;
            }
        }

        public void reset()
        {
            assignmentCount = 0;
            inferenceCount = 0;
        }

        public Metrics getResults()
        {
            Metrics result = new Metrics();
            result.set(ASSIGNMENT_COUNT, assignmentCount);
            result.set(INFERENCE_COUNT, inferenceCount);
            return result;
        }
    }
}
