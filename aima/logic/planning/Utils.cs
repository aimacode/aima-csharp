using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;

namespace aima.core.logic.planning
{
    /**
     * Utils for parsing planning problems.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public class Utils
    {
        /**
         * Parse a conjunction of literals, e.g. "At(C1,SFO)^~At(P1,SFO)", where
         * the terms in lower case are variables and the others constants.
         *
         * @param s
         *            the conjunction, with '^' between the literals and '~'
         *            before the negative ones.
         * @return the list of the literals, empty for the empty string.
         */
        public static List<Literal> parse(String s)
        {
            List<Literal> literals = new List<Literal>();
            s = new String(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (s.Length == 0)
            {
                return literals;
            }
            String[] tokens = s.Split('^');
            foreach (String token in tokens)
            {
                String[] terms = token.Split(new char[] { '(', ',', ')' }, StringSplitOptions.RemoveEmptyEntries);
                List<Term> literalTerms = new List<Term>();
                for (int i = 1; i < terms.Length; i++)
                {
                    String termString = terms[i];
                    Term term;
                    if (termString.Equals(termString.ToLower()))
                    {
                        term = new Variable(termString);
                    }
                    else
                    {
                        term = new Constant(termString);
                    }
                    literalTerms.Add(term);
                }

                String name = terms[0];
                bool negated = false;
                if (name[0] == '~')
                {
                    negated = true;
                    name = name.Substring(1);
                }
                literals.Add(new Literal(new Predicate(name, literalTerms), negated));
            }
            return literals;
        }
    }
}
