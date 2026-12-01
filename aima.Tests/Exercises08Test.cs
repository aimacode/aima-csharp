using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.inference.proof;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // The exercises of chapter 8 (First-Order Logic) of aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises08Test
    {
        private static FOLDomain domainOf(IEnumerable<string> constants, IEnumerable<string> predicates)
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
            return domain;
        }

        private static HashSet<string> answers(InferenceResult result, string variable)
        {
            return new HashSet<string>(result.getProofs().Select(p => p.getAnswerBindings()[new Variable(variable)].ToString()));
        }

        // the parent-child pairs of the family tree of the exercise
        private static readonly string[][] PARENTS =
        {
            new[] { "George", "Elizabeth" }, new[] { "George", "Margaret" }, new[] { "Mum", "Elizabeth" },
            new[] { "Mum", "Margaret" }, new[] { "Spencer", "Diana" }, new[] { "Kydd", "Diana" },
            new[] { "Elizabeth", "Charles" }, new[] { "Elizabeth", "Anne" }, new[] { "Elizabeth", "Andrew" },
            new[] { "Elizabeth", "Edward" }, new[] { "Philip", "Charles" }, new[] { "Philip", "Anne" },
            new[] { "Philip", "Andrew" }, new[] { "Philip", "Edward" }, new[] { "Diana", "William" },
            new[] { "Diana", "Harry" }, new[] { "Charles", "William" }, new[] { "Charles", "Harry" },
            new[] { "Anne", "Peter" }, new[] { "Anne", "Zara" }, new[] { "Mark", "Peter" }, new[] { "Mark", "Zara" },
            new[] { "Andrew", "Beatrice" }, new[] { "Andrew", "Eugenie" }, new[] { "Sarah", "Beatrice" },
            new[] { "Sarah", "Eugenie" }, new[] { "Edward", "Louise" }, new[] { "Edward", "James" },
            new[] { "Sophie", "Louise" }, new[] { "Sophie", "James" }
        };

        private static FOLKnowledgeBase familyKB(InferenceProcedure procedure)
        {
            IEnumerable<string> people = PARENTS.SelectMany(p => p).Distinct();
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(people,
                new[] { "Parent", "Grandparent", "Grandchild", "GreatGrandparent", "Ancestor" }), procedure);
            foreach (string[] p in PARENTS)
            {
                kb.tell("Parent(" + p[0] + "," + p[1] + ")");
            }
            kb.tell("((Parent(g,p) AND Parent(p,c)) => Grandparent(g,c))");
            kb.tell("(Grandparent(g,c) => Grandchild(c,g))");
            kb.tell("((Parent(g,p) AND Grandparent(p,c)) => GreatGrandparent(g,c))");
            kb.tell("(Parent(a,d) => Ancestor(a,d))");
            kb.tell("((Parent(a,p) AND Ancestor(p,d)) => Ancestor(a,d))");
            return kb;
        }

        private static HashSet<string> parentsOf(IEnumerable<string> children)
        {
            return new HashSet<string>(PARENTS.Where(p => children.Contains(p[1])).Select(p => p[0]));
        }

        // 8-First-Order-Logic/ex_17
        [Fact]
        public void Ch08Ex17FamilyQueriesAgreeBetweenForwardAndBackwardChaining()
        {
            // the expected answers, from the parent pairs
            HashSet<string> grandchildren = new HashSet<string>(PARENTS.Where(p => p[0] == "Elizabeth")
                .SelectMany(p => PARENTS.Where(q => q[0] == p[1]).Select(q => q[1])));
            HashSet<string> greatGrandparents = parentsOf(parentsOf(parentsOf(new[] { "Zara" })));
            HashSet<string> ancestors = new HashSet<string>();
            HashSet<string> frontier = parentsOf(new[] { "Eugenie" });
            while (frontier.Count > 0)
            {
                ancestors.UnionWith(frontier);
                frontier = parentsOf(frontier);
                frontier.ExceptWith(ancestors);
            }
            Assert.Equal(8, grandchildren.Count);
            Assert.Equal(new HashSet<string> { "George", "Mum" }, greatGrandparents);

            FOLKnowledgeBase bc = familyKB(new FOLBCAsk());
            Assert.Equal(grandchildren, answers(bc.ask("Grandchild(x,Elizabeth)"), "x"));
            Assert.Equal(greatGrandparents, answers(bc.ask("GreatGrandparent(x,Zara)"), "x"));
            Assert.Equal(ancestors, answers(bc.ask("Ancestor(x,Eugenie)"), "x"));
            Assert.False(bc.ask("Ancestor(Eugenie,Andrew)").isTrue());

            // forward chaining stops at the first answer, so it is asked about
            // every person in turn
            FOLKnowledgeBase fc = familyKB(new FOLFCAsk());
            List<string> people = PARENTS.SelectMany(p => p).Distinct().ToList();
            Assert.Equal(grandchildren, new HashSet<string>(people.Where(p => fc.ask("Grandchild(" + p + ",Elizabeth)").isTrue())));
            Assert.Equal(greatGrandparents, new HashSet<string>(people.Where(p => fc.ask("GreatGrandparent(" + p + ",Zara)").isTrue())));
            Assert.Equal(ancestors, new HashSet<string>(people.Where(p => fc.ask("Ancestor(" + p + ",Eugenie)").isTrue())));
        }

        private static FOLKnowledgeBase adderKB()
        {
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domainOf(new[] { "0", "1" },
                new[] { "Xor", "And", "Or", "Adder", "Adder4" }), new FOLBCAsk());
            for (int a = 0; a <= 1; a++)
            {
                for (int b = 0; b <= 1; b++)
                {
                    kb.tell("Xor(" + a + "," + b + "," + (a ^ b) + ")");
                    kb.tell("And(" + a + "," + b + "," + (a & b) + ")");
                    kb.tell("Or(" + a + "," + b + "," + (a | b) + ")");
                }
            }
            kb.tell("(((((Xor(a,b,t) AND Xor(t,c,s)) AND And(a,b,u)) AND And(t,c,v)) AND Or(u,v,co)) => Adder(a,b,c,s,co))");
            kb.tell("((((Adder(a0,b0,c0,s0,c1) AND Adder(a1,b1,c1,s1,c2)) AND Adder(a2,b2,c2,s2,c3))"
                + " AND Adder(a3,b3,c3,s3,c4)) => Adder4(a3,a2,a1,a0,b3,b2,b1,b0,c0,s3,s2,s1,s0,c4))");
            return kb;
        }

        private static int bit(Proof proof, string variable)
        {
            return int.Parse(proof.getAnswerBindings()[new Variable(variable)].ToString());
        }

        // 8-First-Order-Logic/ex_33
        [Fact]
        public void Ch08Ex33FourBitAdderAddsEveryPair()
        {
            FOLKnowledgeBase kb = adderKB();
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    string bits(int n) => ((n >> 3) & 1) + "," + ((n >> 2) & 1) + "," + ((n >> 1) & 1) + "," + (n & 1);
                    InferenceResult result = kb.ask("Adder4(" + bits(x) + "," + bits(y) + ",0,s3,s2,s1,s0,c4)");
                    Assert.Single(result.getProofs());
                    Proof proof = result.getProofs()[0];
                    int sum = 16 * bit(proof, "c4") + 8 * bit(proof, "s3") + 4 * bit(proof, "s2") + 2 * bit(proof, "s1")
                        + bit(proof, "s0");
                    Assert.Equal(x + y, sum);
                }
            }
        }

        // 8-First-Order-Logic/ex_34
        [Fact]
        public void Ch08Ex34GatePredicateAddersAdd()
        {
            FOLKnowledgeBase kb = adderKB();
            for (int a = 0; a <= 1; a++)
            {
                for (int b = 0; b <= 1; b++)
                {
                    for (int c = 0; c <= 1; c++)
                    {
                        InferenceResult result = kb.ask("Adder(" + a + "," + b + "," + c + ",s,co)");
                        Assert.Single(result.getProofs());
                        Proof proof = result.getProofs()[0];
                        Assert.Equal(a + b + c, bit(proof, "s") + 2 * bit(proof, "co"));
                    }
                }
            }
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    for (int c = 0; c <= 1; c++)
                    {
                        string bits(int n) => ((n >> 3) & 1) + "," + ((n >> 2) & 1) + "," + ((n >> 1) & 1) + "," + (n & 1);
                        InferenceResult result = kb.ask("Adder4(" + bits(x) + "," + bits(y) + "," + c + ",s3,s2,s1,s0,c4)");
                        Assert.Single(result.getProofs());
                        Proof proof = result.getProofs()[0];
                        int sum = 8 * bit(proof, "s3") + 4 * bit(proof, "s2") + 2 * bit(proof, "s1") + bit(proof, "s0")
                            + 16 * bit(proof, "c4");
                        Assert.Equal(x + y + c, sum);
                    }
                }
            }
        }
    }
}
