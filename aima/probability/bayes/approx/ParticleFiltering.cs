using System;
using System.Collections.Generic;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;
using aima.core.util;

namespace aima.core.probability.bayes.approx
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 14.17
     * (3rd Edition: Figure 15.17, page 598).<br>
     * <br>
     *
     * <pre>
     * function PARTICLE-FILTERING(<b>e</b>, N, dbn) returns a set of samples for the next time step
     *   inputs: <b>e</b>, the new incoming evidence
     *           N, the number of samples to be maintained
     *           dbn, a DBN defined by <b>P</b>(<b>X</b><sub>0</sub>), <b>P</b>(<b>X</b><sub>1</sub> | <b>X</b><sub>0</sub>), and <b>P</b>(<b>E</b><sub>1</sub> | <b>X</b><sub>1</sub>)
     *   persistent: S, a vector of samples of size N, initially generated from <b>P</b>(<b>X</b><sub>0</sub>)
     *   local variables: W, a vector of weights of size N
     *
     *   for i = 1 to N do
     *       S[i] &lt;- sample from <b>P</b>(<b>X</b><sub>1</sub> | <b>X</b><sub>0</sub> = S[i])   /* step 1 *&#47;
     *       W[i] &lt;- <b>P</b>(<b>e</b> | <b>X</b><sub>1</sub> = S[i])                   /* step 2 *&#47;
     *   S &lt;- WEIGHTED-SAMPLE-WITH-REPLACEMENT(N, S, W)         /* step 3 *&#47;
     *   return S
     * </pre>
     *
     * Figure 14.17 The particle filtering algorithm implemented as a recursive
     * update operation with state (the set of samples). Each of the sampling
     * operations involves sampling the relevant slice variables in topological
     * order, much as in PRIOR-SAMPLE. The WEIGHTED-SAMPLE-WITH-REPLACEMENT
     * operation can be implemented to run in O(N) expected time. The step
     * numbers refer to the description in the text.<br>
     * <br>
     * <b>Note:</b> the weight of step 2 is the product of P(e<sub>j</sub> |
     * parents(E<sub>j</sub>)) over the evidence variables, whose parents are
     * in slice 1.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class ParticleFiltering
    {
        private int N = 0;
        private DynamicBayesianNetwork dbn = null;
        private AssignmentProposition[][] S = new AssignmentProposition[0][];
        private readonly Randomizer randomizer;
        private readonly PriorSample priorSampler;
        private AssignmentProposition[][] S_tp1 = new AssignmentProposition[0][];
        private RandomVariable sampleIndexes = null;

        /**
         * @param N
         *            the number of samples to be maintained
         * @param dbn
         *            a DBN with prior <b>P</b>(<b>X</b><sub>0</sub>),
         *            transition model <b>P</b>(<b>X</b><sub>1</sub> |
         *            <b>X</b><sub>0</sub>) and sensor model
         *            <b>P</b>(<b>E</b><sub>1</sub> | <b>X</b><sub>1</sub>)
         */
        public ParticleFiltering(int N, DynamicBayesianNetwork dbn) : this(N, dbn, new CSharpRandomizer(new Random()))
        {

        }

        /**
         * @param N
         *            the number of samples to be maintained
         * @param dbn
         *            a DBN with prior <b>P</b>(<b>X</b><sub>0</sub>),
         *            transition model <b>P</b>(<b>X</b><sub>1</sub> |
         *            <b>X</b><sub>0</sub>) and sensor model
         *            <b>P</b>(<b>E</b><sub>1</sub> | <b>X</b><sub>1</sub>)
         * @param randomizer
         *            the source of the random numbers of the sampling.
         */
        public ParticleFiltering(int N, DynamicBayesianNetwork dbn, Randomizer randomizer)
        {
            this.randomizer = randomizer;
            this.priorSampler = new PriorSample(this.randomizer);
            initPersistent(N, dbn);
        }

        // function PARTICLE-FILTERING(e, N, dbn) returns a set of samples for
        // the next time step
        /**
         * The particle filtering algorithm, as a recursive update operation
         * with state (the set of samples).
         *
         * @param e
         *            <b>e</b>, the new incoming evidence
         * @return a vector of N samples, each a vector of assignments to the
         *         state variables X<sub>1</sub>, which represents the samples
         *         for the current time step.
         */
        public AssignmentProposition[][] particleFiltering(AssignmentProposition[] e)
        {
            // local variables: W, a vector of weights of size N
            double[] W = new double[N];
            // for i = 1 to N do
            for (int i = 0; i < N; i++)
            {
                // step 1: S[i] <- sample from P(X_1 | X_0 = S[i])
                Dictionary<RandomVariable, object> x = sampleFromTransitionModel(i);
                // step 2: W[i] <- P(e | X_1 = S[i])
                W[i] = sensorProbability(e, x);
            }
            // step 3: S <- WEIGHTED-SAMPLE-WITH-REPLACEMENT(N, S, W)
            S = weightedSampleWithReplacement(N, S, W);
            // return S
            return S;
        }

        /**
         * Reset the persistent variables, S initially generated from
         * <b>P</b>(<b>X</b><sub>0</sub>).
         *
         * @param N
         *            the number of samples to be maintained
         * @param dbn
         *            a DBN with prior <b>P</b>(<b>X</b><sub>0</sub>),
         *            transition model <b>P</b>(<b>X</b><sub>1</sub> |
         *            <b>X</b><sub>0</sub>) and sensor model
         *            <b>P</b>(<b>E</b><sub>1</sub> | <b>X</b><sub>1</sub>)
         */
        public void initPersistent(int N, DynamicBayesianNetwork dbn)
        {
            this.N = N;
            this.dbn = dbn;
            int nX = dbn.getX_0().Count;
            // persistent: S, a vector of samples of size N, initially
            // generated from P(X_0)
            S = new AssignmentProposition[N][];
            S_tp1 = new AssignmentProposition[N][];
            int[] indexes = new int[N];
            for (int i = 0; i < N; i++)
            {
                indexes[i] = i;
                S[i] = new AssignmentProposition[nX];
                S_tp1[i] = new AssignmentProposition[nX];
                Dictionary<RandomVariable, object> sample = priorSampler.priorSample(dbn.getPriorNetwork());
                int idx = 0;
                foreach (RandomVariable x0 in dbn.getPriorNetwork().getVariablesInTopologicalOrder())
                {
                    RandomVariable x1 = dbn.getX_0_to_X_1().GetValueOrDefault(x0);
                    S[i][idx] = new AssignmentProposition(x1, sample.GetValueOrDefault(x0));
                    S_tp1[i][idx] = new AssignmentProposition(x1, sample.GetValueOrDefault(x0));
                    idx++;
                }
            }
            sampleIndexes = new RandVar("SAMPLE_INDEXES", new FiniteIntegerDomain(indexes));
        }

        // x <- an event initialized with S[i] (as slice 0), extended with a
        // sample of the state variables of slice 1 in topological order, which
        // becomes the new S[i]
        private Dictionary<RandomVariable, object> sampleFromTransitionModel(int i)
        {
            Dictionary<RandomVariable, object> x = new Dictionary<RandomVariable, object>();
            foreach (AssignmentProposition x1 in S[i])
            {
                x[dbn.getX_1_to_X_0().GetValueOrDefault(x1.getTermVariable())] = x1.getValue();
            }
            foreach (RandomVariable X1_i in dbn.getX_1_VariablesInTopologicalOrder())
            {
                // x1[i] <- a random sample from P(X1_i | parents(X1_i))
                x[X1_i] = ProbUtil.randomSample(dbn.getNode(X1_i), x, randomizer);
            }
            foreach (AssignmentProposition x1 in S_tp1[i])
            {
                x1.setValue(x.GetValueOrDefault(x1.getTermVariable()));
            }
            return x;
        }

        // P(e | X_1 = S[i]), the product of the sensor probabilities of the
        // evidence variables given their parents
        private double sensorProbability(AssignmentProposition[] e, Dictionary<RandomVariable, object> x)
        {
            foreach (AssignmentProposition ap in e)
            {
                x[ap.getTermVariable()] = ap.getValue();
            }
            double w = 1.0;
            foreach (AssignmentProposition ap in e)
            {
                Node n = dbn.getNode(ap.getTermVariable());
                w *= n.getCPD().getValue(ProbUtil.getEventValuesForXiGivenParents(n, x));
            }
            return w;
        }

        /**
         * The population is re-sampled to generate a new population of N
         * samples. Each new sample is selected from the current population;
         * the probability that a particular sample is selected is proportional
         * to its weight. The new samples are unweighted.
         *
         * @param N
         *            the number of samples
         * @param S
         *            the samples for the current time step
         * @param W
         *            a vector of weights of size N
         * @return a new vector of N samples drawn from S according to W
         */
        private AssignmentProposition[][] weightedSampleWithReplacement(int N, AssignmentProposition[][] S, double[] W)
        {
            AssignmentProposition[][] newS = new AssignmentProposition[N][];
            double[] normalizedW = Util.normalize(W);
            for (int i = 0; i < N; i++)
            {
                int sample = (int)ProbUtil.sample(randomizer.nextDouble(), sampleIndexes, normalizedW);
                newS[i] = new AssignmentProposition[S_tp1[sample].Length];
                for (int idx = 0; idx < S_tp1[sample].Length; idx++)
                {
                    AssignmentProposition ap = S_tp1[sample][idx];
                    newS[i][idx] = new AssignmentProposition(ap.getTermVariable(), ap.getValue());
                }
            }
            return newS;
        }
    }
}
