using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.learning.framework;
using aima.core.probability.util;

namespace aima.core.learning.learners
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.2.2
     * (3rd Edition: Section 20.2.2).<br>
     * <br>
     * The naive Bayes model: the attributes are independent given the class,
     * so the most likely class of an example is argmax<sub>c</sub> P(c)
     * &Pi;<sub>i</sub> P(x<sub>i</sub> | c), with the probabilities estimated
     * by counting the training examples, with add-one smoothing over the
     * possible values of each attribute and of the class.
     *
     * @author Donato Meoli
     */
    public class NaiveBayesLearner : Learner
    {
        private List<String> classes;
        private List<String> attributes;
        private CountingProbDist<String> classDist;
        private Dictionary<(String, String), CountingProbDist<String>> attributeDists;

        public void train(DataSet ds)
        {
            String target = ds.getTargetAttributeName();
            classes = ds.getPossibleAttributeValues(target);
            attributes = ds.getNonTargetAttributes();
            classDist = new CountingProbDist<String>(classes);
            attributeDists = new Dictionary<(String, String), CountingProbDist<String>>();
            foreach (String c in classes)
            {
                foreach (String a in attributes)
                {
                    attributeDists[(c, a)] = new CountingProbDist<String>(ds.getPossibleAttributeValues(a));
                }
            }
            foreach (Example e in ds.examples)
            {
                String c = e.targetValue();
                classDist.add(c);
                foreach (String a in attributes)
                {
                    attributeDists.GetValueOrDefault((c, a)).add(e.getAttributeValueAsString(a));
                }
            }
        }

        /**
         * @return P(c) &Pi;<sub>i</sub> P(x<sub>i</sub> | c), the unnormalized
         *         probability of the class for the example.
         */
        public double classProbability(String c, Example e)
        {
            double p = classDist.probability(c);
            foreach (String a in attributes)
            {
                p *= attributeDists.GetValueOrDefault((c, a)).probability(e.getAttributeValueAsString(a));
            }
            return p;
        }

        public String predict(Example e)
        {
            String best = classes[0];
            foreach (String c in classes)
            {
                if (classProbability(c, e) > classProbability(best, e))
                {
                    best = c;
                }
            }
            return best;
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

        public override String ToString()
        {
            return "NaiveBayesLearner(" + (classes == null ? "" : string.Join(", ", classes)) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 20.2.2
     * (3rd Edition: Section 20.2.2).<br>
     * <br>
     * A naive Bayes classifier given directly by the prior of each class and
     * the distribution of the observations in it: a sequence of observations
     * goes to the class that maximizes P(c) &Pi;<sub>i</sub> P(o<sub>i</sub>
     * | c) (the first one in case of ties).
     *
     * @author Donato Meoli
     */
    public class SimpleNaiveBayes<T>
    {
        private readonly List<(String name, double prior, CountingProbDist<T> dist)> classes;

        public SimpleNaiveBayes(List<(String name, double prior, CountingProbDist<T> dist)> classes)
        {
            this.classes = classes;
        }

        public String predict(IEnumerable<T> observations)
        {
            List<T> obs = observations.ToList();
            String best = null;
            double bestP = double.NegativeInfinity;
            foreach ((String name, double prior, CountingProbDist<T> dist) c in classes)
            {
                double p = c.prior;
                foreach (T o in obs)
                {
                    p *= c.dist.probability(o);
                }
                if (p > bestP)
                {
                    best = c.name;
                    bestP = p;
                }
            }
            return best;
        }

        public override String ToString()
        {
            return "SimpleNaiveBayes(" + string.Join(", ", classes.Select(c => c.name)) + ")";
        }
    }
}
