using System.Collections.ObjectModel;

namespace aima.core.logic.fol.inference.proof
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public class ProofStepGoal : AbstractProofStep
    {
        private static readonly List<ProofStep> _noPredecessors = new List<ProofStep>();

        private Object proof = "";

        public ProofStepGoal(Object proof)
        {
            this.proof = proof;
        }

        // START-ProofStep

        public override List<ProofStep> getPredecessorSteps()
        {
            return new ReadOnlyCollection<ProofStep>(_noPredecessors).ToList<ProofStep>();
        }

        public override String getProof()
        {
            return proof.ToString();
        }

        public override String getJustification()
        {
            return "Goal";
        }

        // END-ProofStep
    }
}
