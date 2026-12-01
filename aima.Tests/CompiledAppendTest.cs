using System.Collections.Generic;
using aima.core.logic.fol.inference.compiled;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class CompiledAppendTest
    {
        private static List<object> list(params object[] items)
        {
            return new List<object>(items);
        }

        private static void assertSolution(object[] expected, object[] solution)
        {
            Assert.Equal(3, solution.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.Equal((List<object>)expected[i], (List<object>)solution[i]);
            }
        }

        [Fact]
        public void AppendFindsEverySplitOfAList()
        {
            Append append = new Append();
            List<object[]> solutions = append.appendSolutions(new LogicVariable(), new LogicVariable(), list(1, 2, 3));
            Assert.Equal(4, solutions.Count);
            assertSolution(new object[] { list(), list(1, 2, 3), list(1, 2, 3) }, solutions[0]);
            assertSolution(new object[] { list(1), list(2, 3), list(1, 2, 3) }, solutions[1]);
            assertSolution(new object[] { list(1, 2), list(3), list(1, 2, 3) }, solutions[2]);
            assertSolution(new object[] { list(1, 2, 3), list(), list(1, 2, 3) }, solutions[3]);
            // every binding was undone
            Assert.Equal(0, append.getTrail().pointer());
        }

        [Fact]
        public void AppendConcatenatesTwoLists()
        {
            Append append = new Append();
            List<object[]> solutions = append.appendSolutions(list(1, 2), list(3), new LogicVariable());
            Assert.Single(solutions);
            assertSolution(new object[] { list(1, 2), list(3), list(1, 2, 3) }, solutions[0]);
            Assert.Empty(append.appendSolutions(list(1), list(2), list(1, 3)));
            Assert.Equal(0, append.getTrail().pointer());
        }

        [Fact]
        public void AppendCallsTheContinuationWithTheVariablesBound()
        {
            Append append = new Append();
            LogicVariable x = new LogicVariable();
            List<object> found = new List<object>();
            // Append(X, [c], [a, b, c])
            append.append(x, Cons.list("c"), Cons.list("a", "b", "c"), () => found.Add(Trail.resolve(x)));
            Assert.Single(found);
            Assert.Equal(list("a", "b"), (List<object>)found[0]);
        }

        [Fact]
        public void TrailUndoesTheBindings()
        {
            Trail trail = new Trail();
            LogicVariable x = new LogicVariable();
            LogicVariable y = new LogicVariable();
            Assert.True(trail.unify(Cons.list(x, 2), Cons.list(1, y)));
            Assert.Equal(1, Trail.deref(x));
            Assert.Equal(2, Trail.deref(y));
            Assert.False(trail.unify(x, 3));
            trail.reset(0);
            Assert.Same(x, Trail.deref(x));
            Assert.Equal(0, trail.pointer());
        }

        [Fact]
        public void AppendOfEmptyLists()
        {
            Append append = new Append();
            // the empty list splits only into two empty lists
            List<object[]> solutions = append.appendSolutions(new LogicVariable(), new LogicVariable(), list());
            Assert.Single(solutions);
            assertSolution(new object[] { list(), list(), list() }, solutions[0]);
            // appending the empty list is the identity, on either side
            assertSolution(new object[] { list(), list(1), list(1) },
                Assert.Single(append.appendSolutions(list(), list(1), new LogicVariable())));
            assertSolution(new object[] { list(1), list(), list(1) },
                Assert.Single(append.appendSolutions(list(1), list(), new LogicVariable())));
            Assert.Empty(append.appendSolutions(list(), list(), list(1)));
            Assert.Equal(0, append.getTrail().pointer());
        }
    }
}
