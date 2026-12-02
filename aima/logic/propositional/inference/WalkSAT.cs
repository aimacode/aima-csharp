using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.inference
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 7.18 (3rd
     * Edition: Figure 7.18, page 263).<br>
     * <br>
     *
     * <pre>
     * <code>
     * function WALKSAT(clauses, p, max_flips) returns a satisfying model or failure
     *   inputs: clauses, a set of clauses in propositional logic
     *           p, the probability of choosing to do a "random walk" move, typically around 0.5
     *           max_flips, number of value flips allowed before giving up
     *
     *   model &larr; a random assignment of true/false to the symbols in clauses
     *   for each i = 1 to max_flips do
     *       if model satisfies clauses then return model
     *       clause &larr; a randomly selected clause from clauses that is false in model
     *       if RANDOM(0, 1) &le; p then
     *           flip the value in model of a randomly selected symbol from clause
     *       else flip whichever symbol in clause maximizes the number of satisfied clauses
     *   return failure
     * </code>
     * </pre>
     *
     * Figure 7.18 The WALKSAT algorithm for checking satisfiability by randomly
     * flipping the values of variables. Many versions of the algorithm exist.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class WalkSAT
    {
        /**
         * WALKSAT(clauses, p, max_flips)<br>
         *
         * @param clauses
         *            a set of clauses in propositional logic
         * @param p
         *            the probability of choosing to do a "random walk" move,
         *            typically around 0.5
         * @param maxFlips
         *            number of flips allowed before giving up. Note: a value
         *            &lt; 0 is interpreted as infinity.
         *
         * @return a satisfying model or failure (null).
         */
        public Model walkSAT(IReadOnlySet<Clause> clauses, double p, int maxFlips)
        {
            assertLegalProbability(p);
            // an empty clause is never satisfied, and has no symbol to flip
            if (clauses.Any(c => c.isFalse()))
            {
                return null;
            }

            // model <- a random assignment of true/false to the symbols in
            // clauses
            Model model = randomAssignmentToSymbolsInClauses(clauses);
            // for each i = 1 to max_flips do (Note: maxFlips < 0 means infinity)
            for (int i = 0; i < maxFlips || maxFlips < 0; i++)
            {
                // if model satisfies clauses then return model
                if (model.satisfies(clauses))
                {
                    return model;
                }

                // clause <- a randomly selected clause from clauses that is
                // false in model
                Clause clause = randomlySelectFalseClause(clauses, model);

                // if RANDOM(0, 1) <= p then
                if (random.NextDouble() <= p)
                {
                    // flip the value in model of a randomly selected symbol
                    // from clause
                    model = model.flip(randomlySelectSymbolFromClause(clause));
                }
                else
                {
                    // else flip whichever symbol in clause maximizes the number
                    // of satisfied clauses
                    model = flipSymbolInClauseMaximizesNumberSatisfiedClauses(clause, clauses, model);
                }
            }

            // return failure
            return null;
        }

        // SUPPORTING CODE

        private Random random = new Random();

        /**
         * Default Constructor.
         */
        public WalkSAT()
        {

        }

        /**
         * Constructor.
         *
         * @param random
         *            the random generator to be used by the algorithm.
         */
        public WalkSAT(Random random)
        {
            this.random = random;
        }

        // PROTECTED

        protected void assertLegalProbability(double p)
        {
            if (p < 0 || p > 1)
            {
                throw new ArgumentException("p is not a legal propbability value [0-1]: " + p);
            }
        }

        protected Model randomAssignmentToSymbolsInClauses(IReadOnlySet<Clause> clauses)
        {
            // Collect the symbols in clauses
            LinkedHashSet<PropositionSymbol> symbols = new LinkedHashSet<PropositionSymbol>();
            foreach (Clause c in clauses)
            {
                symbols.UnionWith(c.getSymbols());
            }

            // Make initial set of assignments
            Dictionary<PropositionSymbol, bool> values = new Dictionary<PropositionSymbol, bool>();
            foreach (PropositionSymbol symbol in symbols)
            {
                // a random assignment of true/false to the symbols in clauses
                values[symbol] = random.Next(2) == 1;
            }

            return new Model(values);
        }

        protected Clause randomlySelectFalseClause(IReadOnlySet<Clause> clauses, Model model)
        {
            // Collect the clauses that are false in the model
            List<Clause> falseClauses = new List<Clause>();
            foreach (Clause c in clauses)
            {
                if (model.determineValue(c) == false)
                {
                    falseClauses.Add(c);
                }
            }

            // a randomly selected clause from clauses that is false
            return falseClauses[random.Next(falseClauses.Count)];
        }

        protected PropositionSymbol randomlySelectSymbolFromClause(Clause clause)
        {
            // all the symbols in clause
            List<PropositionSymbol> symbols = new List<PropositionSymbol>(clause.getSymbols());

            // a randomly selected symbol from clause
            return symbols[random.Next(symbols.Count)];
        }

        protected Model flipSymbolInClauseMaximizesNumberSatisfiedClauses(Clause clause,
                IReadOnlySet<Clause> clauses, Model model)
        {
            Model result = model;

            // all the symbols in clause
            int maxClausesSatisfied = -1;
            foreach (PropositionSymbol symbol in clause.getSymbols())
            {
                // Note: each candidate is a flip of the given model, so that
                // exactly one symbol is flipped
                Model flippedModel = model.flip(symbol);
                int numberClausesSatisfied = 0;
                foreach (Clause c in clauses)
                {
                    if (flippedModel.determineValue(c) == true)
                    {
                        numberClausesSatisfied++;
                    }
                }
                // test if this symbol flip is the new maximum
                if (numberClausesSatisfied > maxClausesSatisfied)
                {
                    result = flippedModel;
                    maxClausesSatisfied = numberClausesSatisfied;
                    if (numberClausesSatisfied == clauses.Count)
                    {
                        // i.e. satisfies all clauses
                        break; // this is our goal.
                    }
                }
            }

            return result;
        }
    }
}
