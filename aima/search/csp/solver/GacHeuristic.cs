namespace aima.core.search.csp.solver
{
    /**
     * An ordering heuristic for the to-do set of (variable, constraint) pairs of
     * the generalized arc consistency of {@link ACSolver}: the pairs with the
     * lowest priority are popped first, and those with the same priority in the
     * order in which they were added. The heuristics are those of aima-python's
     * csp.py, no_heuristic and sat_up.
     *
     * @author Donato Meoli
     */
    public interface GacHeuristic<VAR, VAL> where VAR : Variable
    {
        /** Returns the priority of the pair; lower priorities are popped first. */
        int priority(VAR var, Constraint<VAR, VAL> constraint);
    }

    /** Factory methods of the GAC heuristics. */
    public static class GacHeuristics
    {
        /** Pops the pairs in the order in which they were added (no_heuristic). */
        public static GacHeuristic<VAR, VAL> noHeuristic<VAR, VAL>() where VAR : Variable
        {
            return new NoGacHeuristic<VAR, VAL>();
        }

        /** Pops first the pairs whose constraint has the smallest scope (sat_up). */
        public static GacHeuristic<VAR, VAL> satUp<VAR, VAL>() where VAR : Variable
        {
            return new SatUpHeuristic<VAR, VAL>();
        }
    }

    /** The FIFO order of the pairs, no_heuristic in aima-python. */
    public class NoGacHeuristic<VAR, VAL> : GacHeuristic<VAR, VAL> where VAR : Variable
    {
        public int priority(VAR var, Constraint<VAR, VAL> constraint)
        {
            return 0;
        }

        public override String ToString()
        {
            return "no_heuristic";
        }
    }

    /** The pairs whose constraint has the smallest scope first, sat_up in aima-python. */
    public class SatUpHeuristic<VAR, VAL> : GacHeuristic<VAR, VAL> where VAR : Variable
    {
        public int priority(VAR var, Constraint<VAR, VAL> constraint)
        {
            return constraint.getScope().Count;
        }

        public override String ToString()
        {
            return "sat_up";
        }
    }
}
