using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.knowledge;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class KnowledgeInLearningTest
    {
        private static KnowledgeExample E(object goal, params (string, object)[] attributes)
        {
            return new KnowledgeExample(attributes, goal);
        }

        private static readonly List<KnowledgeExample> PARTY = new List<KnowledgeExample>
        {
            E(true, ("Pizza", "Yes"), ("Soda", "No")),
            E(true, ("Pizza", "Yes"), ("Soda", "Yes")),
            E(false, ("Pizza", "No"), ("Soda", "No"))
        };

        private static readonly List<KnowledgeExample> ANIMALS_UMBRELLAS = new List<KnowledgeExample>
        {
            E(true, ("Species", "Cat"), ("Rain", "Yes"), ("Coat", "No")),
            E(true, ("Species", "Cat"), ("Rain", "Yes"), ("Coat", "Yes")),
            E(true, ("Species", "Dog"), ("Rain", "Yes"), ("Coat", "Yes")),
            E(false, ("Species", "Dog"), ("Rain", "Yes"), ("Coat", "No")),
            E(false, ("Species", "Dog"), ("Rain", "No"), ("Coat", "No")),
            E(false, ("Species", "Cat"), ("Rain", "No"), ("Coat", "No")),
            E(true, ("Species", "Cat"), ("Rain", "No"), ("Coat", "Yes"))
        };

        private static KnowledgeExample C(string sample, int mass, int temp, string material, int size, double goal)
        {
            return E(goal, ("Sample", sample), ("Mass", mass), ("Temp", temp), ("Material", material), ("Size", size));
        }

        // the conductance of Figure 19.8 (3rd edition)
        private static readonly List<KnowledgeExample> CONDUCTANCE = new List<KnowledgeExample>
        {
            C("S1", 12, 26, "Cu", 3, 0.59),
            C("S1", 12, 100, "Cu", 3, 0.57),
            C("S2", 24, 26, "Cu", 6, 0.59),
            C("S3", 12, 26, "Pb", 2, 0.05),
            C("S3", 12, 100, "Pb", 2, 0.04),
            C("S4", 18, 100, "Pb", 3, 0.04),
            C("S4", 18, 100, "Pb", 3, 0.04),
            C("S5", 24, 100, "Pb", 4, 0.04),
            C("S6", 36, 26, "Pb", 6, 0.05)
        };

        private static List<KnowledgeExample> Restaurant()
        {
            string[] names = { "Alt", "Bar", "Fri", "Hun", "Pat", "Price", "Rain", "Res", "Type", "Est" };
            string[] rows =
            {
                "Yes No No Yes Some $$$ No Yes French 0-10 True",
                "Yes No No Yes Full $ No No Thai 30-60 False",
                "No Yes No No Some $ No No Burger 0-10 True",
                "Yes No Yes Yes Full $ Yes No Thai 10-30 True",
                "Yes No Yes No Full $$$ No Yes French >60 False",
                "No Yes No Yes Some $$ Yes Yes Italian 0-10 True",
                "No Yes No No None $ Yes No Burger 0-10 False",
                "No No No Yes Some $$ Yes Yes Thai 0-10 True",
                "No Yes Yes No Full $ Yes No Burger >60 False",
                "Yes Yes Yes Yes Full $$$ No Yes Italian 10-30 False",
                "No No No No None $ No No Thai 0-10 False",
                "Yes Yes Yes Yes Full $ No No Burger 30-60 True"
            };
            return rows.Select(r =>
            {
                string[] v = r.Split(' ');
                return new KnowledgeExample(names.Select((n, i) => (n, (object)v[i])), v[10] == "True");
            }).ToList();
        }

        private static Dictionary<string, string> D(params (string, string)[] tests)
        {
            return tests.ToDictionary(t => t.Item1, t => t.Item2);
        }

        [Fact]
        public void HypothesesClassifyExamples()
        {
            Hypothesis h = new Hypothesis(D(("Pizza", "Yes")), D(("Soda", "!No")));
            Assert.True(h.guess(PARTY[0]));
            Assert.True(h.isConsistent(PARTY[2]));
            Assert.False(new Hypothesis(D(("Pizza", "!Yes"))).guess(PARTY[0]));
            Assert.True(new Hypothesis(D()).guess(PARTY[2]));
            Assert.False(new Hypothesis().guess(PARTY[0]));
            Assert.True(new Hypothesis(D(("Pizza", "No"))).isFalsePositive(PARTY[2]));
            Assert.True(new Hypothesis(D(("Pizza", "No"))).isFalseNegative(PARTY[0]));
            Assert.Equal(new Hypothesis(D(("Pizza", "Yes"))), new Hypothesis(D(("Pizza", "Yes"))));
            Assert.Equal(new Hypothesis(D(("Pizza", "Yes"))).GetHashCode(), new Hypothesis(D(("Pizza", "Yes"))).GetHashCode());
        }

        [Fact]
        public void CurrentBestLearningFindsAConsistentHypothesis()
        {
            Random random = new Random(1);
            List<KnowledgeExample> restaurant = Restaurant();
            Hypothesis h = CurrentBestLearning.learn(restaurant, new Hypothesis(D(("Alt", "Yes"))), random);
            Assert.Equal(new[] { true, false, true, true, false, true, false, true, false, false, false, true },
                restaurant.Select(e => h.guess(e)).ToArray());

            h = CurrentBestLearning.learn(ANIMALS_UMBRELLAS, new Hypothesis(D(("Species", "Cat"))), random);
            Assert.Equal(new[] { true, true, true, false, false, false, true },
                ANIMALS_UMBRELLAS.Select(e => h.guess(e)).ToArray());

            h = CurrentBestLearning.learn(PARTY, new Hypothesis(D(("Pizza", "Yes"))), random);
            Assert.Equal(new[] { true, true, false }, PARTY.Select(e => h.guess(e)).ToArray());
        }

        [Fact]
        public void VersionSpaceLearning()
        {
            List<Hypothesis> V = aima.core.learning.knowledge.VersionSpaceLearning.learn(PARTY);
            Assert.Equal(new[] { true, true, false }, PARTY.Select(e => V.Any(h => h.guess(e))).ToArray());
            Assert.Contains(new Hypothesis(D(("Pizza", "Yes"))), V);
            Assert.All(V, h => Assert.True(h.isConsistent(PARTY)));
        }

        [Fact]
        public void MinimalConsistentDetermination()
        {
            Assert.Equal(new HashSet<string> { "Pizza" }, MinimalConsistentDet.find(PARTY, new List<string> { "Pizza", "Soda" }));
            Assert.Empty(MinimalConsistentDet.find(PARTY.Take(2).ToList(), new List<string> { "Pizza", "Soda" }));
            Assert.Equal(new HashSet<string> { "Species", "Rain", "Coat" },
                MinimalConsistentDet.find(ANIMALS_UMBRELLAS, new List<string> { "Species", "Rain", "Coat" }));
            Assert.Equal(new HashSet<string> { "Temp", "Material" },
                MinimalConsistentDet.find(CONDUCTANCE, new List<string> { "Mass", "Temp", "Material", "Size" }));
            Assert.Equal(new HashSet<string> { "Mass", "Temp", "Size" },
                MinimalConsistentDet.find(CONDUCTANCE, new List<string> { "Mass", "Temp", "Size" }));
        }

        private static FOILContainer SmallFamily()
        {
            return new FOILContainer(new[]
            {
                "Mother(Anne, Peter)", "Mother(Anne, Zara)", "Mother(Sarah, Beatrice)", "Mother(Sarah, Eugenie)",
                "Father(Mark, Peter)", "Father(Mark, Zara)", "Father(Andrew, Beatrice)", "Father(Andrew, Eugenie)",
                "Father(Philip, Anne)", "Father(Philip, Andrew)", "Mother(Elizabeth, Anne)", "Mother(Elizabeth, Andrew)",
                "Male(Philip)", "Male(Mark)", "Male(Andrew)", "Male(Peter)", "Female(Elizabeth)", "Female(Anne)",
                "Female(Sarah)", "Female(Zara)", "Female(Beatrice)", "Female(Eugenie)"
            }.Select(Literal.parse));
        }

        private static List<Dictionary<string, string>> XY(params string[] pairs)
        {
            return pairs.Select(p =>
            {
                string[] xy = p.Split(' ');
                return new Dictionary<string, string> { { "x", xy[0] }, { "y", xy[1] } };
            }).ToList();
        }

        private static List<Dictionary<string, string>> X(params string[] xs)
        {
            return xs.Select(x => new Dictionary<string, string> { { "x", x } }).ToList();
        }

        private static readonly Literal PARENT = Literal.parse("Parent(x, y)");

        private static List<Dictionary<string, string>> ParentPositive()
        {
            return XY("Elizabeth Anne", "Elizabeth Andrew", "Philip Anne", "Philip Andrew", "Anne Peter", "Anne Zara",
                "Mark Peter", "Mark Zara", "Andrew Beatrice", "Andrew Eugenie", "Sarah Beatrice", "Sarah Eugenie");
        }

        private static List<Dictionary<string, string>> ParentNegative()
        {
            return XY("Anne Eugenie", "Beatrice Eugenie", "Mark Elizabeth", "Beatrice Philip");
        }

        [Fact]
        public void TellAskAndExtendExample()
        {
            FOILContainer kb = SmallFamily();
            kb.tell(Literal.parse("Male(George)"));
            Assert.Single(kb.ask(Literal.parse("Male(George)")));
            Assert.Empty(kb.ask(Literal.parse("Female(George)")));
            Assert.Throws<ArgumentException>(() => kb.tell(Literal.parse("Male(x)")));

            Dictionary<string, string> andrew = new Dictionary<string, string> { { "x", "Andrew" } };
            Assert.Equal(2, kb.extendExample(andrew, Literal.parse("Father(x, y)")).Count());
            Assert.Empty(kb.extendExample(andrew, Literal.parse("Mother(x, y)")));
            Assert.Equal(6, kb.extendExample(andrew, Literal.parse("Female(y)")).Count());
            Assert.Empty(kb.ask(Literal.parse("Father(x, x)")));
        }

        [Fact]
        public void NewLiteralsGainAndChoice()
        {
            FOILContainer kb = SmallFamily();
            Assert.Equal(8, kb.newLiterals(new Literal("P", "p"), new List<Literal>()).Count);
            Assert.Equal(20, kb.newLiterals(new Literal("P", "p", "q"), new List<Literal>()).Count);

            Assert.Equal(2.49, Math.Round(kb.gain(Literal.parse("Father(x, y)"), ParentPositive(), ParentNegative()), 2));
            Assert.Equal(1.16, Math.Round(kb.gain(Literal.parse("Male(x)"), ParentPositive(), ParentNegative()), 2));

            List<Literal> literals = new[] { "Father(x, y)", "Father(x, y)", "Mother(x, y)", "Mother(x, y)" }
                .Select(Literal.parse).ToList();
            Assert.Equal(Literal.parse("Father(x, y)"), kb.chooseLiteral(literals, X("Philip", "Mark", "Peter"), X("Elizabeth", "Sarah")));
            literals = new[] { "Father(x, y)", "Father(y, x)", "Male(x)" }.Select(Literal.parse).ToList();
            Assert.Equal(Literal.parse("Father(x, y)"), kb.chooseLiteral(literals, X("Philip", "Mark", "Andrew"), X("Elizabeth", "Sarah")));

            HornClause clause = kb.newClause(ParentPositive(), ParentNegative(), PARENT, out List<Dictionary<string, string>> extended);
            Assert.Single(clause.getBody());
            Assert.Contains(clause.getBody()[0].getPredicate(), new[] { "Male", "Female", "Father", "Mother" });
            Assert.NotEmpty(extended);
        }

        [Fact]
        public void UpdateExamples()
        {
            FOILContainer kb = SmallFamily();
            List<Dictionary<string, string>> uncovered = kb.updateExamples(PARENT, ParentPositive(), XY("Mark Peter", "Philip Anne"));
            Assert.Equal(10, uncovered.Count);
            Assert.Contains(uncovered, e => e.GetValueOrDefault("x") == "Elizabeth" && e.GetValueOrDefault("y") == "Anne");
            Assert.DoesNotContain(uncovered, e => e.GetValueOrDefault("x") == "Mark" && e.GetValueOrDefault("y") == "Peter");
            Assert.True(kb.contains(Literal.parse("Parent(Mark, Peter)")));
            Assert.True(kb.contains(Literal.parse("Parent(Philip, Anne)")));
        }

        [Fact]
        public void FOILLearnsParentAndThenGrandparent()
        {
            FOILContainer kb = SmallFamily();
            List<HornClause> clauses = kb.foil(ParentPositive(), ParentNegative(), PARENT);
            Assert.Equal(2, clauses.Count);
            Assert.Equal(new HashSet<Literal> { Literal.parse("Father(x, y)"), Literal.parse("Mother(x, y)") },
                new HashSet<Literal>(clauses.Select(c => c.getBody()[0])));
            Assert.All(clauses, c => Assert.Single(c.getBody()));

            List<Dictionary<string, string>> positive = XY("Elizabeth Peter", "Elizabeth Zara", "Elizabeth Beatrice",
                "Elizabeth Eugenie", "Philip Peter", "Philip Zara", "Philip Beatrice", "Philip Eugenie");
            List<Dictionary<string, string>> negative = XY("Anne Eugenie", "Beatrice Eugenie", "Elizabeth Andrew",
                "Elizabeth Anne", "Elizabeth Mark", "Elizabeth Sarah", "Philip Anne", "Philip Andrew", "Anne Peter",
                "Anne Zara", "Mark Peter", "Mark Zara", "Andrew Beatrice", "Andrew Eugenie", "Sarah Beatrice",
                "Mark Elizabeth", "Beatrice Philip", "Peter Andrew", "Zara Mark", "Peter Anne", "Zara Eugenie");
            clauses = kb.foil(positive, negative, Literal.parse("Grandparent(x, y)"));
            Assert.Single(clauses);
            List<Literal> body = clauses[0].getBody();
            Assert.Equal(2, body.Count);
            Assert.Equal("Parent", body[0].getPredicate());
            Assert.Equal("x", body[0].getTerms()[0]);
            Assert.Equal("Parent", body[1].getPredicate());
            Assert.Equal("y", body[1].getTerms()[1]);
            // the middle variable links the two literals
            Assert.Equal(body[0].getTerms()[1], body[1].getTerms()[0]);
        }

        [Fact]
        public void LearnersOnNoExamplesAndOnASingleExample()
        {
            // no examples leave the hypothesis as it is
            Hypothesis pizza = new Hypothesis(D(("Pizza", "Yes")));
            Assert.Equal(pizza, CurrentBestLearning.learn(new List<KnowledgeExample>(), pizza, new Random(1)));
            // a single positive example generalizes the empty hypothesis
            List<KnowledgeExample> one = PARTY.Take(1).ToList();
            Hypothesis h = CurrentBestLearning.learn(one, new Hypothesis(), new Random(1));
            Assert.NotNull(h);
            Assert.True(h.isConsistent(one));
            List<Hypothesis> V = aima.core.learning.knowledge.VersionSpaceLearning.learn(one);
            Assert.NotEmpty(V);
            Assert.All(V, v => Assert.True(v.isConsistent(one)));

            // no examples and a single one are determined by no attribute
            Assert.Empty(MinimalConsistentDet.find(new List<KnowledgeExample>(), new List<string> { "Pizza", "Soda" }));
            Assert.Empty(MinimalConsistentDet.find(one, new List<string> { "Pizza", "Soda" }));
            // contradictory examples are determined by no set of attributes
            List<KnowledgeExample> contradictory = new List<KnowledgeExample>
            {
                E(true, ("Pizza", "Yes")), E(false, ("Pizza", "Yes"))
            };
            Assert.Null(MinimalConsistentDet.find(contradictory, new List<string> { "Pizza" }));

            // FOIL with no positive examples learns no clause
            Assert.Empty(SmallFamily().foil(new List<Dictionary<string, string>>(), ParentNegative(), PARENT));
        }

        [Fact]
        public void LearnersOnContradictoryExamples()
        {
            // two examples with the same attributes and different goals: no
            // hypothesis is consistent with both, so CURRENT-BEST-LEARNING
            // fails and the version space collapses
            List<KnowledgeExample> contradictory = new List<KnowledgeExample>
            {
                E(true, ("Pizza", "Yes"), ("Soda", "No")), E(false, ("Pizza", "Yes"), ("Soda", "No"))
            };
            Assert.Null(CurrentBestLearning.learn(contradictory, new Hypothesis(), new Random(1)));
            Assert.Null(CurrentBestLearning.learn(contradictory, new Hypothesis(D(("Pizza", "Yes"))), new Random(1)));
            Assert.Empty(aima.core.learning.knowledge.VersionSpaceLearning.learn(contradictory));
        }

        [Fact]
        public void VersionSpaceOfNoExamples()
        {
            // every hypothesis is consistent with no examples: the version
            // space holds at least the one always true and the one always false
            List<Hypothesis> V = aima.core.learning.knowledge.VersionSpaceLearning.learn(new List<KnowledgeExample>());
            Assert.Contains(new Hypothesis(), V);
            Assert.Contains(new Hypothesis(D()), V);
            Assert.True(V.Single(h => h.Equals(new Hypothesis(D()))).guess(PARTY[2]));
            Assert.False(new Hypothesis().guess(PARTY[0]));
        }

        [Fact]
        public void FOILWithoutNegativeExamples()
        {
            // nothing to exclude: the clause with an empty body covers all
            // the positive examples
            List<HornClause> clauses = SmallFamily().foil(ParentPositive(), new List<Dictionary<string, string>>(), PARENT);
            Assert.Single(clauses);
            Assert.Empty(clauses[0].getBody());
            Assert.Equal(PARENT, clauses[0].getHead());
        }
    }
}
