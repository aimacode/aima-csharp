using System.Diagnostics;
using aima.core.search.framework;
using aima.core.util;

namespace aima.core.search.local
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 4.7 (3rd
     * Edition: Figure 4.8).<br>
     * <br>
     * 
     * <pre>
     * function GENETIC-ALGORITHM(population, fitness) returns an individual
     *   repeat
     *     weights &lt;- WEIGHTED-BY(population, fitness)
     *     population2 &lt;- empty list
     *     for i = 1 to SIZE(population) do
     *       parent1, parent2 &lt;- WEIGHTED-RANDOM-CHOICES(population, weights, 2)
     *       child &lt;- REPRODUCE(parent1, parent2)
     *       if (small random probability) then child &lt;- MUTATE(child)
     *       add child to population2
     *     population &lt;- population2
     *   until some individual is fit enough, or enough time has elapsed
     *   return the best individual in population, according to fitness
     * 
     * function REPRODUCE(parent1, parent2) returns an individual
     *   n &lt;- LENGTH(parent1)
     *   c &lt;- random number from 1 to n
     *   return APPEND(SUBSTRING(parent1, 1, c), SUBSTRING(parent2, c + 1, n))
     * </pre>
     * 
     * Figure 4.7 A genetic algorithm. Within the function, population is an
     * ordered list of individuals, weights is a list of corresponding fitness
     * values for each individual, and fitness is a function to compute these
     * values.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Mike Stampone
     * @author Ruediger Lunde
     * 
     * @param <A>
     *            the type of the alphabet used in the representation of the
     *            individuals in the population (this is to provide flexibility in
     *            terms of how a problem can be encoded).
     */
    public class GeneticAlgorithm<A>
    {
        protected const String POPULATION_SIZE = "populationSize";
        protected const String ITERATIONS = "iterations";
        protected const String TIME_IN_MILLISECONDS = "timeInMSec";

        protected Metrics metrics = new Metrics();
        protected int individualLength;
        protected List<A> finiteAlphabet;
        protected double mutationProbability;
        protected Random random;

        public GeneticAlgorithm(int individualLength, IEnumerable<A> finiteAlphabet, double mutationProbability)
            : this(individualLength, finiteAlphabet, mutationProbability, new Random())
        {

        }

        public GeneticAlgorithm(int individualLength, IEnumerable<A> finiteAlphabet, double mutationProbability,
            Random random)
        {
            if (mutationProbability < 0.0 || mutationProbability > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(mutationProbability));
            }
            this.individualLength = individualLength;
            this.finiteAlphabet = new List<A>(finiteAlphabet);
            this.mutationProbability = mutationProbability;
            this.random = random;
        }

        /**
         * Starts the genetic algorithm and stops after a specified number of
         * iterations.
         */
        public Individual<A> geneticAlgorithm(ICollection<Individual<A>> initPopulation, FitnessFunction<A> fitnessFn,
            int maxIterations)
        {
            return geneticAlgorithm(initPopulation, fitnessFn, individual => getIterations() >= maxIterations, 0L);
        }

        /**
         * Template method controlling search. It returns the best individual in
         * the specified population, according to the specified FITNESS-FN and goal
         * test.
         * 
         * @param initPopulation
         *            a set of individuals
         * @param fitnessFn
         *            a function that measures the fitness of an individual
         * @param goalTest
         *            test determines whether a given individual is fit enough to
         *            return. Can be used in subclasses to implement additional
         *            termination criteria, e.g. maximum number of iterations.
         * @param maxTimeMilliseconds
         *            the maximum time in milliseconds that the algorithm is to run
         *            for (approximate). Only used if > 0L.
         * @return the best individual in the specified population, according to
         *         the specified FITNESS-FN and goal test.
         */
        // function GENETIC-ALGORITHM(population, fitness) returns an individual
        public Individual<A> geneticAlgorithm(ICollection<Individual<A>> initPopulation, FitnessFunction<A> fitnessFn,
            Predicate<Individual<A>> goalTest, long maxTimeMilliseconds)
        {
            Individual<A> bestIndividual = null;
            // Create a local copy of the population to work with
            List<Individual<A>> population = new List<Individual<A>>(initPopulation);
            // Validate the population and setup the instrumentation
            validatePopulation(population);
            updateMetrics(population, 0, 0L);
            Stopwatch watch = Stopwatch.StartNew();
            // repeat
            int itCount = 0;
            do
            {
                population = nextGeneration(population, fitnessFn);
                bestIndividual = retrieveBestIndividual(population, fitnessFn);
                updateMetrics(population, ++itCount, watch.ElapsedMilliseconds);
                // until some individual is fit enough, or enough time has elapsed
                if (maxTimeMilliseconds > 0L && watch.ElapsedMilliseconds > maxTimeMilliseconds)
                {
                    break;
                }
            } while (!goalTest(bestIndividual));
            // return the best individual in population, according to fitness
            return bestIndividual;
        }

        public Individual<A> retrieveBestIndividual(ICollection<Individual<A>> population, FitnessFunction<A> fitnessFn)
        {
            Individual<A> bestIndividual = null;
            double bestSoFarFValue = double.NegativeInfinity;
            foreach (Individual<A> individual in population)
            {
                double fValue = fitnessFn.apply(individual);
                if (fValue > bestSoFarFValue)
                {
                    bestIndividual = individual;
                    bestSoFarFValue = fValue;
                }
            }
            return bestIndividual;
        }

        /** Sets the population size and number of iterations to zero. */
        public void clearInstrumentation()
        {
            updateMetrics(new List<Individual<A>>(), 0, 0L);
        }

        /** Returns all the metrics of the genetic algorithm. */
        public Metrics getMetrics()
        {
            return metrics;
        }

        /** Returns the population size. */
        public int getPopulationSize()
        {
            return metrics.getInt(POPULATION_SIZE);
        }

        /** Returns the number of iterations of the genetic algorithm. */
        public int getIterations()
        {
            return metrics.getInt(ITERATIONS);
        }

        /** Returns the time in milliseconds that the genetic algorithm took. */
        public long getTimeInMilliseconds()
        {
            return metrics.getLong(TIME_IN_MILLISECONDS);
        }

        /** Updates statistic data collected during search. */
        protected void updateMetrics(ICollection<Individual<A>> population, int itCount, long time)
        {
            metrics.set(POPULATION_SIZE, population.Count);
            metrics.set(ITERATIONS, itCount);
            metrics.set(TIME_IN_MILLISECONDS, time);
        }

        // PROTECTED METHODS
        //
        // Note: Override these protected methods to create your own desired
        // behavior.

        /** Primitive operation which is responsible for creating the next generation. */
        protected virtual List<Individual<A>> nextGeneration(List<Individual<A>> population, FitnessFunction<A> fitnessFn)
        {
            // weights <- WEIGHTED-BY(population, fitness)
            double[] weights = Util.normalize(population.Select(individual => fitnessFn.apply(individual)).ToArray());
            // population2 <- empty list
            List<Individual<A>> newPopulation = new List<Individual<A>>(population.Count);
            // for i = 1 to SIZE(population) do
            for (int i = 0; i < population.Count; i++)
            {
                // parent1, parent2 <- WEIGHTED-RANDOM-CHOICES(population, weights, 2)
                Individual<A> x = randomSelection(population, weights);
                Individual<A> y = randomSelection(population, weights);
                // child <- REPRODUCE(parent1, parent2)
                Individual<A> child = reproduce(x, y);
                // if (small random probability) then child <- MUTATE(child)
                if (random.NextDouble() <= mutationProbability)
                {
                    child = mutate(child);
                }
                // add child to population2
                newPopulation.Add(child);
            }
            return newPopulation;
        }

        // WEIGHTED-RANDOM-CHOICES(population, weights, 1), with normalized weights
        protected virtual Individual<A> randomSelection(List<Individual<A>> population, double[] weights)
        {
            // Default result is last individual
            // (just to avoid problems with rounding errors)
            Individual<A> selected = population[population.Count - 1];
            double prob = random.NextDouble();
            double totalSoFar = 0.0;
            for (int i = 0; i < weights.Length; i++)
            {
                totalSoFar += weights[i];
                if (prob <= totalSoFar)
                {
                    selected = population[i];
                    break;
                }
            }
            selected.incDescendants();
            return selected;
        }

        // function REPRODUCE(parent1, parent2) returns an individual
        protected virtual Individual<A> reproduce(Individual<A> x, Individual<A> y)
        {
            // n <- LENGTH(parent1)
            // c <- random number from 1 to n
            int c = randomOffset(individualLength);
            // return APPEND(SUBSTRING(parent1, 1, c), SUBSTRING(parent2, c + 1, n))
            List<A> childRepresentation = new List<A>();
            childRepresentation.AddRange(x.getRepresentation().GetRange(0, c));
            childRepresentation.AddRange(y.getRepresentation().GetRange(c, individualLength - c));
            return new Individual<A>(childRepresentation);
        }

        protected virtual Individual<A> mutate(Individual<A> child)
        {
            int mutateOffset = randomOffset(individualLength);
            int alphaOffset = randomOffset(finiteAlphabet.Count);
            List<A> mutatedRepresentation = new List<A>(child.getRepresentation());
            mutatedRepresentation[mutateOffset] = finiteAlphabet[alphaOffset];
            return new Individual<A>(mutatedRepresentation);
        }

        protected int randomOffset(int length)
        {
            return random.Next(length);
        }

        protected void validatePopulation(ICollection<Individual<A>> population)
        {
            // Require at least 1 individual in population in order
            // for algorithm to work
            if (population.Count < 1)
            {
                throw new ArgumentException("Must start with at least a population of size 1");
            }
            // String lengths are assumed to be of fixed size,
            // therefore ensure initial populations lengths correspond to this
            foreach (Individual<A> individual in population)
            {
                if (individual.length() != individualLength)
                {
                    throw new ArgumentException("Individual [" + individual
                        + "] in population is not the required length of " + individualLength);
                }
            }
        }
    }
}
