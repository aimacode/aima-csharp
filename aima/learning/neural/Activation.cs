using System;

namespace aima.core.learning.neural
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 21.1
     * (3rd Edition: Section 18.7).<br>
     * <br>
     * The activation function g of a unit, a<sub>j</sub> =
     * g(&Sigma;<sub>i</sub> w<sub>i,j</sub> a<sub>i</sub>), with its
     * derivative written in terms of the output a<sub>j</sub> of the unit,
     * the value that back-propagation has at hand.
     *
     * @author Donato Meoli
     */
    public abstract class Activation
    {
        public abstract double function(double x);

        /**
         * @return g'(x), given the value g(x) of the unit.
         */
        public abstract double derivative(double value);

        public override bool Equals(object o)
        {
            return o != null && GetType() == o.GetType();
        }

        public override int GetHashCode()
        {
            return GetType().Name.GetHashCode();
        }

        public override string ToString()
        {
            return GetType().Name;
        }
    }

    /**
     * The logistic function 1 / (1 + e<sup>-x</sup>), with g' = g (1 - g).
     *
     * @author Donato Meoli
     */
    public class Sigmoid : Activation
    {
        public override double function(double x)
        {
            return 1 / (1 + Math.Exp(-x));
        }

        public override double derivative(double value)
        {
            return value * (1 - value);
        }
    }

    /**
     * The rectified linear unit max(0, x).
     *
     * @author Donato Meoli
     */
    public class ReLU : Activation
    {
        public override double function(double x)
        {
            return Math.Max(0, x);
        }

        public override double derivative(double value)
        {
            return value > 0 ? 1 : 0;
        }
    }

    /**
     * The hyperbolic tangent, with g' = 1 - g<sup>2</sup>.
     *
     * @author Donato Meoli
     */
    public class Tanh : Activation
    {
        public override double function(double x)
        {
            return Math.Tanh(x);
        }

        public override double derivative(double value)
        {
            return 1 - value * value;
        }
    }

    /**
     * The softplus log(1 + e<sup>x</sup>), a smooth version of the ReLU,
     * whose derivative is the logistic function, 1 - e<sup>-g</sup>.
     *
     * @author Donato Meoli
     */
    public class SoftPlus : Activation
    {
        public override double function(double x)
        {
            return Math.Log(1 + Math.Exp(x));
        }

        public override double derivative(double value)
        {
            return 1 - Math.Exp(-value);
        }
    }

    /**
     * The identity, for the output of a regression.
     *
     * @author Donato Meoli
     */
    public class Linear : Activation
    {
        public override double function(double x)
        {
            return x;
        }

        public override double derivative(double value)
        {
            return 1;
        }
    }

    /**
     * An activation with a slope alpha for the negative inputs.
     *
     * @author Donato Meoli
     */
    public abstract class AlphaActivation : Activation
    {
        protected readonly double alpha;

        protected AlphaActivation(double alpha)
        {
            this.alpha = alpha;
        }

        public override bool Equals(object o)
        {
            return base.Equals(o) && alpha == ((AlphaActivation)o).alpha;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode() ^ alpha.GetHashCode();
        }

        public override string ToString()
        {
            return GetType().Name + "(" + alpha + ")";
        }
    }

    /**
     * The exponential linear unit: x if x &gt; 0, alpha (e<sup>x</sup> - 1)
     * otherwise.
     *
     * @author Donato Meoli
     */
    public class ELU : AlphaActivation
    {
        public ELU(double alpha = 0.01) : base(alpha)
        {

        }

        public override double function(double x)
        {
            return x > 0 ? x : alpha * (Math.Exp(x) - 1);
        }

        public override double derivative(double value)
        {
            // for x <= 0, g'(x) = alpha e^x = g(x) + alpha
            return value > 0 ? 1 : value + alpha;
        }
    }

    /**
     * The leaky ReLU: x if x &gt; 0, alpha x otherwise.
     *
     * @author Donato Meoli
     */
    public class LeakyReLU : AlphaActivation
    {
        public LeakyReLU(double alpha = 0.01) : base(alpha)
        {

        }

        public override double function(double x)
        {
            return x > 0 ? x : alpha * x;
        }

        public override double derivative(double value)
        {
            return value > 0 ? 1 : alpha;
        }
    }
}
