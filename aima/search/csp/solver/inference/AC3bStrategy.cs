using aima.core.util;

namespace aima.core.search.csp.solver.inference
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.2.2.<br>
     * <br>
     * AC-3b, an improvement of AC-3 (Figure 6.3) by double-support checks, as in
     * aima-python's csp.py.<br>
     * <br>
     * When the arc (Xi, Xj) is revised, the values of Dj which support some value
     * of Di are recorded; if the reverse arc (Xj, Xi) is also in the queue, it is
     * removed from it and revised at once, checking only the values of Dj not yet
     * known to be supported. A check (x, y) where neither x nor y is known to be
     * supported is a double-support check, and such checks are tried first. The
     * queue holds one arc for each binary constraint and direction (constraints
     * which are not binary are ignored), popped as the {@link ArcHeuristic} says,
     * by default dom_j_up. The strategy can be used as inference of the
     * backtracking search (MAC, maintaining arc consistency).
     *
     * @author Donato Meoli
     */
    public class AC3bStrategy<VAR, VAL> : InferenceStrategy<VAR, VAL> where VAR : Variable
    {
        private readonly ArcHeuristic<VAR, VAL> heuristic;
        private int checks;

        public AC3bStrategy() : this(ArcHeuristics.domJUp<VAR, VAL>())
        {

        }

        public AC3bStrategy(ArcHeuristic<VAR, VAL> heuristic)
        {
            this.heuristic = heuristic;
        }

        /** Returns the number of consistency checks performed since the creation of this strategy. */
        public int getChecks()
        {
            return checks;
        }

        /** Makes the CSP arc-consistent, starting from all its arcs. */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp)
        {
            ArcQueue<VAR, VAL> queue = new ArcQueue<VAR, VAL>(heuristic);
            queue.addAll(csp);
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            reduceDomains(queue, csp, log);
            return log;
        }

        /**
         * Reduces the domain of var to its value in the assignment and
         * reestablishes arc consistency from the arcs (X, var).
         */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            Domain<VAL> domain = csp.getDomain(var);
            VAL value = assignment.getValue(var);
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            if (domain.size() > 1)
            {
                log.storeDomainFor(var, domain);
                csp.setDomain(var, new Domain<VAL>(value));
                ArcQueue<VAR, VAL> queue = new ArcQueue<VAR, VAL>(heuristic);
                queue.addArcsInto(csp, var, null);
                reduceDomains(queue, csp, log);
            }
            return log;
        }

        private void reduceDomains(ArcQueue<VAR, VAL> queue, CSP<VAR, VAL> csp, DomainLog<VAR, VAL> log)
        {
            while (!queue.isEmpty())
            {
                var (xi, xj, constraint) = queue.pop(csp);
                // siP: the values of Di supported by Xj; sjP: the values of Dj known
                // to be supported by Xi; sjU: the other values of Dj
                partition(csp, xi, xj, constraint, out LinkedHashSet<VAL> siP, out LinkedHashSet<VAL> sjP,
                    out List<VAL> sjU);
                if (siP.Count == 0)
                {
                    log.storeDomainFor(xi, csp.getDomain(xi));
                    csp.setDomain(xi, new Domain<VAL>(new List<VAL>()));
                    log.setEmptyDomainFound(true);
                    return;
                }
                if (restrict(csp, xi, siP, log))
                {
                    queue.addArcsInto(csp, xi, constraint);
                }
                if (queue.remove(xj, xi, constraint))
                {
                    // the values of Dj supported by Xi are those of sjP and those
                    // of sjU which are supported by some value of siP
                    foreach (VAL vj in sjU)
                    {
                        foreach (VAL vi in siP)
                        {
                            if (check(constraint, xj, vj, xi, vi))
                            {
                                sjP.Add(vj);
                                break;
                            }
                        }
                    }
                    if (restrict(csp, xj, sjP, log))
                    {
                        queue.addArcsInto(csp, xj, constraint);
                    }
                }
            }
        }

        // the double-support partition of the domains of Xi and Xj
        private void partition(CSP<VAR, VAL> csp, VAR xi, VAR xj, Constraint<VAR, VAL> constraint,
            out LinkedHashSet<VAL> siP, out LinkedHashSet<VAL> sjP, out List<VAL> sjU)
        {
            siP = new LinkedHashSet<VAL>();
            sjP = new LinkedHashSet<VAL>();
            List<VAL> dj = csp.getDomain(xj).asList();
            foreach (VAL vi in csp.getDomain(xi))
            {
                bool supported = false;
                // double-support checks first, with the values of Dj not yet
                // known to be supported...
                foreach (VAL vj in dj)
                {
                    if (!sjP.Contains(vj) && check(constraint, xi, vi, xj, vj))
                    {
                        supported = true;
                        siP.Add(vi);
                        sjP.Add(vj);
                        break;
                    }
                }
                // ... and only then single-support checks with the others
                if (!supported)
                {
                    foreach (VAL vj in sjP)
                    {
                        if (check(constraint, xi, vi, xj, vj))
                        {
                            siP.Add(vi);
                            break;
                        }
                    }
                }
            }
            LinkedHashSet<VAL> known = sjP;
            sjU = dj.Where(vj => !known.Contains(vj)).ToList();
        }

        // restricts the domain of var to the given values, and tells whether it shrank
        private static bool restrict(CSP<VAR, VAL> csp, VAR var, LinkedHashSet<VAL> values, DomainLog<VAR, VAL> log)
        {
            Domain<VAL> domain = csp.getDomain(var);
            List<VAL> newValues = domain.Where(v => values.Contains(v)).ToList();
            if (newValues.Count < domain.size())
            {
                log.storeDomainFor(var, domain);
                csp.setDomain(var, new Domain<VAL>(newValues));
                return true;
            }
            return false;
        }

        private bool check(Constraint<VAR, VAL> constraint, VAR xi, VAL vi, VAR xj, VAL vj)
        {
            checks++;
            Assignment<VAR, VAL> assignment = new Assignment<VAR, VAL>();
            assignment.add(xi, vi);
            assignment.add(xj, vj);
            return constraint.isSatisfiedWith(assignment);
        }
    }
}
