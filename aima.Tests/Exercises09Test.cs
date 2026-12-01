using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // The exercises of chapter 9 (Inference in First-Order Logic) of
    // aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises09Test
    {
        private static FOLDomain domainOf(string[] constants, string[] predicates, string[] functions)
        {
            FOLDomain domain = new FOLDomain();
            foreach (string c in constants)
            {
                domain.addConstant(c);
            }
            foreach (string p in predicates)
            {
                domain.addPredicate(p);
            }
            foreach (string f in functions)
            {
                domain.addFunction(f);
            }
            return domain;
        }

        private static HashSet<string> answers(InferenceResult result, string variable)
        {
            return new HashSet<string>(result.getProofs().Select(p => p.getAnswerBindings()[new Variable(variable)].ToString()));
        }

        // whenever UNIFY succeeds, SUBST makes the two sentences identical
        private static void unifyPairs(string[][] pairs, bool[] unifiable)
        {
            FOLParser parser = new FOLParser(domainOf(new[] { "A", "B", "John", "Jerry" },
                new[] { "P", "Q", "Older", "Knows" }, new[] { "G", "Father" }));
            for (int i = 0; i < pairs.Length; i++)
            {
                Sentence s1 = parser.parse(pairs[i][0]);
                Sentence s2 = parser.parse(pairs[i][1]);
                Dictionary<Variable, Term> theta = new Unifier().unify(s1, s2);
                Assert.Equal(unifiable[i], theta != null);
                // the Martelli-Montanari unifier agrees
                Assert.Equal(unifiable[i], new MartelliMontanariUnifier().unify(s1, s2) != null);
                if (theta != null)
                {
                    SubstVisitor subst = new SubstVisitor();
                    Assert.Equal(subst.subst(theta, s1), subst.subst(theta, s2));
                }
            }
        }

        // 9-Inference-In-First-Order-Logic/ex_4
        [Fact]
        public void Ch09Ex04UnifiersMakeThePairsIdentical()
        {
            unifyPairs(new[]
            {
                new[] { "P(A,B,B)", "P(x,y,z)" },
                new[] { "Q(y,G(A,B))", "Q(G(x,x),y)" },
                new[] { "Older(Father(y),y)", "Older(Father(x),John)" },
                new[] { "Knows(Father(y),y)", "Knows(x,x)" }
            }, new[] { true, false, true, false });
        }

        // 9-Inference-In-First-Order-Logic/ex_5
        [Fact]
        public void Ch09Ex05UnifiersMakeThePairsIdentical()
        {
            unifyPairs(new[]
            {
                new[] { "P(A,A,B)", "P(x,y,z)" },
                new[] { "Q(y,G(A,B))", "Q(G(x,x),y)" },
                new[] { "Older(Father(y),y)", "Older(Father(x),Jerry)" },
                new[] { "Knows(Father(y),y)", "Knows(x,x)" }
            }, new[] { true, false, true, false });
        }

        // 9-Inference-In-First-Order-Logic/ex_7
        [Fact]
        public void Ch09Ex07ForwardChainingOnTheHorseDomain()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "Bluebeard", "Charlie" },
                new[] { "Horse", "Cow", "Pig", "Mammal", "Offspring", "Parent" }, new[] { "ParentOf" }), new FOLFCAsk());
            kb.tell("(Horse(x) => Mammal(x))");
            kb.tell("(Cow(x) => Mammal(x))");
            kb.tell("(Pig(x) => Mammal(x))");
            kb.tell("((Offspring(x,y) AND Horse(y)) => Horse(x))");
            kb.tell("Horse(Bluebeard)");
            kb.tell("Parent(Bluebeard,Charlie)");
            kb.tell("(Offspring(x,y) => Parent(y,x))");
            kb.tell("(Parent(x,y) => Offspring(y,x))");
            // every mammal has a parent, with a Skolem function
            kb.tell("(Mammal(x) => Parent(ParentOf(x),x))");
            Assert.True(kb.ask("Mammal(Bluebeard)").isTrue());
            Assert.True(kb.ask("Horse(Charlie)").isTrue());
            Assert.True(kb.ask("Mammal(Charlie)").isTrue());
            Assert.False(kb.ask("Cow(Charlie)").isTrue());
        }

        // 9-Inference-In-First-Order-Logic/ex_8
        [Fact]
        public void Ch09Ex08OccursCheckAndSkolemFunctionsBlockTheUnsoundInference()
        {
            FOLParser parser = new FOLParser(domainOf(new[] { "A" }, new[] { "P" }, new[] { "F" }));
            // UNIFY refuses P(x,F(x)) against P(q,q)
            Assert.Null(new Unifier().unify(parser.parse("P(x,F(x))"), parser.parse("P(q,q)")));
            // the existential becomes a Skolem function of x
            string cnf = new CNFConverter(parser).convertToCNF(parser.parse("FORALL x EXISTS y P(x,y)")).ToString();
            Assert.Contains("(x))", cnf);
            // so the premise and the negated conclusion are consistent for resolution
            Assert.False(refutes(domainOf(new string[0], new[] { "P" }, new string[0]),
                "FORALL x EXISTS y P(x,y)", "NOT(EXISTS q P(q,q))"));
            // while a Skolem constant in place of the function lets it derive P(q,q)
            Assert.True(refutes(domainOf(new[] { "Sk0" }, new[] { "P" }, new string[0]),
                "FORALL x P(x,Sk0)", "NOT(EXISTS q P(q,q))"));
        }

        // 9-Inference-In-First-Order-Logic/ex_9
        [Fact]
        public void Ch09Ex09ForwardChainingInfersPOfBButNotQOfA()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "A", "B" }, new[] { "P", "Q" }, new[] { "F" }),
                new FOLFCAsk());
            kb.tell("(P(F(x)) => P(x))");
            kb.tell("(Q(x) => P(F(x)))");
            kb.tell("P(A)");
            kb.tell("Q(B)");
            Assert.True(kb.ask("P(B)").isTrue());
            Assert.True(kb.ask("P(F(B))").isTrue());
            Assert.False(kb.ask("Q(A)").isTrue());
        }

        // 9-Inference-In-First-Order-Logic/ex_17
        [Fact]
        public void Ch09Ex17BackwardAndForwardChainingProveWestIsACriminal()
        {
            foreach (InferenceProcedure procedure in new InferenceProcedure[] { new FOLBCAsk(), new FOLFCAsk() })
            {
                FOLKnowledgeBase kb = FOLKnowledgeBaseFactory.createWeaponsKnowledgeBase(procedure);
                InferenceResult answer = kb.ask("Criminal(x)");
                Assert.True(answer.isTrue());
                Assert.Equal(new HashSet<string> { "West" }, answers(answer, "x"));
                Assert.True(kb.ask("Criminal(West)").isTrue());
                Assert.False(kb.ask("Criminal(Nono)").isTrue());
            }
        }

        // the member predicate of the exercise over a Cons/Nil list encoding
        private static FOLKnowledgeBase memberKB()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "Nil", "1", "2", "3" }, new[] { "P" },
                new[] { "Cons" }), new FOLBCAsk());
            kb.tell("P(x,Cons(x,y))");
            kb.tell("(P(x,z) => P(x,Cons(y,z)))");
            return kb;
        }

        private static string list(params string[] items)
        {
            string result = "Nil";
            for (int i = items.Length - 1; i >= 0; i--)
            {
                result = "Cons(" + items[i] + "," + result + ")";
            }
            return result;
        }

        // 9-Inference-In-First-Order-Logic/ex_18
        [Fact]
        public void Ch09Ex18MemberAnswersOnTheTwoQueries()
        {
            FOLKnowledgeBase kb = memberKB();
            Assert.Equal(new HashSet<string> { "2", "1", "3" }, answers(kb.ask("P(a," + list("2", "1", "3") + ")"), "a"));
            InferenceResult result = kb.ask("P(2," + list("1", "a", "3") + ")");
            Assert.Single(result.getProofs());
            Assert.Equal(new HashSet<string> { "2" }, answers(result, "a"));
        }

        // 9-Inference-In-First-Order-Logic/ex_19
        [Fact]
        public void Ch09Ex19MemberAnswersOnTheTwoQueries()
        {
            FOLKnowledgeBase kb = memberKB();
            Assert.Equal(new HashSet<string> { "1", "2", "3" }, answers(kb.ask("P(a," + list("1", "2", "3") + ")"), "a"));
            Assert.Equal(new HashSet<string> { "2" }, answers(kb.ask("P(2," + list("1", "a", "3") + ")"), "a"));
            Assert.False(kb.ask("P(2," + list("1", "3") + ")").isTrue());
            Assert.False(kb.ask("P(a,Nil)").isTrue());
        }

        // 9-Inference-In-First-Order-Logic/ex_21
        [Fact]
        public void Ch09Ex21DemodulationRewritesXPlusZeroToX()
        {
            FOLParser parser = new FOLParser(domainOf(new[] { "A", "B", "0" }, new[] { "Q" }, new[] { "Plus", "Times" }));
            TermEquality rule = (TermEquality)parser.parse("Plus(x,0) = x");
            AtomicSentence rewritten = new Demodulation().apply(rule, (AtomicSentence)parser.parse("Q(Plus(A,0))"));
            Assert.Equal("Q(A)", rewritten.ToString());
            rewritten = new Demodulation().apply(rule, (AtomicSentence)parser.parse("Q(Times(Plus(B,0),A))"));
            Assert.Equal("Q(Times(B,A))", rewritten.ToString());
            // nothing to rewrite
            Assert.Null(new Demodulation().apply(rule, (AtomicSentence)parser.parse("Q(Plus(A,B))")));
        }

        // a KB with the given sentences, asked a ground atom of an unrelated
        // predicate: true only when resolution derives the empty clause from
        // the KB alone
        private static bool refutes(FOLDomain domain, params string[] sentences)
        {
            domain.addPredicate("Unrelated");
            domain.addConstant("Probe");
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLTFMResolution(10 * 1000));
            foreach (string s in sentences)
            {
                kb.tell(s);
            }
            InferenceResult result = kb.ask("Unrelated(Probe)");
            Assert.False(result.isUnknownDueToTimeout());
            return result.isTrue();
        }

        // 9-Inference-In-First-Order-Logic/ex_24
        [Fact]
        public void Ch09Ex24TheBarberSentenceIsInconsistent()
        {
            string barber = "EXISTS p FORALL q (S(p,q) <=> NOT(S(q,q)))";
            Assert.True(refutes(domainOf(new string[0], new[] { "S" }, new string[0]), barber));
            // while a barber who shaves everybody is consistent
            Assert.False(refutes(domainOf(new string[0], new[] { "S" }, new string[0]), "EXISTS p FORALL q S(p,q)"));
        }

        // 9-Inference-In-First-Order-Logic/ex_26
        [Fact]
        public void Ch09Ex26TwoClausesResolveInTwoWays()
        {
            FOLParser parser = new FOLParser(domainOf(new[] { "A", "B" }, new[] { "P", "Q" }, new string[0]));
            Clause c1 = clauseOf(parser, "P(x)", "Q(x)");
            Clause c2 = clauseOf(parser, "~P(A)", "~Q(B)");
            List<Clause> resolvents = c1.binaryResolvents(c2);
            Assert.Contains(clauseOf(parser, "Q(A)", "~Q(B)"), resolvents);
            Assert.Contains(clauseOf(parser, "P(B)", "~P(A)"), resolvents);
            Assert.NotEqual(clauseOf(parser, "Q(A)", "~Q(B)"), clauseOf(parser, "P(B)", "~P(A)"));
        }

        private static Clause clauseOf(FOLParser parser, params string[] literals)
        {
            return new Clause(literals.Select(l => l.StartsWith("~")
                ? new Literal((AtomicSentence)parser.parse(l.Substring(1)), true)
                : new Literal((AtomicSentence)parser.parse(l))).ToList());
        }

        private static readonly string[] HEAD_PREDICATES = { "HeadOf", "Animal", "Horse", "Sheep" };

        private static void headOfAnAnimal(string kind)
        {
            string premise = "FORALL x (" + kind + "(x) => Animal(x))";
            string conclusion = "FORALL h ((EXISTS x (" + kind + "(x) AND HeadOf(h,x))) => (EXISTS y (Animal(y) AND HeadOf(h,y))))";
            Assert.True(refutes(domainOf(new string[0], HEAD_PREDICATES, new string[0]),
                premise, "NOT(" + conclusion + ")"));
            // the premise alone, and the negated conclusion alone, are consistent
            Assert.False(refutes(domainOf(new string[0], HEAD_PREDICATES, new string[0]), premise));
            Assert.False(refutes(domainOf(new string[0], HEAD_PREDICATES, new string[0]), "NOT(" + conclusion + ")"));
        }

        // 9-Inference-In-First-Order-Logic/ex_27
        [Fact]
        public void Ch09Ex27TheHeadOfAHorseIsTheHeadOfAnAnimal()
        {
            headOfAnAnimal("Horse");
        }

        // 9-Inference-In-First-Order-Logic/ex_28
        [Fact]
        public void Ch09Ex28TheHeadOfASheepIsTheHeadOfAnAnimal()
        {
            headOfAnAnimal("Sheep");
        }

        // 9-Inference-In-First-Order-Logic/ex_29
        [Fact]
        public void Ch09Ex29ResolutionProvesAFromBButNotBFromA()
        {
            string a = "FORALL x EXISTS y Geq(x,y)";
            string b = "EXISTS y FORALL x Geq(x,y)";
            Assert.True(refutes(domainOf(new string[0], new[] { "Geq" }, new string[0]), b, "NOT(" + a + ")"));
            // the Skolem functions make the unifications fail the occurs check
            Assert.False(refutes(domainOf(new string[0], new[] { "Geq" }, new string[0]), a, "NOT(" + b + ")"));
        }
    }
}
