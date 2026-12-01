namespace aima.core.agent.impl
{
    /**
     * @author Shobhit Lamba
     * @author Ravi Mohan
     * @author Ciaran O'Reilly
     */
    public class DynamicEnvironmentState : ObjectWithDynamicAttributes, EnvironmentState
    {
        public DynamicEnvironmentState()
        {

        }

        public override String describeType()
        {
            return typeof(EnvironmentState).Name;
        }
    }
}
