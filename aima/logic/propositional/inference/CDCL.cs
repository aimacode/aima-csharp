using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;

namespace aima.core.logic.propositional.inference
{
    /**
     * Conflict-Driven Clause Learning, the SAT solver that the 4th edition
     * mentions in section 7.6.1 as the descendant of DPLL used by modern
     * solvers (J. P. Marques-Silva and K. A. Sakallah, "GRASP: A Search
     * Algorithm for Propositional Satisfiability", IEEE Transactions on
     * Computers 48, 1999), as cdcl_satisfiable of aima-python:
     *
     * <pre>
     * function CDCL(clauses) returns a model or failure
     *   dl &larr; 0
     *   loop
     *     if UNIT-PROPAGATION(clauses, model) finds a conflict then
     *       if dl = 0 then return failure
     *       dl, learnt, lbd &larr; CONFLICT-ANALYSIS(conflict)
     *       BACKJUMP(dl); add learnt to clauses; update the VSIDS scores
     *       if RESTART?(conflicts, restarts, lbds) then BACKJUMP(0)
     *     else
     *       if every symbol is assigned then return model
     *       dl &larr; dl + 1; assign the decision literal with the highest score
     * </pre>
     *
     * Unit propagation uses the two watched literals of
     * {@link TwoWLClauseDatabase}; the conflict analysis resolves the conflict
     * clause backwards along the implication graph (here the trail of the
     * assignments, each with its decision level and its antecedent clause)
     * until a single literal of the current decision level is left, the first
     * unique implication point (1UIP), and backjumps to the second highest
     * level of the learnt clause; the decisions follow the VSIDS scores of
     * Chaff (each literal of a learnt clause gains 1, then every score decays),
     * taking the symbol x maximizing S(x) + S(~x), true if S(x) &gt;= S(~x),
     * ties going to the symbol met first; the restarts follow a
     * {@link RestartStrategy}, and the literal block distance of a learnt clause
     * is its number of distinct decision levels.<br>
     * <br>
     * Unlike DPLL, the model returned assigns every symbol of the clauses.
     *
     * @author Donato Meoli
     */
    public class CDCL : SatisfiabilityChecker, SATSolver
    {
        private readonly double vsidsDecay;
        private readonly RestartStrategy restartStrategy;

        // the state of the last search
        private int numberOfConflicts;
        private int numberOfRestarts;

        // the state of the current search
        private TwoWLClauseDatabase db;
        private int[] assignment; // per variable: -1 unassigned, 1 true, 0 false
        private int[] level;
        private int[] reason; // antecedent clause, -1 for a decision
        private double[] scores; // per literal
        private List<int> trail;
        private List<int> trailLimits; // trail position where each level starts
        private int propagated;
        private int decisionLevel;

        /** CDCL with a VSIDS decay of 0.95 and no restarts. */
        public CDCL() : this(0.95, RestartStrategies.NO_RESTART)
        {

        }

        public CDCL(RestartStrategy restartStrategy) : this(0.95, restartStrategy)
        {

        }

        public CDCL(double vsidsDecay, RestartStrategy restartStrategy)
        {
            this.vsidsDecay = vsidsDecay;
            this.restartStrategy = restartStrategy;
        }

        public bool isSatisfiable(Sentence s)
        {
            return solve(ConvertToConjunctionOfClauses.apply(s).getClauses()) != null;
        }

        /** The number of conflicts met by the last call of solve. */
        public int getConflicts()
        {
            return numberOfConflicts;
        }

        /** The number of restarts made by the last call of solve. */
        public int getRestarts()
        {
            return numberOfRestarts - 1;
        }

        /**
         * @return a model of the clauses, which assigns all their symbols, or
         *         null if they are unsatisfiable.
         */
        public Model solve(IReadOnlySet<Clause> cnf)
        {
            // number the symbols, in the order they are met
            List<PropositionSymbol> symbols = new List<PropositionSymbol>();
            Dictionary<PropositionSymbol, int> index = new Dictionary<PropositionSymbol, int>();
            foreach (Clause c in cnf)
            {
                foreach (PropositionSymbol p in c.getSymbols())
                {
                    if (!p.isAlwaysTrue() && !p.isAlwaysFalse() && !index.ContainsKey(p))
                    {
                        index[p] = symbols.Count;
                        symbols.Add(p);
                    }
                }
            }
            int n = symbols.Count;
            db = new TwoWLClauseDatabase(n);
            assignment = Enumerable.Repeat(-1, n).ToArray();
            level = new int[n];
            reason = new int[n];
            scores = new double[2 * n];
            trail = new List<int>();
            trailLimits = new List<int>();
            propagated = 0;
            decisionLevel = 0;
            numberOfConflicts = 0;
            numberOfRestarts = 1;

            List<int> units = new List<int>();
            foreach (Clause c in cnf)
            {
                if (c.isTautology())
                {
                    continue;
                }
                if (c.isFalse())
                {
                    return null;
                }
                int[] lits = c.getLiterals()
                        .Select(l => TwoWLClauseDatabase.literal(index[l.getAtomicSentence()], l.isPositiveLiteral()))
                        .ToArray();
                int ci = db.add(lits);
                if (lits.Length == 1)
                {
                    units.Add(ci);
                }
            }
            foreach (int ci in units)
            {
                int l = db.getClause(ci)[0];
                int v = value(l);
                if (v == 0)
                {
                    return null;
                }
                if (v == -1)
                {
                    enqueue(l, ci);
                }
            }

            int sumLbd = 0;
            List<int> queueLbd = new List<int>();
            while (true)
            {
                int conflict = unitPropagation();
                if (conflict >= 0)
                {
                    if (decisionLevel == 0)
                    {
                        return null;
                    }
                    numberOfConflicts++;
                    int[] learnt = conflictAnalysis(conflict, out int backjumpLevel, out int lbd);
                    queueLbd.Add(lbd);
                    sumLbd += lbd;
                    backjump(backjumpLevel);
                    int li = db.add(learnt);
                    enqueue(learnt[0], li);
                    foreach (int l in learnt)
                    {
                        scores[l] += 1;
                    }
                    for (int l = 0; l < scores.Length; l++)
                    {
                        scores[l] *= vsidsDecay;
                    }
                    if (restartStrategy.restart(numberOfConflicts, numberOfRestarts, queueLbd, sumLbd))
                    {
                        backjump(0);
                        queueLbd.Clear();
                        numberOfRestarts++;
                    }
                }
                else
                {
                    int decision = decisionLiteral();
                    if (decision < 0)
                    {
                        Model model = new Model();
                        for (int v = 0; v < n; v++)
                        {
                            model = model.unionInPlace(symbols[v], assignment[v] == 1);
                        }
                        return model;
                    }
                    decisionLevel++;
                    trailLimits.Add(trail.Count);
                    enqueue(decision, -1);
                }
            }
        }

        // PRIVATE

        private int value(int literal)
        {
            int a = assignment[TwoWLClauseDatabase.variable(literal)];
            if (a == -1)
            {
                return -1;
            }
            return TwoWLClauseDatabase.isPositive(literal) ? a : 1 - a;
        }

        private void enqueue(int literal, int antecedent)
        {
            int v = TwoWLClauseDatabase.variable(literal);
            assignment[v] = TwoWLClauseDatabase.isPositive(literal) ? 1 : 0;
            level[v] = decisionLevel;
            reason[v] = antecedent;
            trail.Add(literal);
        }

        // Boolean constraint propagation: the index of a clause in conflict, or -1.
        private int unitPropagation()
        {
            while (propagated < trail.Count)
            {
                int p = trail[propagated++];
                int conflict = db.propagate(TwoWLClauseDatabase.negate(p), value, enqueue);
                if (conflict >= 0)
                {
                    return conflict;
                }
            }
            return -1;
        }

        // The unassigned literal with the highest VSIDS score, or -1.
        private int decisionLiteral()
        {
            int best = -1;
            double bestScore = double.NegativeInfinity;
            for (int v = 0; v < assignment.Length; v++)
            {
                if (assignment[v] != -1)
                {
                    continue;
                }
                double s = scores[TwoWLClauseDatabase.literal(v, true)] + scores[TwoWLClauseDatabase.literal(v, false)];
                if (s > bestScore)
                {
                    bestScore = s;
                    best = v;
                }
            }
            if (best < 0)
            {
                return -1;
            }
            bool positive = scores[TwoWLClauseDatabase.literal(best, true)]
                    >= scores[TwoWLClauseDatabase.literal(best, false)];
            return TwoWLClauseDatabase.literal(best, positive);
        }

        /**
         * The 1UIP scheme: resolves the conflict clause with the antecedents of
         * its literals of the current level, latest first, until one literal of
         * this level is left. The learnt clause has the negation of the UIP
         * first and a literal of the backjump level second, its watched
         * literals after the backjump.
         */
        private int[] conflictAnalysis(int conflict, out int backjumpLevel, out int lbd)
        {
            bool[] seen = new bool[assignment.Length];
            List<int> learnt = new List<int> { -1 };
            int pathCount = 0;
            int p = -1;
            int next = trail.Count - 1;
            int clause = conflict;
            do
            {
                foreach (int q in db.getClause(clause))
                {
                    int v = TwoWLClauseDatabase.variable(q);
                    if (p != -1 && v == TwoWLClauseDatabase.variable(p))
                    {
                        continue;
                    }
                    if (!seen[v] && level[v] > 0)
                    {
                        seen[v] = true;
                        if (level[v] >= decisionLevel)
                        {
                            pathCount++;
                        }
                        else
                        {
                            learnt.Add(q);
                        }
                    }
                }
                // the latest assigned literal taking part in the resolution
                while (!seen[TwoWLClauseDatabase.variable(trail[next])])
                {
                    next--;
                }
                p = trail[next];
                next--;
                clause = reason[TwoWLClauseDatabase.variable(p)];
                seen[TwoWLClauseDatabase.variable(p)] = false;
                pathCount--;
            } while (pathCount > 0);
            learnt[0] = TwoWLClauseDatabase.negate(p);

            // backjump to the second highest level, kept in the second position
            backjumpLevel = 0;
            int second = 1;
            for (int i = 1; i < learnt.Count; i++)
            {
                int li = level[TwoWLClauseDatabase.variable(learnt[i])];
                if (li > backjumpLevel)
                {
                    backjumpLevel = li;
                    second = i;
                }
            }
            if (learnt.Count > 1)
            {
                int tmp = learnt[1];
                learnt[1] = learnt[second];
                learnt[second] = tmp;
            }
            lbd = learnt.Select(lit => level[TwoWLClauseDatabase.variable(lit)]).Distinct().Count();
            return learnt.ToArray();
        }

        // Undoes the assignments of the levels above the given one.
        private void backjump(int toLevel)
        {
            if (decisionLevel <= toLevel)
            {
                return;
            }
            int start = trailLimits[toLevel];
            for (int i = trail.Count - 1; i >= start; i--)
            {
                assignment[TwoWLClauseDatabase.variable(trail[i])] = -1;
            }
            trail.RemoveRange(start, trail.Count - start);
            trailLimits.RemoveRange(toLevel, trailLimits.Count - toLevel);
            propagated = trail.Count;
            decisionLevel = toLevel;
        }
    }
}
