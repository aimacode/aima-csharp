namespace aima.core.search.csp.examples
{
    /**
     * The n-queens problem as a CSP: variable Qi is the row (from 1 to n) of the
     * queen in column i, and two queens must be neither in the same row nor on the
     * same diagonal.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class NQueensCSP : CSP<Variable, int>
    {
        public NQueensCSP(int size)
        {
            for (int i = 0; i < size; i++)
            {
                addVariable(new Variable("Q" + (i + 1)));
            }
            Domain<int> positions = new Domain<int>(Enumerable.Range(1, size).ToList());
            foreach (Variable var in getVariables())
            {
                setDomain(var, positions);
            }
            for (int i = 0; i < size; i++)
            {
                Variable var1 = getVariables()[i];
                for (int j = i + 1; j < size; j++)
                {
                    Variable var2 = getVariables()[j];
                    addConstraint(new DiffNotEqualConstraint(var1, var2, 0));
                    addConstraint(new DiffNotEqualConstraint(var1, var2, j - i));
                }
            }
        }
    }
}
