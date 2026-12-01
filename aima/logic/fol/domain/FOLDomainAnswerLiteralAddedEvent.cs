namespace aima.core.logic.fol.domain
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public class FOLDomainAnswerLiteralAddedEvent : FOLDomainEvent
    {

        private String answerLiteralName;

        public FOLDomainAnswerLiteralAddedEvent(Object source,
                String answerLiteralName) : base(source)
        {
            this.answerLiteralName = answerLiteralName;
        }

        public String getAnswerLiteralNameName()
        {
            return answerLiteralName;
        }

        public override void notifyListener(FOLDomainListener listener)
        {
            listener.answerLiteralNameAdded(this);
        }
    }
}
