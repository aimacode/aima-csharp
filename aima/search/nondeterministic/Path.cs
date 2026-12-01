namespace aima.core.search.nondeterministic
{
    /**
     * Represents the path from the root node to the current node in an AND-OR
     * search; it is used to detect cycles.
     * 
     * @author Donato Meoli
     * @author Andrew Brown
     */
    public class Path : List<Object>
    {
        public Path()
        {

        }

        private Path(IEnumerable<Object> states) : base(states)
        {

        }

        /** Returns a new path with the specified state appended at the end. */
        public Path append(Object state)
        {
            Path appendedPath = new Path(this);
            appendedPath.Add(state);
            return appendedPath;
        }

        /** Returns a new path with the specified state prepended at the start. */
        public Path prepend(Object state)
        {
            Path prependedPath = new Path();
            prependedPath.Add(state);
            prependedPath.AddRange(this);
            return prependedPath;
        }
    }
}
