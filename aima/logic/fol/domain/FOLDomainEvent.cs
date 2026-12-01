namespace aima.core.logic.fol.domain
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public abstract class FOLDomainEvent
    {

        public FOLDomainEvent(Object source)
        {

        }

        public abstract void notifyListener(FOLDomainListener listener);
    }
}
