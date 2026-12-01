namespace aima.core.logic.propositional.inference
{
    /**
     * The restart policy of {@link CDCL}: after each conflict it decides
     * whether the solver abandons its current assignments (keeping the learnt
     * clauses and the VSIDS scores) and starts again from decision level 0.
     *
     * @author Donato Meoli
     */
    public interface RestartStrategy
    {
        /**
         * @param conflicts
         *            the number of conflicts found so far.
         * @param restarts
         *            the number of restarts so far, plus 1.
         * @param queueLbd
         *            the literal block distances of the clauses learnt since
         *            the last restart.
         * @param sumLbd
         *            the sum of the literal block distances of all the learnt
         *            clauses.
         * @return true if the solver has to restart.
         */
        bool restart(int conflicts, int restarts, IReadOnlyList<int> queueLbd, int sumLbd);
    }

    /**
     * The restart strategies of aima-python's CDCL solver: no restart, the
     * restarts after a number of conflicts given by the Luby sequence (M. Luby,
     * A. Sinclair and D. Zuckerman, "Optimal speedup of Las Vegas algorithms",
     * Information Processing Letters 47, 1993), and the dynamic restarts of
     * Glucose based on the literal block distance of the learnt clauses (G.
     * Audemard and L. Simon, "Predicting learnt clauses quality in modern SAT
     * solvers", IJCAI 2009, and "Refining restarts strategies for SAT and
     * UNSAT", CP 2012).
     */
    public static class RestartStrategies
    {
        public static readonly RestartStrategy NO_RESTART = new NoRestart();
        public static readonly RestartStrategy LUBY = new LubyRestart(512);
        public static readonly RestartStrategy GLUCOSE = new GlucoseRestart(100, 0.7);

        /**
         * The i-th term (i &gt;= 1) of the Luby sequence 1, 1, 2, 1, 1, 2, 4,
         * 1, 1, 2, 1, 1, 2, 4, 8, ...
         */
        public static int luby(int i)
        {
            int k = 1;
            while (true)
            {
                if (i == (1 << k) - 1)
                {
                    return 1 << (k - 1);
                }
                if ((1 << (k - 1)) <= i && i < (1 << k) - 1)
                {
                    return luby(i - (1 << (k - 1)) + 1);
                }
                k++;
            }
        }

        /** Never restarts. */
        public class NoRestart : RestartStrategy
        {
            public bool restart(int conflicts, int restarts, IReadOnlyList<int> queueLbd, int sumLbd)
            {
                return false;
            }

            public override String ToString()
            {
                return "no_restart";
            }
        }

        /**
         * Restarts when the conflicts since the last restart reach unit times
         * the Luby term of the number of restarts (the literature tests units
         * from 1 to 512).
         */
        public class LubyRestart : RestartStrategy
        {
            private readonly int unit;

            public LubyRestart(int unit)
            {
                this.unit = unit;
            }

            public bool restart(int conflicts, int restarts, IReadOnlyList<int> queueLbd, int sumLbd)
            {
                return unit * luby(restarts) == queueLbd.Count;
            }

            public override String ToString()
            {
                return "luby(unit=" + unit + ")";
            }
        }

        /**
         * Restarts when there were at least x conflicts since the last restart
         * and the average literal block distance of the clauses learnt since
         * then, times k, exceeds the average of all the learnt clauses (the
         * literature tests (x, k) = (50, 0.8) and (100, 0.7)).
         */
        public class GlucoseRestart : RestartStrategy
        {
            private readonly int x;
            private readonly double k;

            public GlucoseRestart(int x, double k)
            {
                this.x = x;
                this.k = k;
            }

            public bool restart(int conflicts, int restarts, IReadOnlyList<int> queueLbd, int sumLbd)
            {
                return queueLbd.Count >= x
                        && (double)queueLbd.Sum() / queueLbd.Count * k > (double)sumLbd / conflicts;
            }

            public override String ToString()
            {
                return "glucose(x=" + x + ", k=" + k + ")";
            }
        }
    }
}
