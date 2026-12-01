using aima.core.logic.propositional.kb.data;

namespace aima.core.logic.propositional.inference
{
    /**
     * Basic interface to a SAT Solver.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public interface SATSolver
    {
        /**
         * Solve a given problem in CNF format.
         *
         * @param cnf
         *            a CNF representation of the problem to be solved.
         * @return a satisfiable model or null if it cannot be satisfied.
         */
        Model solve(IReadOnlySet<Clause> cnf);
    }
}
