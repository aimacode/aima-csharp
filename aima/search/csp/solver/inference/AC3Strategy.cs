namespace aima.core.search.csp.solver.inference
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.3.<br>
     * <br>
     * 
     * <pre>
     * function AC-3(csp) returns false if an inconsistency is found and true otherwise
     *   queue &lt;- a queue of arcs, initially all the arcs in csp
     *   while queue is not empty do
     *     (Xi, Xj) &lt;- POP(queue)
     *     if REVISE(csp, Xi, Xj) then
     *       if size of Di = 0 then return false
     *       for each Xk in Xi.NEIGHBORS - {Xj} do
     *         add (Xk, Xi) to queue
     *   return true
     * 
     * function REVISE(csp, Xi, Xj) returns true iff we revise the domain of Xi
     *   revised &lt;- false
     *   for each x in Di do
     *     if no value y in Dj allows (x,y) to satisfy the constraint between Xi and Xj then
     *       delete x from Di
     *       revised &lt;- true
     *   return revised
     * </pre>
     * 
     * Figure 6.3 The arc-consistency algorithm AC-3. After applying AC-3, either
     * every arc is arc-consistent, or some variable has an empty domain,
     * indicating that the CSP cannot be solved.<br>
     * <br>
     * The queue holds variables instead of arcs: when a variable Xj is taken
     * from the queue, all the arcs (Xi, Xj) are revised, and each Xi whose domain
     * shrinks is queued again, if it is not queued already. The returned log
     * tells whether an inconsistency was found, and allows to restore the
     * domains. This implementation is also used as inference strategy of the
     * backtracking search, maintaining arc consistency after each assignment.
     * Since the popped variable is the second variable Xj of the revised arcs, an
     * {@link ArcHeuristic} chooses it among the queued ones (by default in FIFO
     * order); {@link #getChecks()} counts the consistency checks, as aima-python
     * does to compare AC-3 with AC-3b and AC-4.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class AC3Strategy<VAR, VAL> : InferenceStrategy<VAR, VAL> where VAR : Variable
    {
        private readonly ArcHeuristic<VAR, VAL> heuristic;
        private int checks;

        public AC3Strategy() : this(ArcHeuristics.noArcHeuristic<VAR, VAL>())
        {

        }

        public AC3Strategy(ArcHeuristic<VAR, VAL> heuristic)
        {
            this.heuristic = heuristic;
        }

        /** Returns the number of consistency checks performed since the creation of this strategy. */
        public int getChecks()
        {
            return checks;
        }

        /**
         * Makes a CSP consisting of binary constraints arc-consistent.
         * 
         * @return An object which indicates success/failure and contains data to
         *         undo the operation.
         */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp)
        {
            // queue <- a queue of arcs, initially all the arcs in csp
            VariableQueue queue = new VariableQueue();
            foreach (VAR var in csp.getVariables())
            {
                queue.add(var);
            }
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            reduceDomains(queue, csp, log);
            return log;
        }

        /**
         * Reduces the domain of the specified variable to the specified value and
         * reestablishes arc-consistency. It is assumed that the provided CSP was
         * arc-consistent before the call.
         * 
         * @return An object which indicates success/failure and contains data to
         *         undo the operation.
         */
        public InferenceLog<VAR, VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            Domain<VAL> domain = csp.getDomain(var);
            VAL value = assignment.getValue(var);
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            if (domain.size() > 1)
            {
                VariableQueue queue = new VariableQueue();
                queue.add(var);
                log.storeDomainFor(var, domain);
                csp.setDomain(var, new Domain<VAL>(value));
                reduceDomains(queue, csp, log);
            }
            return log;
        }

        // while queue is not empty do
        private void reduceDomains(VariableQueue queue, CSP<VAR, VAL> csp, DomainLog<VAR, VAL> log)
        {
            while (!queue.isEmpty())
            {
                // (Xi, Xj) <- POP(queue), for all the arcs (Xi, Xj) into var
                VAR var = queue.remove(csp, heuristic);
                foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(var))
                {
                    VAR neighbor = csp.getNeighbor(var, constraint);
                    // if REVISE(csp, Xi, Xj) then
                    if (neighbor != null && revise(neighbor, var, constraint, csp, log))
                    {
                        // if size of Di = 0 then return false
                        if (csp.getDomain(neighbor).isEmpty())
                        {
                            log.setEmptyDomainFound(true);
                            return;
                        }
                        // for each Xk in Xi.NEIGHBORS - {Xj} do add (Xk, Xi) to queue
                        queue.add(neighbor);
                    }
                }
            }
        }

        /**
         * REVISE(csp, Xi, Xj) on all the binary constraints between Xi and Xj:
         * deletes from the domain of Xi the values with no support in the domain
         * of Xj, and returns true iff the domain of Xi is revised.
         */
        public bool revise(CSP<VAR, VAL> csp, VAR xi, VAR xj)
        {
            DomainLog<VAR, VAL> log = new DomainLog<VAR, VAL>();
            bool revised = false;
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(xi))
            {
                if (xj.Equals(csp.getNeighbor(xi, constraint)) && revise(xi, xj, constraint, csp, log))
                {
                    revised = true;
                }
            }
            return revised;
        }

        // function REVISE(csp, Xi, Xj) returns true iff we revise the domain of Xi
        private bool revise(VAR xi, VAR xj, Constraint<VAR, VAL> constraint, CSP<VAR, VAL> csp,
            DomainLog<VAR, VAL> log)
        {
            Domain<VAL> currDomain = csp.getDomain(xi);
            List<VAL> newValues = new List<VAL>(currDomain.size());
            Assignment<VAR, VAL> assignment = new Assignment<VAR, VAL>();
            // for each x in Di do
            foreach (VAL vi in currDomain)
            {
                assignment.add(xi, vi);
                // if no value y in Dj allows (x,y) to satisfy the constraint
                // between Xi and Xj then delete x from Di
                foreach (VAL vj in csp.getDomain(xj))
                {
                    assignment.add(xj, vj);
                    checks++;
                    if (constraint.isSatisfiedWith(assignment))
                    {
                        newValues.Add(vi);
                        break;
                    }
                }
            }
            if (newValues.Count < currDomain.size())
            {
                log.storeDomainFor(xi, csp.getDomain(xi));
                csp.setDomain(xi, new Domain<VAL>(newValues));
                return true;
            }
            return false;
        }

        // a queue of variables without duplicates, popped as the heuristic says
        private class VariableQueue
        {
            private readonly List<VAR> queue = new List<VAR>();
            private readonly HashSet<VAR> elements = new HashSet<VAR>();

            public void add(VAR var)
            {
                if (elements.Add(var))
                {
                    queue.Add(var);
                }
            }

            public VAR remove(CSP<VAR, VAL> csp, ArcHeuristic<VAR, VAL> heuristic)
            {
                int index = heuristic.select(csp, queue);
                VAR result = queue[index];
                queue.RemoveAt(index);
                elements.Remove(result);
                return result;
            }

            public bool isEmpty()
            {
                return queue.Count == 0;
            }
        }
    }
}
