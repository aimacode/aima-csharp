namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.9 (3rd
     * Edition: Figure 6.8).<br>
     * <br>
     * 
     * <pre>
     * function MIN-CONFLICTS(csp, max_steps) returns a solution or failure
     *   inputs: csp, a constraint satisfaction problem
     *           max_steps, the number of steps allowed before giving up
     *   current &lt;- an initial complete assignment for csp
     *   for i = 1 to max_steps do
     *     if current is a solution for csp then return current
     *     var &lt;- a randomly chosen conflicted variable from csp.VARIABLES
     *     value &lt;- the value v for var that minimizes CONFLICTS(csp, var, v, current)
     *     set var = value in current
     *   return failure
     * </pre>
     * 
     * Figure 6.9 The MIN-CONFLICTS local search algorithm for CSPs. The initial
     * state may be chosen randomly or by a greedy assignment process that chooses
     * a minimal-conflict value for each variable in turn. The CONFLICTS function
     * counts the number of constraints violated by a particular value, given the
     * rest of the current assignment.<br>
     * <br>
     * The initial assignment is random, and ties between values with the same
     * number of conflicts are broken at random; the random choices are drawn from
     * the given random number generator, so that a seeded one gives reproducible
     * runs.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Mike Stampone
     */
    public class MinConflictsSolver<VAR, VAL> : CspSolver<VAR, VAL> where VAR : Variable
    {
        private readonly int maxSteps;
        private readonly Random random;

        /** Constructs a min-conflicts solver which gives up after maxSteps steps. */
        public MinConflictsSolver(int maxSteps) : this(maxSteps, new Random())
        {

        }

        public MinConflictsSolver(int maxSteps, Random random)
        {
            this.maxSteps = maxSteps;
            this.random = random;
        }

        // function MIN-CONFLICTS(csp, max_steps) returns a solution or failure
        public override Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp)
        {
            // a variable without values cannot be assigned
            if (csp.getVariables().Any(var => csp.getDomain(var).isEmpty()))
            {
                return null;
            }
            // current <- an initial complete assignment for csp
            Assignment<VAR, VAL> current = generateRandomAssignment(csp);
            fireStateChanged(csp, current, null);
            // for i = 1 to max_steps do
            for (int i = 0; i < maxSteps; i++)
            {
                // if current is a solution for csp then return current
                if (current.isSolution(csp))
                {
                    return current;
                }
                // var <- a randomly chosen conflicted variable from csp.VARIABLES
                List<VAR> vars = getConflictedVariables(current, csp);
                VAR var = vars[random.Next(vars.Count)];
                // value <- the value v for var that minimizes CONFLICTS(csp, var, v, current)
                VAL value = getMinConflictValueFor(var, current, csp);
                // set var = value in current
                current.add(var, value);
                fireStateChanged(csp, current, var);
            }
            // return failure (also when max_steps = 0, since the loop never
            // runs and the solution test is inside it)
            return null;
        }

        private Assignment<VAR, VAL> generateRandomAssignment(CSP<VAR, VAL> csp)
        {
            Assignment<VAR, VAL> result = new Assignment<VAR, VAL>();
            foreach (VAR var in csp.getVariables())
            {
                Domain<VAL> domain = csp.getDomain(var);
                result.add(var, domain.get(random.Next(domain.size())));
            }
            return result;
        }

        // the variables of the violated constraints, in the order of the constraints
        private List<VAR> getConflictedVariables(Assignment<VAR, VAL> assignment, CSP<VAR, VAL> csp)
        {
            List<VAR> result = new List<VAR>();
            HashSet<VAR> seen = new HashSet<VAR>();
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints())
            {
                if (!constraint.isSatisfiedWith(assignment))
                {
                    foreach (VAR var in constraint.getScope())
                    {
                        if (seen.Add(var))
                        {
                            result.Add(var);
                        }
                    }
                }
            }
            return result;
        }

        /**
         * CONFLICTS(csp, var, v, current): the number of constraints on var that
         * the current assignment violates once var is set to value.
         */
        public static int conflicts(CSP<VAR, VAL> csp, VAR var, VAL value, Assignment<VAR, VAL> current)
        {
            Assignment<VAR, VAL> testAssignment = current.clone();
            testAssignment.add(var, value);
            return countConflicts(testAssignment, csp.getConstraints(var));
        }

        /**
         * The value v for var that minimizes CONFLICTS(csp, var, v, current), ties
         * broken at random.
         */
        public VAL minConflictsValue(CSP<VAR, VAL> csp, VAR var, Assignment<VAR, VAL> current)
        {
            return getMinConflictValueFor(var, current, csp);
        }

        private VAL getMinConflictValueFor(VAR var, Assignment<VAR, VAL> assignment, CSP<VAR, VAL> csp)
        {
            List<Constraint<VAR, VAL>> constraints = csp.getConstraints(var);
            Assignment<VAR, VAL> testAssignment = assignment.clone();
            int minConflict = int.MaxValue;
            List<VAL> resultCandidates = new List<VAL>();
            foreach (VAL value in csp.getDomain(var))
            {
                testAssignment.add(var, value);
                int currConflict = countConflicts(testAssignment, constraints);
                if (currConflict <= minConflict)
                {
                    if (currConflict < minConflict)
                    {
                        resultCandidates.Clear();
                        minConflict = currConflict;
                    }
                    resultCandidates.Add(value);
                }
            }
            return resultCandidates[random.Next(resultCandidates.Count)];
        }

        // CONFLICTS(csp, var, v, current)
        private static int countConflicts(Assignment<VAR, VAL> assignment, List<Constraint<VAR, VAL>> constraints)
        {
            return constraints.Count(constraint => !constraint.isSatisfiedWith(assignment));
        }
    }
}
