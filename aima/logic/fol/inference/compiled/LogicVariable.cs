namespace aima.core.logic.fol.inference.compiled
{
    /**
     * Artificial Intelligence A Modern Approach (4th and 3rd Edition): section
     * 9.4, efficient implementation of logic programs.<br>
     * <br>
     * A variable of compiled logic programs: binding it is destructive, and the
     * {@link Trail} records the binding so that backtracking can undo it.
     *
     * @author Donato Meoli
     */
    public class LogicVariable
    {
        private static int count = 0;

        private readonly int id;

        /**
         * The term the variable is bound to, null while it is unbound.
         */
        public Object binding = null;

        /**
         * NEW-VARIABLE(): a new variable, distinct from all other variables
         * used so far.
         */
        public LogicVariable()
        {
            id = Interlocked.Increment(ref count);
        }

        public override String ToString()
        {
            return "_G" + id;
        }
    }
}
