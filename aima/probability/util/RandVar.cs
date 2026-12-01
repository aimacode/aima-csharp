using System;
using aima.core.probability.domain;

namespace aima.core.probability.util
{
    /**
     * Default implementation of the RandomVariable interface: the name (not
     * the name and domain together) identifies the variable.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class RandVar : RandomVariable
    {
        private readonly string name;
        private readonly Domain domain;

        public RandVar(string name, Domain domain)
        {
            ProbUtil.checkValidRandomVariableName(name);
            if (null == domain)
            {
                throw new ArgumentException("Domain of RandomVariable must be specified.");
            }
            this.name = name;
            this.domain = domain;
        }

        // START-RandomVariable

        public string getName()
        {
            return name;
        }

        public Domain getDomain()
        {
            return domain;
        }

        // END-RandomVariable

        public override bool Equals(object o)
        {
            if (ReferenceEquals(this, o))
            {
                return true;
            }
            if (!(o is RandomVariable))
            {
                return false;
            }
            return name.Equals(((RandomVariable)o).getName());
        }

        public override int GetHashCode()
        {
            return name.GetHashCode();
        }

        public override string ToString()
        {
            return name;
        }
    }
}
