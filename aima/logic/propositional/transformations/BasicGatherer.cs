using aima.core.logic.propositional.parsing;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.transformations
{
    /**
     * Super class of Visitors that are "read only" and gather information from an
     * existing parse tree .
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     *
     * @param <T>
     *            the type of elements to be gathered.
     */
    public abstract class BasicGatherer<T> : PLVisitor<ISet<T>, ISet<T>>
    {
        public virtual ISet<T> visitPropositionSymbol(PropositionSymbol s, ISet<T> arg)
        {
            return arg;
        }

        public virtual ISet<T> visitUnarySentence(ComplexSentence s, ISet<T> arg)
        {
            return union(arg, s.getSimplerSentence(0).accept(this, arg));
        }

        public virtual ISet<T> visitBinarySentence(ComplexSentence s, ISet<T> arg)
        {
            ISet<T> termunion = union(s.getSimplerSentence(0).accept(this, arg),
                    s.getSimplerSentence(1).accept(this, arg));
            return union(arg, termunion);
        }

        // PROTECTED

        // The union of two sets, keeping the order in which the elements were met.
        protected static ISet<T> union(ISet<T> s1, ISet<T> s2)
        {
            if (s1 == s2)
            {
                return s1;
            }
            LinkedHashSet<T> result = new LinkedHashSet<T>(s1);
            result.UnionWith(s2);
            return result;
        }
    }
}
