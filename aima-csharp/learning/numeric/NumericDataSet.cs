using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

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
         * The iris data of Fisher, as iris.csv of aima-data: the length and
         * width of the sepal and of the petal of 150 flowers, and their
         * species, setosa, versicolor or virginica.
         */
        public static NumericDataSet getIrisDataSet()
        {
            return parseCsv(IRIS);
        }

        private static readonly string[] IRIS =
        {
            "5.1,3.5,1.4,0.2,setosa",
            "4.9,3.0,1.4,0.2,setosa",
            "4.7,3.2,1.3,0.2,setosa",
            "4.6,3.1,1.5,0.2,setosa",
            "5.0,3.6,1.4,0.2,setosa",
            "5.4,3.9,1.7,0.4,setosa",
            "4.6,3.4,1.4,0.3,setosa",
            "5.0,3.4,1.5,0.2,setosa",
            "4.4,2.9,1.4,0.2,setosa",
            "4.9,3.1,1.5,0.1,setosa",
            "5.4,3.7,1.5,0.2,setosa",
            "4.8,3.4,1.6,0.2,setosa",
            "4.8,3.0,1.4,0.1,setosa",
            "4.3,3.0,1.1,0.1,setosa",
            "5.8,4.0,1.2,0.2,setosa",
            "5.7,4.4,1.5,0.4,setosa",
            "5.4,3.9,1.3,0.4,setosa",
            "5.1,3.5,1.4,0.3,setosa",
            "5.7,3.8,1.7,0.3,setosa",
            "5.1,3.8,1.5,0.3,setosa",
            "5.4,3.4,1.7,0.2,setosa",
            "5.1,3.7,1.5,0.4,setosa",
            "4.6,3.6,1.0,0.2,setosa",
            "5.1,3.3,1.7,0.5,setosa",
            "4.8,3.4,1.9,0.2,setosa",
            "5.0,3.0,1.6,0.2,setosa",
            "5.0,3.4,1.6,0.4,setosa",
            "5.2,3.5,1.5,0.2,setosa",
            "5.2,3.4,1.4,0.2,setosa",
            "4.7,3.2,1.6,0.2,setosa",
            "4.8,3.1,1.6,0.2,setosa",
            "5.4,3.4,1.5,0.4,setosa",
            "5.2,4.1,1.5,0.1,setosa",
            "5.5,4.2,1.4,0.2,setosa",
            "4.9,3.1,1.5,0.1,setosa",
            "5.0,3.2,1.2,0.2,setosa",
            "5.5,3.5,1.3,0.2,setosa",
            "4.9,3.1,1.5,0.1,setosa",
            "4.4,3.0,1.3,0.2,setosa",
            "5.1,3.4,1.5,0.2,setosa",
            "5.0,3.5,1.3,0.3,setosa",
            "4.5,2.3,1.3,0.3,setosa",
            "4.4,3.2,1.3,0.2,setosa",
            "5.0,3.5,1.6,0.6,setosa",
            "5.1,3.8,1.9,0.4,setosa",
            "4.8,3.0,1.4,0.3,setosa",
            "5.1,3.8,1.6,0.2,setosa",
            "4.6,3.2,1.4,0.2,setosa",
            "5.3,3.7,1.5,0.2,setosa",
            "5.0,3.3,1.4,0.2,setosa",
            "7.0,3.2,4.7,1.4,versicolor",
            "6.4,3.2,4.5,1.5,versicolor",
            "6.9,3.1,4.9,1.5,versicolor",
            "5.5,2.3,4.0,1.3,versicolor",
            "6.5,2.8,4.6,1.5,versicolor",
            "5.7,2.8,4.5,1.3,versicolor",
            "6.3,3.3,4.7,1.6,versicolor",
            "4.9,2.4,3.3,1.0,versicolor",
            "6.6,2.9,4.6,1.3,versicolor",
            "5.2,2.7,3.9,1.4,versicolor",
            "5.0,2.0,3.5,1.0,versicolor",
            "5.9,3.0,4.2,1.5,versicolor",
            "6.0,2.2,4.0,1.0,versicolor",
            "6.1,2.9,4.7,1.4,versicolor",
            "5.6,2.9,3.6,1.3,versicolor",
            "6.7,3.1,4.4,1.4,versicolor",
            "5.6,3.0,4.5,1.5,versicolor",
            "5.8,2.7,4.1,1.0,versicolor",
            "6.2,2.2,4.5,1.5,versicolor",
            "5.6,2.5,3.9,1.1,versicolor",
            "5.9,3.2,4.8,1.8,versicolor",
            "6.1,2.8,4.0,1.3,versicolor",
            "6.3,2.5,4.9,1.5,versicolor",
            "6.1,2.8,4.7,1.2,versicolor",
            "6.4,2.9,4.3,1.3,versicolor",
            "6.6,3.0,4.4,1.4,versicolor",
            "6.8,2.8,4.8,1.4,versicolor",
            "6.7,3.0,5.0,1.7,versicolor",
            "6.0,2.9,4.5,1.5,versicolor",
            "5.7,2.6,3.5,1.0,versicolor",
            "5.5,2.4,3.8,1.1,versicolor",
            "5.5,2.4,3.7,1.0,versicolor",
            "5.8,2.7,3.9,1.2,versicolor",
            "6.0,2.7,5.1,1.6,versicolor",
            "5.4,3.0,4.5,1.5,versicolor",
            "6.0,3.4,4.5,1.6,versicolor",
            "6.7,3.1,4.7,1.5,versicolor",
            "6.3,2.3,4.4,1.3,versicolor",
            "5.6,3.0,4.1,1.3,versicolor",
            "5.5,2.5,4.0,1.3,versicolor",
            "5.5,2.6,4.4,1.2,versicolor",
            "6.1,3.0,4.6,1.4,versicolor",
            "5.8,2.6,4.0,1.2,versicolor",
            "5.0,2.3,3.3,1.0,versicolor",
            "5.6,2.7,4.2,1.3,versicolor",
            "5.7,3.0,4.2,1.2,versicolor",
            "5.7,2.9,4.2,1.3,versicolor",
            "6.2,2.9,4.3,1.3,versicolor",
            "5.1,2.5,3.0,1.1,versicolor",
            "5.7,2.8,4.1,1.3,versicolor",
            "6.3,3.3,6.0,2.5,virginica",
            "5.8,2.7,5.1,1.9,virginica",
            "7.1,3.0,5.9,2.1,virginica",
            "6.3,2.9,5.6,1.8,virginica",
            "6.5,3.0,5.8,2.2,virginica",
            "7.6,3.0,6.6,2.1,virginica",
            "4.9,2.5,4.5,1.7,virginica",
            "7.3,2.9,6.3,1.8,virginica",
            "6.7,2.5,5.8,1.8,virginica",
            "7.2,3.6,6.1,2.5,virginica",
            "6.5,3.2,5.1,2.0,virginica",
            "6.4,2.7,5.3,1.9,virginica",
            "6.8,3.0,5.5,2.1,virginica",
            "5.7,2.5,5.0,2.0,virginica",
            "5.8,2.8,5.1,2.4,virginica",
            "6.4,3.2,5.3,2.3,virginica",
            "6.5,3.0,5.5,1.8,virginica",
            "7.7,3.8,6.7,2.2,virginica",
            "7.7,2.6,6.9,2.3,virginica",
            "6.0,2.2,5.0,1.5,virginica",
            "6.9,3.2,5.7,2.3,virginica",
            "5.6,2.8,4.9,2.0,virginica",
            "7.7,2.8,6.7,2.0,virginica",
            "6.3,2.7,4.9,1.8,virginica",
            "6.7,3.3,5.7,2.1,virginica",
            "7.2,3.2,6.0,1.8,virginica",
            "6.2,2.8,4.8,1.8,virginica",
            "6.1,3.0,4.9,1.8,virginica",
            "6.4,2.8,5.6,2.1,virginica",
            "7.2,3.0,5.8,1.6,virginica",
            "7.4,2.8,6.1,1.9,virginica",
            "7.9,3.8,6.4,2.0,virginica",
            "6.4,2.8,5.6,2.2,virginica",
            "6.3,2.8,5.1,1.5,virginica",
            "6.1,2.6,5.6,1.4,virginica",
            "7.7,3.0,6.1,2.3,virginica",
            "6.3,3.4,5.6,2.4,virginica",
            "6.4,3.1,5.5,1.8,virginica",
            "6.0,3.0,4.8,1.8,virginica",
            "6.9,3.1,5.4,2.1,virginica",
            "6.7,3.1,5.6,2.4,virginica",
            "6.9,3.1,5.1,2.3,virginica",
            "5.8,2.7,5.1,1.9,virginica",
            "6.8,3.2,5.9,2.3,virginica",
            "6.7,3.3,5.7,2.5,virginica",
            "6.7,3.0,5.2,2.3,virginica",
            "6.3,2.5,5.0,1.9,virginica",
            "6.5,3.0,5.2,2.0,virginica",
            "6.2,3.4,5.4,2.3,virginica",
            "5.9,3.0,5.1,1.8,virginica"
        };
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
