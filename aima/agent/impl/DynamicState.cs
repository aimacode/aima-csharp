namespace aima.core.agent.impl
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     */
    public class DynamicState : ObjectWithDynamicAttributes, State
    {
        public DynamicState()
        {

        }


        public override String describeType()
        {
            return typeof(State).Name;
        }
    }
}
