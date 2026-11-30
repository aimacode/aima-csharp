using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.learning.numeric
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 19.7.1
     * (3rd Edition: Section 18.8.1).<br>
     * <br>
     * k-nearest neighbors: the class of an input is the majority vote of the
     * k training examples closest to it in Euclidean distance (the Minkowski
     * distance L<sup>2</sup>). The ties of distance go to the example that
     * comes first in the data set, the ties of the vote to the class of the
     * nearest example among the tied ones.
     *
     * @author Donato Meoli
     */
    public class KNearestNeighborsLearner : NumericLearner
    {
        private readonly int k;
        private NumericDataSet examples = new NumericDataSet();

        public KNearestNeighborsLearner(int k = 1)
        {
            if (k < 1)
            {
                throw new ArgumentException("k must be at least 1.");
            }
            this.k = k;
        }

        public void train(NumericDataSet ds)
        {
            examples = ds;
        }

        public string predict(double[] x)
        {
            List<int> nearest = Enumerable.Range(0, examples.size())
                .OrderBy(i => distance(examples.getInput(i), x)).ThenBy(i => i).Take(k).ToList();
            Dictionary<string, int> votes = new Dictionary<string, int>();
            foreach (int i in nearest)
            {
                string c = examples.getTarget(i);
                votes[c] = votes.GetValueOrDefault(c) + 1;
            }
            string best = examples.getTarget(nearest[0]);
            foreach (int i in nearest)
            {
                string c = examples.getTarget(i);
                if (votes.GetValueOrDefault(c) > votes.GetValueOrDefault(best))
                {
                    best = c;
                }
            }
            return best;
        }

        public static double distance(double[] a, double[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                sum += (a[i] - b[i]) * (a[i] - b[i]);
            }
            return Math.Sqrt(sum);
        }

        public override string ToString()
        {
            return "KNearestNeighborsLearner(k = " + k + ")";
        }
    }
}
