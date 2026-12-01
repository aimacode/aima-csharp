namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.3.<br>
     * <br>
     * An n-ary CSP for a Kakuro puzzle (Kakuro in aima-python). Each cell "_" of
     * the grid is a variable, named "X&lt;row&gt;&lt;column&gt;" with two digits for
     * each, whose domain holds the digits from 1 to 9; "*" is a blocked cell and a
     * clue cell "down\right" gives the sums of the run of cells below it and of
     * the run on its right (either sum may be missing, as in "10\" or "\3"). The
     * digits of each run are all different (Alldiff) and add up to the clue.
     * {@link #KAKURO1} and {@link #KAKURO2} are of difficulty 0, {@link #KAKURO3}
     * of difficulty 1 and {@link #KAKURO4} of difficulty 2.
     *
     * @author Donato Meoli
     */
    public class KakuroCSP : NaryCSP<int>
    {
        public static readonly String[][] KAKURO1 =
        {
            new String[] { "*", "*", "*", "6\\", "3\\" },
            new String[] { "*", "4\\", "3\\3", "_", "_" },
            new String[] { "\\10", "_", "_", "_", "_" },
            new String[] { "\\3", "_", "_", "*", "*" },
        };

        public static readonly String[][] KAKURO2 =
        {
            new String[] { "*", "10\\", "13\\", "*" },
            new String[] { "\\3", "_", "_", "13\\" },
            new String[] { "\\12", "_", "_", "_" },
            new String[] { "\\21", "_", "_", "_" },
        };

        public static readonly String[][] KAKURO3 =
        {
            new String[] { "*", "17\\", "28\\", "*", "42\\", "22\\" },
            new String[] { "\\9", "_", "_", "31\\14", "_", "_" },
            new String[] { "\\20", "_", "_", "_", "_", "_" },
            new String[] { "*", "\\30", "_", "_", "_", "_" },
            new String[] { "*", "22\\24", "_", "_", "_", "*" },
            new String[] { "\\25", "_", "_", "_", "_", "11\\" },
            new String[] { "\\20", "_", "_", "_", "_", "_" },
            new String[] { "\\14", "_", "_", "\\17", "_", "_" },
        };

        public static readonly String[][] KAKURO4 =
        {
            new String[] { "*", "*", "*", "*", "*", "4\\", "24\\", "11\\", "*", "*", "*", "11\\", "17\\", "*", "*" },
            new String[] { "*", "*", "*", "17\\", "11\\12", "_", "_", "_", "*", "*", "24\\10", "_", "_", "11\\",
                "*" },
            new String[] { "*", "4\\", "16\\26", "_", "_", "_", "_", "_", "*", "\\20", "_", "_", "_", "_",
                "16\\" },
            new String[] { "\\20", "_", "_", "_", "_", "24\\13", "_", "_", "16\\", "\\12", "_", "_", "23\\10",
                "_", "_" },
            new String[] { "\\10", "_", "_", "24\\12", "_", "_", "16\\5", "_", "_", "16\\30", "_", "_", "_", "_",
                "_" },
            new String[] { "*", "*", "3\\26", "_", "_", "_", "_", "\\12", "_", "_", "4\\", "16\\14", "_", "_",
                "*" },
            new String[] { "*", "\\8", "_", "_", "\\15", "_", "_", "34\\26", "_", "_", "_", "_", "_", "*", "*" },
            new String[] { "*", "\\11", "_", "_", "3\\", "17\\", "\\14", "_", "_", "\\8", "_", "_", "7\\", "17\\",
                "*" },
            new String[] { "*", "*", "*", "23\\10", "_", "_", "3\\9", "_", "_", "4\\", "23\\", "\\13", "_", "_",
                "*" },
            new String[] { "*", "*", "10\\26", "_", "_", "_", "_", "_", "\\7", "_", "_", "30\\9", "_", "_", "*" },
            new String[] { "*", "17\\11", "_", "_", "11\\", "24\\8", "_", "_", "11\\21", "_", "_", "_", "_",
                "16\\", "17\\" },
            new String[] { "\\29", "_", "_", "_", "_", "_", "\\7", "_", "_", "23\\14", "_", "_", "3\\17", "_",
                "_" },
            new String[] { "\\10", "_", "_", "3\\10", "_", "_", "*", "\\8", "_", "_", "4\\25", "_", "_", "_",
                "_" },
            new String[] { "*", "\\16", "_", "_", "_", "_", "*", "\\23", "_", "_", "_", "_", "_", "*", "*" },
            new String[] { "*", "*", "\\6", "_", "_", "*", "*", "\\15", "_", "_", "_", "*", "*", "*", "*" },
        };

        private readonly String[][] puzzle;

        public KakuroCSP(String[][] puzzle)
        {
            this.puzzle = puzzle.Select(line => (String[])line.Clone()).ToArray();
            for (int i = 0; i < puzzle.Length; i++)
            {
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    if (puzzle[i][j] == "_")
                    {
                        addVariable(cell(i, j), new Domain<int>(Enumerable.Range(1, 9).ToList()));
                    }
                }
            }
            for (int i = 0; i < puzzle.Length; i++)
            {
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    String element = puzzle[i][j];
                    if (element == "_" || element == "*")
                    {
                        continue;
                    }
                    String[] sums = element.Split('\\');
                    // down - column
                    if (sums[0].Length > 0)
                    {
                        List<Variable> run = new List<Variable>();
                        for (int k = i + 1; k < puzzle.Length && j < puzzle[k].Length && puzzle[k][j] == "_"; k++)
                        {
                            run.Add(cell(k, j));
                        }
                        addRun(run, int.Parse(sums[0]));
                    }
                    // right - line
                    if (sums[1].Length > 0)
                    {
                        List<Variable> run = new List<Variable>();
                        for (int k = j + 1; k < puzzle[i].Length && puzzle[i][k] == "_"; k++)
                        {
                            run.Add(cell(i, k));
                        }
                        addRun(run, int.Parse(sums[1]));
                    }
                }
            }
        }

        /** Returns the variable of the cell in the given row and column. */
        public static Variable cell(int row, int col)
        {
            return new Variable("X" + row.ToString("D2") + col.ToString("D2"));
        }

        /** Returns the grid with the digits of the assignment, the clues, and '_' for the cells without a digit. */
        public String display(Assignment<Variable, int> assignment)
        {
            List<String> lines = new List<String>();
            for (int i = 0; i < puzzle.Length; i++)
            {
                List<String> cells = new List<String>();
                for (int j = 0; j < puzzle[i].Length; j++)
                {
                    String element = puzzle[i][j];
                    if (element == "*")
                    {
                        cells.Add("[*]");
                    }
                    else if (element == "_")
                    {
                        cells.Add("[" + (assignment.tryGetValue(cell(i, j), out int digit) ? digit.ToString() : "_")
                            + "]");
                    }
                    else
                    {
                        cells.Add(element);
                    }
                }
                lines.Add(String.Join("\t", cells));
            }
            return String.Join("\n", lines);
        }

        private void addRun(List<Variable> run, int sum)
        {
            addConstraint(new NaryConstraint<Variable, int>(run, NaryConstraints.sum(sum), sum + "==sum"));
            addConstraint(new NaryConstraint<Variable, int>(run, NaryConstraints.allDiff<int>, "allDiff"));
        }
    }
}
