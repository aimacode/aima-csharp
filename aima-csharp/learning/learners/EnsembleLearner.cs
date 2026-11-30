using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;

namespace aima.core.learning.learners
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.8
     * (3rd Edition: Section 18.10).<br>
     * <br>
     * Ensemble learning: a collection of hypotheses, trained on the same
     * examples, that vote on the classification (the ties go to the value
     * voted by the first hypothesis among the tied ones).
     *
     * @author Donato Meoli
     */
    public class EnsembleLearner : Learner
    {
        private readonly List<Learner> learners;

        public EnsembleLearner(IEnumerable<Learner> learners)
        {
            this.learners = new List<Learner>(learners);
        }

        public virtual void train(DataSet ds)
        {
            foreach (Learner l in learners)
            {
                l.train(ds);
            }
        }

        public String predict(Example e)
        {
            return vote(learners.Select(l => l.predict(e)).ToList());
        }

        public int[] test(DataSet ds)
        {
            int[] results = new int[] { 0, 0 };
            foreach (Example e in ds.examples)
            {
                if (e.targetValue().Equals(predict(e)))
                {
                    results[0]++;
                }
                else
                {
                    results[1]++;
                }
            }
            return results;
        }

        public List<Learner> getLearners()
        {
            return new List<Learner>(learners);
        }

        /**
         * @return the most frequent of the values, the first one in case of
         *         ties.
         */
        public static String vote(List<String> values)
        {
            Dictionary<String, int> counts = new Dictionary<String, int>();
            foreach (String v in values)
            {
                counts[v] = counts.GetValueOrDefault(v) + 1;
            }
            String best = values[0];
            foreach (String v in values)
            {
                if (counts.GetValueOrDefault(v) > counts.GetValueOrDefault(best))
                {
                    best = v;
                }
            }
            return best;
        }

        /**
         * @return the value with the greatest total weight, the first one in
         *         case of ties (WEIGHTED-MODE of aima-python).
         */
        public static T weightedMode<T>(IList<T> values, IList<double> weights)
        {
            Dictionary<T, double> totals = new Dictionary<T, double>();
            for (int i = 0; i < values.Count; i++)
            {
                totals[values[i]] = totals.GetValueOrDefault(values[i]) + weights[i];
            }
            T best = values[0];
            foreach (T v in values)
            {
                if (totals.GetValueOrDefault(v) > totals.GetValueOrDefault(best))
                {
                    best = v;
                }
            }
            return best;
        }

        public override String ToString()
        {
            return "EnsembleLearner(" + string.Join(", ", learners) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.8.2
     * (3rd Edition: Section 18.10).<br>
     * <br>
     * Random forests: an ensemble of decision trees, each trained on a
     * bootstrap sample of the examples (bagging) and on a random subset of the
     * attributes (each kept with probability p, all of them if none is kept).
     *
     * @author Donato Meoli
     */
    public class RandomForestLearner : Learner
    {
        private readonly int n;
        private readonly double p;
        private readonly Random random;
        private readonly List<DecisionTreeLearner> trees = new List<DecisionTreeLearner>();

        public RandomForestLearner(int n = 5, double p = 0.7, Random random = null)
        {
            this.n = n;
            this.p = p;
            this.random = random ?? new Random(0);
        }

        public void train(DataSet ds)
        {
            trees.Clear();
            for (int k = 0; k < n; k++)
            {
                List<String> attributes = ds.getNonTargetAttributes().Where(a => random.NextDouble() < p).ToList();
                if (attributes.Count == 0)
                {
                    attributes = ds.getNonTargetAttributes();
                }
                DataSet bag = project(ds, attributes);
                DataSet sample = bag.emptyDataSet();
                for (int j = 0; j < ds.size(); j++)
                {
                    sample.add(bag.getExample(random.Next(ds.size())));
                }
                DecisionTreeLearner tree = new DecisionTreeLearner();
                tree.train(sample);
                trees.Add(tree);
            }
        }

        public String predict(Example e)
        {
            return EnsembleLearner.vote(trees.Select(t => t.predict(e)).ToList());
        }

        public int[] test(DataSet ds)
        {
            int[] results = new int[] { 0, 0 };
            foreach (Example e in ds.examples)
            {
                if (e.targetValue().Equals(predict(e)))
                {
                    results[0]++;
                }
                else
                {
                    results[1]++;
                }
            }
            return results;
        }

        public List<DecisionTreeLearner> getTrees()
        {
            return new List<DecisionTreeLearner>(trees);
        }

        // the examples restricted to the attributes and the target
        private static DataSet project(DataSet ds, List<String> attributes)
        {
            DataSetSpecification spec = new DataSetSpecification();
            foreach (String a in attributes)
            {
                spec.defineStringAttribute(a, ds.getPossibleAttributeValues(a).ToArray());
            }
            String target = ds.getTargetAttributeName();
            spec.defineStringAttribute(target, ds.getPossibleAttributeValues(target).ToArray());
            DataSet projected = new DataSet(spec);
            foreach (Example e in ds.examples)
            {
                Dictionary<String, String> values = new Dictionary<String, String>();
                foreach (String a in attributes)
                {
                    values[a] = e.getAttributeValueAsString(a);
                }
                values[target] = e.targetValue();
                projected.add(new Example(values, target));
            }
            return projected;
        }

        public override String ToString()
        {
            return "RandomForestLearner(" + n + " trees)";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.8.3
     * (3rd Edition: page 749, footnote 14).<br>
     * <br>
     * Turns a learner of unweighted examples into a weighted learner, as
     * ADABOOST needs: the training set is replicated, each example in
     * proportion to its weight, the fractions being filled by a weighted
     * random sample (WEIGHTED-REPLICATE of aima-python).
     *
     * @author Donato Meoli
     */
    public class ReplicatedWeightedLearner : WeightedLearner
    {
        private readonly Learner learner;
        private readonly Random random;

        public ReplicatedWeightedLearner(Learner learner, Random random = null)
        {
            this.learner = learner;
            this.random = random ?? new Random(0);
        }

        public void train(DataSet ds)
        {
            learner.train(ds);
        }

        public void train(DataSet ds, double[] w)
        {
            DataSet replicated = ds.emptyDataSet();
            foreach (Example e in weightedReplicate(ds.examples, w, ds.size(), random))
            {
                replicated.add(e);
            }
            learner.train(replicated);
        }

        public String predict(Example e)
        {
            return learner.predict(e);
        }

        public int[] test(DataSet ds)
        {
            return learner.test(ds);
        }

        /**
         * @return n elements of the sequence, each repeated in proportion to
         *         its weight, the fractions filled by a sample with
         *         replacement weighted by them.
         */
        public static List<T> weightedReplicate<T>(IList<T> seq, IList<double> weights, int n, Random random)
        {
            double total = weights.Sum();
            List<T> result = new List<T>();
            double[] fractions = new double[seq.Count];
            for (int i = 0; i < seq.Count; i++)
            {
                double share = weights[i] / total * n;
                // a share within rounding of an integer is that integer
                int whole = (int)Math.Floor(share + 1e-9);
                fractions[i] = Math.Max(0, share - whole);
                for (int k = 0; k < whole; k++)
                {
                    result.Add(seq[i]);
                }
            }
            double fractionTotal = fractions.Sum();
            int missing = n - result.Count;
            for (int k = 0; k < missing; k++)
            {
                double r = random.NextDouble() * fractionTotal;
                int i = 0;
                while (i < seq.Count - 1 && r >= fractions[i])
                {
                    r -= fractions[i];
                    i++;
                }
                result.Add(seq[i]);
            }
            return result;
        }

        public override String ToString()
        {
            return "ReplicatedWeightedLearner(" + learner + ")";
        }
    }
}
