namespace aima.core.search.csp
{
    /**
     * A variable is a distinguishable object with a name.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class Variable
    {
        private readonly String name;

        public Variable(String name)
        {
            this.name = name;
        }

        public String getName()
        {
            return name;
        }

        public override String ToString()
        {
            return name;
        }

        public sealed override bool Equals(Object obj)
        {
            return obj != null && obj.GetType() == GetType() && name == ((Variable)obj).name;
        }

        public sealed override int GetHashCode()
        {
            return name.GetHashCode();
        }
    }
}
