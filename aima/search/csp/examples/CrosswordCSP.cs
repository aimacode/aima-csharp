namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.3.<br>
     * <br>
     * An n-ary CSP for a crossword puzzle (Crossword in aima-python, after Poole
     * and Mackworth, Artificial Intelligence: Foundations of Computational Agents,
     * chapter 4). The puzzle is a grid of rows where '_' marks a writable cell
     * and '*' a blocked one; each writable cell is a variable, named "p&lt;column&gt;_&lt;row&gt;",
     * whose domain holds the 26 lowercase letters, and each maximal run of two or
     * more cells, across or down, must spell one of the words.
     *
     * @author Donato Meoli
     */
    public class CrosswordCSP : NaryCSP<String>
    {
        public static readonly String[] CROSSWORD1 = { "___**", "_*_**", "____*", "_*_**", "**___", "**_**" };

        public static readonly String[] WORDS1 =
        {
            "ant", "big", "bus", "car", "has", "book", "buys", "hold",
            "lane", "year", "ginger", "search", "symbol", "syntax"
        };

        private readonly String[] puzzle;

        public CrosswordCSP(String[] puzzle, IEnumerable<String> words)
        {
            this.puzzle = (String[])puzzle.Clone();
            HashSet<String> wordSet = new HashSet<String>(words);
            String[] letters = Enumerable.Range('a', 26).Select(c => ((char)c).ToString()).ToArray();
            for (int i = 0; i < puzzle.Length; i++)
            {
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    if (puzzle[i][j] == '_')
                    {
                        addVariable(cell(i, j), new Domain<String>(letters));
                    }
                }
            }
            // the runs across
            for (int i = 0; i < puzzle.Length; i++)
            {
                List<Variable> scope = new List<Variable>();
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    if (puzzle[i][j] == '_')
                    {
                        scope.Add(cell(i, j));
                    }
                    else
                    {
                        addWord(scope, wordSet);
                    }
                }
                addWord(scope, wordSet);
            }
            // the runs down
            int width = puzzle.Max(line => line.Length);
            for (int j = 0; j < width; j++)
            {
                List<Variable> scope = new List<Variable>();
                for (int i = 0; i < puzzle.Length; i++)
                {
                    if (j < puzzle[i].Length && puzzle[i][j] == '_')
                    {
                        scope.Add(cell(i, j));
                    }
                    else
                    {
                        addWord(scope, wordSet);
                    }
                }
                addWord(scope, wordSet);
            }
        }

        /**
         * Returns the variable of the cell in the given row and column; the
         * separator keeps the names distinct once the grid has ten or more rows or
         * columns.
         */
        public static Variable cell(int row, int col)
        {
            return new Variable("p" + col + "_" + row);
        }

        /** Returns the grid with the letters of the assignment, uppercase, and '_' for the cells without one. */
        public String display(Assignment<Variable, String> assignment)
        {
            List<String> lines = new List<String>();
            for (int i = 0; i < puzzle.Length; i++)
            {
                List<String> cells = new List<String>();
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    if (puzzle[i][j] == '*')
                    {
                        cells.Add("[*]");
                    }
                    else
                    {
                        cells.Add("[" + (assignment.tryGetValue(cell(i, j), out String letter) ? letter.ToUpper() : "_")
                            + "]");
                    }
                }
                lines.Add(String.Join(" ", cells));
            }
            return String.Join("\n", lines);
        }

        // adds the word constraint of a run of two or more cells, and clears it
        private void addWord(List<Variable> scope, HashSet<String> words)
        {
            if (scope.Count > 1)
            {
                addConstraint(new NaryConstraint<Variable, String>(scope, NaryConstraints.isWord(words), "isWord"));
            }
            scope.Clear();
        }
    }
}
