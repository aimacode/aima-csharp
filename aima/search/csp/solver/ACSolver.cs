namespace aima.core.search.csp.solver
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.2.2.<br>
     * <br>
     * Solves a CSP with generalized arc consistency (GAC) and domain splitting,
     * after Poole and Mackworth, Artificial Intelligence: Foundations of
     * Computational Agents, chapter 4, as in aima-python's csp.py
     * (ACSolver and ac_solver).<br>
     * <br>
     * A variable X is generalized arc consistent with an n-ary constraint if
     * every value of its domain is part of some tuple of values of the other
     * variables of the constraint which satisfies it. GAC keeps a to-do set of
     * (variable, constraint) pairs, popped as the {@link GacHeuristic} says (by
     * default sat_up); when the domain of X shrinks, the pairs (Z, C') of the
     * other constraints C' of X are added again. The domains are not those of the
     * CSP, which is left untouched, but maps from the variables to their domains.
     * If GAC leaves some domain with more than one value, the first such domain
     * is split in two halves and each half is solved in turn.
     *
     * @author Donato Meoli
     */
    public class ACSolver<VAR, VAL> : CspSolver<VAR, VAL> where VAR : Variable
    {
        private readonly GacHeuristic<VAR, VAL> heuristic;

        public ACSolver() : this(GacHeuristics.satUp<VAR, VAL>())
        {

        }

        public ACSolver(GacHeuristic<VAR, VAL> heuristic)
        {
            this.heuristic = heuristic;
        }

        public GacHeuristic<VAR, VAL> getHeuristic()
        {
            return heuristic;
        }

        /** Solves the CSP by GAC and domain splitting, or returns null if it has no solution (ac_solver). */
        public override Assignment<VAR, VAL> solve(CSP<VAR, VAL> csp)
        {
            return domainSplitting(csp, null, null);
        }

        /** Returns the map from the variables of the CSP to their current domains. */
        public static Dictionary<VAR, Domain<VAL>> getDomains(CSP<VAR, VAL> csp)
        {
            Dictionary<VAR, Domain<VAL>> result = new Dictionary<VAR, Domain<VAL>>();
            foreach (VAR var in csp.getVariables())
            {
                result[var] = csp.getDomain(var);
            }
            return result;
        }

        /**
         * Makes the domains generalized arc consistent.
         *
         * @param origDomains
         *            the domains, which are not changed (null for those of the CSP).
         * @param toDo
         *            the (variable, constraint) pairs to check (null for all).
         * @param domains
         *            the reduced domains.
         * @param checks
         *            the number of consistency checks performed.
         * @return false if some domain became empty, true otherwise.
         */
        public bool gac(CSP<VAR, VAL> csp, Dictionary<VAR, Domain<VAL>> origDomains,
            IEnumerable<(VAR variable, Constraint<VAR, VAL> constraint)> toDo,
            out Dictionary<VAR, Domain<VAL>> domains, out int checks)
        {
            domains = new Dictionary<VAR, Domain<VAL>>(origDomains ?? getDomains(csp));
            int numChecks = 0;
            ToDo queue = new ToDo(heuristic);
            if (toDo == null)
            {
                foreach (Constraint<VAR, VAL> constraint in csp.getConstraints())
                {
                    foreach (VAR var in constraint.getScope())
                    {
                        queue.add((var, constraint));
                    }
                }
            }
            else
            {
                foreach ((VAR variable, Constraint<VAR, VAL> constraint) pair in toDo)
                {
                    queue.add(pair);
                }
            }
            while (!queue.isEmpty())
            {
                (VAR xi, Constraint<VAR, VAL> constraint) = queue.pop();
                List<VAR> otherVars = constraint.getScope().Where(v => !v.Equals(xi)).ToList();
                Domain<VAL> domain = domains[xi];
                List<VAL> newValues = new List<VAL>();
                foreach (VAL val in domain)
                {
                    Assignment<VAR, VAL> env = new Assignment<VAR, VAL>();
                    env.add(xi, val);
                    if (anyHolds(domains, constraint, env, otherVars, 0, ref numChecks))
                    {
                        newValues.Add(val);
                    }
                }
                if (newValues.Count < domain.size())
                {
                    domains[xi] = new Domain<VAL>(newValues);
                    if (newValues.Count == 0)
                    {
                        checks = numChecks;
                        return false;
                    }
                    foreach ((VAR variable, Constraint<VAR, VAL> constraint) pair in newToDo(csp, xi, constraint))
                    {
                        queue.add(pair);
                    }
                }
            }
            checks = numChecks;
            return true;
        }

        /**
         * Returns the pairs (Z, C') to be checked again after the domain of var
         * has been reduced by the constraint (which may be null), i.e., those of
         * the other variables Z of the other constraints C' of var.
         */
        public List<(VAR variable, Constraint<VAR, VAL> constraint)> newToDo(CSP<VAR, VAL> csp, VAR var,
            Constraint<VAR, VAL> constraint)
        {
            List<(VAR variable, Constraint<VAR, VAL> constraint)> result = new List<(VAR variable, Constraint<VAR, VAL> constraint)>();
            HashSet<(VAR, Constraint<VAR, VAL>)> seen = new HashSet<(VAR, Constraint<VAR, VAL>)>();
            foreach (Constraint<VAR, VAL> nconst in csp.getConstraints(var))
            {
                if (nconst != constraint)
                {
                    foreach (VAR nvar in nconst.getScope())
                    {
                        if (!nvar.Equals(var) && seen.Add((nvar, nconst)))
                        {
                            result.Add((nvar, nconst));
                        }
                    }
                }
            }
            return result;
        }

        // true if the constraint holds for an assignment which extends env with
        // values of the domains of otherVars[ind..]; env is changed
        private static bool anyHolds(Dictionary<VAR, Domain<VAL>> domains, Constraint<VAR, VAL> constraint,
            Assignment<VAR, VAL> env, List<VAR> otherVars, int ind, ref int checks)
        {
            if (ind == otherVars.Count)
            {
                checks++;
                return constraint.isSatisfiedWith(env);
            }
            VAR var = otherVars[ind];
            foreach (VAL val in domains[var])
            {
                env.add(var, val);
                if (anyHolds(domains, constraint, env, otherVars, ind + 1, ref checks))
                {
                    return true;
                }
            }
            return false;
        }

        /**
         * Returns a solution of the CSP whose variables have the given domains (null
         * for those of the CSP), after checking again the given pairs (null for
         * all), or null if there is none.
         */
        public Assignment<VAR, VAL> domainSplitting(CSP<VAR, VAL> csp, Dictionary<VAR, Domain<VAL>> domains,
            IEnumerable<(VAR variable, Constraint<VAR, VAL> constraint)> toDo)
        {
            if (!gac(csp, domains, toDo, out Dictionary<VAR, Domain<VAL>> newDomains, out int checks))
            {
                return null;
            }
            // a variable outside every constraint may still have an empty domain
            if (csp.getVariables().Any(v => newDomains[v].isEmpty()))
            {
                return null;
            }
            VAR splitVar = csp.getVariables().FirstOrDefault(v => newDomains[v].size() > 1);
            if (splitVar == null)
            {
                Assignment<VAR, VAL> result = new Assignment<VAR, VAL>();
                foreach (VAR var in csp.getVariables())
                {
                    result.add(var, newDomains[var].get(0));
                }
                return result;
            }
            (Domain<VAL> dom1, Domain<VAL> dom2) = partitionDomain(newDomains[splitVar]);
            List<(VAR variable, Constraint<VAR, VAL> constraint)> splitToDo = newToDo(csp, splitVar, null);
            Dictionary<VAR, Domain<VAL>> newDoms1 = new Dictionary<VAR, Domain<VAL>>(newDomains);
            newDoms1[splitVar] = dom1;
            Assignment<VAR, VAL> solution = domainSplitting(csp, newDoms1, splitToDo);
            if (solution != null)
            {
                return solution;
            }
            Dictionary<VAR, Domain<VAL>> newDoms2 = new Dictionary<VAR, Domain<VAL>>(newDomains);
            newDoms2[splitVar] = dom2;
            return domainSplitting(csp, newDoms2, splitToDo);
        }

        /** Splits the domain into its first half and the rest (partition_domain). */
        public static (Domain<VAL> first, Domain<VAL> second) partitionDomain(Domain<VAL> domain)
        {
            List<VAL> values = domain.asList();
            int split = values.Count / 2;
            return (new Domain<VAL>(values.GetRange(0, split)),
                new Domain<VAL>(values.GetRange(split, values.Count - split)));
        }

        // the to-do set, whose pairs are popped by priority and then in FIFO order
        private class ToDo
        {
            private readonly GacHeuristic<VAR, VAL> heuristic;
            private readonly SortedDictionary<int, Queue<(VAR variable, Constraint<VAR, VAL> constraint)>> buckets =
                new SortedDictionary<int, Queue<(VAR variable, Constraint<VAR, VAL> constraint)>>();
            private readonly HashSet<(VAR, Constraint<VAR, VAL>)> elements = new HashSet<(VAR, Constraint<VAR, VAL>)>();

            public ToDo(GacHeuristic<VAR, VAL> heuristic)
            {
                this.heuristic = heuristic;
            }

            public void add((VAR variable, Constraint<VAR, VAL> constraint) pair)
            {
                if (elements.Add(pair))
                {
                    int priority = heuristic.priority(pair.variable, pair.constraint);
                    if (!buckets.TryGetValue(priority, out Queue<(VAR variable, Constraint<VAR, VAL> constraint)> bucket))
                    {
                        bucket = new Queue<(VAR variable, Constraint<VAR, VAL> constraint)>();
                        buckets[priority] = bucket;
                    }
                    bucket.Enqueue(pair);
                }
            }

            public (VAR variable, Constraint<VAR, VAL> constraint) pop()
            {
                int priority = buckets.Keys.First();
                Queue<(VAR variable, Constraint<VAR, VAL> constraint)> bucket = buckets[priority];
                (VAR variable, Constraint<VAR, VAL> constraint) result = bucket.Dequeue();
                if (bucket.Count == 0)
                {
                    buckets.Remove(priority);
                }
                elements.Remove(result);
                return result;
            }

            public bool isEmpty()
            {
                return elements.Count == 0;
            }
        }
    }
}
