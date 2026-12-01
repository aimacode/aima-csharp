namespace aima.core.search.csp.solver
{
    /**
     * Defines variable selection and value ordering heuristics for the
     * backtracking search (section 6.3.1).
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class CspHeuristics
    {
        /** Selects the variables with the minimum remaining values, keeping their order. */
        public static VariableSelectionStrategy<VAR, VAL> mrv<VAR, VAL>() where VAR : Variable
        {
            return new MrvHeuristic<VAR, VAL>();
        }

        /** Selects the variables with the largest degree, keeping their order. */
        public static VariableSelectionStrategy<VAR, VAL> deg<VAR, VAL>() where VAR : Variable
        {
            return new DegHeuristic<VAR, VAL>();
        }

        /** Combines MRV with degree heuristic as tie-breaker. */
        public static VariableSelectionStrategy<VAR, VAL> mrvDeg<VAR, VAL>() where VAR : Variable
        {
            return new MrvDegHeuristic<VAR, VAL>();
        }

        /** Orders the values by the least constraining value heuristic. */
        public static ValueOrderingStrategy<VAR, VAL> lcv<VAR, VAL>() where VAR : Variable
        {
            return new LcvHeuristic<VAR, VAL>();
        }
    }

    public interface VariableSelectionStrategy<VAR, VAL> where VAR : Variable
    {
        List<VAR> apply(CSP<VAR, VAL> csp, List<VAR> vars);
    }

    public interface ValueOrderingStrategy<VAR, VAL> where VAR : Variable
    {
        List<VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var);
    }

    /**
     * Implements the minimum-remaining-values heuristic: it returns the
     * variables with the fewest values left in their domains.
     */
    public class MrvHeuristic<VAR, VAL> : VariableSelectionStrategy<VAR, VAL> where VAR : Variable
    {
        public List<VAR> apply(CSP<VAR, VAL> csp, List<VAR> vars)
        {
            List<VAR> result = new List<VAR>();
            int minValues = int.MaxValue;
            foreach (VAR var in vars)
            {
                int values = csp.getDomain(var).size();
                if (values < minValues)
                {
                    result.Clear();
                    minValues = values;
                }
                if (values == minValues)
                {
                    result.Add(var);
                }
            }
            return result;
        }
    }

    /**
     * Implements the degree heuristic: it returns the variables which are
     * involved in the largest number of constraints.
     */
    public class DegHeuristic<VAR, VAL> : VariableSelectionStrategy<VAR, VAL> where VAR : Variable
    {
        public List<VAR> apply(CSP<VAR, VAL> csp, List<VAR> vars)
        {
            List<VAR> result = new List<VAR>();
            int maxDegree = -1;
            foreach (VAR var in vars)
            {
                int degree = csp.getConstraints(var).Count;
                if (degree > maxDegree)
                {
                    result.Clear();
                    maxDegree = degree;
                }
                if (degree == maxDegree)
                {
                    result.Add(var);
                }
            }
            return result;
        }
    }

    /** MRV with the degree heuristic as tie-breaker. */
    public class MrvDegHeuristic<VAR, VAL> : VariableSelectionStrategy<VAR, VAL> where VAR : Variable
    {
        public List<VAR> apply(CSP<VAR, VAL> csp, List<VAR> vars)
        {
            return new DegHeuristic<VAR, VAL>().apply(csp, new MrvHeuristic<VAR, VAL>().apply(csp, vars));
        }
    }

    /**
     * Implements the least constraining value heuristic: it orders the values by
     * the number of values they rule out for the neighboring unassigned
     * variables, the ties keeping their order in the domain.
     */
    public class LcvHeuristic<VAR, VAL> : ValueOrderingStrategy<VAR, VAL> where VAR : Variable
    {
        public List<VAL> apply(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var)
        {
            // OrderBy is a stable sort
            return csp.getDomain(var).OrderBy(value => countLostValues(csp, assignment, var, value)).ToList();
        }

        private int countLostValues(CSP<VAR, VAL> csp, Assignment<VAR, VAL> assignment, VAR var, VAL value)
        {
            int result = 0;
            Assignment<VAR, VAL> assign = new Assignment<VAR, VAL>();
            assign.add(var, value);
            foreach (Constraint<VAR, VAL> constraint in csp.getConstraints(var))
            {
                if (constraint.getScope().Count == 2)
                {
                    VAR neighbor = csp.getNeighbor(var, constraint);
                    if (!assignment.contains(neighbor))
                    {
                        foreach (VAL nValue in csp.getDomain(neighbor))
                        {
                            assign.add(neighbor, nValue);
                            if (!constraint.isSatisfiedWith(assign))
                            {
                                ++result;
                            }
                        }
                    }
                }
            }
            return result;
        }
    }
}
