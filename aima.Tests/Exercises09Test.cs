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

        // the terms obtained from t by replacing some of its subterms with
        // new variables
        private static List<Term> generalizations(Term t, ref int fresh)
        {
            List<Term> options = new List<Term> { new Variable("v" + fresh++) };
            if (t is Function f)
            {
                List<List<Term>> argOptions = new List<List<Term>>();
                foreach (Term a in f.getTerms())
                {
                    argOptions.Add(generalizations(a, ref fresh));
                }
                foreach (List<Term> args in product(argOptions))
                {
                    options.Add(new Function(f.getFunctionName(), args));
                }
            }
            else
            {
                options.Add(t);
            }
            return options;
        }

        private static List<List<Term>> product(List<List<Term>> options)
        {
            List<List<Term>> result = new List<List<Term>> { new List<Term>() };
            foreach (List<Term> choice in options)
            {
                result = result.SelectMany(prefix => choice.Select(c => new List<Term>(prefix) { c })).ToList();
            }
            return result;
        }

        private static void variablesInOrder(Term t, List<Variable> acc)
        {
            if (t is Variable v)
            {
                if (!acc.Contains(v))
                {
                    acc.Add(v);
                }
            }
            else if (t is Function f)
            {
                foreach (Term a in f.getTerms())
                {
                    variablesInOrder(a, acc);
                }
            }
        }

        private static List<Variable> variablesOf(Predicate p)
        {
            List<Variable> acc = new List<Variable>();
            foreach (Term t in p.getTerms())
            {
                variablesInOrder(t, acc);
            }
            return acc;
        }

        // p with its variables replaced by the given terms, in order of
        // appearance
        private static Predicate replaceVariables(Predicate p, Func<int, Variable, Term> replacement)
        {
            Dictionary<Variable, Term> theta = new Dictionary<Variable, Term>();
            List<Variable> vars = variablesOf(p);
            for (int i = 0; i < vars.Count; i++)
            {
                theta[vars[i]] = replacement(i, vars[i]);
            }
            return (Predicate)new SubstVisitor().subst(theta, p);
        }

        // a subsumes b when some substitution of the variables of a makes it b
        private static bool subsumes(Predicate a, Predicate b)
        {
            Predicate ground = replaceVariables(b, (i, v) => new Constant("Sk" + v.getValue()));
            return new Unifier().unify(a, ground) != null;
        }

        // 9-Inference-In-First-Order-Logic/ex_6
        [Fact]
        public void Ch09Ex06SubsumptionLatticeOfEmploys()
        {
            Predicate b = new Predicate("Employs", new List<Term>
            {
                new Function("Mother", new List<Term> { new Constant("John") }),
                new Function("Father", new List<Term> { new Constant("Richard") })
            });
            int fresh = 0;
            List<List<Term>> argOptions = new List<List<Term>>();
            foreach (Term a in b.getTerms())
            {
                argOptions.Add(generalizations(a, ref fresh));
            }
            List<Predicate> lattice = product(argOptions).Select(args => new Predicate("Employs", args)).ToList();
            Assert.Equal(9, lattice.Count);
            foreach (Predicate node in lattice)
            {
                Assert.NotNull(new Unifier().unify(node, b));
                Assert.True(subsumes(node, b));
            }
            foreach (Predicate parent in lattice)
            {
                foreach (Predicate child in lattice)
                {
                    if (!ReferenceEquals(parent, child) && subsumes(parent, child) && !subsumes(child, parent))
                    {
                        Assert.NotNull(new Unifier().unify(parent, child));
                    }
                }
            }
            List<Predicate> top = lattice.Where(n => lattice.All(m => subsumes(n, m))).ToList();
            Assert.Single(top);
            Assert.All(top[0].getTerms(), t => Assert.IsType<Variable>(t));
        }

        // the substitution theta applied until nothing changes
        private static Term resolve(Dictionary<Variable, Term> theta, Term t)
        {
            SubstVisitor subst = new SubstVisitor();
            for (int i = 0; i < 100; i++)
            {
                Term next = subst.subst(theta, t);
                if (next.Equals(t))
                {
                    break;
                }
                t = next;
            }
            return t;
        }

        private static Dictionary<Variable, Term> compose(FOLKnowledgeBase kb, Dictionary<Variable, Term> theta1,
            Dictionary<Variable, Term> theta2)
        {
            Dictionary<Variable, Term> composed = new Dictionary<Variable, Term>();
            foreach (Variable v in theta1.Keys)
            {
                composed[v] = kb.subst(theta2, theta1[v]);
            }
            foreach (Variable v in theta2.Keys)
            {
                if (!theta1.ContainsKey(v))
                {
                    composed[v] = theta2[v];
                }
            }
            foreach (Variable v in composed.Keys.ToList())
            {
                composed[v] = kb.subst(composed, composed[v]);
            }
            return composed;
        }

        // FOL-BC-ASK on goals that carry the depth left to them: a goal with
        // no depth left is not expanded and onCutoff is called instead;
        // onAnswer returns true to stop the search
        private static bool boundedBC(FOLKnowledgeBase kb, List<Literal> goals, List<int> depths,
            Dictionary<Variable, Term> theta, Func<Dictionary<Variable, Term>, bool> onAnswer, Action onCutoff)
        {
            if (goals.Count == 0)
            {
                return onAnswer(theta);
            }
            if (depths[0] <= 0)
            {
                onCutoff();
                return false;
            }
            Literal q = kb.subst(theta, goals[0]);
            foreach (Clause r in kb.getAllDefiniteClauses())
            {
                Clause r2 = kb.standardizeApart(r);
                Dictionary<Variable, Term> delta = kb.unify(r2.getPositiveLiterals()[0].getAtomicSentence(),
                    q.getAtomicSentence());
                if (delta == null)
                {
                    continue;
                }
                List<Literal> newGoals = new List<Literal>(r2.getNegativeLiterals());
                List<int> newDepths = newGoals.Select(g => depths[0] - 1).ToList();
                newGoals.AddRange(goals.Skip(1));
                newDepths.AddRange(depths.Skip(1));
                if (boundedBC(kb, newGoals, newDepths, compose(kb, delta, theta), onAnswer, onCutoff))
                {
                    return true;
                }
            }
            return false;
        }

        private static Literal goal(FOLKnowledgeBase kb, FOLDomain domain, string query)
        {
            return new Literal((AtomicSentence)new FOLParser(domain).parse(query));
        }

        // the depth of the first proof found by iterative deepening, or 0
        private static int iterativeDeepeningProof(FOLKnowledgeBase kb, FOLDomain domain, string query, int maxDepth)
        {
            for (int depth = 1; depth <= maxDepth; depth++)
            {
                bool proved = false;
                boundedBC(kb, new List<Literal> { goal(kb, domain, query) }, new List<int> { depth },
                    new Dictionary<Variable, Term>(), theta => proved = true, () => { });
                if (proved)
                {
                    return depth;
                }
            }
            return 0;
        }

        // the eight axioms of the <= exercises, with the facts 0 <= a and
        // b <= 9
        private static FOLKnowledgeBase leqKB(FOLDomain domain, string a, string b)
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLBCAsk());
            kb.tell("Leq(0," + a + ")");
            kb.tell("Leq(" + b + ",9)");
            kb.tell("Leq(x,x)");
            kb.tell("Leq(x,Plus(x,0))");
            kb.tell("Leq(Plus(x,0),x)");
            kb.tell("Leq(Plus(x,y),Plus(y,x))");
            kb.tell("((Leq(w,y) AND Leq(x,z)) => Leq(Plus(w,x),Plus(y,z)))");
            kb.tell("((Leq(x,y) AND Leq(y,z)) => Leq(x,z))");
            return kb;
        }

        private static void leqProof(string a, string b, string query)
        {
            FOLDomain domain = domainOf(new[] { "0", a, b, "9" }, new[] { "Leq" }, new[] { "Plus" });
            FOLKnowledgeBase kb = leqKB(domain, a, b);
            int depth = iterativeDeepeningProof(kb, domain, query, 5);
            Assert.InRange(depth, 2, 5);
        }

        // 9-Inference-In-First-Order-Logic/ex_11
        [Fact]
        public void Ch09Ex11BoundedBackwardChainingProvesSevenAtMostThreePlusNine()
        {
            leqProof("3", "7", "Leq(7,Plus(3,9))");
        }

        // 9-Inference-In-First-Order-Logic/ex_12
        [Fact]
        public void Ch09Ex12BoundedBackwardChainingProvesFiveAtMostFourPlusNine()
        {
            leqProof("4", "5", "Leq(5,Plus(4,9))");
        }

        // 9-Inference-In-First-Order-Logic/ex_13
        [Fact]
        public void Ch09Ex13WithNoSiblingsTheMansFatherIsTheSpeaker()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "HisFather", "Man", "MyFather", "Me" },
                new[] { "Father", "Son", "Child" }, new string[0]), new FOLOTTERLikeTheoremProver(10 * 1000, true));
            kb.tell("Father(HisFather,Man)");
            kb.tell("Father(MyFather,Me)");
            kb.tell("Son(HisFather,MyFather)");
            kb.tell("(Son(x,y) => Child(x,y))");
            // the speaker has no brothers or sisters
            kb.tell("((Father(p,Me) AND Child(x,p)) => x = Me)");
            InferenceResult result = kb.ask("Father(Me,Man)");
            Assert.False(result.isUnknownDueToTimeout());
            Assert.True(result.isTrue());
        }

        // 9-Inference-In-First-Order-Logic/ex_16
        [Fact]
        public void Ch09Ex16BoundedBackwardChainingEnumeratesHorses()
        {
            FOLDomain domain = domainOf(new[] { "Bluebeard", "Charlie" },
                new[] { "Horse", "Cow", "Pig", "Mammal", "Offspring", "Parent" }, new[] { "ParentOf" });
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLBCAsk());
            foreach (string s in new[]
            {
                "(Horse(x) => Mammal(x))", "(Cow(x) => Mammal(x))", "(Pig(x) => Mammal(x))",
                "((Offspring(x,y) AND Horse(y)) => Horse(x))", "Horse(Bluebeard)", "Parent(Bluebeard,Charlie)",
                "(Offspring(x,y) => Parent(y,x))", "(Parent(x,y) => Offspring(y,x))",
                "(Mammal(x) => Parent(ParentOf(x),x))"
            })
            {
                kb.tell(s);
            }
            HashSet<string> horses = new HashSet<string>();
            bool cutoff = false;
            Variable h = new Variable("h");
            boundedBC(kb, new List<Literal> { goal(kb, domain, "Horse(h)") }, new List<int> { 4 },
                new Dictionary<Variable, Term>(), theta =>
                {
                    horses.Add(resolve(theta, h).ToString());
                    return false;
                }, () => cutoff = true);
            Assert.Contains("Bluebeard", horses);
            Assert.Contains("Charlie", horses);
            // the depth-first search does not terminate on its own
            Assert.True(cutoff);
            // and every answer is entailed, by forward chaining
            FOLKnowledgeBase fc = new FOLKnowledgeBase(domain, new FOLFCAsk());
            foreach (Sentence s in kb.getOriginalSentences())
            {
                fc.tell(s);
            }
            foreach (string horse in horses)
            {
                Assert.True(fc.ask("Horse(" + horse + ")").isTrue());
            }
        }

        // 9-Inference-In-First-Order-Logic/ex_20
        [Fact]
        public void Ch09Ex20SortingByDefiniteClauses()
        {
            string[] numbers = { "1", "2", "3", "4", "5" };
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(numbers.Concat(new[] { "Nil" }).ToArray(),
                new[] { "Select", "Perm", "Sorted", "Leq", "Sort" }, new[] { "Cons" }), new FOLBCAsk());
            kb.tell("Select(x,Cons(x,t),t)");
            kb.tell("(Select(x,t,r) => Select(x,Cons(h,t),Cons(h,r)))");
            kb.tell("Perm(Nil,Nil)");
            kb.tell("((Select(h,l,r) AND Perm(r,t)) => Perm(l,Cons(h,t)))");
            kb.tell("Sorted(Nil)");
            kb.tell("Sorted(Cons(x,Nil))");
            kb.tell("((Leq(x,y) AND Sorted(Cons(y,t))) => Sorted(Cons(x,Cons(y,t))))");
            kb.tell("((Perm(l,s) AND Sorted(s)) => Sort(l,s))");
            for (int i = 1; i <= 5; i++)
            {
                for (int j = i; j <= 5; j++)
                {
                    kb.tell("Leq(" + i + "," + j + ")");
                }
            }
            foreach (string[] l in new[]
            {
                new[] { "3", "1", "2" }, new[] { "5", "4", "3", "2" }, new[] { "1", "2", "3" },
                new[] { "2", "5", "1", "4" }, new[] { "4" }
            })
            {
                string sorted = list(l.OrderBy(x => int.Parse(x)).ToArray());
                InferenceResult result = kb.ask("Sort(" + list(l) + ",s)");
                Assert.True(result.isTrue());
                Assert.Equal(new HashSet<string> { sorted }, answers(result, "s"));
            }
        }

        // 9-Inference-In-First-Order-Logic/ex_22
        [Fact]
        public void Ch09Ex22SolveReturnsAPathToAGoal()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "A", "B", "C", "D", "E", "F", "Nil" },
                new[] { "Successor", "Goal", "Solve" }, new[] { "Cons" }), new FOLBCAsk());
            string[][] successors =
            {
                new[] { "A", "B" }, new[] { "A", "C" }, new[] { "B", "D" }, new[] { "C", "E" }, new[] { "D", "F" }
            };
            foreach (string[] s in successors)
            {
                kb.tell("Successor(" + s[0] + "," + s[1] + ")");
            }
            kb.tell("Goal(E)");
            kb.tell("(Goal(x) => Solve(x,Cons(x,Nil)))");
            kb.tell("((Successor(x,y) AND Solve(y,p)) => Solve(x,Cons(x,p)))");
            InferenceResult result = kb.ask("Solve(A,p)");
            // the only path from A to the goal E
            Assert.Equal(new HashSet<string> { list("A", "C", "E") }, answers(result, "p"));
            Assert.False(kb.ask("Solve(B,p)").isTrue());
        }

        private static Predicate renameApart(Predicate p, int[] counter)
        {
            int k = counter[0]++;
            return replaceVariables(p, (i, v) => new Variable(v.getValue() + "r" + k));
        }

        // the fact with its variables named by order of appearance, to find
        // renamings
        private static string canonical(Predicate p)
        {
            return replaceVariables(p, (i, v) => new Variable("c" + i)).ToString();
        }

        private static void matchPremises(List<Predicate> facts, Predicate[] premises, int i,
            Dictionary<Variable, Term> theta, int[] counter, Action<Dictionary<Variable, Term>> onMatch)
        {
            if (i == premises.Length)
            {
                onMatch(theta);
                return;
            }
            foreach (Predicate fact in facts)
            {
                Dictionary<Variable, Term> next = new Unifier().unify(premises[i], renameApart(fact, counter),
                    new Dictionary<Variable, Term>(theta));
                if (next != null)
                {
                    matchPremises(facts, premises, i + 1, next, counter, onMatch);
                }
            }
        }

        private static Predicate resolve(Dictionary<Variable, Term> theta, Predicate p)
        {
            return new Predicate(p.getPredicateName(), p.getTerms().Select(t => resolve(theta, t)).ToList());
        }

        // forward chaining in iterations over facts that may contain
        // variables: the bindings of the query as soon as a fact unifies with
        // it, null when the bound is reached
        private static Dictionary<Variable, Term> boundedFC(List<Predicate> facts, Predicate[] premises,
            Predicate conclusion, Predicate query, int maxIterations)
        {
            int[] counter = { 0 };
            facts = new List<Predicate>(facts);
            for (int j = 0; j < maxIterations; j++)
            {
                foreach (Predicate fact in facts)
                {
                    Dictionary<Variable, Term> theta = new Unifier().unify(query, renameApart(fact, counter));
                    if (theta != null)
                    {
                        return theta;
                    }
                }
                HashSet<string> known = new HashSet<string>(facts.Select(canonical));
                List<Predicate> inferred = new List<Predicate>();
                matchPremises(facts, premises, 0, new Dictionary<Variable, Term>(), counter, theta =>
                {
                    Predicate q = resolve(theta, conclusion);
                    if (known.Add(canonical(q)))
                    {
                        inferred.Add(q);
                    }
                });
                facts.AddRange(inferred);
            }
            return null;
        }

        // 9-Inference-In-First-Order-Logic/ex_23
        [Fact]
        public void Ch09Ex23BoundedForwardChainingOnAncestors()
        {
            FOLParser parser = new FOLParser(domainOf(new[] { "John" }, new[] { "Ancestor" }, new[] { "Mother" }));
            Predicate P(string s) => (Predicate)parser.parse(s);
            List<Predicate> facts = new List<Predicate> { P("Ancestor(Mother(x),x)") };
            Predicate[] premises = { P("Ancestor(x,y)"), P("Ancestor(y,z)") };
            Predicate conclusion = P("Ancestor(x,z)");
            Variable y = new Variable("y");
            Dictionary<Variable, Term> theta = boundedFC(facts, premises, conclusion, P("Ancestor(Mother(y),John)"), 5);
            Assert.NotNull(theta);
            Assert.Equal("John", resolve(theta, y).ToString());
            theta = boundedFC(facts, premises, conclusion, P("Ancestor(Mother(Mother(y)),John)"), 5);
            Assert.NotNull(theta);
            Assert.Equal("John", resolve(theta, y).ToString());
            // the query that cannot be derived reaches the bound
            Assert.Null(boundedFC(facts, premises, conclusion, P("Ancestor(Mother(John),Mother(Mother(John)))"), 5));
        }
    }
}
