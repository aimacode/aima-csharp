using System.Collections.Generic;
using aima.core.agent;
using aima.core.agent.impl;
using aima.core.probability.proposition;

namespace aima.core.probability
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 16.9
     * (3rd Edition: Figure 16.9, page 632).<br>
     * <br>
     *
     * <pre>
     * function INFORMATION-GATHERING-AGENT(percept) returns an action
     *   persistent: D, a decision network
     *
     *   integrate percept into D
     *   j &lt;- the value that maximizes VPI(E<sub>j</sub>) / C(E<sub>j</sub>)
     *   if VPI(E<sub>j</sub>) &gt; C(E<sub>j</sub>)
     *       then return Request(E<sub>j</sub>)
     *   else return the best action from D
     * </pre>
     *
     * Figure 16.9 Design of a simple, myopic information-gathering agent. The
     * agent works by repeatedly selecting the observation with the highest
     * information value, until the cost of the next observation is greater
     * than its expected benefit.<br>
     * <br>
     * <b>Note:</b> the percepts are integrated into D as evidence; the
     * candidate observations E<sub>j</sub> are the observable variables that
     * have no value yet, the result of Request(E<sub>j</sub>) is that the next
     * percept provides the value of E<sub>j</sub>, and the values of the
     * decision node of D are the actions of the agent.
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     */
    public abstract class InformationGatheringAgent : AbstractAgent
    {
        // persistent: D, a decision network
        protected DecisionNetwork decisionNetwork;
        // the evidence integrated into D so far
        protected List<AssignmentProposition> observedEvidence;
        // the variables whose value can be requested
        private readonly List<RandomVariable> observableVariables;

        protected InformationGatheringAgent(DecisionNetwork decisionNetwork, IEnumerable<RandomVariable> observableVariables,
            List<AssignmentProposition> initialEvidence)
        {
            this.decisionNetwork = decisionNetwork;
            this.observableVariables = new List<RandomVariable>(observableVariables);
            this.observedEvidence = new List<AssignmentProposition>(initialEvidence);
        }

        protected InformationGatheringAgent(DecisionNetwork decisionNetwork, IEnumerable<RandomVariable> observableVariables)
            : this(decisionNetwork, observableVariables, new List<AssignmentProposition>())
        {

        }

        // function INFORMATION-GATHERING-AGENT(percept) returns an action
        public override aima.core.agent.Action execute(Percept percept)
        {
            // integrate percept into D
            observedEvidence = integratePercept(observedEvidence, percept);
            // j <- the value that maximizes VPI(E_j) / C(E_j)
            RandomVariable Ej = null;
            double EjVPI = 0, bestRatio = double.NegativeInfinity;
            foreach (RandomVariable candidate in observableVariables)
            {
                if (isObserved(candidate))
                {
                    continue;
                }
                double vpi = decisionNetwork.getVPI(candidate, observedEvidence);
                double ratio = vpi / getCost(candidate);
                if (ratio > bestRatio)
                {
                    Ej = candidate;
                    EjVPI = vpi;
                    bestRatio = ratio;
                }
            }
            // if VPI(E_j) > C(E_j) then return Request(E_j)
            if (null != Ej && EjVPI > getCost(Ej))
            {
                return request(Ej);
            }
            // else return the best action from D
            return (aima.core.agent.Action)decisionNetwork.getBestAction(observedEvidence);
        }

        /**
         * @return the evidence extended with the information of the percept.
         */
        protected abstract List<AssignmentProposition> integratePercept(List<AssignmentProposition> observedEvidence, Percept percept);

        /**
         * @return C(E<sub>j</sub>), the cost of obtaining the value of
         *         E<sub>j</sub> through tests, consultants or questions.
         */
        public abstract double getCost(RandomVariable Ej);

        /**
         * @return the action whose result is that the next percept provides
         *         the value of E<sub>j</sub>.
         */
        protected abstract aima.core.agent.Action request(RandomVariable Ej);

        /**
         * @return the evidence integrated into D so far.
         */
        public List<AssignmentProposition> getObservedEvidence()
        {
            return observedEvidence;
        }

        private bool isObserved(RandomVariable rv)
        {
            foreach (AssignmentProposition ap in observedEvidence)
            {
                if (ap.getTermVariable().Equals(rv))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
