using System.Text;
using System.Diagnostics;

namespace aima.core.agent.impl.aprog.simplerule
{
    /**
     * Implementation of an EQUALity condition.
     * 
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public class EQUALCondition : Condition
    {
        private Object key;

        private Object value;

        public EQUALCondition(Object k, Object val)
        {
            Debug.Assert(null != k);
            Debug.Assert(null != val);

            key = k;
            value = val;
        }

        public override bool evaluate(ObjectWithDynamicAttributes p)
        {
            return value.Equals(p.getAttribute(key));
        }

        public override String ToString()
        {
            StringBuilder sb = new StringBuilder();

            return sb.Append(key).Append("==").Append(value).ToString();
        }
    }
}
