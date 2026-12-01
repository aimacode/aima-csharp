using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.logic.propositional.transformations;
using aima.core.util;

namespace aima.core.logic.propositional.kb
{
    /**
     * A knowledge base of sentences in propositional logic, which keeps also
     * their conjunctive normal form and the set of their proposition symbols.
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class KnowledgeBase
    {
        private readonly List<Sentence> sentences = new List<Sentence>();
        private ConjunctionOfClauses asCNFClauses = new ConjunctionOfClauses(new List<Clause>());
        private readonly LinkedHashSet<PropositionSymbol> symbols = new LinkedHashSet<PropositionSymbol>();
        private readonly PLParser parser = new PLParser();

        /**
         * Adds the specified sentence to the knowledge base.
         *
         * @param aSentence
         *            a fact to be added to the knowledge base.
         */
        public void tell(String aSentence)
        {
            tell(parser.parse(aSentence));
        }

        /**
         * Adds the specified sentence to the knowledge base.
         *
         * @param aSentence
         *            a fact to be added to the knowledge base.
         */
        public void tell(Sentence aSentence)
        {
            if (!(sentences.Contains(aSentence)))
            {
                sentences.Add(aSentence);
                asCNFClauses = asCNFClauses.extend(ConvertToConjunctionOfClauses.apply(aSentence).getClauses());
                symbols.UnionWith(SymbolCollector.getSymbolsFrom(aSentence));
            }
        }

        /**
         * Each time the agent program is called, it TELLS the knowledge base
         * what it perceives.
         *
         * @param percepts
         *            what the agent perceives
         */
        public void tellAll(String[] percepts)
        {
            foreach (String percept in percepts)
            {
                tell(percept);
            }
        }

        /**
         * Returns the number of sentences in the knowledge base.
         *
         * @return the number of sentences in the knowledge base.
         */
        public int size()
        {
            return sentences.Count;
        }

        /**
         * Returns the list of sentences in the knowledge base chained together
         * as a single sentence.
         *
         * @return the list of sentences in the knowledge base chained together
         *         as a single sentence.
         */
        public Sentence asSentence()
        {
            return Sentence.newConjunction(sentences);
        }

        /**
         * @return a Conjunctive Normal Form (CNF) representation of the
         *         Knowledge Base.
         */
        public IReadOnlySet<Clause> asCNF()
        {
            return asCNFClauses.getClauses();
        }

        /**
         * @return a unique set of the symbols currently contained in the
         *         Knowledge Base.
         */
        public IReadOnlySet<PropositionSymbol> getSymbols()
        {
            return symbols;
        }

        /**
         * Returns the answer to the specified question using the TT-Entails
         * algorithm.
         *
         * @param queryString
         *            a question to ASK the knowledge base
         *
         * @return the answer to the specified question using the TT-Entails
         *         algorithm.
         */
        public bool askWithTTEntails(String queryString)
        {
            Sentence alpha = new PLParser().parse(queryString);
            return new TTEntails().isEntailed(this, alpha);
        }

        public override String ToString()
        {
            return sentences.Count == 0 ? "" : asSentence().ToString();
        }

        /**
         * Returns the list of sentences in the knowledge base.
         *
         * @return the list of sentences in the knowledge base.
         */
        public IReadOnlyList<Sentence> getSentences()
        {
            return sentences;
        }
    }
}
