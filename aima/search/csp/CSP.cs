namespace aima.core.search.csp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.<br>
     * <br>
     * A constraint satisfaction problem or CSP consists of three components, X,
     * D, and C:
     * <ul>
     * <li>X is a set of variables, {X1, ... ,Xn}.</li>
     * <li>D is a set of domains, {D1, ... ,Dn}, one for each variable.</li>
     * <li>C is a set of constraints that specify allowable combinations of
     * values.</li>
     * </ul>
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class CSP<VAR, VAL> where VAR : Variable
    {
        private readonly List<VAR> variables;
        private List<Domain<VAL>> domains;
        private readonly List<Constraint<VAR, VAL>> constraints;
        private readonly Dictionary<Variable, int> varIndexHash;
        private readonly Dictionary<Variable, List<Constraint<VAR, VAL>>> cnet;

        /** Creates a new CSP. */
        public CSP()
        {
            variables = new List<VAR>();
            domains = new List<Domain<VAL>>();
            constraints = new List<Constraint<VAR, VAL>>();
            varIndexHash = new Dictionary<Variable, int>();
            cnet = new Dictionary<Variable, List<Constraint<VAR, VAL>>>();
        }

        /** Creates a new CSP with the specified variables. */
        public CSP(List<VAR> vars) : this()
        {
            foreach (VAR var in vars)
            {
                addVariable(var);
            }
        }

        // shares everything but the list of domains
        private CSP(CSP<VAR, VAL> other)
        {
            variables = other.variables;
            domains = new List<Domain<VAL>>(other.domains);
            constraints = other.constraints;
            varIndexHash = other.varIndexHash;
            cnet = other.cnet;
        }

        /**
         * Adds a new variable only if its name is new; the domain is initially
         * empty.
         */
        protected void addVariable(VAR var)
        {
            if (varIndexHash.ContainsKey(var))
            {
                throw new ArgumentException("Variable with same name already exists.");
            }
            variables.Add(var);
            domains.Add(new Domain<VAL>(new List<VAL>()));
            varIndexHash[var] = variables.Count - 1;
            cnet[var] = new List<Constraint<VAR, VAL>>();
        }

        public List<VAR> getVariables()
        {
            return variables;
        }

        public int indexOf(Variable var)
        {
            if (!varIndexHash.TryGetValue(var, out int index))
            {
                throw new ArgumentException("Unknown variable " + var + ".");
            }
            return index;
        }

        public void setDomain(VAR var, Domain<VAL> domain)
        {
            domains[indexOf(var)] = domain;
        }

        public Domain<VAL> getDomain(Variable var)
        {
            return domains[indexOf(var)];
        }

        /**
         * Replaces the domain of the specified variable by a new domain, which
         * contains all values of the old domain except the specified value.
         */
        public bool removeValueFromDomain(VAR var, VAL value)
        {
            Domain<VAL> currDomain = getDomain(var);
            List<VAL> values = currDomain.Where(v => !EqualityComparer<VAL>.Default.Equals(v, value)).ToList();
            if (values.Count < currDomain.size())
            {
                setDomain(var, new Domain<VAL>(values));
                return true;
            }
            return false;
        }

        public void addConstraint(Constraint<VAR, VAL> constraint)
        {
            constraints.Add(constraint);
            foreach (VAR var in constraint.getScope())
            {
                getConstraints(var).Add(constraint);
            }
        }

        public bool removeConstraint(Constraint<VAR, VAL> constraint)
        {
            if (constraints.Remove(constraint))
            {
                foreach (VAR var in constraint.getScope())
                {
                    getConstraints(var).Remove(constraint);
                }
                return true;
            }
            return false;
        }

        public List<Constraint<VAR, VAL>> getConstraints()
        {
            return constraints;
        }

        /** Returns all constraints in which the specified variable participates. */
        public List<Constraint<VAR, VAL>> getConstraints(Variable var)
        {
            if (!cnet.TryGetValue(var, out List<Constraint<VAR, VAL>> result))
            {
                throw new ArgumentException("Unknown variable " + var + ".");
            }
            return result;
        }

        /**
         * Returns for binary constraints the other variable from the scope, and
         * null otherwise.
         */
        public VAR getNeighbor(VAR var, Constraint<VAR, VAL> constraint)
        {
            List<VAR> scope = constraint.getScope();
            if (scope.Count == 2)
            {
                if (var.Equals(scope[0]))
                {
                    return scope[1];
                }
                else if (var.Equals(scope[1]))
                {
                    return scope[0];
                }
            }
            return null;
        }

        /**
         * Returns the partial assignment implied by the current domains, which
         * assigns each variable with a single value in its domain to that value
         * (infer_assignment in aima-python).
         */
        public Assignment<VAR, VAL> inferAssignment()
        {
            Assignment<VAR, VAL> result = new Assignment<VAR, VAL>();
            for (int i = 0; i < variables.Count; i++)
            {
                if (domains[i].size() == 1)
                {
                    result.add(variables[i], domains[i].get(0));
                }
            }
            return result;
        }

        /**
         * Returns a copy which contains a copy of the domains list and is in all
         * other aspects a flat copy of this.
         */
        public CSP<VAR, VAL> copyDomains()
        {
            return new CSP<VAR, VAL>(this);
        }
    }
}
