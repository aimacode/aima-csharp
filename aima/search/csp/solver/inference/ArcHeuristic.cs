namespace aima.core.search.csp.solver.inference
{
    /**
     * An ordering heuristic for the queue of arcs (Xi, Xj) of the arc-consistency
     * algorithms AC-3, AC-3b and AC-4 (Artificial Intelligence A Modern Approach
     * (4th Edition): section 6.2.2): given the second variable Xj of each queued
     * arc, it chooses the arc to pop next. The heuristics are those of
     * aima-python's csp.py, no_arc_heuristic and dom_j_up.
     *
     * @author Donato Meoli
     */
    public interface ArcHeuristic<VAR, VAL> where VAR : Variable
    {
        /**
         * Returns the position in the queue of the arc to pop next; the queue is
         * given by the second variable Xj of each arc.
         */
        int select(CSP<VAR, VAL> csp, IReadOnlyList<VAR> secondVariables);
    }

    /** Factory methods of the arc heuristics. */
    public static class ArcHeuristics
    {
        /** Pops the arcs in the order in which they were queued (no_arc_heuristic). */
        public static ArcHeuristic<VAR, VAL> noArcHeuristic<VAR, VAL>() where VAR : Variable
        {
            return new NoArcHeuristic<VAR, VAL>();
        }

        /**
         * Pops first the arcs whose second variable Xj has the smallest current
         * domain (dom_j_up); ties go to the arc queued first.
         */
        public static ArcHeuristic<VAR, VAL> domJUp<VAR, VAL>() where VAR : Variable
        {
            return new DomJUpHeuristic<VAR, VAL>();
        }
    }

    /** The FIFO order of the arcs, no_arc_heuristic in aima-python. */
    public class NoArcHeuristic<VAR, VAL> : ArcHeuristic<VAR, VAL> where VAR : Variable
    {
        public int select(CSP<VAR, VAL> csp, IReadOnlyList<VAR> secondVariables)
        {
            return 0;
        }

        public override String ToString()
        {
            return "no_arc_heuristic";
        }
    }

    /** The arcs whose second variable has the smallest domain first, dom_j_up in aima-python. */
    public class DomJUpHeuristic<VAR, VAL> : ArcHeuristic<VAR, VAL> where VAR : Variable
    {
        public int select(CSP<VAR, VAL> csp, IReadOnlyList<VAR> secondVariables)
        {
            int result = 0;
            int minSize = int.MaxValue;
            for (int i = 0; i < secondVariables.Count; i++)
            {
                int size = csp.getDomain(secondVariables[i]).size();
                if (size < minSize)
                {
                    minSize = size;
                    result = i;
                }
            }
            return result;
        }

        public override String ToString()
        {
            return "dom_j_up";
        }
    }

    /**
     * A queue of arcs (Xi, Xj, C), one for each binary constraint C between Xi and
     * Xj, without duplicates, whose pop order is given by an {@link
     * ArcHeuristic}; it is shared by AC-3b and AC-4.
     */
    public class ArcQueue<VAR, VAL> where VAR : Variable
    {
        private readonly List<(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)> arcs =
            new List<(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)>();
        private readonly List<VAR> secondVariables = new List<VAR>();
        private readonly HashSet<(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)> elements =
            new HashSet<(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)>();
        private readonly ArcHeuristic<VAR, VAL> heuristic;

        public ArcQueue(ArcHeuristic<VAR, VAL> heuristic)
        {
            this.heuristic = heuristic;
        }

        /** Queues all the arcs of the binary constraints of the CSP, in both directions. */
        public void addAll(CSP<VAR, VAL> csp)
        {
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints())
            {
                List<VAR> scope = constraint.getScope();
                if (scope.Count == 2)
                {
                    add(scope[0], scope[1], constraint);
                    add(scope[1], scope[0], constraint);
                }
            }
        }

        /**
         * Queues the arcs (Xk, Xi, C) of all the binary constraints C of Xi but
         * the excluded one, which may be null.
         */
        public void addArcsInto(CSP<VAR, VAL> csp, VAR xi, Constraint<VAR, VAL> excluded)
        {
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(xi))
            {
                VAR xk = csp.getNeighbor(xi, constraint);
                if (xk != null && constraint != excluded)
                {
                    add(xk, xi, constraint);
                }
            }
        }

        public void add(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)
        {
            if (elements.Add((xi, xj, constraint)))
            {
                arcs.Add((xi, xj, constraint));
                secondVariables.Add(xj);
            }
        }

        public bool contains(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)
        {
            return elements.Contains((xi, xj, constraint));
        }

        public bool remove(VAR xi, VAR xj, Constraint<VAR, VAL> constraint)
        {
            if (elements.Remove((xi, xj, constraint)))
            {
                int index = arcs.IndexOf((xi, xj, constraint));
                arcs.RemoveAt(index);
                secondVariables.RemoveAt(index);
                return true;
            }
            return false;
        }

        public (VAR xi, VAR xj, Constraint<VAR, VAL> constraint) pop(CSP<VAR, VAL> csp)
        {
            int index = heuristic.select(csp, secondVariables);
            var result = arcs[index];
            arcs.RemoveAt(index);
            secondVariables.RemoveAt(index);
            elements.Remove(result);
            return result;
        }

        public bool isEmpty()
        {
            return arcs.Count == 0;
        }

        public int size()
        {
            return arcs.Count;
        }
    }
}
