using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.search.csp;
using aima.core.search.csp.examples;
using aima.core.search.csp.solver;
using aima.core.search.csp.solver.inference;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 6 (constraint satisfaction problems),
     * checking the answers of the solvers against brute-force enumeration and
     * against the constraints the tests state themselves.
     *
     * @author Donato Meoli
     */
    public class Exercises06Test
    {
        // every complete assignment satisfying the constraints, by enumeration
        // pruned on the constraints of the variables assigned so far
        private static List<Assignment<Variable, VAL>> allSolutions<VAL>(CSP<Variable, VAL> csp)
        {
            var result = new List<Assignment<Variable, VAL>>();
            enumerate(csp, 0, new Assignment<Variable, VAL>(), result);
            return result;
        }

        private static void enumerate<VAL>(CSP<Variable, VAL> csp, int index, Assignment<Variable, VAL> assignment,
            List<Assignment<Variable, VAL>> result)
        {
            List<Variable> vars = csp.getVariables();
            if (index == vars.Count)
            {
                if (assignment.isSolution(csp))
                {
                    result.Add(assignment.clone());
                }
                return;
            }
            Variable var = vars[index];
            foreach (VAL value in csp.getDomain(var))
            {
                assignment.add(var, value);
                if (assignment.isConsistent(csp.getConstraints(var)))
                {
                    enumerate(csp, index + 1, assignment, result);
                }
                assignment.remove(var);
            }
        }

        private static FlexibleBacktrackingSolver<Variable, VAL> forwardChecking<VAL>()
        {
            return new FlexibleBacktrackingSolver<Variable, VAL>().set(CspHeuristics.mrv<Variable, VAL>())
                .set(new ForwardCheckingStrategy<Variable, VAL>());
        }

        private static NaryConstraint<Variable, int> binary(Variable x, Variable y, Func<int, int, bool> condition)
        {
            return new NaryConstraint<Variable, int>(new List<Variable> { x, y }, v => condition(v[0], v[1]));
        }

        // 6-Constraint-Satisfaction-Problems/ex_1
        [Fact]
        public void Ch06Ex01CountingTheColoringsOfAustralia()
        {
            var counts = new Dictionary<int, int>();
            foreach (int k in new[] { 2, 3, 4 })
            {
                String[] colors = new[] { "R", "G", "B", "Y" }.Take(k).ToArray();
                var csp = new MapColoringCSP(colors, MapColoringCSP.AUSTRALIA);
                counts[k] = allSolutions(csp).Count;
                Assignment<Variable, String> result = new FlexibleBacktrackingSolver<Variable, String>().solve(csp);
                Assert.Equal(counts[k] == 0, result == null);
            }
            Assert.Equal(0, counts[2]);
            Assert.True(counts[3] > 0);
            Assert.True(counts[4] > counts[3]);
            // Tasmania is free: every coloring of the mainland goes with each color of it
            Assert.Equal(0, counts[3] % 3);
            Assert.Equal(0, counts[4] % 4);
        }

        // 6-Constraint-Satisfaction-Problems/ex_2
        [Fact]
        public void Ch06Ex02KnightsWhichDoNotAttack()
        {
            foreach (int n in new[] { 3, 4 })
            {
                Func<int, int, bool> attack = (p, q) =>
                {
                    int dr = Math.Abs(p / n - q / n), dc = Math.Abs(p % n - q % n);
                    return dr == 1 && dc == 2 || dr == 2 && dc == 1;
                };
                // the largest number of knights, by brute force over the subsets of squares
                int bound = 0;
                for (int set = 0; set < 1 << (n * n); set++)
                {
                    List<int> squares = Enumerable.Range(0, n * n).Where(s => (set & (1 << s)) != 0).ToList();
                    if (squares.Count > bound && squares.All(p => squares.All(q => !attack(p, q))))
                    {
                        bound = squares.Count;
                    }
                }
                foreach (int k in new[] { bound, bound + 1 })
                {
                    List<Variable> knights = Enumerable.Range(0, k).Select(i => new Variable("K" + i)).ToList();
                    var csp = new CSP<Variable, int>(knights);
                    foreach (Variable knight in knights)
                    {
                        csp.setDomain(knight, new Domain<int>(Enumerable.Range(0, n * n).ToList()));
                    }
                    for (int i = 0; i < k; i++)
                    {
                        for (int j = i + 1; j < k; j++)
                        {
                            // the knights are ordered by square, which also keeps them apart
                            csp.addConstraint(binary(knights[i], knights[j], (p, q) => p < q && !attack(p, q)));
                        }
                    }
                    Assignment<Variable, int> result = forwardChecking<int>().solve(csp);
                    if (k > bound)
                    {
                        Assert.Null(result);
                        continue;
                    }
                    Assert.NotNull(result);
                    List<int> placed = knights.Select(result.getValue).ToList();
                    Assert.Equal(k, placed.Distinct().Count());
                    Assert.True(placed.All(p => placed.All(q => !attack(p, q))));
                }
            }
        }

        // 6-Constraint-Satisfaction-Problems/ex_3
        [Fact]
        public void Ch06Ex03FillingTheCrosswordWithWords()
        {
            NaryCSP<String> csp = NaryCSPExamples.crossword();
            Assignment<Variable, String> result = forwardChecking<String>().solve(csp);
            Assert.NotNull(result);
            Func<String, String> word = name => result.getValue(new Variable(name));
            foreach (Variable var in csp.getVariables())
            {
                Assert.True(csp.getDomain(var).contains(result.getValue(var)));
            }
            // the crossings: (word, position) of one slot equals that of the other
            var crossings = new List<(String, int, String, int)>
            {
                ("one_across", 0, "one_down", 0), ("one_across", 2, "two_down", 0),
                ("three_across", 2, "two_down", 2), ("three_across", 0, "one_down", 2),
                ("four_across", 0, "two_down", 4)
            };
            foreach ((String w1, int p1, String w2, int p2) in crossings)
            {
                Assert.Equal(word(w1)[p1], word(w2)[p2]);
            }
        }

        // 6-Constraint-Satisfaction-Problems/ex_5
        [Fact]
        public void Ch06Ex05TwoPlusTwoIsFourWithForwardCheckingMrvAndLcv()
        {
            NaryCSP<int> csp = NaryCSPExamples.twoTwoFour();
            Assignment<Variable, int> result = new FlexibleBacktrackingSolver<Variable, int>()
                .set(CspHeuristics.mrv<Variable, int>()).set(CspHeuristics.lcv<Variable, int>())
                .set(new ForwardCheckingStrategy<Variable, int>()).solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
            Func<String, int> d = name => result.getValue(new Variable(name));
            int[] letters = { d("T"), d("W"), d("O"), d("F"), d("U"), d("R") };
            Assert.Equal(6, letters.Distinct().Count());
            int two = 100 * d("T") + 10 * d("W") + d("O");
            int four = 1000 * d("F") + 100 * d("O") + 10 * d("U") + d("R");
            Assert.Equal(four, two + two);
            Assert.NotEqual(0, d("T"));
            Assert.NotEqual(0, d("F"));
        }

        // 6-Constraint-Satisfaction-Problems/ex_6
        [Fact]
        public void Ch06Ex06TernaryConstraintAsBinaryConstraints()
        {
            Variable a = new Variable("A"), b = new Variable("B"), c = new Variable("C"), y = new Variable("Y");
            int[] digits = { 0, 1, 2, 3 };
            var nary = new NaryCSP<int>();
            nary.addVariable("A", digits);
            nary.addVariable("B", digits);
            nary.addVariable("C", digits);
            nary.addConstraint(new NaryConstraint<Variable, int>(new List<Variable> { a, b, c },
                v => v[0] + v[1] == v[2]));

            // Y ranges over the triples (a, b, c) with a + b = c, coded as 16 a + 4 b + c,
            // and A, B and C are its components
            var binaryCsp = new NaryCSP<int>();
            binaryCsp.addVariable("A", digits);
            binaryCsp.addVariable("B", digits);
            binaryCsp.addVariable("C", digits);
            binaryCsp.addVariable("Y", (from i in digits from j in digits from k in digits where i + j == k
                select 16 * i + 4 * j + k).ToArray());
            binaryCsp.addConstraint(binary(a, y, (av, yv) => av == yv / 16));
            binaryCsp.addConstraint(binary(b, y, (bv, yv) => bv == yv / 4 % 4));
            binaryCsp.addConstraint(binary(c, y, (cv, yv) => cv == yv % 4));
            Assert.True(binaryCsp.getConstraints().All(constraint => constraint.getScope().Count == 2));

            Func<Assignment<Variable, int>, String> project = s =>
                s.getValue(a) + "+" + s.getValue(b) + "=" + s.getValue(c);
            List<String> naryProjections = allSolutions(nary).Select(project).OrderBy(s => s).ToList();
            List<String> binaryProjections = allSolutions(binaryCsp).Select(project).OrderBy(s => s).ToList();
            Assert.Equal(10, naryProjections.Count);
            Assert.Equal(naryProjections, binaryProjections);

            Assignment<Variable, int> result = forwardChecking<int>().solve(binaryCsp);
            Assert.NotNull(result);
            Assert.Contains(project(result), naryProjections);
        }

        // 6-Constraint-Satisfaction-Problems/ex_7
        [Fact]
        public void Ch06Ex07TheZebraPuzzleHasOneSolution()
        {
            var zebra = new ZebraCSP();
            Assignment<Variable, int> result = forwardChecking<int>().solve(zebra);
            Assert.NotNull(result);
            Assert.True(result.isSolution(zebra));

            // a second search, which excludes the first solution, fails
            var again = new ZebraCSP();
            List<Variable> vars = new List<Variable>(again.getVariables());
            int[] solution = vars.Select(result.getValue).ToArray();
            again.addConstraint(new NaryConstraint<Variable, int>(vars, v => !v.SequenceEqual(solution)));
            Assert.Null(forwardChecking<int>().solve(again));
        }

        // 6-Constraint-Satisfaction-Problems/ex_11
        [Fact]
        public void Ch06Ex11AC3DetectsWAGreenAndVRed()
        {
            var csp = new MapCSP();
            csp.setDomain(MapCSP.WA, new Domain<String>(MapCSP.GREEN));
            csp.setDomain(MapCSP.V, new Domain<String>(MapCSP.RED));
            Assert.Empty(allSolutions(csp));
            Assert.True(new AC3Strategy<Variable, String>().apply(csp.copyDomains()).inconsistencyFound());
        }

        // 6-Constraint-Satisfaction-Problems/ex_12
        [Fact]
        public void Ch06Ex12AC3DetectsWARedAndVBlue()
        {
            var csp = new MapCSP();
            csp.setDomain(MapCSP.WA, new Domain<String>(MapCSP.RED));
            csp.setDomain(MapCSP.V, new Domain<String>(MapCSP.BLUE));
            Assert.Empty(allSolutions(csp));
            Assert.True(new AC3Strategy<Variable, String>().apply(csp.copyDomains()).inconsistencyFound());
        }

        // a random binary CSP whose constraints allow each pair of values with probability 0.7
        private static CSP<Variable, int> randomBinaryCsp(Random random)
        {
            List<Variable> vars = Enumerable.Range(0, 6).Select(i => new Variable("X" + i)).ToList();
            var csp = new CSP<Variable, int>(vars);
            foreach (Variable var in vars)
            {
                csp.setDomain(var, new Domain<int>(0, 1, 2, 3));
            }
            for (int i = 0; i < vars.Count; i++)
            {
                for (int j = i + 1; j < vars.Count; j++)
                {
                    if (random.NextDouble() < 0.5)
                    {
                        bool[,] allowed = new bool[4, 4];
                        for (int p = 0; p < 4; p++)
                        {
                            for (int q = 0; q < 4; q++)
                            {
                                allowed[p, q] = random.NextDouble() < 0.7;
                            }
                        }
                        csp.addConstraint(binary(vars[i], vars[j], (p, q) => allowed[p, q]));
                    }
                }
            }
            return csp;
        }

        // 6-Constraint-Satisfaction-Problems/ex_14
        [Fact]
        public void Ch06Ex14AC4PrunesLikeAC3AndAC3b()
        {
            var random = new Random(14);
            int consistent = 0;
            for (int t = 0; t < 40; t++)
            {
                CSP<Variable, int> csp = randomBinaryCsp(random);
                CSP<Variable, int> ac3 = csp.copyDomains(), ac3b = csp.copyDomains(), ac4 = csp.copyDomains();
                bool ac3Fails = new AC3Strategy<Variable, int>().apply(ac3).inconsistencyFound();
                Assert.Equal(ac3Fails, new AC3bStrategy<Variable, int>().apply(ac3b).inconsistencyFound());
                Assert.Equal(ac3Fails, new AC4Strategy<Variable, int>().apply(ac4).inconsistencyFound());
                if (!ac3Fails)
                {
                    consistent++;
                    foreach (Variable var in csp.getVariables())
                    {
                        Assert.Equal(ac3.getDomain(var), ac3b.getDomain(var));
                        Assert.Equal(ac3.getDomain(var), ac4.getDomain(var));
                    }
                }
            }
            Assert.True(consistent > 0);
        }

        // MAKE-ARC-CONSISTENT from the root to the leaves of a chain, followed by
        // the assignment from the root: the wrong direction of TREE-CSP-SOLVER
        private static Assignment<Variable, String> rootToLeafChain(CSP<Variable, String> csp, List<Variable> order)
        {
            csp = csp.copyDomains();
            for (int j = 1; j < order.Count; j++)
            {
                Variable parent = order[j - 1], child = order[j];
                List<Constraint<Variable, String>> arc = csp.getConstraints(child)
                    .Where(constraint => constraint.getScope().Contains(parent)).ToList();
                foreach (String value in csp.getDomain(child).ToList())
                {
                    bool supported = csp.getDomain(parent).Any(p =>
                    {
                        var pair = new Assignment<Variable, String>();
                        pair.add(parent, p);
                        pair.add(child, value);
                        return pair.isConsistent(arc);
                    });
                    if (!supported)
                    {
                        csp.removeValueFromDomain(child, value);
                    }
                }
            }
            var assignment = new Assignment<Variable, String>();
            foreach (Variable var in order)
            {
                String value = csp.getDomain(var).FirstOrDefault(v =>
                {
                    assignment.add(var, v);
                    return assignment.isConsistent(csp.getConstraints(var));
                });
                if (value == null)
                {
                    return null;
                }
                assignment.add(var, value);
            }
            return assignment;
        }

        // 6-Constraint-Satisfaction-Problems/ex_15
        [Fact]
        public void Ch06Ex15TreeCspSolverMakesTheArcsConsistentFromTheLeaves()
        {
            Variable x = new Variable("X"), y = new Variable("Y"), z = new Variable("Z");
            var csp = new CSP<Variable, String>(new List<Variable> { x, y, z });
            csp.setDomain(x, new Domain<String>("1", "2"));
            csp.setDomain(y, new Domain<String>("1", "2"));
            csp.setDomain(z, new Domain<String>("2"));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(x, y));
            csp.addConstraint(new NotEqualConstraint<Variable, String>(y, z));
            Assignment<Variable, String> result = new TreeCspSolver<Variable, String>().solve(csp);
            Assert.NotNull(result);
            Assert.True(result.isSolution(csp));
            // going from the root, X = 1 is kept and leaves Z without a value
            Assert.Null(rootToLeafChain(csp, new List<Variable> { x, y, z }));
        }

        // 6-Constraint-Satisfaction-Problems/ex_16
        [Fact]
        public void Ch06Ex16MinConflictsOnAnEasySudoku()
        {
            var sudoku = new SudokuCSP(SudokuCSP.EASY1);
            Assignment<Variable, int> result = new MinConflictsSolver<Variable, int>(2000, new Random(16))
                .solve(sudoku);
            if (result != null)
            {
                Assert.True(result.isSolution(sudoku));
                String grid = SudokuCSP.EASY1;
                for (int i = 0; i < 81; i++)
                {
                    if (grid[i] != '.')
                    {
                        Assert.Equal(grid[i] - '0', result.getValue(SudokuCSP.cell(i / 9, i % 9)));
                    }
                }
            }
        }

        // directions of the partner of a square: north, south, west, east
        private static readonly int[] DR = { -1, 1, 0, 0 };
        private static readonly int[] DC = { 0, 0, -1, 1 };

        private static Variable square(int r, int c)
        {
            return new Variable("s" + r + "_" + c);
        }

        // the squares are the variables, and the value of a square is the
        // direction of the other square of its domino
        private static CSP<Variable, int> dominoes(List<(int, int)> cells)
        {
            var csp = new CSP<Variable, int>(cells.Select(cell => square(cell.Item1, cell.Item2)).ToList());
            foreach ((int r, int c) in cells)
            {
                csp.setDomain(square(r, c), new Domain<int>(Enumerable.Range(0, 4)
                    .Where(d => cells.Contains((r + DR[d], c + DC[d]))).ToList()));
                foreach (int d in new[] { 1, 3 })
                {
                    if (cells.Contains((r + DR[d], c + DC[d])))
                    {
                        // d points from the first square to the second, d - 1 back
                        int back = d - 1;
                        csp.addConstraint(binary(square(r, c), square(r + DR[d], c + DC[d]),
                            (u, v) => (u == d) == (v == back)));
                    }
                }
            }
            return csp;
        }

        private static List<(int, int)> board(int rows, int cols)
        {
            return (from r in Enumerable.Range(0, rows) from c in Enumerable.Range(0, cols) select (r, c)).ToList();
        }

        // 6-Constraint-Satisfaction-Problems/ex_20
        [Fact]
        public void Ch06Ex20TilingWithDominoes()
        {
            List<(int, int)> twoByFive = board(2, 5);
            CSP<Variable, int> csp = dominoes(twoByFive);
            Assignment<Variable, int> result = forwardChecking<int>().solve(csp);
            Assert.NotNull(result);
            foreach ((int r, int c) in twoByFive)
            {
                int d = result.getValue(square(r, c));
                int partner = result.getValue(square(r + DR[d], c + DC[d]));
                Assert.Equal(r, r + DR[d] + DR[partner]);
                Assert.Equal(c, c + DC[d] + DC[partner]);
            }

            // without two opposite corners, the 4 x 4 board cannot be tiled
            List<(int, int)> mutilated = board(4, 4).Where(cell => cell != (0, 0) && cell != (3, 3)).ToList();
            Assert.Null(forwardChecking<int>().solve(dominoes(mutilated)));

            // a row of 6 squares has a tree-structured constraint graph, a 2 x 3 board has not
            CSP<Variable, int> row = dominoes(board(1, 6));
            Assignment<Variable, int> tiling = new TreeCspSolver<Variable, int>().solve(row);
            Assert.NotNull(tiling);
            Assert.True(tiling.isSolution(row));
            Assert.Throws<ArgumentException>(() => new TreeCspSolver<Variable, int>().solve(dominoes(board(2, 3))));
        }
    }
}
