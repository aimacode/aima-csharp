using System;
using System.Collections.Generic;
using aima.core.probability.bayes;
using aima.core.probability.domain;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.core.probability
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 16.5
     * (3rd Edition: page 626).<br>
     * <br>
     * Decision networks combine Bayesian networks with additional node types
     * for actions and utilities. In its most general form, a decision network
     * represents information about the agent's current state, its possible
     * actions, the state that will result from the agent's action, and the
     * utility of that state.<br>
     * <br>
     * Here the network has a single decision node, a root of the Bayesian
     * network whose values are the actions (its distribution is never used,
     * since the decision is always set as evidence), and a utility node whose
     * value depends on the action and on the utility parents. The expected
     * utility of an action given the evidence e is then<br>
     * <br>
     * EU(a | e) = &sum;<sub>x</sub> P(x | e, a) U(a, x),<br>
     * <br>
     * where x ranges over the values of the utility parents.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public abstract class DecisionNetwork
    {
        // the underlying Bayesian network
        private readonly BayesianNetwork network;
        // the single decision node
        private readonly RandomVariable decision;
        // the parents of the utility node
        private readonly RandomVariable[] utilityParents;
        // to calculate the conditional probabilities
        private readonly BayesInference inferenceProcedure;

        /**
         * @param network
         *            the Bayesian network of the chance nodes and of the
         *            decision node.
         * @param decision
         *            the decision node, a root of the network whose values are
         *            the actions.
         * @param utilityParents
         *            the variables the utility depends on, besides the action.
         * @param inferenceProcedure
         *            the exact inference algorithm for the posteriors.
         */
        protected DecisionNetwork(BayesianNetwork network, RandomVariable decision, RandomVariable[] utilityParents,
            BayesInference inferenceProcedure)
        {
            if (null == network.getNode(decision) || !network.getNode(decision).isRoot())
            {
                throw new ArgumentException("The decision node must be a root of the network.");
            }
            this.network = network;
            this.decision = decision;
            this.utilityParents = utilityParents;
            this.inferenceProcedure = inferenceProcedure;
        }

        /**
         * @param action
         *            a value of the decision node.
         * @param outcome
         *            the values of the utility parents.
         * @return the utility of the outcome of the action.
         */
        public abstract double getUtility(object action, Dictionary<RandomVariable, object> outcome);

        /**
         * @return EU(a | e), the expected utility of the action given the
         *         evidence.
         */
        public double getExpectedUtility(object action, List<AssignmentProposition> evidence)
        {
            List<AssignmentProposition> e = new List<AssignmentProposition>(evidence);
            e.Add(new AssignmentProposition(decision, action));
            ProbabilityTable distribution = (ProbabilityTable)inferenceProcedure.ask(utilityParents, e.ToArray(), network);
            double utility = 0;
            distribution.iterateOverTable((outcome, probability) =>
            {
                if (probability > 0)
                {
                    utility += probability * getUtility(action, outcome);
                }
            });
            return utility;
        }

        /**
         * @return the action that maximizes the expected utility given the
         *         evidence (the first one in the order of the domain of the
         *         decision node, if more than one does).
         */
        public object getBestAction(List<AssignmentProposition> evidence)
        {
            object best = null;
            double bestUtility = double.NegativeInfinity;
            foreach (object action in getActions())
            {
                double eu = getExpectedUtility(action, evidence);
                if (eu > bestUtility)
                {
                    best = action;
                    bestUtility = eu;
                }
            }
            return best;
        }

        /**
         * @return MEU(e), the expected utility of the best action given the
         *         evidence.
         */
        public double getMaximumExpectedUtility(List<AssignmentProposition> evidence)
        {
            return getExpectedUtility(getBestAction(evidence), evidence);
        }

        /**
         * The value of perfect information of a chance variable E<sub>j</sub>
         * (Section 16.6 of the 4th
         * edition, Equation 16.10 of the 3rd):<br>
         * <br>
         * VPI<sub>e</sub>(E<sub>j</sub>) = (&sum;<sub>k</sub> P(E<sub>j</sub>
         * = e<sub>jk</sub> | e) MEU(&alpha;<sub>e<sub>jk</sub></sub> | e,
         * E<sub>j</sub> = e<sub>jk</sub>)) - MEU(&alpha; | e).<br>
         * <br>
         * E<sub>j</sub> must not be a descendant of the decision node, i.e. it
         * is observed before the action; the information on a variable of
         * the evidence is worth 0.
         */
        public double getVPI(RandomVariable Ej, List<AssignmentProposition> evidence)
        {
            foreach (AssignmentProposition ap in evidence)
            {
                if (ap.getTermVariable().Equals(Ej))
                {
                    // the value is known already
                    return 0;
                }
            }
            CategoricalDistribution distribution = inferenceProcedure.ask(new RandomVariable[] { Ej }, evidence.ToArray(), network);
            double vpi = 0;
            foreach (object value in ((FiniteDomain)Ej.getDomain()).getPossibleValues())
            {
                double p = distribution.getValue(value);
                if (p > 0)
                {
                    List<AssignmentProposition> extended = new List<AssignmentProposition>(evidence);
                    extended.Add(new AssignmentProposition(Ej, value));
                    vpi += p * getMaximumExpectedUtility(extended);
                }
            }
            return vpi - getMaximumExpectedUtility(evidence);
        }

        /**
         * @return the actions, i.e. the values of the decision node.
         */
        public IList<object> getActions()
        {
            return ((FiniteDomain)decision.getDomain()).getPossibleValues();
        }

        /**
         * @return the underlying Bayesian network.
         */
        public BayesianNetwork getNetwork()
        {
            return network;
        }

        /**
         * @return the decision node.
         */
        public RandomVariable getDecision()
        {
            return decision;
        }
    }
}
