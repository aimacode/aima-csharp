using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace aima.core.logic.symbolic
{
    /**
     * A symbolic mathematical expression, as the Expr of aima-python: a number,
     * a symbol (an operator without arguments), or an operator (+, -, *, /, **,
     * or a function name such as log) applied to its arguments. The arithmetic
     * operators build expressions, except that two numbers give their number,
     * and two expressions are equal when they have the same structure.
     *
     * @author Donato Meoli
     */
    public sealed class Expr
    {
        private readonly double number;
        private readonly string op;
        private readonly Expr[] args;

        private Expr(double number)
        {
            this.number = number;
            op = null;
            args = new Expr[0];
        }

        public Expr(string op, params Expr[] args)
        {
            this.op = op ?? throw new ArgumentNullException(nameof(op));
            this.args = args;
        }

        /** The symbol of the given name, such as x. */
        public static Expr symbol(string name)
        {
            return new Expr(name);
        }

        /** The function of the given name, such as log, applied to the argument. */
        public static Expr function(string name, Expr argument)
        {
            return new Expr(name, argument);
        }

        public static Expr log(Expr argument)
        {
            return new Expr("log", argument);
        }

        public static implicit operator Expr(double number)
        {
            return new Expr(number);
        }

        public bool isNumber()
        {
            return op == null;
        }

        public double getNumber()
        {
            if (!isNumber())
            {
                throw new InvalidOperationException(this + " is not a number");
            }
            return number;
        }

        /** The operator, or null for a number. */
        public string getOp()
        {
            return op;
        }

        public IReadOnlyList<Expr> getArgs()
        {
            return args;
        }

        public static Expr operator +(Expr a, Expr b)
        {
            return a.isNumber() && b.isNumber() ? new Expr(a.number + b.number) : new Expr("+", a, b);
        }

        public static Expr operator -(Expr a, Expr b)
        {
            return a.isNumber() && b.isNumber() ? new Expr(a.number - b.number) : new Expr("-", a, b);
        }

        public static Expr operator -(Expr a)
        {
            return a.isNumber() ? new Expr(-a.number) : new Expr("-", a);
        }

        public static Expr operator *(Expr a, Expr b)
        {
            return a.isNumber() && b.isNumber() ? new Expr(a.number * b.number) : new Expr("*", a, b);
        }

        public static Expr operator /(Expr a, Expr b)
        {
            return a.isNumber() && b.isNumber() ? new Expr(a.number / b.number) : new Expr("/", a, b);
        }

        /** a ** b, a raised to the power b. */
        public static Expr pow(Expr a, Expr b)
        {
            return a.isNumber() && b.isNumber() ? new Expr(Math.Pow(a.number, b.number)) : new Expr("**", a, b);
        }

        public Expr pow(Expr b)
        {
            return pow(this, b);
        }

        public static bool operator ==(Expr a, Expr b)
        {
            return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b));
        }

        public static bool operator !=(Expr a, Expr b)
        {
            return !(a == b);
        }

        public override bool Equals(object obj)
        {
            if (!(obj is Expr other) || isNumber() != other.isNumber())
            {
                return false;
            }
            if (isNumber())
            {
                return number == other.number;
            }
            return op == other.op && args.Length == other.args.Length && args.Zip(other.args, (a, b) => a.Equals(b)).All(e => e);
        }

        public override int GetHashCode()
        {
            if (isNumber())
            {
                return number.GetHashCode();
            }
            return args.Aggregate(op.GetHashCode(), (h, a) => h * 31 + a.GetHashCode());
        }

        /**
         * The expression as aima-python writes it: the binary operators in
         * parentheses, such as ((2 * x) - 1), a unary minus before its argument,
         * and the functions as log(x).
         */
        public override string ToString()
        {
            if (isNumber())
            {
                return number.ToString(CultureInfo.InvariantCulture);
            }
            if (char.IsLetter(op[0]) || op[0] == '_')
            {
                return args.Length == 0 ? op : op + "(" + string.Join(", ", args.Select(a => a.ToString())) + ")";
            }
            if (args.Length == 1)
            {
                return op + args[0];
            }
            return "(" + string.Join(" " + op + " ", args.Select(a => a.ToString())) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): exercise 9.21
     * (4th Edition: exercise 9.LOGP).<br>
     * <br>
     * Symbolic differentiation, as the example application at the end of
     * logic.py of aima-python: the rules of the derivatives of sums,
     * differences, products, quotients, powers and logarithms, and the
     * simplification of their results.
     *
     * @author Donato Meoli
     */
    public static class SymbolicDifferentiation
    {
        /**
         * @return the symbolic derivative dy/dx, which simp simplifies; for
         *         instance diff(x * x, x) is ((x * 1) + (x * 1)).
         */
        public static Expr diff(Expr y, Expr x)
        {
            if (y == x)
            {
                return 1;
            }
            if (y.isNumber() || y.getArgs().Count == 0)
            {
                return 0;
            }
            Expr u = y.getArgs()[0], v = y.getArgs()[y.getArgs().Count - 1];
            switch (y.getOp())
            {
                case "+":
                    return diff(u, x) + diff(v, x);
                case "-":
                    return y.getArgs().Count == 1 ? -diff(u, x) : diff(u, x) - diff(v, x);
                case "*":
                    return u * diff(v, x) + v * diff(u, x);
                case "/":
                    return (v * diff(u, x) - u * diff(v, x)) / (v * v);
                case "**":
                    if (v.isNumber())
                    {
                        return v * Expr.pow(u, v - 1) * diff(u, x);
                    }
                    return v * Expr.pow(u, v - 1) * diff(u, x) + Expr.pow(u, v) * Expr.log(u) * diff(v, x);
                case "log":
                    return diff(u, x) / u;
                default:
                    throw new ArgumentException("Unknown op: " + y.getOp() + " in diff(" + y + ", " + x + ")");
            }
        }

        /** @return the expression simplified by the rules of 0 and 1 and of equal arguments. */
        public static Expr simp(Expr x)
        {
            if (x.isNumber() || x.getArgs().Count == 0)
            {
                return x;
            }
            List<Expr> args = x.getArgs().Select(simp).ToList();
            Expr u = args[0], v = args[args.Count - 1];
            string op = x.getOp();
            switch (op)
            {
                case "+":
                    if (v == 0)
                    {
                        return u;
                    }
                    if (u == 0)
                    {
                        return v;
                    }
                    if (u == v)
                    {
                        return 2 * u;
                    }
                    if (u == -v || v == -u)
                    {
                        return 0;
                    }
                    break;
                case "-" when args.Count == 1:
                    if (u.isNumber())
                    {
                        return -u;
                    }
                    if (u.getOp() == "-" && u.getArgs().Count == 1)
                    {
                        // --y ==> y
                        return u.getArgs()[0];
                    }
                    break;
                case "-":
                    if (v == 0)
                    {
                        return u;
                    }
                    if (u == 0)
                    {
                        return -v;
                    }
                    if (u == v)
                    {
                        return 0;
                    }
                    if (u == -v || v == -u)
                    {
                        // u - (-u)
                        return 2 * u;
                    }
                    break;
                case "*":
                    if (u == 0 || v == 0)
                    {
                        return 0;
                    }
                    if (u == 1)
                    {
                        return v;
                    }
                    if (v == 1)
                    {
                        return u;
                    }
                    if (u == v)
                    {
                        return Expr.pow(u, 2);
                    }
                    break;
                case "/":
                    if (u == 0)
                    {
                        return 0;
                    }
                    if (v == 0)
                    {
                        return Expr.symbol("Undefined");
                    }
                    if (u == v)
                    {
                        return 1;
                    }
                    if (u == -v || v == -u)
                    {
                        return -1;
                    }
                    break;
                case "**":
                    if (u == 0)
                    {
                        return 0;
                    }
                    if (v == 0)
                    {
                        return 1;
                    }
                    if (u == 1)
                    {
                        return 1;
                    }
                    if (v == 1)
                    {
                        return u;
                    }
                    break;
                case "log":
                    if (u == 1)
                    {
                        return 0;
                    }
                    break;
                default:
                    throw new ArgumentException("Unknown op: " + op);
            }
            // if we fall through to here, we can not simplify further
            return new Expr(op, args.ToArray());
        }

        /** @return the derivative dy/dx simplified; for instance d(x * x - x, x) is ((2 * x) - 1). */
        public static Expr d(Expr y, Expr x)
        {
            return simp(diff(y, x));
        }
    }
}
