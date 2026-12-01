namespace aima.core.search.csp.solver.inference
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.2.2.<br>
     * <br>
     * AC-4, the arc-consistency algorithm of Mohr and Henderson, "Arc and Path
     * Consistency Revisited" (1986), as in aima-python's csp.py.<br>
     * <br>
     * AC-4 first counts, for each arc (Xi, Xj) and value x of Di, the values of
     * Dj which support x, recording for each value y of Dj the pairs (Xi, x) it
     * supports, and deletes the values without support; then it propagates each
     * deletion of a value y by decrementing the counters of the pairs y
     * supported, deleting in turn those whose counter drops to zero. The arcs,
     * one for each binary constraint and direction (constraints which are not
     * binary are ignored), are popped as the {@link ArcHeuristic} says, by
     * default dom_j_up. The strategy can be used as inference of the
     * backtracking search (MAC, maintaining arc consistency).
     *
     * @author Donato Meoli
     */
    public class AC4Strategy<VAR, VAL> : InferenceStrategy<VAR, VAL> where VAR : Variable
    {
        private readonly ArcHeuristic<VAR, VAL> heuristic;
        private int checks;

        public AC4Strategy() : this(ArcHeuristics.domJUp<VAR, VAL>())
        {

        }

        public AC4Strategy(ArcHeuristic<VAR, VAL> heuristic)
        {
            this.heuristic = heuristic;
        }

        /** Returns the number of consistency checks performed since the creation of this strategy. */
        public int getChecks()
        {
            return checks;
        }

        /** Makes the CSP arc-consistent. */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp)
        {
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            reduceDomains(csp, log);
            return log;
        }

        /**
         * Reduces the domain of var to its value in the assignment and makes the
         * CSP arc-consistent again (the support counters are rebuilt for all the
         * arcs).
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
                reduceDomains(csp, log);
            }
            return log;
        }

        private void reduceDomains(CSP<VAR, VAL> csp, DomainLog<VAR, VAL> log)
        {
            ArcQueue<VAR, VAL> queue = new ArcQueue<VAR, VAL>(heuristic);
            queue.addAll(csp);
            // the number of values of Dj which support Xi = x, for each (Xi, x, C)
            Dictionary<(VAR, VAL, Constraint<VAR, VAL>), int> supportCounter =
                new Dictionary<(VAR, VAL, Constraint<VAR, VAL>), int>();
            // the pairs (Xi, x, C) supported by Xj = y, for each (Xj, y)
            Dictionary<(VAR, VAL), List<(VAR, VAL, Constraint<VAR, VAL>)>> supported =
                new Dictionary<(VAR, VAL), List<(VAR, VAL, Constraint<VAR, VAL>)>>();
            List<(VAR, VAL)> unsupported = new List<(VAR, VAL)>();
            // construction and initialization of the support sets
            while (!queue.isEmpty())
            {
                var (xi, xj, constraint) = queue.pop(csp);
                Domain<VAL> di = csp.getDomain(xi);
                List<VAL> newValues = new List<VAL>();
                foreach (VAL x in di)
                {
                    int count = 0;
                    foreach (VAL y in csp.getDomain(xj))
                    {
                        if (check(constraint, xi, x, xj, y))
                        {
                            count++;
                            if (!supported.TryGetValue((xj, y), out List<(VAR, VAL, Constraint<VAR, VAL>)> pairs))
                            {
                                pairs = new List<(VAR, VAL, Constraint<VAR, VAL>)>();
                                supported[(xj, y)] = pairs;
                            }
                            pairs.Add((xi, x, constraint));
                        }
                    }
                    supportCounter[(xi, x, constraint)] = count;
                    if (count == 0)
                    {
                        unsupported.Add((xi, x));
                    }
                    else
                    {
                        newValues.Add(x);
                    }
                }
                if (newValues.Count < di.size())
                {
                    log.storeDomainFor(xi, di);
                    csp.setDomain(xi, new Domain<VAL>(newValues));
                    if (newValues.Count == 0)
                    {
                        log.setEmptyDomainFound(true);
                        return;
                    }
                }
            }
            // propagation of the removed values
            while (unsupported.Count > 0)
            {
                var (xj, y) = unsupported[unsupported.Count - 1];
                unsupported.RemoveAt(unsupported.Count - 1);
                if (!supported.TryGetValue((xj, y), out List<(VAR, VAL, Constraint<VAR, VAL>)> pairs))
                {
                    continue;
                }
                foreach (var (xi, x, constraint) in pairs)
                {
                    if (csp.getDomain(xi).contains(x))
                    {
                        int count = supportCounter.GetValueOrDefault((xi, x, constraint)) - 1;
                        supportCounter[(xi, x, constraint)] = count;
                        if (count == 0)
                        {
                            log.storeDomainFor(xi, csp.getDomain(xi));
                            csp.removeValueFromDomain(xi, x);
                            unsupported.Add((xi, x));
                            if (csp.getDomain(xi).isEmpty())
                            {
                                log.setEmptyDomainFound(true);
                                return;
                            }
                        }
                    }
                }
            }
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
