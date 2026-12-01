using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.learning.inductive;
using aima.core.learning.learners;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class LearningTest
    {
        private const string YES = "Yes";
        private const string NO = "No";

        private class MockDLTestFactory : DLTestFactory
        {
            private readonly List<DLTest> tests;

            public MockDLTestFactory(List<DLTest> tests)
            {
                this.tests = tests;
            }

            public override List<DLTest> createDLTestsWithAttributeCount(DataSet ds, int i)
            {
                return tests;
            }
        }

        // A learner that errs on |size - 3| examples of any set (at most all
        // of them), to check the search over the sizes of MODEL-SELECTION.
        private class SizeLearner : ParameterizedLearner
        {
            public int size;
            public readonly List<int> sizesTried = new List<int>();

            public void train(DataSet ds)
            {
                train(1, ds);
            }

            public void train(int size, DataSet ds)
            {
                this.size = size;
                sizesTried.Add(size);
            }

            public string predict(Example e)
            {
                return YES;
            }

            public int[] test(DataSet ds)
            {
                int wrong = Math.Min(ds.size(), Math.Abs(size - 3));
                return new int[] { ds.size() - wrong, wrong };
            }
        }

        // the decision tree of Figure 19.3 (3rd Edition: Figure 18.2)
        private static DecisionTree createActualRestaurantDecisionTree()
        {
            DecisionTree raining = new DecisionTree("raining");
            raining.addLeaf(YES, YES);
            raining.addLeaf(NO, NO);
            DecisionTree bar = new DecisionTree("bar");
            bar.addLeaf(YES, YES);
            bar.addLeaf(NO, NO);
            DecisionTree frisat = new DecisionTree("fri/sat");
            frisat.addLeaf(YES, YES);
            frisat.addLeaf(NO, NO);
            DecisionTree reservation = new DecisionTree("reservation");
            reservation.addNode(NO, bar);
            reservation.addLeaf(YES, YES);
            // the alternate node below the wait estimate
            DecisionTree alternate1 = new DecisionTree("alternate");
            alternate1.addNode(NO, reservation);
            alternate1.addNode(YES, frisat);
            // the alternate node below hungry
            DecisionTree alternate2 = new DecisionTree("alternate");
            alternate2.addLeaf(NO, YES);
            alternate2.addNode(YES, raining);
            DecisionTree hungry = new DecisionTree("hungry");
            hungry.addLeaf(NO, YES);
            hungry.addNode(YES, alternate2);
            DecisionTree waitEstimate = new DecisionTree("wait_estimate");
            waitEstimate.addLeaf(">60", NO);
            waitEstimate.addNode("30-60", alternate1);
            waitEstimate.addNode("10-30", hungry);
            waitEstimate.addLeaf("0-10", YES);
            DecisionTree patrons = new DecisionTree("patrons");
            patrons.addLeaf("None", NO);
            patrons.addLeaf("Some", YES);
            patrons.addNode("Full", waitEstimate);
            return patrons;
        }

        // the decision tree of Figure 19.6 (3rd Edition: Figure 18.6), induced
        // from the 12 examples; the branches are added in a different order
        // from the learner's, which equality ignores
        private static DecisionTree createInducedRestaurantDecisionTree()
        {
            DecisionTree frisat = new DecisionTree("fri/sat");
            frisat.addLeaf(NO, NO);
            frisat.addLeaf(YES, YES);
            DecisionTree type = new DecisionTree("type");
            type.addLeaf("Burger", YES);
            type.addLeaf("French", YES);
            type.addLeaf("Italian", NO);
            type.addNode("Thai", frisat);
            DecisionTree hungry = new DecisionTree("hungry");
            hungry.addLeaf(NO, NO);
            hungry.addNode(YES, type);
            DecisionTree patrons = new DecisionTree("patrons");
            patrons.addNode("Full", hungry);
            patrons.addLeaf("None", NO);
            patrons.addLeaf("Some", YES);
            return patrons;
        }

        // Data sets

        [Fact]
        public void RestaurantDataSet()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            Assert.Equal(12, ds.size());
            Example first = ds.getExample(0);
            Assert.Equal(YES, first.getAttributeValueAsString("alternate"));
            Assert.Equal("$$$", first.getAttributeValueAsString("price"));
            Assert.Equal("0-10", first.getAttributeValueAsString("wait_estimate"));
            Assert.Equal(YES, first.getAttributeValueAsString("will_wait"));
            Assert.Equal(YES, first.targetValue());
            Assert.Equal(6, ds.examples.Count(e => e.targetValue() == YES));

            DataSet ds2 = ds.removeExample(ds.getExample(0));
            Assert.Equal(12, ds.size());
            Assert.Equal(11, ds2.size());
            Assert.Equal(ds, DataSetFactory.getRestaurantDataSet());
            Assert.Equal(ds.GetHashCode(), DataSetFactory.getRestaurantDataSet().GetHashCode());
            Assert.NotEqual(ds, ds2);
        }

        [Fact]
        public void InformationAndGain()
        {
            Assert.Equal(1.0, Util.information(new double[] { 0.5, 0.5 }), 3);
            Assert.Equal(0.08079313589591118, Util.information(new double[] { 0.01, 0.99 }), 12);

            DataSet ds = DataSetFactory.getRestaurantDataSet();
            Assert.Equal(1.0, ds.getInformationFor(), 3);
            Dictionary<string, DataSet> split = ds.splitByAttribute("patrons");
            Assert.Equal(3, split.Count);
            Assert.Equal(6, split["Full"].size());
            Assert.Equal(2, split["None"].size());
            Assert.Equal(4, split["Some"].size());
            Assert.Equal(0.541, ds.calculateGainFor("patrons"), 3);
            Assert.Equal(0.0, ds.calculateGainFor("type"), 3);
        }

        // LEARN-DECISION-TREE (Figure 19.5)

        [Fact]
        public void GivenDecisionTreesClassifyTheRestaurantDataSet()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            // the tree of the book (Figure 19.3) classifies every example of Figure 19.2
            DecisionTreeLearner actual = new DecisionTreeLearner(createActualRestaurantDecisionTree(), "Unable to classify");
            Assert.Equal(new[] { 12, 0 }, actual.test(ds));
            Assert.Equal(YES, actual.predict(ds.getExample(3)));
            DecisionTreeLearner induced = new DecisionTreeLearner(createInducedRestaurantDecisionTree(), "Unable to classify");
            Assert.Equal(new[] { 12, 0 }, induced.test(ds));
        }

        [Fact]
        public void LearnDecisionTreeOnTheRestaurantDataSet()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds);
            Assert.Equal(new[] { 12, 0 }, learner.test(ds));
            // the tree of Figure 19.6: Patrons, then Hungry, Type and Fri/Sat
            Assert.Equal(createInducedRestaurantDecisionTree(), learner.getDecisionTree());
            Assert.Equal(createInducedRestaurantDecisionTree().GetHashCode(), learner.getDecisionTree().GetHashCode());
            Assert.NotEqual(createActualRestaurantDecisionTree(), learner.getDecisionTree());
            Assert.Equal("hungry", learner.getDecisionTree().getNode("Full").getAttributeName());
        }

        [Fact]
        public void LearnDecisionTreeBaseCases()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            // no examples: the default value
            DecisionTreeLearner learner = new DecisionTreeLearner();
            learner.train(ds.emptyDataSet());
            Assert.Equal("Unable To Classify", learner.predict(ds.getExample(0)));

            // all the examples have the same classification
            DataSet ds2 = ds.emptyDataSet();
            ds2.add(ds.getExample(0));
            ds2.add(ds.getExample(2));
            ds2.add(ds.getExample(3));
            learner.train(ds2);
            Assert.Equal(new ConstantDecisionTree(YES), learner.getDecisionTree());

            // no attributes: the plurality value, 3 Yes and 1 No
            ds2.add(ds.getExample(1));
            DataSetSpecification targetOnly = new DataSetSpecification();
            targetOnly.defineStringAttribute("will_wait", Util.yesno());
            ds2.setSpecification(targetOnly);
            learner.train(ds2);
            Assert.Equal(YES, learner.predict(ds.getExample(1)));
        }

        [Fact]
        public void MajorityLearnerPredictsThePluralityValue()
        {
            MajorityLearner learner = new MajorityLearner();
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            learner.train(ds);
            // 6 Yes and 6 No: the tie goes to the first value, Yes
            Assert.Equal(YES, learner.predict(ds.getExample(1)));
            Assert.Equal(new[] { 6, 6 }, learner.test(ds));
        }

        [Fact]
        public void Stumps()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            Assert.Equal(26, DecisionTree.getStumpsFor(ds, YES, "Unable to classify").Count);
            DecisionTree tree = DecisionTree.getStumpFor(ds, "hungry", YES, YES, new List<string> { NO },
                    "Unable to Classify");
            Assert.Equal(new[] { 5, 7 }, new DecisionTreeLearner(tree, "Unable to Classify").test(ds));
        }

        // MODEL-SELECTION and CROSS-VALIDATION (Figure 19.8)

        [Fact]
        public void CrossValidationOfDecisionTreesOfLimitedDepth()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            CrossValidation validation = new CrossValidation(0.1, 10);
            DecisionTreeLearner learner = new DecisionTreeLearner();
            // 3 folds of 4 examples: the stumps err on 3 of the 12
            // validation examples, the deeper trees on 6
            Assert.Equal(0.25, validation.crossValidation(learner, 1, ds, 3), 9);
            Assert.Equal(0.5, validation.crossValidation(learner, 2, ds, 3), 9);
            Assert.Equal(0.5, validation.crossValidation(learner, 5, ds, 3), 9);

            // training set x1..x9, test set x10..x12, 4 folds: the error grows
            // from size 1 to size 2, and the stump is chosen
            Tuple<ParameterizedLearner, double> result = validation.modelSelection(learner, ds, 4);
            Assert.Same(learner, result.Item1);
            DecisionTree stump = new DecisionTree("patrons");
            stump.addLeaf("None", NO);
            stump.addLeaf("Some", YES);
            stump.addLeaf("Full", NO);
            Assert.Equal(stump, learner.getDecisionTree());
            Assert.Equal(1.0 / 3, result.Item2, 9);
        }

        [Fact]
        public void ModelSelectionStopsWhenTheErrorIncreases()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            SizeLearner learner = new SizeLearner();
            // the training set has 8 examples, in folds of 2, 3 and 3: err is
            // 0.78, 0.39, 0, 0.39 for size 1, ..., 4, and 0.39 > 0 + 0.15
            CrossValidation validation = new CrossValidation(0.15, 100);
            DataSet first8 = ds.emptyDataSet();
            first8.examples.AddRange(ds.examples.Take(8));
            Assert.Equal(2 * (1.0 / 2 + 1.0 / 3 + 1.0 / 3) / 3, validation.crossValidation(learner, 1, first8, 3), 9);
            learner.sizesTried.Clear();
            Tuple<ParameterizedLearner, double> result = validation.modelSelection(learner, ds, 3);
            Assert.Equal(3, learner.size);
            Assert.Equal(0.0, result.Item2, 9);
            // 3 folds for each size up to 4, then the final training
            Assert.Equal(4 * 3 + 1, learner.sizesTried.Count);
            Assert.Equal(4, learner.sizesTried.Max());

            // without a significant increase, all the sizes up to the maximum
            learner.sizesTried.Clear();
            new CrossValidation(1.0, 8).modelSelection(learner, ds, 3);
            Assert.Equal(3, learner.size);
            Assert.Equal(8 * 3 + 1, learner.sizesTried.Count);
        }

        // DECISION-LIST-LEARNING (Figure 19.11)

        [Fact]
        public void DecisionLists()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            Assert.Equal(NO, new DecisionList(YES, NO).predict(ds.getExample(0)));

            DecisionList dlist = new DecisionList(YES, NO);
            DLTest thai = new DLTest();
            thai.add("type", "Thai");
            dlist.add(thai, "test1success");
            DLTest burger = new DLTest();
            burger.add("type", "Burger");
            dlist.add(burger, "test2success");
            // x1 is French, x3 is a Burger
            Assert.Equal(NO, dlist.predict(ds.getExample(0)));
            Assert.Equal("test2success", dlist.predict(ds.getExample(2)));

            DecisionList french = new DecisionList(YES, NO);
            DLTest frenchTest = new DLTest();
            frenchTest.add("type", "French");
            french.add(frenchTest, "test3success");
            Assert.Equal("test3success", dlist.mergeWith(french).predict(ds.getExample(0)));

            Assert.True(frenchTest.matches(ds.getExample(0)));
            Assert.False(thai.matches(ds.getExample(0)));
            Assert.Equal(4, burger.matchedExamples(ds).size());
            Assert.Equal(8, burger.unmatchedExamples(ds).size());
            DLTest burger2 = new DLTest();
            burger2.add("type", "Burger");
            Assert.Equal(burger, burger2);
            Assert.Equal(burger.GetHashCode(), burger2.GetHashCode());
            Assert.Equal(26, new DLTestFactory().createDLTestsWithAttributeCount(ds, 1).Count);
        }

        [Fact]
        public void DecisionListLearning()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            // no examples: the trivial decision list No
            DecisionListLearner learner = new DecisionListLearner(YES, NO, new MockDLTestFactory(null));
            learner.train(ds.emptyDataSet());
            Assert.Equal(NO, learner.predict(ds.getExample(0)));
            Assert.Equal(NO, learner.predict(ds.getExample(2)));

            // no test: failure
            learner = new DecisionListLearner(YES, NO, new MockDLTestFactory(new List<DLTest>()));
            learner.train(ds);
            Assert.Null(learner.getDecisionList());
            Assert.Equal(DecisionListLearner.FAILURE, learner.predict(ds.getExample(0)));

            learner = new DecisionListLearner(YES, NO, new DLTestFactory());
            learner.train(ds);
            Assert.Equal(new[] { 12, 0 }, learner.test(ds));
            DecisionList dlist = learner.getDecisionList();
            Assert.Equal(8, dlist.getTests().Count);
            DLTest none = new DLTest();
            none.add("patrons", "None");
            DLTest some = new DLTest();
            some.add("patrons", "Some");
            Assert.Equal(none, dlist.getTests()[0]);
            Assert.Equal(NO, dlist.getOutcome(0));
            Assert.Equal(some, dlist.getTests()[1]);
            Assert.Equal(YES, dlist.getOutcome(1));
        }

        // ADABOOST (Figure 19.25)

        [Fact]
        public void WeightedDecisionStump()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DecisionStumpLearner learner = new DecisionStumpLearner();
            learner.train(ds);
            // the best stump errs on 2 examples
            Assert.Equal(new[] { 10, 2 }, learner.test(ds));
            Assert.Equal("patrons", learner.getStump().getAttributeName());

            // all the weight on x1, which only a stump matching it predicts
            double[] w = new double[ds.size()];
            w[0] = 1.0;
            learner.train(ds, w);
            Assert.Equal(YES, learner.predict(ds.getExample(0)));
        }

        [Fact]
        public void AdaBoostOfDecisionStumps()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            AdaBoostLearner learner = new AdaBoostLearner(() => new DecisionStumpLearner(), 20);
            learner.train(ds);
            Assert.Equal(new[] { 12, 0 }, learner.test(ds));
            Assert.Equal(20, learner.getHypotheses().Count);
            Assert.True(learner.getHypothesisWeights().All(z => z > 0));

            // a single stump is the best stump
            AdaBoostLearner one = new AdaBoostLearner(() => new DecisionStumpLearner(), 1);
            one.train(ds);
            Assert.Equal(new[] { 10, 2 }, one.test(ds));
        }

        // Edge cases

        [Fact]
        public void InformationOfEmptyAndSingleExampleSets()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            Assert.Equal(0.0, ds.emptyDataSet().getInformationFor(), 12);
            Assert.Equal(0.0, ds.emptyDataSet().calculateGainFor("patrons"), 12);
            Assert.Empty(ds.emptyDataSet().splitByAttribute("patrons"));
            DataSet one = ds.emptyDataSet();
            one.add(ds.getExample(0));
            Assert.Equal(0.0, one.getInformationFor(), 12);
            Assert.Equal(0.0, one.calculateGainFor("patrons"), 12);
        }

        [Fact]
        public void LearnersOnASingleExample()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DataSet one = ds.emptyDataSet();
            // x2 is a negative example
            one.add(ds.getExample(1));
            DecisionTreeLearner tree = new DecisionTreeLearner();
            tree.train(one);
            Assert.Equal(new ConstantDecisionTree(NO), tree.getDecisionTree());
            MajorityLearner majority = new MajorityLearner();
            majority.train(one);
            Assert.Equal(NO, majority.predict(ds.getExample(0)));
            DecisionListLearner dlist = new DecisionListLearner(YES, NO, new DLTestFactory());
            dlist.train(one);
            Assert.Equal(new[] { 1, 0 }, dlist.test(one));
        }

        [Fact]
        public void DecisionListTestsOfSeveralAttributes()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            DLTestFactory factory = new DLTestFactory();
            // the 26 values give 26^2 - 74 ordered pairs of values of two
            // different attributes, 74 being the pairs of the same attribute
            Assert.Equal((26 * 26 - 74) / 2, factory.createDLTestsWithAttributeCount(ds, 2).Count);
            Assert.Throws<ArgumentException>(() => factory.createDLTestsWithAttributeCount(ds, 0));
            // all the attributes: one test for each example of the values
            Assert.Equal(2 * 2 * 2 * 2 * 3 * 3 * 2 * 2 * 4 * 4,
                factory.createDLTestsWithAttributeCount(ds, ds.getNonTargetAttributes().Count).Count);

            // tests of one attribute are enough for the restaurant examples,
            // so larger ones are never used
            DecisionListLearner single = new DecisionListLearner(YES, NO, factory);
            single.train(ds);
            DecisionListLearner pairs = new DecisionListLearner(YES, NO, factory, 2);
            pairs.train(ds);
            Assert.Equal(single.getDecisionList().getTests(), pairs.getDecisionList().getTests());
        }

        [Fact]
        public void ModelSelectionWithASingleSize()
        {
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            SizeLearner learner = new SizeLearner();
            new CrossValidation(0.1, 1).modelSelection(learner, ds, 3);
            Assert.Equal(1, learner.size);
            Assert.Equal(3 + 1, learner.sizesTried.Count);
        }

        // a learner that errs on no example, whatever its size
        private class FlatLearner : ParameterizedLearner
        {
            public int size;
            public int trials;

            public void train(DataSet ds)
            {
                train(1, ds);
            }

            public void train(int size, DataSet ds)
            {
                this.size = size;
                trials++;
            }

            public string predict(Example e)
            {
                return e.targetValue();
            }

            public int[] test(DataSet ds)
            {
                return new int[] { ds.size(), 0 };
            }
        }

        [Fact]
        public void ModelSelectionOnTiesChoosesTheSmallestSize()
        {
            // the error is 0 for every size: it never increases, all the sizes
            // up to the maximum are tried, and the first of the ties is chosen
            DataSet ds = DataSetFactory.getRestaurantDataSet();
            FlatLearner learner = new FlatLearner();
            Tuple<ParameterizedLearner, double> result = new CrossValidation(0.1, 5).modelSelection(learner, ds, 3);
            Assert.Equal(1, learner.size);
            Assert.Equal(5 * 3 + 1, learner.trials);
            Assert.Equal(0.0, result.Item2, 9);
        }
    }
}
