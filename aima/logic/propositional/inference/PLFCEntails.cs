using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;

namespace aima.core.logic.propositional.inference
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 7.15 (3rd
     * Edition: Figure 7.15, page 258).<br>
     * <br>
     *
     * <pre>
     * <code>
     * function PL-FC-ENTAILS?(KB, q) returns true or false
     *   inputs: KB, the knowledge base, a set of propositional definite clauses
     *           q, the query, a proposition symbol
     *   count &larr; a table, where count[c] is initially the number of symbols in clause c's premise
     *   inferred &larr; a table, where inferred[s] is initially false for all symbols
     *   queue &larr; a queue of symbols, initially symbols known to be true in KB
     *
     *   while queue is not empty do
     *     p &larr; POP(queue)
     *     if p = q then return true
     *     if inferred[p] = false then
     *        inferred[p] &larr; true
     *        for each clause c in KB where p is in c.PREMISE do
     *            decrement count[c]
     *            if count[c] = 0 then add c.CONCLUSION to queue
     *   return false
     * </code>
     * </pre>
     *
     * Figure 7.15 The forward-chaining algorithm for propositional logic. The
     * <i>agenda</i> keeps track of symbols known to be true but not yet
     * "processed." The <i>count</i> table keeps track of how many premises of
     * each implication are not yet proven. Whenever a new symbol p from the
     * agenda is processed, the count is reduced by one for each implication in
     * whose premise p appears (easily identified in constant time with
     * appropriate indexing.) If a count reaches zero, all the premises of the
     * implication are known, so its conclusion can be added to the agenda.
     * Finally, we need to keep track of which symbols have been processed; a
     * symbol that is already in the set of inferred symbols need not be added
     * to the agenda again. This avoids redundant work and prevents loops caused
     * by implications such as P &rArr; Q and Q &rArr; P.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class PLFCEntails
    {
        /**
         * PL-FC-ENTAILS?(KB, q)<br>
         * The forward-chaining algorithm for propositional logic.
         *
         * @param kb
         *            the knowledge base, a set of propositional definite
         *            clauses.
         * @param q
         *            q, the query, a proposition symbol
         * @return true if KB |= q, false otherwise.
         * @throws ArgumentException
         *             if KB contains any non-definite clauses.
         */
        public bool isEntailed(KnowledgeBase kb, PropositionSymbol q)
        {
            // the clauses of KB, in the order in which they were told
            List<Clause> clauses = initializeClauses(kb);
            // count <- a table, where count[c] is the number of symbols in c's
            // premise
            Dictionary<Clause, int> count = initializeCount(clauses);
            // inferred <- a table, where inferred[s] is initially false for all
            // symbols
            Dictionary<PropositionSymbol, bool> inferred = initializeInferred(kb);
            // queue <- a queue of symbols, initially symbols known to be true in
            // KB
            Queue<PropositionSymbol> agenda = initializeAgenda(clauses);
            // Note: an index for p to the clauses where p appears in the premise
            Dictionary<PropositionSymbol, List<Clause>> pToClausesWithPInPremise = initializeIndex(clauses);
            // while queue is not empty do
            while (agenda.Count != 0)
            {
                // p <- Pop(queue)
                PropositionSymbol p = agenda.Dequeue();
                // if p = q then return true
                if (p.Equals(q))
                {
                    return true;
                }
                // if inferred[p] = false then
                if (!inferred.GetValueOrDefault(p, false))
                {
                    // inferred[p] <- true
                    inferred[p] = true;
                    // for each clause c in KB where p is in c.PREMISE do
                    if (pToClausesWithPInPremise.TryGetValue(p, out List<Clause> clausesWithPInPremise))
                    {
                        foreach (Clause c in clausesWithPInPremise)
                        {
                            // decrement count[c]
                            count[c] = count[c] - 1;
                            // if count[c] = 0 then add c.CONCLUSION to queue
                            if (count[c] == 0)
                            {
                                agenda.Enqueue(conclusion(c));
                            }
                        }
                    }
                }
            }

            // return false
            return false;
        }

        // SUPPORTING CODE

        // PROTECTED

        protected List<Clause> initializeClauses(KnowledgeBase kb)
        {
            List<Clause> clauses = new List<Clause>(ConvertToConjunctionOfClauses.apply(kb.asSentence()).getClauses());
            foreach (Clause c in clauses)
            {
                if (!c.isDefiniteClause())
                {
                    throw new ArgumentException("Knowledge Base contains non-definite clauses:" + c);
                }
            }
            return clauses;
        }

        protected Dictionary<Clause, int> initializeCount(List<Clause> clauses)
        {
            // count <- a table, where count[c] is the number of symbols in c's
            // premise
            Dictionary<Clause, int> count = new Dictionary<Clause, int>();
            foreach (Clause c in clauses)
            {
                // Note: # of negative literals is equivalent to the number of
                // symbols in c's premise
                count[c] = c.getNumberNegativeLiterals();
            }
            return count;
        }

        protected Dictionary<PropositionSymbol, bool> initializeInferred(KnowledgeBase kb)
        {
            // inferred <- a table, where inferred[s] is initially false for all
            // symbols
            Dictionary<PropositionSymbol, bool> inferred = new Dictionary<PropositionSymbol, bool>();
            foreach (PropositionSymbol p in SymbolCollector.getSymbolsFrom(kb.asSentence()))
            {
                inferred[p] = false;
            }
            return inferred;
        }

        protected Queue<PropositionSymbol> initializeAgenda(List<Clause> clauses)
        {
            // queue <- a queue of symbols, initially symbols known to be true in
            // KB
            Queue<PropositionSymbol> agenda = new Queue<PropositionSymbol>();
            foreach (Clause c in clauses)
            {
                // No premise just a conclusion, then we know its true
                if (c.getNumberNegativeLiterals() == 0)
                {
                    agenda.Enqueue(conclusion(c));
                }
            }
            return agenda;
        }

        protected Dictionary<PropositionSymbol, List<Clause>> initializeIndex(List<Clause> clauses)
        {
            Dictionary<PropositionSymbol, List<Clause>> pToClausesWithPInPremise =
                    new Dictionary<PropositionSymbol, List<Clause>>();
            foreach (Clause c in clauses)
            {
                // Note: The negative symbols comprise the premise
                foreach (PropositionSymbol p in c.getNegativeSymbols())
                {
                    if (!pToClausesWithPInPremise.TryGetValue(p, out List<Clause> clausesWithPInPremise))
                    {
                        clausesWithPInPremise = new List<Clause>();
                        pToClausesWithPInPremise[p] = clausesWithPInPremise;
                    }
                    clausesWithPInPremise.Add(c);
                }
            }
            return pToClausesWithPInPremise;
        }

        protected PropositionSymbol conclusion(Clause c)
        {
            // Note: the conclusion is from the single positive
            // literal in the definite clause (which we are
            // restricted to).
            return c.getPositiveSymbols().First();
        }
    }
}
