using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.inference
{
    /**
     * The branching rule of DPLL (Figure 7.17): the symbol on which DPLL
     * branches, once neither a pure symbol nor a unit clause is left, and the
     * value it tries first.
     *
     * @author Donato Meoli
     */
    public interface BranchingHeuristic
    {
        /**
         * @param symbols
         *            the symbols not yet assigned (never empty).
         * @param clauses
         *            the clauses whose value is still unknown in the model.
         * @return the symbol to branch on and the value to try first.
         */
        Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols, IReadOnlyCollection<Clause> clauses);
    }

    /**
     * The branching heuristics of aima-python for DPLL (Figure 7.17), all
     * literal-counting rules from the SAT literature (see, e.g., J. P.
     * Marques-Silva, "The Impact of Branching Heuristics in Propositional
     * Satisfiability Algorithms", EPIA 1999):
     * <ul>
     * <li>NO_BRANCHING: the first symbol, tried true (the rule of the book);</li>
     * <li>MOMS: Maximum Occurrences in clauses of Minimum Size;</li>
     * <li>MOMSF: the variant of MOMS maximizing (f(x) + f(~x)) 2^k + f(x) f(~x);</li>
     * <li>POSIT: Freeman's version of MOMS, J. W. Freeman, "Improvements to
     * Propositional Satisfiability Search Algorithms", PhD thesis, 1995;</li>
     * <li>ZM: Zabih and McAllester's version of MOMS, which counts only the
     * negative occurrences;</li>
     * <li>DLIS and DLCS: Dynamic Largest Individual (Combined) Sum;</li>
     * <li>JW and JW2: the one- and two-sided Jeroslow-Wang rules, R. G.
     * Jeroslow and J. Wang, "Solving propositional satisfiability problems",
     * Annals of Mathematics and Artificial Intelligence 1, 1990.</li>
     * </ul>
     * As in aima-python, the clauses of minimum size of the MOMS rules count a
     * unit clause as a clause of size 2, and ties go to the symbol that comes
     * first in the list of symbols.
     */
    public static class BranchingHeuristics
    {
        public static readonly BranchingHeuristic NO_BRANCHING = new NoBranching();
        public static readonly BranchingHeuristic MOMS = new Moms();
        public static readonly BranchingHeuristic MOMSF = new Momsf(0);
        public static readonly BranchingHeuristic POSIT = new Posit();
        public static readonly BranchingHeuristic ZM = new Zm();
        public static readonly BranchingHeuristic DLIS = new Dlis();
        public static readonly BranchingHeuristic DLCS = new Dlcs();
        public static readonly BranchingHeuristic JW = new Jw();
        public static readonly BranchingHeuristic JW2 = new Jw2();

        /** All the heuristics above, in this order. */
        public static IReadOnlyList<BranchingHeuristic> all()
        {
            return new List<BranchingHeuristic> { NO_BRANCHING, MOMS, MOMSF, POSIT, ZM, DLIS, DLCS, JW, JW2 };
        }

        /** The MOMSF rule with the given exponent k. */
        public static BranchingHeuristic momsf(int k)
        {
            return new Momsf(k);
        }

        // The clauses of minimum size, a unit clause counting as one of size 2.
        public static List<Clause> minClauses(IReadOnlyCollection<Clause> clauses)
        {
            int minLen = clauses.Count == 0 ? 2 : clauses.Min(c => c.getNumberLiterals());
            int size = minLen > 1 ? minLen : 2;
            return clauses.Where(c => c.getNumberLiterals() == size).ToList();
        }

        // The (weighted) number of occurrences of each literal in clauses.
        private static Dictionary<Literal, double> literalScores(IEnumerable<Clause> clauses, bool jeroslowWang)
        {
            Dictionary<Literal, double> scores = new Dictionary<Literal, double>();
            foreach (Clause c in clauses)
            {
                double weight = jeroslowWang ? Math.Pow(2, -c.getNumberLiterals()) : 1.0;
                foreach (Literal l in c.getLiterals())
                {
                    scores[l] = scores.GetValueOrDefault(l, 0.0) + weight;
                }
            }
            return scores;
        }

        private static double score(Dictionary<Literal, double> scores, PropositionSymbol p, bool positive)
        {
            return scores.GetValueOrDefault(new Literal(p, positive), 0.0);
        }

        // The first symbol with the highest key.
        private static PropositionSymbol argmax(List<PropositionSymbol> symbols, Func<PropositionSymbol, double> key)
        {
            PropositionSymbol best = symbols[0];
            double bestKey = key(best);
            foreach (PropositionSymbol p in symbols)
            {
                double k = key(p);
                if (k > bestKey)
                {
                    best = p;
                    bestKey = k;
                }
            }
            return best;
        }

        // The symbol maximizing f(x) + f(~x) (with a combined key), true if f(x) >= f(~x).
        private static Pair<PropositionSymbol, bool> signed(List<PropositionSymbol> symbols,
                Dictionary<Literal, double> scores, Func<PropositionSymbol, double> key)
        {
            PropositionSymbol p = argmax(symbols, key);
            return new Pair<PropositionSymbol, bool>(p, score(scores, p, true) >= score(scores, p, false));
        }

        private class NoBranching : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                return new Pair<PropositionSymbol, bool>(symbols[0], true);
            }

            public override String ToString()
            {
                return "no_branching_heuristic";
            }
        }

        private class Moms : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                // occurrences of the symbol, whatever its sign
                Dictionary<PropositionSymbol, double> scores = new Dictionary<PropositionSymbol, double>();
                foreach (Clause c in minClauses(clauses))
                {
                    foreach (PropositionSymbol p in c.getSymbols())
                    {
                        scores[p] = scores.GetValueOrDefault(p, 0.0) + 1;
                    }
                }
                return new Pair<PropositionSymbol, bool>(
                        argmax(symbols, p => scores.GetValueOrDefault(p, 0.0)), true);
            }

            public override String ToString()
            {
                return "moms";
            }
        }

        private class Momsf : BranchingHeuristic
        {
            private readonly int k;

            public Momsf(int k)
            {
                this.k = k;
            }

            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(minClauses(clauses), false);
                return signed(symbols, scores, p => (score(scores, p, true) + score(scores, p, false)) * Math.Pow(2, k)
                        + score(scores, p, true) * score(scores, p, false));
            }

            public override String ToString()
            {
                return "momsf(k=" + k + ")";
            }
        }

        private class Posit : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(minClauses(clauses), false);
                return signed(symbols, scores, p => score(scores, p, true) + score(scores, p, false));
            }

            public override String ToString()
            {
                return "posit";
            }
        }

        private class Zm : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(minClauses(clauses), false);
                return new Pair<PropositionSymbol, bool>(argmax(symbols, p => score(scores, p, false)), true);
            }

            public override String ToString()
            {
                return "zm";
            }
        }

        private class Dlis : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(clauses, false);
                return signed(symbols, scores, p => score(scores, p, true));
            }

            public override String ToString()
            {
                return "dlis";
            }
        }

        private class Dlcs : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(clauses, false);
                return signed(symbols, scores, p => score(scores, p, true) + score(scores, p, false));
            }

            public override String ToString()
            {
                return "dlcs";
            }
        }

        private class Jw : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<PropositionSymbol, double> scores = new Dictionary<PropositionSymbol, double>();
                foreach (Clause c in clauses)
                {
                    foreach (PropositionSymbol p in c.getSymbols())
                    {
                        scores[p] = scores.GetValueOrDefault(p, 0.0) + Math.Pow(2, -c.getNumberLiterals());
                    }
                }
                return new Pair<PropositionSymbol, bool>(
                        argmax(symbols, p => scores.GetValueOrDefault(p, 0.0)), true);
            }

            public override String ToString()
            {
                return "jw";
            }
        }

        private class Jw2 : BranchingHeuristic
        {
            public Pair<PropositionSymbol, bool> choose(List<PropositionSymbol> symbols,
                    IReadOnlyCollection<Clause> clauses)
            {
                Dictionary<Literal, double> scores = literalScores(clauses, true);
                return signed(symbols, scores, p => score(scores, p, true) + score(scores, p, false));
            }

            public override String ToString()
            {
                return "jw2";
            }
        }
    }
}
