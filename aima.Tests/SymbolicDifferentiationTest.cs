using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.symbolic;
using Xunit;
using static aima.core.logic.symbolic.SymbolicDifferentiation;

namespace aima.test
{
    // The expressions and the symbolic differentiation of logic.py of
    // aima-python, with its doctests.
    /**
     * @author Donato Meoli
     */
    public class SymbolicDifferentiationTest
    {
        private static readonly Expr x = Expr.symbol("x");
        private static readonly Expr y = Expr.symbol("y");

        [Fact]
        public void ExpressionsAreWrittenAsInAimaPython()
        {
            Assert.Equal("((2 * x) - 1)", (2 * x - 1).ToString());
            Assert.Equal("(x ** 2)", x.pow(2).ToString());
            Assert.Equal("-x", (-x).ToString());
            Assert.Equal("-(x + 1)", (-(x + 1)).ToString());
            Assert.Equal("log((x * x))", Expr.log(x * x).ToString());
            Assert.Equal("0.5", ((Expr)0.5).ToString());
        }

        [Fact]
        public void NumbersCombineAndExpressionsCompareByStructure()
        {
            Assert.True(((Expr)2 + 3).isNumber());
            Assert.Equal(5.0, ((Expr)2 + 3).getNumber());
            Assert.Equal(8.0, Expr.pow(2, 3).getNumber());
            Assert.Equal(x * y, x * y);
            Assert.NotEqual(x * y, y * x);
            Assert.True((Expr)1 == 1.0);
            Assert.False(x == y);
        }

        [Fact]
        public void DiffAppliesTheRulesWithoutSimplifying()
        {
            Assert.Equal("((x * 1) + (x * 1))", diff(x * x, x).ToString());
            Assert.Equal(1.0, diff(x, x).getNumber());
            Assert.Equal(0.0, diff(y, x).getNumber());
            Assert.Equal(0.0, diff(3, x).getNumber());
            Assert.Throws<ArgumentException>(() => diff(Expr.function("sin", x), x));
        }

        [Fact]
        public void SimpUsesTheRulesOfZeroOneAndEqualArguments()
        {
            Assert.Equal(x, simp(x + 0));
            Assert.Equal(x, simp(0 + x));
            Assert.Equal(2 * x, simp(x + x));
            Assert.Equal(0.0, simp(x + -x).getNumber());
            Assert.Equal(x, simp(-(-x)));
            Assert.Equal(-x, simp(0 - x));
            Assert.Equal(0.0, simp(x - x).getNumber());
            Assert.Equal(2 * x, simp(x - -x));
            Assert.Equal(0.0, simp(x * 0).getNumber());
            Assert.Equal(x, simp(1 * x));
            Assert.Equal(x.pow(2), simp(x * x));
            Assert.Equal(Expr.symbol("Undefined"), simp(x / 0));
            Assert.Equal(1.0, simp(x / x).getNumber());
            Assert.Equal(-1.0, simp(x / -x).getNumber());
            Assert.Equal(1.0, simp(x.pow(0)).getNumber());
            Assert.Equal(x, simp(x.pow(1)));
            Assert.Equal(0.0, simp(Expr.log(1)).getNumber());
            // nothing to simplify
            Assert.Equal(x + y, simp(x + y));
        }

        [Fact]
        public void DSimplifiesTheDerivative()
        {
            Assert.Equal("((2 * x) - 1)", d(x * x - x, x).ToString());
            Assert.Equal(3 * x.pow(2) + 2, d(x.pow(3) + 2 * x, x));
            Assert.Equal(x * x.pow(x - 1) + x.pow(x) * Expr.log(x), d(x.pow(x), x));
            Assert.Equal(2 * x / x.pow(2), d(Expr.log(x * x), x));
            // the variable of differentiation
            Assert.Equal(y, d(x * y, x));
        }
    }
}
