using System;
using System.Collections.Generic;
using aima.core.logic.fol;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.parsing;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // The Martelli-Montanari unification of aima-python's test_unify_mm, and
    // the UNIFY of Figure 9.1 on the same atoms.
    /**
     * @author Donato Meoli
     */
    public class UnifyMMTest
    {
        private readonly FOLParser parser;
        private readonly MartelliMontanariUnifier mm = new MartelliMontanariUnifier();

        public UnifyMMTest()
        {
            FOLDomain domain = new FOLDomain();
            foreach (string c in new[] { "A", "B", "John", "Four", "Six", "Three" })
            {
                domain.addConstant(c);
            }
            foreach (string p in new[] { "P", "Q", "American", "Weapon", "Knows" })
            {
                domain.addPredicate(p);
            }
            foreach (string f in new[] { "F", "G", "Mother" })
            {
                domain.addFunction(f);
            }
            parser = new FOLParser(domain);
        }

        // expected as "x=G(u,a) z=a", or "" for the empty substitution
        private static void assertSubstitution(string expected, Dictionary<Variable, Term> theta)
        {
            Assert.NotNull(theta);
            string[] pairs = expected.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(pairs.Length, theta.Count);
            foreach (string pair in pairs)
            {
                string[] kv = pair.Split('=');
                Assert.True(theta.TryGetValue(new Variable(kv[0]), out Term value), "no binding for " + kv[0]);
                Assert.Equal(kv[1], value.ToString());
            }
        }

        [Fact]
        public void UnifiesVariablesAndConstants()
        {
            Variable x = new Variable("x");
            assertSubstitution("", mm.unify(x, new Variable("x")));
            assertSubstitution("x=Three", mm.unify(x, new Constant("Three")));
            assertSubstitution("x=Three", mm.unify(new Constant("Three"), x));
        }

        [Theory]
        [InlineData("P(x,Four,y)", "P(Six,y,Four)", "x=Six y=Four")]
        [InlineData("Q(x)", "Q(B)", "x=B")]
        [InlineData("(American(x) AND Weapon(B))", "(American(A) AND Weapon(y))", "x=A y=B")]
        [InlineData("P(F(x,z),G(u,z))", "P(F(y,a),y)", "x=G(u,a) z=a y=G(u,a)")]
        // aima-python issue 1053: x is bound to F(A), not to F(z)
        [InlineData("P(A,x,F(G(y)))", "P(z,F(z),F(u))", "z=A x=F(A) u=G(y)")]
        [InlineData("P(x,A,F(G(y)))", "P(F(z),z,F(u))", "x=F(A) z=A u=G(y)")]
        [InlineData("Knows(John,x)", "Knows(y,Mother(y))", "y=John x=Mother(John)")]
        public void UnifiesCompoundExpressions(string s1, string s2, string expected)
        {
            assertSubstitution(expected, mm.unify(parser.parse(s1), parser.parse(s2)));
        }

        [Theory]
        [InlineData("Q(A)", "Q(B)")]
        [InlineData("P(x,y)", "Q(x,y)")]
        [InlineData("P(x)", "P(x,y)")]
        [InlineData("Q(x)", "Q(F(x))")]
        [InlineData("P(x,F(x))", "P(F(y),y)")]
        [InlineData("Knows(John,x)", "Knows(x,Mother(x))")]
        public void FailsOnClashesAndOccurChecks(string s1, string s2)
        {
            Assert.Null(mm.unify(parser.parse(s1), parser.parse(s2)));
        }

        [Fact]
        public void ExtendsTheGivenSubstitution()
        {
            Dictionary<Variable, Term> theta = new Dictionary<Variable, Term> { { new Variable("x"), new Constant("A") } };
            assertSubstitution("x=A y=A", mm.unify(parser.parse("Q(x)"), parser.parse("Q(y)"), theta));
            theta = new Dictionary<Variable, Term> { { new Variable("x"), new Constant("A") } };
            Assert.Null(mm.unify(parser.parse("Q(x)"), parser.parse("Q(B)"), theta));
            Assert.Null(mm.unify(parser.parse("Q(x)"), parser.parse("Q(B)"), null));
        }

        [Fact]
        public void UnifyOfFigure91AgreesOnTheBookExamples()
        {
            Unifier unifier = new Unifier();
            assertSubstitution("x=B", unifier.unify(parser.parse("Q(x)"), parser.parse("Q(B)")));
            assertSubstitution("x=Six y=Four", unifier.unify(parser.parse("P(x,Four,y)"), parser.parse("P(Six,y,Four)")));
            Assert.Null(unifier.unify(parser.parse("Q(A)"), parser.parse("Q(B)")));
            Assert.Null(unifier.unify(parser.parse("Knows(John,x)"), parser.parse("Knows(x,Mother(x))")));
        }

        [Fact]
        public void IdenticalAtomsUnifyWithTheEmptySubstitution()
        {
            Unifier unifier = new Unifier();
            foreach (string s in new[] { "P(A,B,Four)", "Q(x)", "P(F(x,y),G(u,A))" })
            {
                assertSubstitution("", mm.unify(parser.parse(s), parser.parse(s)));
                assertSubstitution("", unifier.unify(parser.parse(s), parser.parse(s)));
            }
            // a variable with a variable
            assertSubstitution("x=y", unifier.unify(parser.parse("Q(x)"), parser.parse("Q(y)")));
            Assert.Single(mm.unify(parser.parse("Q(x)"), parser.parse("Q(y)")));
        }
    }
}
