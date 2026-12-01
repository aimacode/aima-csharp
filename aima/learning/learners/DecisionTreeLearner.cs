using aima.core.learning.framework;
using aima.core.learning.inductive;
using aima.core.util;

namespace aima.core.learning.learners
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 19.5 (3rd
     * Edition: Figure 18.5, page 702).<br>
     * <br>
     *
     * <pre>
     * function LEARN-DECISION-TREE(examples, attributes, parent_examples) returns a tree
     *   if examples is empty then return PLURALITY-VALUE(parent_examples)
     *   else if all examples have the same classification then return the classification
     *   else if attributes is empty then return PLURALITY-VALUE(examples)
     *   else
     *     A &lt;- argmax<sub>a &isin; attributes</sub> IMPORTANCE(a, examples)
     *     tree &lt;- a new decision tree with root test A
     *     for each value v of A do
     *       exs &lt;- {e : e &isin; examples and e.A = v}
     *       subtree &lt;- LEARN-DECISION-TREE(exs, attributes - A, examples)
     *       add a branch to tree with label (A = v) and subtree subtree
     *     return tree
     * </pre>
     *
     * Figure 19.5 The decision tree learning algorithm. The function
     * IMPORTANCE is described in Section 19.3.3. The function PLURALITY-VALUE
     * selects the most common output value among a set of examples, breaking
     * ties randomly.<br>
     * <br>
     * Note: IMPORTANCE is the information gain, and the first attribute (in
     * the order of the specification) wins among those of equal gain;
     * PLURALITY-VALUE breaks ties by the order of the target values (see
     * {@link MajorityLearner#pluralityValue(DataSet)}). The learner is also a
     * {@link ParameterizedLearner} for MODEL-SELECTION: train(size, examples)
     * stops the recursion at depth size, returning PLURALITY-VALUE(examples).
     *
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class DecisionTreeLearner : ParameterizedLearner
    {
        // gains within this tolerance are equal, so that the choice of the
        // attribute does not depend on the rounding of the sums
        private const double GAIN_TOLERANCE = 1e-12;

        private DecisionTree tree;

        private readonly String defaultValue;

        public DecisionTreeLearner()
        {
            this.defaultValue = "Unable To Classify";
        }

        // used when you have to test a non induced tree (eg: for testing)
        public DecisionTreeLearner(DecisionTree tree, String defaultValue)
        {
            this.tree = tree;
            this.defaultValue = defaultValue;
        }

        // START-Learner

        /**
         * Induces the decision tree from the specified set of examples.
         */
        public virtual void train(DataSet ds)
        {
            train(int.MaxValue, ds);
        }

        /**
         * Induces a decision tree of depth at most size.
         */
        public virtual void train(int size, DataSet ds)
        {
            List<String> attributes = ds.getNonTargetAttributes();
            this.tree = learnDecisionTree(ds, attributes, null, size);
        }

        public String predict(Example e)
        {
            return tree.predict(e);
        }

        public int[] test(DataSet ds)
        {
            int[] results = new int[] { 0, 0 };
            foreach (Example e in ds.examples)
            {
                if (e.targetValue().Equals(tree.predict(e)))
                {
                    results[0] = results[0] + 1;
                }
                else
                {
                    results[1] = results[1] + 1;
                }
            }
            return results;
        }

        // END-Learner

        /**
         * Returns the decision tree of this decision tree learner.
         */
        public DecisionTree getDecisionTree()
        {
            return tree;
        }

        // PRIVATE METHODS

        // function LEARN-DECISION-TREE(examples, attributes, parent_examples)
        // returns a tree
        private DecisionTree learnDecisionTree(DataSet examples, List<String> attributes,
                DataSet parentExamples, int depth)
        {
            // if examples is empty then return PLURALITY-VALUE(parent_examples)
            if (examples.size() == 0)
            {
                // the default value when there are no examples at all
                return parentExamples == null ? new ConstantDecisionTree(defaultValue) : pluralityValue(parentExamples);
            }
            // else if all examples have the same classification then return
            // the classification
            if (allExamplesHaveSameClassification(examples))
            {
                return new ConstantDecisionTree(examples.getExample(0).targetValue());
            }
            // else if attributes is empty then return PLURALITY-VALUE(examples)
            if (attributes.Count == 0 || depth <= 0)
            {
                return pluralityValue(examples);
            }
            // A <- argmax_{a in attributes} IMPORTANCE(a, examples)
            String chosenAttribute = chooseAttribute(examples, attributes);
            // tree <- a new decision tree with root test A
            DecisionTree tree = new DecisionTree(chosenAttribute);
            // for each value v of A do
            foreach (String v in examples.getPossibleAttributeValues(chosenAttribute))
            {
                // exs <- {e : e in examples and e.A = v}
                DataSet exs = examples.matchingDataSet(chosenAttribute, v);
                // subtree <- LEARN-DECISION-TREE(exs, attributes - A, examples)
                DecisionTree subtree = learnDecisionTree(exs, Util.removeFrom(attributes, chosenAttribute),
                        examples, depth - 1);
                // add a branch to tree with label (A = v) and subtree subtree
                tree.addNode(v, subtree);
            }
            return tree;
        }

        private static ConstantDecisionTree pluralityValue(DataSet ds)
        {
            return new ConstantDecisionTree(MajorityLearner.pluralityValue(ds));
        }

        private static String chooseAttribute(DataSet ds, List<String> attributeNames)
        {
            double greatestGain = 0.0;
            String attributeWithGreatestGain = attributeNames[0];
            foreach (String attr in attributeNames)
            {
                double gain = ds.calculateGainFor(attr);
                if (gain > greatestGain + GAIN_TOLERANCE)
                {
                    greatestGain = gain;
                    attributeWithGreatestGain = attr;
                }
            }
            return attributeWithGreatestGain;
        }

        private static bool allExamplesHaveSameClassification(DataSet ds)
        {
            String classification = ds.getExample(0).targetValue();
            return ds.examples.All(e => e.targetValue().Equals(classification));
        }
    }
}
