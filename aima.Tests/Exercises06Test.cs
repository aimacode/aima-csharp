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
            var bounds = new List<int>();
            foreach (int n in new[] { 2, 3, 4 })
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
                bounds.Add(bound);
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
            // ceil(n^2 / 2) for n >= 3, and all 4 squares for n = 2, as in the community answer
            Assert.Equal(new List<int> { 4, 5, 8 }, bounds);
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
            // the puzzle has 7 solutions, among them 734 + 734 = 1468, as in the community answer
            var solutions = new List<int>();
            for (int t = 1; t < 10; t++)
            {
                for (int w = 0; w < 10; w++)
                {
                    for (int o = 0; o < 10; o++)
                    {
                        for (int f = 1; f < 10; f++)
                        {
                            for (int u = 0; u < 10; u++)
                            {
                                for (int r = 0; r < 10; r++)
                                {
                                    if (new[] { t, w, o, f, u, r }.Distinct().Count() == 6
                                        && 2 * (100 * t + 10 * w + o) == 1000 * f + 100 * o + 10 * u + r)
                                    {
                                        solutions.Add(100 * t + 10 * w + o);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            Assert.Equal(new List<int> { 734, 765, 836, 846, 867, 928, 938 }, solutions);
            Assert.Contains(two, solutions);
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
            // the Japanese owns the zebra and the Norwegian drinks water, as in the community answer
            Func<String, int> house = name => result.getValue(new Variable(name));
            Assert.Equal(5, house("Zebra"));
            Assert.Equal(5, house("Japanese"));
            Assert.Equal(1, house("Water"));
            Assert.Equal(1, house("Norwegian"));
            Assert.Equal(2, house("Blue"));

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
            // as in the community answer: the revisions in the order of the answer empty Q
            Assert.Equal("SA=B WA=G NT=R Q= NSW=G V=R T=RGB", reviseInOrder("G", "R"));
        }

        /**
         * The domains of the coloring of Australia with WA and V given, as strings
         * of initials, after revising the arcs in the order of the community
         * answers of exercises 6.11 and 6.12.
         */
        private static String reviseInOrder(String wa, String v)
        {
            var domains = new Dictionary<String, String>
            {
                ["SA"] = "RGB", ["WA"] = wa, ["NT"] = "RGB", ["Q"] = "RGB", ["NSW"] = "RGB", ["V"] = v, ["T"] = "RGB"
            };
            var arcs = new[]
            {
                ("SA", "WA"), ("SA", "V"), ("NT", "WA"), ("NT", "SA"), ("NSW", "V"), ("NSW", "SA"), ("Q", "SA"),
                ("Q", "NT"), ("Q", "NSW")
            };
            foreach (var (xi, xj) in arcs)
            {
                domains[xi] = String.Concat(domains[xi].Where(x => domains[xj].Any(y => y != x)));
            }
            return string.Join(" ", domains.Select(e => e.Key + "=" + e.Value));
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
            // as in the community answer: the revisions in the order of the answer empty Q
            Assert.Equal("SA=G WA=R NT=B Q= NSW=R V=B T=RGB", reviseInOrder("R", "B"));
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
            // the chain of the community answer: A in {2, 1}, B in {1, 2}, C in {1}
            Variable a = new Variable("A"), b = new Variable("B"), c = new Variable("C");
            var chain = new CSP<Variable, String>(new List<Variable> { a, b, c });
            chain.setDomain(a, new Domain<String>("2", "1"));
            chain.setDomain(b, new Domain<String>("1", "2"));
            chain.setDomain(c, new Domain<String>("1"));
            chain.addConstraint(new NotEqualConstraint<Variable, String>(a, b));
            chain.addConstraint(new NotEqualConstraint<Variable, String>(b, c));
            Assert.Null(rootToLeafChain(chain, new List<Variable> { a, b, c }));
            Assignment<Variable, String> solved = new TreeCspSolver<Variable, String>().solve(chain);
            // as in the community answer
            Assert.Equal("1 2 1", solved.getValue(a) + " " + solved.getValue(b) + " " + solved.getValue(c));
        }

        // 6-Constraint-Satisfaction-Problems/ex_16
        [Fact]
        public void Ch06Ex16MinConflictsOnAnEasySudoku()
        {
            var sudoku = new SudokuCSP(SudokuCSP.EASY1);
            // as in the community answer
            Assert.Equal(32, SudokuCSP.EASY1.Count(ch => ch != '.'));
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
            Assert.Equal(8, allSolutions(csp).Count); // as in the community answer
            // as in the community answer: the only tiling of the row of 6 squares, each
            // square paired with its east (3) or west (2) neighbour
            List<Assignment<Variable, int>> rowTilings = allSolutions(row);
            Assert.Single(rowTilings);
            for (int c = 0; c < 6; c++)
            {
                Assert.Equal(c % 2 == 0 ? 3 : 2, tiling.getValue(square(0, c)));
                Assert.Equal(c % 2 == 0 ? 3 : 2, rowTilings[0].getValue(square(0, c)));
            }
            // and the T of 4 squares has none
            Assert.Empty(allSolutions(dominoes(new List<(int, int)> { (0, 0), (0, 1), (0, 2), (1, 1) })));
            // a 2x4 board without two opposite corners has 2 squares of one colour and 4 of the other
            Assert.Null(forwardChecking<int>().solve(dominoes(board(2, 4).Where(cell => cell != (0, 0) && cell != (1, 3)).ToList())));
        }

        private static NaryConstraint<Variable, VAL> binaryOf<VAL>(Variable x, Variable y,
            Func<VAL, VAL, bool> condition)
        {
            return new NaryConstraint<Variable, VAL>(new List<Variable> { x, y }, v => condition(v[0], v[1]));
        }

        private static bool solves<VAL>(CSP<Variable, VAL> csp, Assignment<Variable, VAL> assignment)
        {
            return assignment != null && assignment.isSolution(csp);
        }

        // rooms w x h placed by their lower-left corner (coded 100 x + y) on a
        // W x H plot, without overlapping
        private static CSP<Variable, int> floorPlan(int width, int height, int[][] rooms)
        {
            List<Variable> vars = Enumerable.Range(0, rooms.Length).Select(i => new Variable("R" + i)).ToList();
            var csp = new CSP<Variable, int>(vars);
            for (int i = 0; i < rooms.Length; i++)
            {
                var corners = new List<int>();
                for (int x = 0; x + rooms[i][0] <= width; x++)
                {
                    for (int y = 0; y + rooms[i][1] <= height; y++)
                    {
                        corners.Add(100 * x + y);
                    }
                }
                csp.setDomain(vars[i], new Domain<int>(corners));
            }
            for (int i = 0; i < rooms.Length; i++)
            {
                for (int j = i + 1; j < rooms.Length; j++)
                {
                    int w1 = rooms[i][0], h1 = rooms[i][1], w2 = rooms[j][0], h2 = rooms[j][1];
                    csp.addConstraint(binaryOf<int>(vars[i], vars[j], (p, q) =>
                    {
                        int x1 = p / 100, y1 = p % 100, x2 = q / 100, y2 = q % 100;
                        return x1 + w1 <= x2 || x2 + w2 <= x1 || y1 + h1 <= y2 || y2 + h2 <= y1;
                    }));
                }
            }
            return csp;
        }

        // class i, taught by teachers[i], gets a slot t * rooms + r; one class per
        // slot, and a teacher teaches one class at a time
        private static CSP<Variable, int> classSchedule(String[] teachers, int times, int rooms)
        {
            List<Variable> vars = Enumerable.Range(0, teachers.Length).Select(i => new Variable("C" + i)).ToList();
            var csp = new CSP<Variable, int>(vars);
            foreach (Variable var in vars)
            {
                csp.setDomain(var, new Domain<int>(Enumerable.Range(0, times * rooms).ToList()));
            }
            for (int i = 0; i < teachers.Length; i++)
            {
                for (int j = i + 1; j < teachers.Length; j++)
                {
                    bool same = teachers[i] == teachers[j];
                    csp.addConstraint(binaryOf<int>(vars[i], vars[j],
                        (a, b) => a != b && (!same || a / rooms != b / rooms)));
                }
            }
            return csp;
        }

        // position i of the tour holds a city, consecutive positions (and the
        // last and the first) are connected, the tour starts at the first city
        private static CSP<Variable, String> hamiltonianTour(Dictionary<String, List<String>> graph)
        {
            List<String> cities = graph.Keys.OrderBy(c => c, StringComparer.Ordinal).ToList();
            int n = cities.Count;
            List<Variable> vars = Enumerable.Range(0, n).Select(i => new Variable("P" + i)).ToList();
            var csp = new CSP<Variable, String>(vars);
            for (int i = 0; i < n; i++)
            {
                csp.setDomain(vars[i], i == 0 ? new Domain<String>(cities[0]) : new Domain<String>(cities));
            }
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    bool consecutive = j == i + 1 || (i == 0 && j == n - 1);
                    csp.addConstraint(binaryOf<String>(vars[i], vars[j],
                        (a, b) => a != b && (!consecutive || graph[a].Contains(b))));
                }
            }
            return csp;
        }

        // 6-Constraint-Satisfaction-Problems/ex_4
        [Fact]
        public void Ch06Ex04FloorPlanningClassSchedulingAndHamiltonianTours()
        {
            CSP<Variable, int> house = floorPlan(4, 3, new[] { new[] { 2, 2 }, new[] { 2, 2 }, new[] { 4, 1 } });
            Assert.True(solves(house, forwardChecking<int>().solve(house)));
            CSP<Variable, int> cramped = floorPlan(3, 3, new[] { new[] { 2, 2 }, new[] { 2, 2 } });
            Assert.Null(forwardChecking<int>().solve(cramped));

            CSP<Variable, int> week = classSchedule(new[] { "P1", "P1", "P2", "P2", "P3" }, 2, 3);
            Assert.True(solves(week, forwardChecking<int>().solve(week)));
            CSP<Variable, int> busy = classSchedule(new[] { "P1", "P1", "P1" }, 2, 2);
            Assert.Null(new FlexibleBacktrackingSolver<Variable, int>().solve(busy));

            Dictionary<String, List<String>> ringGraph = MapColoringCSP.parseNeighbors("A: B E; B: C D; C: D; D: E");
            CSP<Variable, String> ring = hamiltonianTour(ringGraph);
            Assignment<Variable, String> tour = forwardChecking<String>().solve(ring);
            Assert.True(solves(ring, tour));
            List<String> order = ring.getVariables().Select(tour.getValue).ToList();
            Assert.Equal(ringGraph.Count, order.Distinct().Count());
            for (int i = 0; i < order.Count; i++)
            {
                Assert.Contains(order[(i + 1) % order.Count], ringGraph[order[i]]);
            }
            // D hangs on A alone
            Assert.Null(new FlexibleBacktrackingSolver<Variable, String>().solve(
                hamiltonianTour(MapColoringCSP.parseNeighbors("A: B C D; B: C"))));
        }

        // conflict-directed backjumping on a graph coloring with a fixed
        // variable order: on failure it jumps back to the latest variable of the
        // conflict set; nodes counts the consistent assignments made
        private static bool backjump(Dictionary<String, List<String>> graph, List<String> order, String[] colors,
            int i, Dictionary<String, String> values, ref int nodes, out HashSet<String> conflicts)
        {
            conflicts = new HashSet<String>();
            if (i == order.Count)
            {
                return true;
            }
            String v = order[i];
            foreach (String color in colors)
            {
                String culprit = order.Take(i).FirstOrDefault(u => graph[v].Contains(u) && values[u] == color);
                if (culprit != null)
                {
                    conflicts.Add(culprit);
                    continue;
                }
                values[v] = color;
                nodes++;
                if (backjump(graph, order, colors, i + 1, values, ref nodes, out HashSet<String> sub))
                {
                    return true;
                }
                values.Remove(v);
                if (!sub.Contains(v))
                {
                    // the failure below does not depend on v: jump back over it
                    conflicts = sub;
                    return false;
                }
                foreach (String u in sub)
                {
                    if (u != v)
                    {
                        conflicts.Add(u);
                    }
                }
            }
            return false;
        }

        private static CSP<Variable, String> coloringInOrder(Dictionary<String, List<String>> graph,
            List<String> order, String[] colors)
        {
            var csp = new CSP<Variable, String>(order.Select(v => new Variable(v)).ToList());
            foreach (String v in order)
            {
                csp.setDomain(new Variable(v), new Domain<String>(colors));
            }
            foreach (KeyValuePair<String, List<String>> entry in graph)
            {
                foreach (String w in entry.Value)
                {
                    if (string.CompareOrdinal(entry.Key, w) < 0)
                    {
                        csp.addConstraint(new NotEqualConstraint<Variable, String>(new Variable(entry.Key),
                            new Variable(w)));
                    }
                }
            }
            return csp;
        }

        // 6-Constraint-Satisfaction-Problems/ex_8
        [Fact]
        public void Ch06Ex08ConflictDirectedBackjumpingColorsTheGraph()
        {
            Dictionary<String, List<String>> graph =
                MapColoringCSP.parseNeighbors("A1: A2 H; A2: A3 H; A3: A4 H; A4: H; H: T; T: F1 F2");
            var order = new List<String> { "A1", "H", "A4", "F1", "A2", "F2", "A3", "T" };
            String[] rgb = { "R", "G", "B" };
            var values = new Dictionary<String, String>();
            int nodes = 0;
            Assert.True(backjump(graph, order, rgb, 0, values, ref nodes, out HashSet<String> unused));
            CSP<Variable, String> csp = coloringInOrder(graph, order, rgb);
            var solution = new Assignment<Variable, String>();
            foreach (KeyValuePair<String, String> entry in values)
            {
                solution.add(new Variable(entry.Key), entry.Value);
            }
            Assert.True(solves(csp, solution));

            // chronological backtracking in the same order makes at least as many assignments
            var backtracking = new FlexibleBacktrackingSolver<Variable, String>();
            var counter = new StepCounter<Variable, String>();
            backtracking.addCspListener(counter);
            Assert.True(solves(csp, backtracking.solve(csp)));
            Assert.True(nodes <= counter.getResults().getInt(StepCounter<Variable, String>.ASSIGNMENT_COUNT));

            // with two colors the odd cycle A1 A2 H has no coloring
            int twoColorNodes = 0;
            Assert.False(backjump(graph, order, new[] { "R", "G" }, 0, new Dictionary<String, String>(),
                ref twoColorNodes, out HashSet<String> unused2));
        }

        // a random planar map: n points in the unit square, each step joins a
        // random point to its nearest point not yet joined whose segment crosses
        // no other, until no join is possible; the map is given as for
        // MapColoringCSP
        private static String randomPlanarMap(int n, Random random)
        {
            double[][] pts = Enumerable.Range(0, n).Select(i => new[] { random.NextDouble(), random.NextDouble() })
                .ToArray();
            var edges = new List<(int a, int b)>();
            Func<double[], double[], double[], int> orientation = (p, q, r) =>
                Math.Sign((q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0]));
            Func<(int a, int b), (int a, int b), bool> cross = (e, f) =>
            {
                if (e.a == f.a || e.a == f.b || e.b == f.a || e.b == f.b)
                {
                    return false;
                }
                double[] A = pts[e.a], B = pts[e.b], C = pts[f.a], D = pts[f.b];
                return orientation(A, B, C) != orientation(A, B, D) && orientation(C, D, A) != orientation(C, D, B);
            };
            Func<int, int, bool> joined = (a, b) => edges.Any(e => (e.a == a && e.b == b) || (e.a == b && e.b == a));
            Func<int, double[], double> dist = (y, p) => Math.Sqrt(Math.Pow(pts[y][0] - p[0], 2)
                + Math.Pow(pts[y][1] - p[1], 2));
            Func<int, int> candidate = x => Enumerable.Range(0, n)
                .Where(y => y != x && !joined(x, y) && !edges.Any(e => cross(e, (x, y))))
                .OrderBy(y => dist(y, pts[x])).Select(y => y + 1).FirstOrDefault() - 1;
            while (true)
            {
                List<int> open = Enumerable.Range(0, n).Where(x => candidate(x) >= 0).ToList();
                if (open.Count == 0)
                {
                    break;
                }
                int chosen = open[random.Next(open.Count)];
                edges.Add((chosen, candidate(chosen)));
            }
            return string.Join("; ", Enumerable.Range(0, n).Select(i => "R" + i + ": "
                + string.Join(" ", edges.Where(e => e.a == i).Select(e => "R" + e.b))));
        }

        // 6-Constraint-Satisfaction-Problems/ex_10
        [Fact]
        public void Ch06Ex10ColoringRandomPlanarMaps()
        {
            var random = new Random(10);
            String[] colors = { "R", "G", "B", "Y" };
            for (int i = 0; i < 4; i++)
            {
                String map = randomPlanarMap(10, random);
                Func<int, MapColoringCSP> make = k => new MapColoringCSP(colors.Take(k), map);
                var solvers = new List<CspSolver<Variable, String>>
                {
                    new FlexibleBacktrackingSolver<Variable, String>(),
                    forwardChecking<String>(),
                    new FlexibleBacktrackingSolver<Variable, String>().set(new AC3Strategy<Variable, String>())
                };
                // every complete solver four-colors the map
                foreach (CspSolver<Variable, String> solver in solvers)
                {
                    MapColoringCSP four = make(4);
                    Assert.True(solves(four, solver.solve(four)));
                }
                MapColoringCSP fourColors = make(4);
                Assignment<Variable, String> local =
                    new MinConflictsSolver<Variable, String>(10000, new Random(10 + i)).solve(fourColors);
                Assert.True(local == null || local.isSolution(fourColors));
                // and the complete solvers agree on whether three colors suffice
                List<bool> three = solvers.Select(solver =>
                {
                    MapColoringCSP csp = make(3);
                    Assignment<Variable, String> result = solver.solve(csp);
                    Assert.True(result == null || result.isSolution(csp));
                    return result != null;
                }).ToList();
                Assert.True(three.All(x => x == three[0]));
            }
        }

        // whether the graph without the removed vertices is a forest, by union-find
        private static bool isForest(Dictionary<String, List<String>> graph, HashSet<String> removed)
        {
            var parent = graph.Keys.ToDictionary(v => v, v => v);
            Func<String, String> find = null;
            find = x => parent[x] == x ? x : (parent[x] = find(parent[x]));
            foreach (KeyValuePair<String, List<String>> entry in graph)
            {
                foreach (String b in entry.Value)
                {
                    String a = entry.Key;
                    if (string.CompareOrdinal(a, b) >= 0 || removed.Contains(a) || removed.Contains(b))
                    {
                        continue;
                    }
                    if (find(a) == find(b))
                    {
                        return false;
                    }
                    parent[find(a)] = find(b);
                }
            }
            return true;
        }

        private static IEnumerable<List<String>> subsets(List<String> xs, int k, int start)
        {
            if (k == 0)
            {
                yield return new List<String>();
                yield break;
            }
            for (int i = start; i <= xs.Count - k; i++)
            {
                foreach (List<String> rest in subsets(xs, k - 1, i + 1))
                {
                    rest.Insert(0, xs[i]);
                    yield return rest;
                }
            }
        }

        // a minimal cycle cutset, trying the subsets of size 0, 1, ..., k in turn (O(n^k))
        private static List<String> cycleCutset(Dictionary<String, List<String>> graph)
        {
            List<String> vs = graph.Keys.ToList();
            for (int k = 0; k <= vs.Count; k++)
            {
                foreach (List<String> s in subsets(vs, k, 0))
                {
                    if (isForest(graph, new HashSet<String>(s)))
                    {
                        return s;
                    }
                }
            }
            return vs;
        }

        // 6-Constraint-Satisfaction-Problems/ex_19
        [Fact]
        public void Ch06Ex19AMinimalCycleCutsetLeavesAForest()
        {
            String[] graphs =
            {
                MapColoringCSP.AUSTRALIA, "A: B; B: C; C: D; D: E; E: A", "A: B C D; B: C D; C: D",
                "A: B C; B: C; C: D E; D: E", "A: B; B: C; D: "
            };
            foreach (String g in graphs)
            {
                Dictionary<String, List<String>> graph = MapColoringCSP.parseNeighbors(g);
                List<String> cut = cycleCutset(graph);
                Assert.True(isForest(graph, new HashSet<String>(cut)));
                // brute force over every subset: none smaller works
                List<String> vs = graph.Keys.ToList();
                int min = vs.Count;
                for (int mask = 0; mask < 1 << vs.Count; mask++)
                {
                    List<String> s = vs.Where((v, i) => (mask & (1 << i)) != 0).ToList();
                    if (s.Count < min && isForest(graph, new HashSet<String>(s)))
                    {
                        min = s.Count;
                    }
                }
                Assert.Equal(min, cut.Count);
            }

            // cutset conditioning on Australia: with SA = R fixed, the rest of the
            // mainland is a tree colored by the tree solver with G and B
            Dictionary<String, List<String>> australia = MapColoringCSP.parseNeighbors(MapColoringCSP.AUSTRALIA);
            Assert.Equal(new List<String> { "SA" }, cycleCutset(australia));
            // as in the community answer: Australia, the complete graph on 5 nodes and two triangles
            Assert.Equal(new List<int> { 1, 3, 2 }, new[]
            {
                MapColoringCSP.AUSTRALIA, "0: 1 2 3 4; 1: 2 3 4; 2: 3 4; 3: 4", "0: 1 2; 1: 2; 3: 4 5; 4: 5"
            }.Select(g => cycleCutset(MapColoringCSP.parseNeighbors(g)).Count).ToList());
            var mainland = new List<String> { "WA", "NT", "Q", "NSW", "V" };
            CSP<Variable, String> tree = coloringInOrder(
                mainland.ToDictionary(v => v, v => australia[v].Where(w => mainland.Contains(w)).ToList()), mainland,
                new[] { "G", "B" });
            Assignment<Variable, String> colored = new TreeCspSolver<Variable, String>().solve(tree);
            Assert.NotNull(colored);
            colored.add(new Variable("SA"), "R");
            colored.add(new Variable("T"), "G");
            var full = new MapColoringCSP(new[] { "R", "G", "B" }, MapColoringCSP.AUSTRALIA);
            Assert.True(solves(full, colored));
        }
    }
}
