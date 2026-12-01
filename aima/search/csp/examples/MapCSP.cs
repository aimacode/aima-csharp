namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 6.1.<br>
     * <br>
     * The principal states and territories of Australia. Coloring this map can be
     * viewed as a constraint satisfaction problem (CSP). The goal is to assign
     * colors to each region so that no neighboring regions have the same color.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     * @author Mike Stampone
     */
    public class MapCSP : CSP<Variable, String>
    {
        public static readonly Variable NSW = new Variable("NSW");
        public static readonly Variable NT = new Variable("NT");
        public static readonly Variable Q = new Variable("Q");
        public static readonly Variable SA = new Variable("SA");
        public static readonly Variable T = new Variable("T");
        public static readonly Variable V = new Variable("V");
        public static readonly Variable WA = new Variable("WA");
        public const String RED = "RED";
        public const String GREEN = "GREEN";
        public const String BLUE = "BLUE";

        /**
         * Constructs a map CSP for the principal states and territories of
         * Australia, with the colors Red, Green, and Blue.
         */
        public MapCSP() : base(new List<Variable> { NT, SA, V, T, NSW, Q, WA })
        {
            Domain<String> colors = new Domain<String>(RED, GREEN, BLUE);
            foreach (Variable var in getVariables())
            {
                setDomain(var, colors);
            }
            addConstraint(new NotEqualConstraint<Variable, String>(WA, NT));
            addConstraint(new NotEqualConstraint<Variable, String>(WA, SA));
            addConstraint(new NotEqualConstraint<Variable, String>(NT, SA));
            addConstraint(new NotEqualConstraint<Variable, String>(NT, Q));
            addConstraint(new NotEqualConstraint<Variable, String>(SA, Q));
            addConstraint(new NotEqualConstraint<Variable, String>(SA, NSW));
            addConstraint(new NotEqualConstraint<Variable, String>(SA, V));
            addConstraint(new NotEqualConstraint<Variable, String>(Q, NSW));
            addConstraint(new NotEqualConstraint<Variable, String>(NSW, V));
        }
    }
}
