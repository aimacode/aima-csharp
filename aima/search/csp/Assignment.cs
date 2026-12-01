using System.Text;

namespace aima.core.search.csp
{
    /**
     * An assignment assigns values to some or all variables of a CSP; the
     * variables are kept in the order in which they were assigned.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class Assignment<VAR, VAL> where VAR : Variable
    {
        // the variables in the order of assignment, and their values
        private readonly List<VAR> variables = new List<VAR>();
        private readonly Dictionary<VAR, VAL> variableToValueMap = new Dictionary<VAR, VAL>();

        public Assignment()
        {

        }

        private Assignment(Assignment<VAR, VAL> other)
        {
            variables = new List<VAR>(other.variables);
            variableToValueMap = new Dictionary<VAR, VAL>(other.variableToValueMap);
        }

        public List<VAR> getVariables()
        {
            return new List<VAR>(variables);
        }

        /** Returns the value of the variable, or the default of VAL if it is not assigned. */
        public VAL getValue(VAR var)
        {
            return variableToValueMap.GetValueOrDefault(var);
        }

        public bool tryGetValue(VAR var, out VAL value)
        {
            return variableToValueMap.TryGetValue(var, out value);
        }

        public void add(VAR var, VAL value)
        {
            if (!variableToValueMap.ContainsKey(var))
            {
                variables.Add(var);
            }
            variableToValueMap[var] = value;
        }

        public void remove(VAR var)
        {
            if (variableToValueMap.Remove(var))
            {
                variables.Remove(var);
            }
        }

        public bool contains(VAR var)
        {
            return variableToValueMap.ContainsKey(var);
        }

        /**
         * Returns true if this assignment does not violate any constraints of
         * <code>constraints</code>.
         */
        public bool isConsistent(List<Constraint<VAR, VAL>> constraints)
        {
            return constraints.All(cons => cons.isSatisfiedWith(this));
        }

        /** Returns true if this assignment assigns values to every variable of <code>vars</code>. */
        public bool isComplete(IEnumerable<VAR> vars)
        {
            return vars.All(contains);
        }

        /** Returns true if this assignment is consistent as well as complete with respect to the given CSP. */
        public bool isSolution(CSP<VAR, VAL> csp)
        {
            return isConsistent(csp.getConstraints()) && isComplete(csp.getVariables());
        }

        public Assignment<VAR, VAL> clone()
        {
            return new Assignment<VAR, VAL>(this);
        }

        public override String ToString()
        {
            StringBuilder result = new StringBuilder("{");
            foreach (VAR var in variables)
            {
                if (result.Length > 1)
                {
                    result.Append(", ");
                }
                result.Append(var).Append('=').Append(variableToValueMap.GetValueOrDefault(var));
            }
            result.Append('}');
            return result.ToString();
        }
    }
}
