using System.Text;

namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.2.6.<br>
     * <br>
     * A Sudoku puzzle (Sudoku in aima-python). The 81 cells of the 9x9 grid are
     * the variables, named "r&lt;row&gt;c&lt;column&gt;" with rows and columns from
     * 0 to 8, each holding a digit from 1 to 9; all the digits of a row, of a
     * column and of each of the nine 3x3 boxes are different, which is stated by
     * a binary not-equal constraint for each pair of cells sharing a unit. The
     * grid is given as a string where the digits 1-9 are filled cells, '.' or '0'
     * empty ones and the other characters are ignored.
     *
     * @author Donato Meoli
     */
    public class SudokuCSP : CSP<Variable, int>
    {
        public const String EASY1 = "..3.2.6..9..3.5..1..18.64....81.29..7.......8..67.82....26.95..8..2.3..9..5.1.3..";
        public const String HARDER1 = "4173698.5.3..........7......2.....6.....8.4......1.......6.3.7.5..2.....1.4......";

        public SudokuCSP(String grid)
        {
            List<char> squares = grid.Where(ch => char.IsDigit(ch) || ch == '.').ToList();
            if (squares.Count != 81)
            {
                throw new ArgumentException("Not a Sudoku grid: " + grid);
            }
            Domain<int> digits = new Domain<int>(Enumerable.Range(1, 9).ToList());
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 9; col++)
                {
                    Variable var = cell(row, col);
                    addVariable(var);
                    char ch = squares[9 * row + col];
                    setDomain(var, ch >= '1' && ch <= '9' ? new Domain<int>(ch - '0') : digits);
                }
            }
            for (int i = 0; i < 81; i++)
            {
                for (int j = i + 1; j < 81; j++)
                {
                    int r1 = i / 9, c1 = i % 9, r2 = j / 9, c2 = j % 9;
                    if (r1 == r2 || c1 == c2 || (r1 / 3 == r2 / 3 && c1 / 3 == c2 / 3))
                    {
                        addConstraint(new NotEqualConstraint<Variable, int>(cell(r1, c1), cell(r2, c2)));
                    }
                }
            }
        }

        /** Returns the variable of the cell in the given row and column. */
        public static Variable cell(int row, int col)
        {
            return new Variable("r" + row + "c" + col);
        }

        /** Returns the grid of the assignment, with '.' for the unassigned cells. */
        public String display(Assignment<Variable, int> assignment)
        {
            StringBuilder result = new StringBuilder();
            for (int row = 0; row < 9; row++)
            {
                if (row > 0 && row % 3 == 0)
                {
                    result.Append("------+-------+------\n");
                }
                for (int col = 0; col < 9; col++)
                {
                    if (col > 0)
                    {
                        result.Append(col % 3 == 0 ? " | " : " ");
                    }
                    result.Append(assignment.tryGetValue(cell(row, col), out int value) ? value.ToString() : ".");
                }
                result.Append('\n');
            }
            return result.ToString();
        }
    }
}
