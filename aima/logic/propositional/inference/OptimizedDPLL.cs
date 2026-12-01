using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.inference
{
    /**
     * A version of DPLL (Figure 7.17, see {@link DPLL}) that is faster in
     * practice: on each call it determines the value of every clause only
     * once, it drops the clauses already true in the model before looking for
     * pure symbols and unit clauses, and it updates the model in place,
     * undoing the assignment on backtracking, instead of copying it.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class OptimizedDPLL : DPLL
    {
        public OptimizedDPLL()
        {

        }

        /** OptimizedDPLL branching with the given heuristic (see {@link DPLL}). */
        public OptimizedDPLL(BranchingHeuristic branchingHeuristic) : base(branchingHeuristic)
        {

        }

        /**
         * DPLL(clauses, symbols, model)<br>
         *
         * @param clauses
         *            the set of clauses.
         * @param symbols
         *            a list of unassigned symbols.
         * @param model
         *            contains the values for assigned symbols.
         * @return true if the model is satisfiable under current assignments,
         *         false otherwise.
         */
        public override bool dpll(IReadOnlySet<Clause> clauses, List<PropositionSymbol> symbols, Model model)
        {
            // if every clause in clauses is true in model then return true
            // if some clause in clauses is false in model then return false
            // NOTE: for optimization reasons we only want to determine the
            // values of clauses once on each call to dpll
            bool allTrue = true;
            LinkedHashSet<Clause> unknownClauses = new LinkedHashSet<Clause>();
            foreach (Clause c in clauses)
            {
                bool? clauseValue = model.determineValue(c);
                if (clauseValue != true)
                {
                    allTrue = false;
                    if (clauseValue == false)
                    {
                        return false;
                    }
                    unknownClauses.Add(c);
                }
            }
            if (allTrue)
            {
                satisfyingModel = model.copy();
                return true;
            }

            // NOTE: Performance Optimization -
            // Going forward, algorithm can ignore clauses that are already
            // known to be true (reduces overhead on recursive calls and
            // simplifies findPureSymbols() and findUnitClauses() logic as they
            // can always assume unknown).
            clauses = unknownClauses;

            // P, value <- FIND-PURE-SYMBOL(symbols, clauses, model)
            Pair<PropositionSymbol, bool> pAndValue = findPureSymbol(symbols, clauses, model);
            // if P is non-null then
            if (pAndValue != null)
            {
                // return DPLL(clauses, symbols - P, model U {P = value})
                return callDPLL(clauses, minus(symbols, pAndValue.getFirst()), model,
                        pAndValue.getFirst(), pAndValue.getSecond());
            }

            // P, value <- FIND-UNIT-CLAUSE(clauses, model)
            pAndValue = findUnitClause(clauses, model);
            // if P is non-null then
            if (pAndValue != null)
            {
                // return DPLL(clauses, symbols - P, model U {P = value})
                return callDPLL(clauses, minus(symbols, pAndValue.getFirst()), model,
                        pAndValue.getFirst(), pAndValue.getSecond());
            }

            // P <- FIRST(symbols); rest <- REST(symbols)
            // (P and the value tried first come from the branching heuristic;
            // the clauses left here are all unknown)
            pAndValue = branchingHeuristic.choose(symbols, unknownClauses);
            PropositionSymbol p = pAndValue.getFirst();
            bool value = pAndValue.getSecond();
            List<PropositionSymbol> rest = minus(symbols, p);
            // return DPLL(clauses, rest, model U {P = true}) or
            // ...... DPLL(clauses, rest, model U {P = false})
            return callDPLL(clauses, rest, model, p, value)
                    || callDPLL(clauses, rest, model, p, !value);
        }

        // PROTECTED

        protected bool callDPLL(IReadOnlySet<Clause> clauses, List<PropositionSymbol> symbols, Model model,
                PropositionSymbol p, bool value)
        {
            // We update the model in place with the assignment p=value,
            bool result = dpll(clauses, symbols, model.unionInPlace(p, value));
            // as backtracking can occur during the recursive calls we
            // need to remove the assigned value before we pop back out from
            // this call.
            model.remove(p);
            return result;
        }

        // NOTE: no need to skip the clauses already true in the model, as dpll
        // has removed them up front.
        protected override Pair<PropositionSymbol, bool> findPureSymbol(List<PropositionSymbol> symbols,
                IReadOnlySet<Clause> clauses, Model model)
        {
            return findPureSymbol(symbols, clauses, model, false);
        }

        // NOTE: no need to skip the clauses already true in the model, as dpll
        // has removed them up front.
        protected override Pair<PropositionSymbol, bool> findUnitClause(IReadOnlySet<Clause> clauses, Model model)
        {
            return findUnitClause(clauses, model, false);
        }
    }
}
