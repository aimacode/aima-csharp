using System.Collections.Generic;
using aima.core.probability.bayes;
using aima.core.probability.bayes.impl;

namespace aima.core.probability.example
{
    /**
     * The dynamic Bayesian networks of the examples of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class DynamicBayesNetExampleFactory
    {
        /**
         * The umbrella world of Figure 14.2 of the 4th edition (15.2 of the
         * 3rd) as a dynamic Bayesian network over the slices Rain_t-1,
         * Rain_t and Umbrella_t.
         */
        public static DynamicBayesianNetwork getUmbrellaWorldNetwork()
        {
            FiniteNode prior_rain_tm1 = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            BayesNet priorNetwork = new BayesNet(prior_rain_tm1);

            // Prior belief state
            FiniteNode rain_tm1 = new FullCPTNode(ExampleRV.RAIN_tm1_RV, new double[] { 0.5, 0.5 });
            // Transition Model
            FiniteNode rain_t = new FullCPTNode(ExampleRV.RAIN_t_RV, new double[]
            {
                // R_t-1 = true, R_t = true
                0.7,
                // R_t-1 = true, R_t = false
                0.3,
                // R_t-1 = false, R_t = true
                0.3,
                // R_t-1 = false, R_t = false
                0.7
            }, rain_tm1);
            // Sensor Model
            new FullCPTNode(ExampleRV.UMBRELLA_t_RV, new double[]
            {
                // R_t = true, U_t = true
                0.9,
                // R_t = true, U_t = false
                0.1,
                // R_t = false, U_t = true
                0.2,
                // R_t = false, U_t = false
                0.8
            }, rain_t);

            Dictionary<RandomVariable, RandomVariable> X_0_to_X_1 = new Dictionary<RandomVariable, RandomVariable>();
            X_0_to_X_1[ExampleRV.RAIN_tm1_RV] = ExampleRV.RAIN_t_RV;
            List<RandomVariable> E_1 = new List<RandomVariable> { ExampleRV.UMBRELLA_t_RV };

            return new DynamicBayesNet(priorNetwork, X_0_to_X_1, E_1, rain_tm1);
        }
    }
}
