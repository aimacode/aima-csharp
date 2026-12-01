using System;
using System.Collections.Generic;

namespace aima.core.probability.mdp.search
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 17.16
     * (3rd Edition: Figure 17.9, page 663).<br>
     * <br>
     *
     * <pre>
     * function POMDP-VALUE-ITERATION(pomdp, &epsilon;) returns a utility function
     *   inputs: pomdp, a POMDP with states S, actions A(s), transition model P(s' | s, a),
     *             sensor model P(e | s), rewards R(s), discount &gamma;
     *           &epsilon;, the maximum error allowed in the utility of any state
     *   local variables: U, U', sets of plans p with associated utility vectors &alpha;<sub>p</sub>
     *
     *   U' &lt;- a set containing just the empty plan [ ], with &alpha;<sub>[ ]</sub>(s) = R(s)
     *   repeat
     *       U &lt;- U'
     *       U' &lt;- the set of all plans consisting of an action and, for each possible next percept,
     *             a plan in U with utility vectors computed according to Equation (17.18)
     *       U' &lt;- REMOVE-DOMINATED-PLANS(U')
     *   until MAX-DIFFERENCE(U, U') &le; &epsilon;(1 - &gamma;)/&gamma;
     *   return U
     * </pre>
     *
     * Figure 17.16 A high-level sketch of the value iteration algorithm for
     * POMDPs. The REMOVE-DOMINATED-PLANS step and MAX-DIFFERENCE test are
     * typically implemented as linear programs.<br>
     * <br>
     * <b>Note:</b> as in aima-julia, which works for any number of states,
     * the utility function is a dictionary from each action to the utility
     * vectors &alpha;<sub>p</sub> of the undominated conditional plans that
     * start with it, and the utility of a belief state b is the maximum of
     * &alpha;<sub>p</sub> &middot; b (see utility()). A plan made of the
     * action a and of the plan p<sub>o</sub> for each percept o has the
     * utility vector
     *
     * <pre>
     * &alpha;<sub>p</sub>(s) = R<sub>a</sub>(s) + &gamma; &Sigma;<sub>s'</sub> P(s' | s, a) &Sigma;<sub>o</sub> P(o | s') &alpha;<sub>p<sub>o</sub></sub>(s'),
     * </pre>
     *
     * and REMOVE-DOMINATED-PLANS and MAX-DIFFERENCE are computed on the belief
     * states whose probabilities are multiples of 1/resolution, which
     * approximates the linear programs of the exact method. The rewards
     * depend on the action, so the iteration starts from the empty plan with
     * utility 0, and it returns the last set of plans it computed.
     *
     * @param <S>
     *            the state type.
     * @param <A>
     *            the action type.
     *
     * @author Donato Meoli
     */
    public class POMDPValueIteration<S, A>
    {
        private readonly int resolution;

        public POMDPValueIteration() : this(100)
        {

        }

        /**
         * @param resolution
         *            the belief states of REMOVE-DOMINATED-PLANS and
         *            MAX-DIFFERENCE have probabilities multiple of
         *            1/resolution.
         */
        public POMDPValueIteration(int resolution)
        {
            this.resolution = resolution;
        }

        // function POMDP-VALUE-ITERATION(pomdp, epsilon) returns a utility
        // function
        /**
         * The POMDP-VALUE-ITERATION algorithm.
         *
         * @param pomdp
         *            a POMDP with states S, actions A(s), transition model
         *            P(s' | s, a), sensor model P(e | s), rewards R and
         *            discount &gamma;
         * @param epsilon
         *            the maximum error allowed in the utility of any state
         * @return for each action, the utility vectors of the undominated
         *         plans that start with it.
         */
        public Dictionary<A, List<double[]>> pomdpValueIteration(POMDP<S, A> pomdp, double epsilon)
        {
            int n = pomdp.states().Count;
            double gamma = pomdp.getDiscount();
            List<double[]> beliefs = beliefGrid(n, resolution);
            // U' <- a set containing just the empty plan [ ]
            List<double[]> UPrimeAlphas = new List<double[]> { new double[n] };
            // repeat
            while (true)
            {
                // U <- U'
                List<double[]> U = UPrimeAlphas;
                // U' <- the set of all plans consisting of an action and, for
                // each possible next percept, a plan in U
                List<KeyValuePair<A, double[]>> newPlans = new List<KeyValuePair<A, double[]>>();
                for (int i = 0; i < pomdp.actions().Count; i++)
                {
                    double[,] T = pomdp.getTransitionModel(i);
                    double[,] E = pomdp.getSensorModel(i);
                    double[] R = pomdp.getReward(i);
                    int nPercepts = E.GetLength(1);
                    // one plan of U for each percept, as the digits of a
                    // number in base |U|
                    int[] choice = new int[nPercepts];
                    do
                    {
                        double[] future = new double[n];
                        for (int s1 = 0; s1 < n; s1++)
                        {
                            for (int o = 0; o < nPercepts; o++)
                            {
                                future[s1] += E[s1, o] * U[choice[o]][s1];
                            }
                        }
                        double[] alpha = new double[n];
                        for (int s = 0; s < n; s++)
                        {
                            double sum = 0;
                            for (int s1 = 0; s1 < n; s1++)
                            {
                                sum += T[s, s1] * future[s1];
                            }
                            alpha[s] = R[s] + gamma * sum;
                        }
                        newPlans.Add(new KeyValuePair<A, double[]>(pomdp.actions()[i], alpha));
                    } while (next(choice, U.Count));
                }
                // U' <- REMOVE-DOMINATED-PLANS(U')
                Dictionary<A, List<double[]>> UPrime = removeDominatedPlans(newPlans, beliefs);
                UPrimeAlphas = new List<double[]>();
                foreach (List<double[]> alphas in UPrime.Values)
                {
                    UPrimeAlphas.AddRange(alphas);
                }
                // until MAX-DIFFERENCE(U, U') <= epsilon(1 - gamma)/gamma
                if (maxDifference(U, UPrimeAlphas, beliefs) <= epsilon * (1 - gamma) / gamma)
                {
                    return UPrime;
                }
            }
        }

        /**
         * @return the utility of the belief state for the plans of U, i.e. the
         *         maximum of &alpha;<sub>p</sub> &middot; b.
         */
        public static double utility(Dictionary<A, List<double[]>> U, double[] belief)
        {
            List<double[]> alphas = new List<double[]>();
            foreach (List<double[]> plans in U.Values)
            {
                alphas.AddRange(plans);
            }
            return utility(alphas, belief);
        }

        /**
         * @return the belief states over n states whose probabilities are
         *         multiples of 1/resolution.
         */
        public static List<double[]> beliefGrid(int n, int resolution)
        {
            List<double[]> grid = new List<double[]>();
            compositions(n, resolution, new int[n], 0, grid, resolution);
            return grid;
        }

        /**
         * REMOVE-DOMINATED-PLANS: the plans that are the best plan of at least
         * one belief state of the grid, grouped by their first action.
         */
        public static Dictionary<A, List<double[]>> removeDominatedPlans(List<KeyValuePair<A, double[]>> plans, List<double[]> beliefs)
        {
            bool[] keep = new bool[plans.Count];
            foreach (double[] b in beliefs)
            {
                int best = 0;
                double bestValue = double.NegativeInfinity;
                for (int i = 0; i < plans.Count; i++)
                {
                    double v = dot(plans[i].Value, b);
                    if (v > bestValue)
                    {
                        best = i;
                        bestValue = v;
                    }
                }
                keep[best] = true;
            }
            Dictionary<A, List<double[]>> result = new Dictionary<A, List<double[]>>();
            for (int i = 0; i < plans.Count; i++)
            {
                if (keep[i])
                {
                    List<double[]> alphas;
                    if (!result.TryGetValue(plans[i].Key, out alphas))
                    {
                        alphas = new List<double[]>();
                        result[plans[i].Key] = alphas;
                    }
                    alphas.Add(plans[i].Value);
                }
            }
            return result;
        }

        /**
         * MAX-DIFFERENCE: the maximum difference between the utilities that
         * the two sets of plans give to the belief states of the grid.
         */
        public static double maxDifference(List<double[]> U, List<double[]> UPrime, List<double[]> beliefs)
        {
            double max = 0;
            foreach (double[] b in beliefs)
            {
                max = Math.Max(max, Math.Abs(utility(U, b) - utility(UPrime, b)));
            }
            return max;
        }

        private static double utility(List<double[]> alphas, double[] belief)
        {
            double max = double.NegativeInfinity;
            foreach (double[] alpha in alphas)
            {
                max = Math.Max(max, dot(alpha, belief));
            }
            return max;
        }

        private static double dot(double[] alpha, double[] belief)
        {
            double sum = 0;
            for (int s = 0; s < alpha.Length; s++)
            {
                sum += alpha[s] * belief[s];
            }
            return sum;
        }

        // the next combination of the digits in base 'radix', false after the
        // last one
        private static bool next(int[] digits, int radix)
        {
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                digits[i]++;
                if (digits[i] < radix)
                {
                    return true;
                }
                digits[i] = 0;
            }
            return false;
        }

        // the ways of splitting 'total' units among the states from 'idx' on
        private static void compositions(int n, int total, int[] counts, int idx, List<double[]> grid, int resolution)
        {
            if (idx == n - 1)
            {
                counts[idx] = total;
                double[] b = new double[n];
                for (int s = 0; s < n; s++)
                {
                    b[s] = (double)counts[s] / resolution;
                }
                grid.Add(b);
                return;
            }
            for (int k = 0; k <= total; k++)
            {
                counts[idx] = k;
                compositions(n, total - k, counts, idx + 1, grid, resolution);
            }
        }
    }
}
