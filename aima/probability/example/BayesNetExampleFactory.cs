using aima.core.probability.bayes;
using aima.core.probability.bayes.impl;

namespace aima.core.probability.example
{
    /**
     * The Bayesian networks of the examples of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class BayesNetExampleFactory
    {
        /**
         * The network of Figure 13.1 of the 4th edition (14.1 of the 3rd):
         * Cavity is the parent of Toothache and Catch, with the probabilities
         * of the full joint distribution of Figure 12.3 (13.3).
         */
        public static BayesianNetwork constructToothacheCavityCatchNetwork()
        {
            FiniteNode cavity = new FullCPTNode(ExampleRV.CAVITY_RV, new double[] { 0.2, 0.8 });
            new FullCPTNode(ExampleRV.TOOTHACHE_RV, new double[]
            {
                // C=true, T=true
                0.6,
                // C=true, T=false
                0.4,
                // C=false, T=true
                0.1,
                // C=false, T=false
                0.9
            }, cavity);
            new FullCPTNode(ExampleRV.CATCH_RV, new double[]
            {
                // C=true, Catch=true
                0.9,
                // C=true, Catch=false
                0.1,
                // C=false, Catch=true
                0.2,
                // C=false, Catch=false
                0.8
            }, cavity);
            return new BayesNet(cavity);
        }

        /**
         * The burglary network of Figure 13.2 of the 4th edition (14.2 of the
         * 3rd).
         */
        public static BayesianNetwork constructBurglaryAlarmNetwork()
        {
            FiniteNode burglary = new FullCPTNode(ExampleRV.BURGLARY_RV, new double[] { 0.001, 0.999 });
            FiniteNode earthquake = new FullCPTNode(ExampleRV.EARTHQUAKE_RV, new double[] { 0.002, 0.998 });
            FiniteNode alarm = new FullCPTNode(ExampleRV.ALARM_RV, new double[]
            {
                // B=true, E=true, A=true
                0.95,
                // B=true, E=true, A=false
                0.05,
                // B=true, E=false, A=true
                0.94,
                // B=true, E=false, A=false
                0.06,
                // B=false, E=true, A=true
                0.29,
                // B=false, E=true, A=false
                0.71,
                // B=false, E=false, A=true
                0.001,
                // B=false, E=false, A=false
                0.999
            }, burglary, earthquake);
            new FullCPTNode(ExampleRV.JOHN_CALLS_RV, new double[]
            {
                // A=true, J=true
                0.90,
                // A=true, J=false
                0.10,
                // A=false, J=true
                0.05,
                // A=false, J=false
                0.95
            }, alarm);
            new FullCPTNode(ExampleRV.MARY_CALLS_RV, new double[]
            {
                // A=true, M=true
                0.70,
                // A=true, M=false
                0.30,
                // A=false, M=true
                0.01,
                // A=false, M=false
                0.99
            }, alarm);
            return new BayesNet(burglary, earthquake);
        }

        /**
         * The sprinkler network of Figure 13.15 of the 4th edition (14.12 of
         * the 3rd).
         */
        public static BayesianNetwork constructCloudySprinklerRainWetGrassNetwork()
        {
            FiniteNode cloudy = new FullCPTNode(ExampleRV.CLOUDY_RV, new double[] { 0.5, 0.5 });
            FiniteNode sprinkler = new FullCPTNode(ExampleRV.SPRINKLER_RV, new double[]
            {
                // Cloudy=true, Sprinkler=true
                0.1,
                // Cloudy=true, Sprinkler=false
                0.9,
                // Cloudy=false, Sprinkler=true
                0.5,
                // Cloudy=false, Sprinkler=false
                0.5
            }, cloudy);
            FiniteNode rain = new FullCPTNode(ExampleRV.RAIN_RV, new double[]
            {
                // Cloudy=true, Rain=true
                0.8,
                // Cloudy=true, Rain=false
                0.2,
                // Cloudy=false, Rain=true
                0.2,
                // Cloudy=false, Rain=false
                0.8
            }, cloudy);
            new FullCPTNode(ExampleRV.WET_GRASS_RV, new double[]
            {
                // Sprinkler=true, Rain=true, WetGrass=true
                0.99,
                // Sprinkler=true, Rain=true, WetGrass=false
                0.01,
                // Sprinkler=true, Rain=false, WetGrass=true
                0.9,
                // Sprinkler=true, Rain=false, WetGrass=false
                0.1,
                // Sprinkler=false, Rain=true, WetGrass=true
                0.9,
                // Sprinkler=false, Rain=true, WetGrass=false
                0.1,
                // Sprinkler=false, Rain=false, WetGrass=true
                0.0,
                // Sprinkler=false, Rain=false, WetGrass=false
                1.0
            }, sprinkler, rain);
            return new BayesNet(cloudy);
        }
    }
}
