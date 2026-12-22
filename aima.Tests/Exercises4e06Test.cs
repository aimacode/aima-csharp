using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.map;
using aima.core.search.csp;
using aima.core.search.csp.solver;
using aima.core.search.csp.solver.inference;
using aima.core.search.uninformed;
using Xunit;
using static aima.test.SearchTestUtil;
using R = aima.core.environment.map.SimplifiedRoadMapOfPartOfRomania;

namespace aima.test
{
    /**
     * Tests of the exercises new in the 4th edition, chapter 6 (constraint
     * satisfaction problems).
     *
     * @author Donato Meoli
     */
    public class Exercises4e06Test
    {
        // a binary constraint given by a condition on (X, x, Y, y), true while
        // one of its variables is unassigned
        private class Binary<VAL> : Constraint<Variable, VAL>
        {
            private readonly List<Variable> scope;
            private readonly Func<string, VAL, string, VAL, bool> condition;

            public Binary(Variable x, Variable y, Func<string, VAL, string, VAL, bool> condition)
            {
                scope = new List<Variable> { x, y };
                this.condition = condition;
            }

            public List<Variable> getScope()
            {
                return scope;
            }

            public bool isSatisfiedWith(Assignment<Variable, VAL> assignment)
            {
                if (!assignment.tryGetValue(scope[0], out VAL x) || !assignment.tryGetValue(scope[1], out VAL y))
                {
                    return true;
                }
                return condition(scope[0].getName(), x, scope[1].getName(), y);
            }
        }

        // picks the variable to pop from the queue of AC-3 at random
        private class RandomArcHeuristic<VAL> : ArcHeuristic<Variable, VAL>
        {
            private readonly Random random;

            public RandomArcHeuristic(Random random)
            {
                this.random = random;
            }

            public int select(CSP<Variable, VAL> csp, IReadOnlyList<Variable> secondVariables)
            {
                return random.Next(secondVariables.Count);
            }
        }

        private static Variable V(string name)
        {
            return new Variable(name);
        }

        // a CSP over the named variables with a binary constraint on each edge
        private static CSP<Variable, VAL> csp<VAL>(IEnumerable<string> names, Func<string, IEnumerable<VAL>> domain,
            IEnumerable<(string, string)> edges, Func<string, VAL, string, VAL, bool> condition)
        {
            var result = new CSP<Variable, VAL>(names.Select(V).ToList());
            foreach (Variable var in result.getVariables())
            {
                result.setDomain(var, new Domain<VAL>(domain(var.getName()).ToList()));
            }
            foreach ((string x, string y) in edges)
            {
                result.addConstraint(new Binary<VAL>(V(x), V(y), condition));
            }
            return result;
        }

        private static IEnumerable<(string, string)> allPairs(IList<string> names)
        {
            for (int i = 0; i < names.Count; i++)
            {
                for (int j = i + 1; j < names.Count; j++)
                {
                    yield return (names[i], names[j]);
                }
            }
        }

        private static bool differentValues<VAL>(string x, VAL a, string y, VAL b)
        {
            return !a.Equals(b);
        }

        // the complete consistent assignments, by enumeration in the order of the
        // variables and of their domains
        private static List<Assignment<Variable, VAL>> solutions<VAL>(CSP<Variable, VAL> csp)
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
                result.Add(assignment.clone());
                return;
            }
            foreach (VAL value in csp.getDomain(vars[index]))
            {
                assignment.add(vars[index], value);
                if (assignment.isConsistent(csp.getConstraints(vars[index])))
                {
                    enumerate(csp, index + 1, assignment, result);
                }
                assignment.remove(vars[index]);
            }
        }

        private static string show<VAL>(CSP<Variable, VAL> csp, Assignment<Variable, VAL> assignment)
        {
            return assignment == null
                ? "none"
                : string.Join(",", csp.getVariables().Select(v => v + "=" + assignment.getValue(v)));
        }

        private static string domains<VAL>(CSP<Variable, VAL> csp)
        {
            return string.Join(";", csp.getVariables().Select(v =>
                v + "=" + string.Join(",", csp.getDomain(v).Select(x => x.ToString()).OrderBy(x => x))));
        }

        private static bool isArcConsistent<VAL>(CSP<Variable, VAL> csp)
        {
            foreach (Constraint<Variable, VAL> constraint in csp.getConstraints())
            {
                List<Variable> scope = constraint.getScope();
                foreach ((Variable x, Variable y) in new[] { (scope[0], scope[1]), (scope[1], scope[0]) })
                {
                    foreach (VAL a in csp.getDomain(x))
                    {
                        bool supported = false;
                        foreach (VAL b in csp.getDomain(y))
                        {
                            var assignment = new Assignment<Variable, VAL>();
                            assignment.add(x, a);
                            assignment.add(y, b);
                            supported |= constraint.isSatisfiedWith(assignment);
                        }
                        if (!supported)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        private static Assignment<Variable, VAL> assign<VAL>(string var, VAL value)
        {
            var result = new Assignment<Variable, VAL>();
            result.add(V(var), value);
            return result;
        }

        private static FlexibleBacktrackingSolver<Variable, VAL> backtracking<VAL>()
        {
            return new FlexibleBacktrackingSolver<Variable, VAL>();
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_1
        // 4e/6/MDBS
        [Fact]
        public void Ch4e06Ex01SeatingTheFamily()
        {
            string[] people = { "M", "D", "B", "S", "T", "G" };
            Func<string, int, string, int, bool> constraint = (A, a, B, b) =>
            {
                if (a == b)
                {
                    return false;
                }
                foreach ((string X, int x) in new[] { (A, a), (B, b) })
                {
                    if (X == "G" && x != 1 && x != 6)
                    {
                        // the unary constraint, as a constraint
                        return false;
                    }
                }
                var pair = new HashSet<string> { A, B };
                if (pair.SetEquals(new[] { "B", "M" }) || pair.SetEquals(new[] { "B", "D" })
                    || pair.SetEquals(new[] { "S", "T" }))
                {
                    return Math.Abs(a - b) == 1;
                }
                return true;
            };
            var problem = csp(people, p => Enumerable.Range(1, 6), allPairs(people), constraint);
            Assignment<Variable, int> solution = backtracking<int>().solve(problem);
            Assert.Contains(show(problem, solution), solutions(problem).Select(s => show(problem, s)));
            Func<string, int> at = p => solution.getValue(V(p));
            Assert.True(at("G") == 1 || at("G") == 6);
            Assert.Equal(1, Math.Abs(at("S") - at("T")));
            Assert.True(Math.Min(at("M"), at("D")) < at("B") && at("B") < Math.Max(at("M"), at("D")));
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_2
        // 4e/6/XYAC
        [Fact]
        public void Ch4e06Ex02ReviseKeepsTheSupportedValues()
        {
            Func<string, int, string, int, bool> constraint = (A, a, B, b) =>
            {
                (int x, int y) = A == "X" ? (a, b) : (b, a);
                return x < y && x + y > 8;
            };
            int[] ys = { 2, 4, 6 };
            var problem = csp(new[] { "X", "Y" }, v => v == "X" ? Enumerable.Range(1, 6) : ys,
                new[] { ("X", "Y") }, constraint);
            new AC3Strategy<Variable, int>().revise(problem, V("X"), V("Y"));
            // what is left of X is exactly the values with a support in Y, and Y is untouched
            Assert.Equal(Enumerable.Range(1, 6).Where(x => ys.Any(y => constraint("X", x, "Y", y))).ToList(),
                problem.getDomain(V("X")).asList());
            Assert.Equal(ys.ToList(), problem.getDomain(V("Y")).asList());
        }

        // a random binary CSP: each pair of variables is constrained with
        // probability density, and each constraint forbids a fraction tightness
        // of the value pairs
        private static CSP<Variable, int> randomCsp(Random rng, int n = 6, int d = 3, double density = 0.5,
            double tightness = 0.4)
        {
            List<string> names = Enumerable.Range(0, n).Select(i => i.ToString()).ToList();
            var allowed = new Dictionary<(string, string), HashSet<(int, int)>>();
            foreach ((string a, string b) in allPairs(names))
            {
                if (rng.NextDouble() < density)
                {
                    List<(int, int)> pairs = (from x in Enumerable.Range(0, d) from y in Enumerable.Range(0, d)
                        select (x, y)).ToList();
                    var ok = new HashSet<(int, int)>();
                    int keep = (int)Math.Round(pairs.Count * (1 - tightness), MidpointRounding.ToEven);
                    while (ok.Count < keep)
                    {
                        ok.Add(pairs[rng.Next(pairs.Count)]);
                    }
                    allowed[(a, b)] = ok;
                }
            }
            return csp(names, v => Enumerable.Range(0, d), allowed.Keys,
                (A, a, B, b) => allowed[(A, B)].Contains((a, b)));
        }

        // the domains left by AC-3 popping the queue in a random order, null if it
        // finds the CSP inconsistent (it then stops at once, with domains that
        // depend on the order)
        private static string ac3Domains(CSP<Variable, int> csp, Random order)
        {
            CSP<Variable, int> copy = csp.copyDomains();
            if (new AC3Strategy<Variable, int>(new RandomArcHeuristic<int>(order)).apply(copy).inconsistencyFound())
            {
                return null;
            }
            return domains(copy);
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_3
        // 4e/6/CPTF
        [Fact]
        public void Ch4e06Ex03ArcConsistencyAndForwardChecking()
        {
            Random rng = new Random(3);
            for (int i = 0; i < 50; i++)
            {
                CSP<Variable, int> problem = randomCsp(rng);
                string first = domains(problem);
                CSP<Variable, int> fifo = problem.copyDomains();
                string expected = new AC3Strategy<Variable, int>().apply(fifo).inconsistencyFound()
                    ? null
                    : domains(fifo);
                // (viii) false: any order of the queue gives the same domains, as in the authors' answer
                for (int k = 0; k < 3; k++)
                {
                    Assert.Equal(expected, ac3Domains(problem, rng));
                }
                Assert.Equal(first, domains(problem));
                // (vi) true: what forward checking removes after X0 = x, arc consistency removes too
                Variable x0 = V("0");
                foreach (int x in problem.getDomain(x0))
                {
                    CSP<Variable, int> fc = problem.copyDomains();
                    new ForwardCheckingStrategy<Variable, int>().apply(fc, assign("0", x), x0);
                    CSP<Variable, int> ac = problem.copyDomains();
                    ac.setDomain(x0, new Domain<int>(x));
                    if (!new AC3Strategy<Variable, int>().apply(ac).inconsistencyFound())
                    {
                        Assert.True(ac.getVariables().All(v =>
                            ac.getDomain(v).All(value => fc.getDomain(v).contains(value))));
                    }
                }
            }
            // (vii) false: on the chain X - Y - Z with X != Y and Y != Z, after X = 1 arc
            // consistency removes 1 from Z (through Y = {2}), forward checking does not
            var chain = csp(new[] { "X", "Y", "Z" }, v => new[] { 1, 2 }, new[] { ("X", "Y"), ("Y", "Z") },
                differentValues<int>);
            new ForwardCheckingStrategy<Variable, int>().apply(chain, assign("X", 1), V("X"));
            Assert.Equal(new List<int> { 1, 2 }, chain.getDomain(V("Z")).asList());
            // (i) false: so the CSP is not arc consistent after forward checking
            Assert.False(isArcConsistent(chain));
            chain.setDomain(V("X"), new Domain<int>(1));
            new AC3Strategy<Variable, int>().apply(chain);
            Assert.Equal(new List<int> { 1 }, chain.getDomain(V("Z")).asList());
            // (iv) true: two search algorithms can return different solutions
            var colors = csp(new[] { "A", "B", "C" }, v => new[] { 1, 2, 3 }, new[] { ("A", "B") }, differentValues<int>);
            var found = new HashSet<string>
            {
                show(colors, backtracking<int>().solve(colors)),
                show(colors, backtracking<int>().set(CspHeuristics.lcv<Variable, int>()).solve(colors))
            };
            Random random = new Random(3);
            for (int i = 0; i < 20; i++)
            {
                found.Add(show(colors, new MinConflictsSolver<Variable, int>(100, random).solve(colors)));
            }
            Assert.True(found.Count > 1);
        }

        private static readonly HashSet<(string, string)> LESS = new HashSet<(string, string)>
        {
            ("X11", "X12"), ("X13", "X23"), ("X14", "X24"), ("X32", "X22"), ("X32", "X42")
        };

        // the 4x4 Futoshiki of the figure: X11 < X12, X13 < X23, X14 < X24,
        // X32 < X22, X32 < X42, with X34 = 3 and X43 = 2 as unary constraints on
        // the domains
        private static CSP<Variable, int> futoshiki()
        {
            List<string> cells = (from i in Enumerable.Range(1, 4) from j in Enumerable.Range(1, 4)
                select "X" + i + j).ToList();
            var edges = allPairs(cells).Where(p => p.Item1[1] == p.Item2[1] || p.Item1[2] == p.Item2[2]);
            Func<string, int, string, int, bool> constraint = (A, a, B, b) =>
            {
                if ((A[1] == B[1] || A[2] == B[2]) && a == b)
                {
                    return false;
                }
                return !(LESS.Contains((A, B)) && a >= b || LESS.Contains((B, A)) && b >= a);
            };
            return csp(cells, c => c == "X34" ? new[] { 3 } : c == "X43" ? new[] { 2 } : new[] { 1, 2, 3, 4 },
                edges, constraint);
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_4
        // 4e/6/FUTO
        [Fact]
        public void Ch4e06Ex04Futoshiki()
        {
            CSP<Variable, int> problem = futoshiki();
            Assignment<Variable, int> solution = backtracking<int>().set(CspHeuristics.mrv<Variable, int>())
                .set(new ForwardCheckingStrategy<Variable, int>()).solve(futoshiki());
            Assert.True(solution.isSolution(futoshiki()));
            // (b) the two arcs between X14 and X24 alone keep the values AC3 keeps there
            CSP<Variable, int> local = futoshiki();
            var ac3 = new AC3Strategy<Variable, int>();
            for (int i = 0; i < 2; i++)
            {
                ac3.revise(local, V("X14"), V("X24"));
                ac3.revise(local, V("X24"), V("X14"));
            }
            Assert.False(new AC3Strategy<Variable, int>().apply(problem).inconsistencyFound());
            Assert.True(isArcConsistent(problem));
            foreach (string v in new[] { "X14", "X24" })
            {
                Assert.True(problem.getDomain(V(v)).All(x => local.getDomain(V(v)).contains(x)));
            }
            // (c)-(e) arc consistency keeps the solution and agrees with AC4
            Assert.True(problem.getVariables().All(v => problem.getDomain(v).contains(solution.getValue(v))));
            CSP<Variable, int> other = futoshiki();
            new AC4Strategy<Variable, int>().apply(other);
            Assert.Equal(domains(problem), domains(other));
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_5
        // 4e/6/ABCT
        [Fact]
        public void Ch4e06Ex05ArcConsistencyOnATriangle()
        {
            string[] abc = { "A", "B", "C" };
            Func<Func<string, int[]>, CSP<Variable, int>> triangle = d => csp<int>(abc, d, allPairs(abc), differentValues<int>);

            CSP<Variable, int> problem = triangle(v => new[] { 1, 2 });
            bool consistent = !new AC3Strategy<Variable, int>().apply(problem).inconsistencyFound();
            CSP<Variable, int> other = triangle(v => new[] { 1, 2 });
            Assert.Equal(consistent, !new AC4Strategy<Variable, int>().apply(other).inconsistencyFound());
            Assert.Equal(domains(problem), domains(other));
            Assert.Equal(consistent, isArcConsistent(problem));
            CSP<Variable, int> fresh = triangle(v => new[] { 1, 2 });
            Assert.Equal(solutions(fresh).Count > 0, backtracking<int>().solve(fresh) != null);
            // on another instance, A = 1 makes arc consistency solve the triangle
            problem = triangle(v => v == "A" ? new[] { 1 } : v == "B" ? new[] { 1, 2, 3 } : new[] { 2, 3 });
            Assert.False(new AC3Strategy<Variable, int>().apply(problem).inconsistencyFound());
            Assert.Equal("A=1;B=2,3;C=2,3", domains(problem));
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_7
        // 4e/6/RCSP
        [Fact]
        public void Ch4e06Ex07RandomCspsAreHardInACriticalRange()
        {
            Random rng = new Random(7);
            Func<double, int> effort = ratio =>
            {
                int n = 15;
                CSP<Variable, int> problem = randomCsp(rng, n, 3, Math.Min(1, ratio / ((n - 1) / 2.0)), 0.33);
                var solver = backtracking<int>();
                var counter = new StepCounter<Variable, int>();
                solver.addCspListener(counter);
                solver.solve(problem);
                return counter.getResults().getInt(StepCounter<Variable, int>.ASSIGNMENT_COUNT);
            };
            double[] ratios = { 0.5, 1, 1.5, 2, 3, 4, 7 };
            List<int> work = ratios.Select(r => Enumerable.Range(0, 20).Sum(i => effort(r))).ToList();
            int peak = work.IndexOf(work.Max());
            // the solving effort is low at both ends and peaks in a critical range,
            // as in the authors' answer
            Assert.True(0 < peak && peak < ratios.Length - 1);
            Assert.True(work[0] < work.Max() / 2.0 && work[work.Count - 1] < work.Max() / 2.0);
        }

        // unary constraints as domains: B in {P, R}, C != S, D != Q
        private static CSP<Variable, string> restaurant()
        {
            var domain = new Dictionary<string, string[]>
            {
                { "A", new[] { "P", "Q", "R", "S" } }, { "B", new[] { "P", "R" } }, { "C", new[] { "P", "Q", "R" } },
                { "D", new[] { "P", "R", "S" } }
            };
            return csp(new[] { "A", "B", "C", "D" }, v => domain[v],
                new[] { ("A", "B"), ("A", "C"), ("B", "C"), ("C", "D") },
                (A, a, B, b) => new HashSet<string> { A, B }.SetEquals(new[] { "A", "C" }) ? a == b : a != b);
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_8
        // 4e/6/BCTA
        [Fact]
        public void Ch4e06Ex08BacktrackingForwardCheckingAndMinConflicts()
        {
            // (b) backtracking in alphabetical order returns the first solution in that order
            CSP<Variable, string> problem = restaurant();
            Assert.Equal(show(problem, solutions(restaurant())[0]), show(problem, backtracking<string>().solve(problem)));
            // (c) forward checking after A = P removes exactly the values that clash with it
            problem = restaurant();
            CSP<Variable, string> before = restaurant();
            new ForwardCheckingStrategy<Variable, string>().apply(problem, assign("A", "P"), V("A"));
            var removals = new List<string>();
            var clashes = new List<string>();
            foreach (Constraint<Variable, string> constraint in problem.getConstraints(V("A")))
            {
                Variable B = problem.getNeighbor(V("A"), constraint);
                foreach (string b in before.getDomain(B))
                {
                    if (!problem.getDomain(B).contains(b))
                    {
                        removals.Add(B + "=" + b);
                    }
                    Assignment<Variable, string> pair = assign("A", "P");
                    pair.add(B, b);
                    if (!constraint.isSatisfiedWith(pair))
                    {
                        clashes.Add(B + "=" + b);
                    }
                }
            }
            Assert.Equal(clashes.OrderBy(x => x), removals.OrderBy(x => x));
            // (d) the conflicts of B are the violated constraints, and min-conflicts takes the fewest
            var current = new Assignment<Variable, string>();
            problem = restaurant();
            foreach (Variable v in problem.getVariables())
            {
                current.add(v, "P");
            }
            foreach (string b in problem.getDomain(V("B")))
            {
                Assignment<Variable, string> changed = current.clone();
                changed.add(V("B"), b);
                Assert.Equal(problem.getConstraints(V("B")).Count(c => !c.isSatisfiedWith(changed)),
                    MinConflictsSolver<Variable, string>.conflicts(problem, V("B"), b, current));
            }
            string best = new MinConflictsSolver<Variable, string>(100, new Random(8)).minConflictsValue(problem, V("B"),
                current);
            Assert.Equal(problem.getDomain(V("B")).Min(b => MinConflictsSolver<Variable, string>.conflicts(problem,
                    V("B"), b, current)),
                MinConflictsSolver<Variable, string>.conflicts(problem, V("B"), best, current));
        }

        // solves a CSP whose graph is a tree once X is removed: for each value of
        // X, keeps the values of its neighbors consistent with it and solves the
        // rest as a tree
        private static Assignment<Variable, int> cutsetConditioning(CSP<Variable, int> problem, Variable X)
        {
            List<Variable> rest = problem.getVariables().Where(v => !v.Equals(X)).ToList();
            foreach (int x in problem.getDomain(X))
            {
                var tree = new CSP<Variable, int>(rest);
                foreach (Variable v in rest)
                {
                    tree.setDomain(v, new Domain<int>(problem.getDomain(v).Where(y =>
                    {
                        var pair = new Assignment<Variable, int>();
                        pair.add(X, x);
                        pair.add(v, y);
                        return pair.isConsistent(problem.getConstraints(X));
                    }).ToList()));
                }
                foreach (Constraint<Variable, int> constraint in problem.getConstraints())
                {
                    if (!constraint.getScope().Contains(X))
                    {
                        tree.addConstraint(constraint);
                    }
                }
                Assignment<Variable, int> assignment = new TreeCspSolver<Variable, int>().solve(tree);
                if (assignment != null)
                {
                    assignment.add(X, x);
                    return assignment;
                }
            }
            return null;
        }

        private static IEnumerable<(string, string)> cycle(int n)
        {
            return Enumerable.Range(0, n).Select(i => (i.ToString(), ((i + 1) % n).ToString()));
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_9
        // 4e/6/CGCS
        [Fact]
        public void Ch4e06Ex09CutsetConditioningOnACycle()
        {
            Random rng = new Random(9);
            for (int n = 3; n < 9; n++)
            {
                foreach (int d in new[] { 2, 3 })
                {
                    var allowed = new Dictionary<(string, string), HashSet<(int, int)>>();
                    foreach ((string a, string b) in cycle(n))
                    {
                        var ok = new HashSet<(int, int)>();
                        for (int x = 0; x < d; x++)
                        {
                            for (int y = 0; y < d; y++)
                            {
                                if (rng.NextDouble() < 0.6)
                                {
                                    ok.Add((x, y));
                                }
                            }
                        }
                        allowed[(a, b)] = ok;
                    }
                    var problem = csp(Enumerable.Range(0, n).Select(i => i.ToString()), v => Enumerable.Range(0, d),
                        cycle(n), (A, a, B, b) => allowed[(A, B)].Contains((a, b)));
                    Assignment<Variable, int> result = cutsetConditioning(problem, V("0"));
                    // the same answer as backtracking: a solution exactly when there is one
                    Assert.Equal(result == null, backtracking<int>().solve(problem) == null);
                    Assert.True(result == null || result.isSolution(problem));
                }
            }
            // the odd cycle with two colors has no solution, the one with three has
            foreach ((int d, bool expected) in new[] { (2, false), (3, true) })
            {
                var odd = csp(Enumerable.Range(0, 5).Select(i => i.ToString()), v => Enumerable.Range(0, d), cycle(5),
                    differentValues<int>);
                Assert.Equal(expected, cutsetConditioning(odd, V("0")) != null);
            }
        }

        private static readonly Map ROMANIA = new R();
        private const string NO_OP = "NoOp";

        // the CSP of the authors' answer with S_{t+1} = Result(S_t, A_t) made
        // binary: Z_t is the pair (S_t, A_t), Z_0 starts in the initial state and
        // Z_{T-1} reaches a goal
        private static List<string> planAsCsp(string initial, string goal, List<string> states, int T)
        {
            Func<(string, string), string> result = p => p.Item2 == NO_OP ? p.Item1 : p.Item2;
            Func<int, List<(string, string)>> pairs = t =>
                (from s in states
                    from a in ROMANIA.getPossibleNextLocations(s).Append(NO_OP)
                    where (t > 0 || s == initial) && (t < T - 1 || result((s, a)) == goal)
                    select (s, a)).ToList();
            List<string> names = Enumerable.Range(0, T).Select(t => t.ToString()).ToList();
            var problem = new CSP<Variable, (string, string)>(names.Select(V).ToList());
            for (int t = 0; t < T; t++)
            {
                problem.setDomain(V(names[t]), new Domain<(string, string)>(pairs(t)));
            }
            for (int t = 0; t + 1 < T; t++)
            {
                problem.addConstraint(new Binary<(string, string)>(V(names[t]), V(names[t + 1]),
                    (A, a, B, b) => b.Item1 == result(a)));
            }
            Assignment<Variable, (string, string)> solution = backtracking<(string, string)>()
                .set(new ForwardCheckingStrategy<Variable, (string, string)>()).solve(problem);
            return solution == null ? null : names.Select(t => solution.getValue(V(t)).Item2).ToList();
        }

        // 4e6-Constraint-Satisfaction-Problems/ex_11
        // 4e/6/SPCS
        [Fact]
        public void Ch4e06Ex11PlanningAsAConstraintSatisfactionProblem()
        {
            List<string> states = ROMANIA.getLocations().OrderBy(s => s, StringComparer.Ordinal).ToList();
            int shortest = new BreadthFirstSearch().search(mapProblem(ROMANIA, R.ARAD, R.BUCHAREST)).Count;
            for (int T = 1; T < shortest + 2; T++)
            {
                List<string> plan = planAsCsp(R.ARAD, R.BUCHAREST, states, T);
                // a plan of T steps (padded with NoOp) exists exactly from the shortest length on,
                // as in the authors' answer
                Assert.Equal(T >= shortest, plan != null);
                if (plan != null)
                {
                    string state = R.ARAD;
                    foreach (string action in plan)
                    {
                        if (action != NO_OP)
                        {
                            Assert.Contains(action, ROMANIA.getPossibleNextLocations(state));
                            state = action;
                        }
                    }
                    Assert.Equal(R.BUCHAREST, state);
                    Assert.True(plan.Count(a => a != NO_OP) >= shortest);
                }
            }
        }
    }
}
