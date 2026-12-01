namespace aima.core.logic.fol.domain
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public class FOLDomainSkolemFunctionAddedEvent : FOLDomainEvent
    {

        private String skolemFunctionName;

        public FOLDomainSkolemFunctionAddedEvent(Object source,
                String skolemFunctionName) : base(source)
        {
            this.skolemFunctionName = skolemFunctionName;
        }

        public String getSkolemConstantName()
        {
            return skolemFunctionName;
        }

        public override void notifyListener(FOLDomainListener listener)
        {
            listener.skolemFunctionAdded(this);
        }
    }
}
