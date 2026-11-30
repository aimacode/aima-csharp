using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.probability.bayes.hybrid
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2.3
     * (3rd Edition: Section 14.3).<br>
     * <br>
     * The conditional distribution of a node of a hybrid Bayesian network
     * given the values of its continuous parents, for one assignment of its
     * discrete parents.
     *
     * @author Donato Meoli
     */
    public abstract class HybridDistribution
    {
        /**
         * @param value
         *            the value of the node (a double for a continuous node, a
         *            bool for a discrete one).
         * @param continuousEvent
         *            the values of the continuous parents, by name.
         * @return the density (continuous node) or the probability (discrete
         *         node) of the value.
         */
        public abstract double p(object value, Dictionary<string, double> continuousEvent);
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2.3
     * (3rd Edition: Section 14.3).<br>
     * <br>
     * The linear Gaussian distribution of a continuous variable whose mean
     * varies linearly with the values h<sub>i</sub> of its continuous
     * parents: N(&Sigma;<sub>i</sub> a<sub>i</sub> h<sub>i</sub> + b,
     * &sigma;<sup>2</sup>), as P(c | h, subsidy) of the example of the
     * harvest and the cost (Equation 13.4).
     *
     * @author Donato Meoli
     */
    public class LinearGaussianDistribution : HybridDistribution
    {
        private readonly double sigma;
        private readonly double b;
        private readonly Dictionary<string, double> a;

        public LinearGaussianDistribution(double sigma, double b, Dictionary<string, double> a)
        {
            this.sigma = sigma;
            this.b = b;
            this.a = a;
        }

        public override double p(object value, Dictionary<string, double> continuousEvent)
        {
            double mean = b;
            foreach (KeyValuePair<string, double> h in continuousEvent)
            {
                mean += a.GetValueOrDefault(h.Key) * h.Value;
            }
            double z = (Convert.ToDouble(value) - mean) / sigma;
            return 1 / (sigma * Math.Sqrt(2 * Math.PI)) * Math.Exp(-0.5 * z * z);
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
            LinearGaussianDistribution other = (LinearGaussianDistribution)o;
            return sigma == other.sigma && b == other.b && a.Count == other.a.Count
                && a.All(kv => other.a.TryGetValue(kv.Key, out double w) && w == kv.Value);
        }

        public override int GetHashCode()
        {
            int hashCode = sigma.GetHashCode() ^ (31 * b.GetHashCode());
            foreach (KeyValuePair<string, double> kv in a)
            {
                hashCode = unchecked(hashCode + (kv.Key.GetHashCode() ^ kv.Value.GetHashCode()));
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "N(" + string.Join(" + ", a.OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => kv.Value + "*" + kv.Key)) + " + " + b + ", " + sigma + "^2)";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2.3
     * (3rd Edition: Section 14.3).<br>
     * <br>
     * The soft threshold of a boolean variable with continuous parents, as
     * P(buys | cost): the logistic function of the standardized values
     * (h - &mu;) / &sigma; of the parents, with the slope 4 / &radic;(2&pi;)
     * that makes it close to the probit distribution (Equation 13.5);
     * P(true) decreases as the parent grows.
     *
     * @author Donato Meoli
     */
    public class LogisticDistribution : HybridDistribution
    {
        private readonly double mu;
        private readonly double sigma;

        public LogisticDistribution(double mu, double sigma)
        {
            this.mu = mu;
            this.sigma = sigma;
        }

        public override double p(object value, Dictionary<string, double> continuousEvent)
        {
            double x = 1;
            foreach (double h in continuousEvent.Values)
            {
                x *= (h - mu) / sigma;
            }
            double pTrue = 1 - 1 / (1 + Math.Exp(-4 / Math.Sqrt(2 * Math.PI) * x));
            return (bool)value ? pTrue : 1 - pTrue;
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
            LogisticDistribution other = (LogisticDistribution)o;
            return mu == other.mu && sigma == other.sigma;
        }

        public override int GetHashCode()
        {
            return mu.GetHashCode() ^ (31 * sigma.GetHashCode());
        }

        public override string ToString()
        {
            return "Logistic(" + mu + ", " + sigma + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2.3
     * (3rd Edition: Section 14.3).<br>
     * <br>
     * A node of a hybrid Bayesian network, i.e., a continuous node or a
     * discrete node with continuous parents. The values of its discrete
     * parents select a distribution (as the two linear Gaussians of P(Cost |
     * Harvest, Subsidy) of Figure 13.5), which is then evaluated on the values
     * of its continuous parents.
     *
     * @author Donato Meoli
     */
    public class ContinuousBayesNode
    {
        private readonly string variable;
        private readonly List<string> discreteParents;
        private readonly List<string> continuousParents;
        private readonly Dictionary<string, HybridDistribution> parameters;

        /**
         * @param variable
         *            the name of the variable.
         * @param discreteParents
         *            the names of the discrete parents.
         * @param continuousParents
         *            the names of the continuous parents.
         * @param parameters
         *            the distribution for each assignment of the discrete
         *            parents, keyed by their values joined with ", " in the
         *            order of the parents ("" if there are none).
         */
        public ContinuousBayesNode(string variable, List<string> discreteParents, List<string> continuousParents,
            Dictionary<string, HybridDistribution> parameters)
        {
            this.variable = variable;
            this.discreteParents = discreteParents;
            this.continuousParents = continuousParents;
            this.parameters = parameters;
        }

        public string getVariable()
        {
            return variable;
        }

        public List<string> getParents()
        {
            return discreteParents.Concat(continuousParents).ToList();
        }

        /**
         * @return the probability (or density) of the value of the node given
         *         the values of its continuous and discrete parents.
         */
        public double continuousP(object value, Dictionary<string, double> continuousEvent,
            Dictionary<string, object> discreteEvent)
        {
            string key = string.Join(", ", discreteParents.Select(parent => discreteEvent.GetValueOrDefault(parent)));
            if (!parameters.TryGetValue(key, out HybridDistribution distribution))
            {
                throw new ArgumentException("No distribution for the discrete parents " + key);
            }
            Dictionary<string, double> parentValues = new Dictionary<string, double>();
            foreach (string parent in continuousParents)
            {
                parentValues[parent] = continuousEvent.GetValueOrDefault(parent);
            }
            return distribution.p(value, parentValues);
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
            ContinuousBayesNode other = (ContinuousBayesNode)o;
            return variable == other.variable && discreteParents.SequenceEqual(other.discreteParents)
                && continuousParents.SequenceEqual(other.continuousParents);
        }

        public override int GetHashCode()
        {
            return variable.GetHashCode();
        }

        public override string ToString()
        {
            return "(" + variable + ", " + string.Join(" ", getParents()) + ")";
        }
    }
}
