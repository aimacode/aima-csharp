using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using aima.core.learning.knowledge;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.parsing;
using aima.core.logic.fol.parsing.ast;
using Xunit;
using FolClause = aima.core.logic.fol.kb.data.Clause;
using FolLiteral = aima.core.logic.fol.kb.data.Literal;
using Literal = aima.core.learning.knowledge.Literal;

namespace aima.test
{
    // The exercises of chapter 19 (Knowledge in Learning) of aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises19Test
    {
        // 19-Knowledge-In-Learning/ex_1
        [Fact]
        public void Ch19Ex01FernandoSpeaksPortuguese()
        {
            FOLDomain domain = new FOLDomain();
            foreach (string c in new[] { "Fernando", "Jose", "Brazil", "Portuguese" })
            {
                domain.addConstant(c);
            }
            domain.addPredicate("Nationality");
            domain.addPredicate("Language");
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLOTTERLikeTheoremProver(10 * 1000, false));
            // the determination: the nationality determines the language
            string determination = "(((Nationality(x,n) AND Nationality(y,n)) AND Language(x,l)) => Language(y,l))";
            Assert.Single(kb.convertToClauses(kb.tell(determination)));
            kb.tell("Nationality(Fernando,Brazil)");
            kb.tell("Nationality(Jose,Brazil)");
            kb.tell("Language(Jose,Portuguese)");
            InferenceResult result = kb.ask("Language(Fernando,Portuguese)");
            Assert.True(result.isTrue());
            Assert.False(result.isUnknownDueToTimeout());
            Assert.False(kb.ask("Language(Fernando,Brazil)").isTrue());
        }

        private static FolClause clauseOf(FOLParser parser, params string[] literals)
        {
            return new FolClause(literals.Select(l => l.StartsWith("~")
                ? new FolLiteral((AtomicSentence)parser.parse(l.Substring(1)), true)
                : new FolLiteral((AtomicSentence)parser.parse(l))).ToList());
        }

        // 19-Knowledge-In-Learning/ex_5
        [Fact]
        public void Ch19Ex05TheChosenClausesResolveToTheGivenResolvent()
        {
            FOLDomain domain = new FOLDomain();
            domain.addConstant("A");
            domain.addConstant("B");
            domain.addPredicate("P");
            domain.addPredicate("Q");
            domain.addPredicate("R");
            domain.addFunction("F");
            FOLParser parser = new FOLParser(domain);
            // True => P(A,B), from a clause with an extra literal and its negation
            FolClause c = clauseOf(parser, "P(A,B)");
            Assert.Contains(c, clauseOf(parser, "P(A,B)", "R(A)").binaryResolvents(clauseOf(parser, "~R(A)")));
            // or from a general clause and a ground one
            Assert.Contains(c, clauseOf(parser, "P(x,y)", "~Q(x,y)").binaryResolvents(clauseOf(parser, "Q(A,B)")));
            // P(x,y) => P(x,F(y)), up to the renaming of the variables
            FolClause chain = clauseOf(parser, "~P(x,y)", "P(x,F(y))");
            List<FolClause> resolvents = clauseOf(parser, "~P(u,v)", "Q(u,v)")
                .binaryResolvents(clauseOf(parser, "~Q(w,z)", "P(w,F(z))"));
            Assert.Contains(chain, resolvents);
        }

        // 19-Knowledge-In-Learning/ex_7
        [Fact]
        public void Ch19Ex07FOILLiteralsOfABinaryPredicateOverFiveVariables()
        {
            FOILContainer kb = new FOILContainer(new[] { Literal.parse("R(A, B)") });
            Literal head = new Literal("Target", "a", "b", "c", "d", "e");
            // the argument pairs over the 5 old variables and one new one, with
            // at least one old variable
            string[] terms = { "a", "b", "c", "d", "e", "new" };
            int expected = 0;
            foreach (string t1 in terms)
            {
                foreach (string t2 in terms)
                {
                    if (t1 != "new" || t2 != "new")
                    {
                        expected++;
                    }
                }
            }
            List<Literal> literals = kb.newLiterals(head, new List<Literal>());
            Assert.Equal(expected, literals.Count);
            Assert.Equal(literals.Count, literals.Distinct().Count());
            Assert.All(literals, l => Assert.Contains(l.getTerms(), t => head.getTerms().Contains(t)));
        }

        // 19-Knowledge-In-Learning/ex_8
        [Fact]
        public void Ch19Ex08FOILLearnsAncestor()
        {
            string[][] parents =
            {
                new[] { "Elizabeth", "Anne" }, new[] { "Elizabeth", "Andrew" }, new[] { "Philip", "Anne" },
                new[] { "Philip", "Andrew" }, new[] { "Anne", "Peter" }, new[] { "Anne", "Zara" },
                new[] { "Mark", "Peter" }, new[] { "Mark", "Zara" }, new[] { "Andrew", "Beatrice" },
                new[] { "Andrew", "Eugenie" }, new[] { "Sarah", "Beatrice" }, new[] { "Sarah", "Eugenie" }
            };
            FOILContainer kb = new FOILContainer(parents.Select(p => new Literal("Parent", p[0], p[1])));
            List<string> people = parents.SelectMany(p => p).Distinct().ToList();
            HashSet<(string, string)> ancestors = new HashSet<(string, string)>(parents.Select(p => (p[0], p[1])));
            foreach (string[] p in parents)
            {
                foreach (string[] q in parents.Where(q => q[0] == p[1]))
                {
                    ancestors.Add((p[0], q[1]));
                }
            }
            List<Dictionary<string, string>> positive = new List<Dictionary<string, string>>();
            List<Dictionary<string, string>> negative = new List<Dictionary<string, string>>();
            foreach (string x in people)
            {
                foreach (string y in people.Where(y => y != x))
                {
                    Dictionary<string, string> e = new Dictionary<string, string> { { "x", x }, { "y", y } };
                    (ancestors.Contains((x, y)) ? positive : negative).Add(e);
                }
            }
            Literal target = Literal.parse("Ancestor(x, y)");
            Task<List<HornClause>> learning = Task.Run(() => kb.foil(positive, negative, target));
            Assert.True(learning.Wait(TimeSpan.FromSeconds(60)), "FOIL did not terminate");
            List<HornClause> clauses = learning.Result;
            Assert.NotEmpty(clauses);

            // the examples covered by a clause, on the facts of the container
            Func<HornClause, Dictionary<string, string>, bool> covers = (clause, example) =>
            {
                IEnumerable<Dictionary<string, string>> extended = new[] { example };
                foreach (Literal l in clause.getBody())
                {
                    extended = extended.SelectMany(d => kb.extendExample(d, l)).ToList();
                }
                return extended.Any();
            };
            Assert.All(positive, e => Assert.Contains(clauses, c => covers(c, e)));
            Assert.All(negative, e => Assert.DoesNotContain(clauses, c => covers(c, e)));
        }
    }
}
