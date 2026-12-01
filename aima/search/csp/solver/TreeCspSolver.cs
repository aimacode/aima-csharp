namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.11.<br>
     * <br>
     * 
     * <pre>
     * function TREE-CSP-SOLVER(csp) returns a solution, or failure
     *   inputs: csp, a CSP with components X, D, C
     *   n &lt;- number of variables in X
     *   assignment &lt;- an empty assignment
     *   root &lt;- any variable in X
     *   X &lt;- TOPOLOGICALSORT(X, root)
     *   for j = n down to 2 do
     *     MAKE-ARC-CONSISTENT(PARENT(Xj), Xj)
     *     if it cannot be made consistent then return failure
     *   for i = 1 to n do
     *     assignment[Xi] &lt;- any consistent value from Di
     *     if there is no consistent value then return failure
     *   return assignment
     * </pre>
     * 
     * Figure 6.11 The TREE-CSP-SOLVER algorithm for solving tree-structured CSPs.
     * If the CSP has a solution, we will find it in linear time; if not, we will
     * detect a contradiction.<br>
     * <br>
     * The constraints must be binary and their graph a tree; otherwise an
     * ArgumentException is thrown. The root is the first variable of the CSP, or
     * a random one if {@link #useRandom(bool)} is set.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Anurag Rai
     */
    public class TreeCspSolver<VAR, VAL> : CspSolver<VAR, VAL> where VAR : Variable
    {
        private Random random = null;

        /** Makes the solver choose the root at random with the specified generator, or the first variable if null. */
        public TreeCspSolver<VAR, VAL> useRandom(Random random)
        {
            this.random = random;
            return this;
        }

        // function TREE-CSP-SOLVER(csp) returns a solution, or failure
        public override Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp)
        {
            // assignment <- an empty assignment
            Assignment<VAR, VAL> assignment = new Assignment<VAR, VAL>();
            // root <- any variable in X
            List<VAR> variables = csp.getVariables();
            if (variables.Count == 0)
            {
                return assignment;
            }
            VAR root = random != null ? variables[random.Next(variables.Count)] : variables[0];
            // X <- TOPOLOGICALSORT(X, root)
            List<VAR> orderedVars = new List<VAR>();
            Dictionary<VAR, Constraint<VAR, VAL>> parentConstraints = new Dictionary<VAR, Constraint<VAR, VAL>>();
            topologicalSort(csp, root, orderedVars, parentConstraints);
            if (csp.getDomain(root).isEmpty())
            {
                // CSP has no solution! (needed if orderedVars.Count == 1)
                return null;
            }
            // do not change the original CSP!
            csp = csp.copyDomains();
            // for j = n down to 2 do
            for (int j = orderedVars.Count - 1; j > 0; j--)
            {
                VAR var = orderedVars[j];
                Constraint<VAR, VAL> constraint = parentConstraints.GetValueOrDefault(var);
                VAR parent = csp.getNeighbor(var, constraint);
                // MAKE-ARC-CONSISTENT(PARENT(Xj), Xj)
                if (makeArcConsistent(parent, var, constraint, csp))
                {
                    fireStateChanged(csp, null, parent);
                    // if it cannot be made consistent then return failure
                    if (csp.getDomain(parent).isEmpty())
                    {
                        return null;
                    }
                }
            }
            // for i = 1 to n do
            foreach (VAR var in orderedVars)
            {
                // assignment[Xi] <- any consistent value from Di
                bool found = false;
                foreach (VAL value in csp.getDomain(var))
                {
                    assignment.add(var, value);
                    if (assignment.isConsistent(csp.getConstraints(var)))
                    {
                        fireStateChanged(csp, assignment, var);
                        found = true;
                        break;
                    }
                }
                // if there is no consistent value then return failure
                if (!found)
                {
                    return null;
                }
            }
            // return assignment
            return assignment;
        }

        /**
         * Computes an order of the variables starting at the root, in which the
         * parent of each variable comes before it, and the constraint between
         * each variable and its parent.
         */
        private void topologicalSort(CSP<VAR, VAL> csp, VAR root, List<VAR> orderedVars,
            Dictionary<VAR, Constraint<VAR, VAL>> parentConstraints)
        {
            orderedVars.Add(root);
            parentConstraints[root] = null;
            int currParentIdx = -1;
            while (currParentIdx < orderedVars.Count - 1)
            {
                currParentIdx++;
                VAR currParent = orderedVars[currParentIdx];
                int arcsPointingUpwards = 0;
                foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(currParent))
                {
                    VAR neighbor = csp.getNeighbor(currParent, constraint);
                    if (neighbor == null)
                    {
                        throw new ArgumentException("Constraint " + constraint + " is not binary.");
                    }
                    if (parentConstraints.ContainsKey(neighbor))
                    {
                        arcsPointingUpwards++;
                        if (arcsPointingUpwards > 1)
                        {
                            throw new ArgumentException("CSP is not tree-structured.");
                        }
                    }
                    else
                    {
                        orderedVars.Add(neighbor);
                        parentConstraints[neighbor] = constraint;
                    }
                }
            }
            if (orderedVars.Count < csp.getVariables().Count)
            {
                throw new ArgumentException("Constraint graph is not connected.");
            }
        }

        // MAKE-ARC-CONSISTENT(Xi, Xj): removes the values of Xi without support in Xj
        private bool makeArcConsistent(VAR xi, VAR xj, Constraint<VAR, VAL> constraint, CSP<VAR, VAL> csp)
        {
            Domain<VAL> currDomain = csp.getDomain(xi);
            List<VAL> newValues = new List<VAL>(currDomain.size());
            Assignment<VAR, VAL> assignment = new Assignment<VAR, VAL>();
            foreach (VAL vi in currDomain)
            {
                assignment.add(xi, vi);
                foreach (VAL vj in csp.getDomain(xj))
                {
                    assignment.add(xj, vj);
                    if (constraint.isSatisfiedWith(assignment))
                    {
                        newValues.Add(vi);
                        break;
                    }
                }
            }
            if (newValues.Count < currDomain.size())
            {
                csp.setDomain(xi, new Domain<VAL>(newValues));
                return true;
            }
            return false;
        }
    }
}
