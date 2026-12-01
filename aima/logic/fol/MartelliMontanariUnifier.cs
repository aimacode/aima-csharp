using aima.core.logic.fol.parsing.ast;
using aima.core.util;

namespace aima.core.logic.fol
{
    /**
     * The rule-based unification algorithm of A. Martelli and U. Montanari, "An
     * Efficient Unification Algorithm", ACM Transactions on Programming
     * Languages and Systems 4(2), 1982, as unify_mm of aima-python: an
     * alternative to UNIFY (Figure 9.1, see {@link Unifier}) that rewrites a
     * set of equations until it is in solved form, by the rules
     * <ul>
     * <li>(a) t = x, t not a variable, is rewritten as x = t;</li>
     * <li>(b) x = x is deleted;</li>
     * <li>(c) f(s1, ..., sn) = f(t1, ..., tn) is replaced by s1 = t1, ..., sn =
     * tn (term reduction), and f(...) = g(...) is a failure;</li>
     * <li>(d) x = t, x not in t, replaces x by t in every other equation
     * (variable elimination), and x = t with x in t is a failure (occur
     * check).</li>
     * </ul>
     * The solved form, returned as a substitution, is idempotent: no variable
     * it binds occurs in a term it binds.
     *
     * @author Donato Meoli
     */
    public class MartelliMontanariUnifier
    {
        private static readonly SubstVisitor substVisitor = new SubstVisitor();
        private readonly VariableCollector variableCollector = new VariableCollector();

        public MartelliMontanariUnifier()
        {

        }

        /**
         * @return the most general unifier of x and y, or null if they do not
         *         unify.
         */
        public Dictionary<Variable, Term> unify(FOLNode x, FOLNode y)
        {
            return unify(x, y, new Dictionary<Variable, Term>());
        }

        /**
         * @return the most general unifier of x and y that extends theta (whose
         *         bindings are taken as further equations), or null.
         */
        public Dictionary<Variable, Term> unify(FOLNode x, FOLNode y, Dictionary<Variable, Term> theta)
        {
            if (theta == null)
            {
                return null;
            }
            Stack<Pair<FOLNode, FOLNode>> equations = new Stack<Pair<FOLNode, FOLNode>>();
            foreach (KeyValuePair<Variable, Term> e in theta)
            {
                equations.Push(new Pair<FOLNode, FOLNode>(e.Key, e.Value));
            }
            equations.Push(new Pair<FOLNode, FOLNode>(x, y));
            Dictionary<Variable, Term> solved = new Dictionary<Variable, Term>();
            while (equations.Count > 0)
            {
                Pair<FOLNode, FOLNode> eq = equations.Pop();
                FOLNode s = apply(solved, eq.getFirst());
                FOLNode t = apply(solved, eq.getSecond());
                if (s.Equals(t))
                {
                    // (b) delete
                    continue;
                }
                if (!(s is Variable) && t is Variable)
                {
                    // (a) orient
                    FOLNode tmp = s;
                    s = t;
                    t = tmp;
                }
                if (s is Variable)
                {
                    Variable v = (Variable)s;
                    // (d) occur check and variable elimination
                    if (!(t is Term) || occurs(v, (Term)t))
                    {
                        return null;
                    }
                    eliminate(solved, v, (Term)t);
                    continue;
                }
                // (c) term reduction, or failure on different symbols
                if (!s.isCompound() || !t.isCompound() || !s.getSymbolicName().Equals(t.getSymbolicName()))
                {
                    return null;
                }
                List<FOLNode> sArgs = s.getArgs();
                List<FOLNode> tArgs = t.getArgs();
                if (s.GetType() != t.GetType() || sArgs.Count != tArgs.Count)
                {
                    return null;
                }
                for (int i = sArgs.Count - 1; i >= 0; i--)
                {
                    equations.Push(new Pair<FOLNode, FOLNode>(sArgs[i], tArgs[i]));
                }
            }
            return solved;
        }

        // PRIVATE

        private static FOLNode apply(Dictionary<Variable, Term> theta, FOLNode x)
        {
            if (theta.Count > 0 && x is Term)
            {
                return substVisitor.subst(theta, (Term)x);
            }
            return x;
        }

        private bool occurs(Variable v, Term t)
        {
            return variableCollector.collectAllVariables(t).Contains(v);
        }

        // x = t replaces x by t in the solved equations, and joins them.
        private static void eliminate(Dictionary<Variable, Term> solved, Variable x, Term t)
        {
            Dictionary<Variable, Term> binding = new Dictionary<Variable, Term> { { x, t } };
            foreach (Variable k in solved.Keys.ToList())
            {
                solved[k] = substVisitor.subst(binding, solved[k]);
            }
            solved[x] = t;
        }
    }
}
