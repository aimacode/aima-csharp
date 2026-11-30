using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using aima.core.util;

namespace aima.core.learning.numeric
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Chapter 19
     * (3rd Edition: Chapter 18).<br>
     * <br>
     * A data set of examples with numeric attributes, the input vectors
     * x<sub>j</sub>, and a target y<sub>j</sub>, a class name for
     * classification or a number written as a string for regression. It is
     * the counterpart, for the learners that compute with the values of the
     * attributes (nearest neighbors, linear models, neural networks), of the
     * DataSet of the learning framework, whose attributes take a finite set
     * of string values.
     *
     * @author Donato Meoli
     */
    public class NumericDataSet
    {
        private readonly List<double[]> inputs = new List<double[]>();
        private readonly List<string> targets = new List<string>();

        public NumericDataSet()
        {

        }

        public NumericDataSet(IEnumerable<double[]> inputs, IEnumerable<string> targets)
        {
            this.inputs.AddRange(inputs);
            this.targets.AddRange(targets);
            if (this.inputs.Count != this.targets.Count)
            {
                throw new ArgumentException("There must be one target for each input.");
            }
        }

        /**
         * Parses lines of comma separated values, the last one being the
         * target; blank lines are skipped.
         */
        public static NumericDataSet parseCsv(IEnumerable<string> lines)
        {
            NumericDataSet ds = new NumericDataSet();
            foreach (string line in lines)
            {
                if (line.Trim().Length == 0)
                {
                    continue;
                }
                string[] fields = line.Split(',').Select(f => f.Trim()).ToArray();
                double[] x = new double[fields.Length - 1];
                for (int i = 0; i < x.Length; i++)
                {
                    x[i] = double.Parse(fields[i], CultureInfo.InvariantCulture);
                }
                ds.add(x, fields[fields.Length - 1]);
            }
            return ds;
        }

        public void add(double[] input, string target)
        {
            inputs.Add(input);
            targets.Add(target);
        }

        public int size()
        {
            return inputs.Count;
        }

        public int inputSize()
        {
            return inputs.Count == 0 ? 0 : inputs[0].Length;
        }

        public double[] getInput(int i)
        {
            return inputs[i];
        }

        public string getTarget(int i)
        {
            return targets[i];
        }

        /**
         * @return the target of the example as a number, for regression.
         */
        public double getTargetValue(int i)
        {
            return double.Parse(targets[i], CultureInfo.InvariantCulture);
        }

        /**
         * @return the distinct targets, in the order of their first
         *         occurrence.
         */
        public List<string> getClasses()
        {
            return targets.Distinct().ToList();
        }

        /**
         * @return the examples of the indexes, in their order.
         */
        public NumericDataSet subset(IEnumerable<int> indexes)
        {
            NumericDataSet ds = new NumericDataSet();
            foreach (int i in indexes)
            {
                ds.add(inputs[i], targets[i]);
            }
            return ds;
        }

        /**
         * @return the fraction of the examples whose target is not the one
         *         predicted by the learner.
         */
        public double errorRatio(NumericLearner learner)
        {
            if (size() == 0)
            {
                return 0;
            }
            int wrong = 0;
            for (int i = 0; i < size(); i++)
            {
                if (learner.predict(inputs[i]) != targets[i])
                {
                    wrong++;
                }
            }
            return (double)wrong / size();
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            NumericDataSet other = (NumericDataSet)o;
            if (size() != other.size())
            {
                return false;
            }
            for (int i = 0; i < size(); i++)
            {
                if (targets[i] != other.targets[i] || !inputs[i].SequenceEqual(other.inputs[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            for (int i = 0; i < size(); i++)
            {
                hashCode = unchecked(37 * hashCode + targets[i].GetHashCode());
                foreach (double v in inputs[i])
                {
                    hashCode = unchecked(37 * hashCode + v.GetHashCode());
                }
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "NumericDataSet(" + size() + " examples, " + inputSize() + " inputs)";
        }

        /**
         * The iris data of Fisher, read from iris.csv of aima-data: the length and
         * width of the sepal and of the petal of 150 flowers, and their
         * species, setosa, versicolor or virginica.
         */
        public static NumericDataSet getIrisDataSet()
        {
            return parseCsv(AimaData.readLines("iris.csv"));
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Chapter 19
     * (3rd Edition: Chapter 18).<br>
     * <br>
     * A learner of a numeric data set, which predicts the target of an input
     * vector.
     *
     * @author Donato Meoli
     */
    public interface NumericLearner
    {
        void train(NumericDataSet ds);

        string predict(double[] x);
    }
}
