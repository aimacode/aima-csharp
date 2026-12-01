namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): the Zebra puzzle of
     * the exercises of chapter 6.<br>
     * <br>
     * The Zebra puzzle (Zebra in aima-python): five houses in a row, numbered from
     * 1 to 5, have each a different color and are inhabited by people of
     * different nationalities, with different pets, drinks and cigarettes. Each
     * attribute value is a variable whose value is its house; the values of the
     * same attribute are in different houses, and the clues of the puzzle are
     * binary constraints (the Norwegian lives in the first house and milk is drunk
     * in the middle one, which restricts their domains). Who owns the zebra, and
     * who drinks water?
     *
     * @author Donato Meoli
     */
    public class ZebraCSP : CSP<Variable, int>
    {
        public static readonly String[] COLORS = { "Red", "Yellow", "Blue", "Green", "Ivory" };
        public static readonly String[] PETS = { "Dog", "Fox", "Snails", "Horse", "Zebra" };
        public static readonly String[] DRINKS = { "OJ", "Tea", "Coffee", "Milk", "Water" };
        public static readonly String[] COUNTRIES = { "Englishman", "Spaniard", "Norwegian", "Ukrainian", "Japanese" };
        public static readonly String[] SMOKES = { "Kools", "Chesterfields", "Winston", "LuckyStrike", "Parliaments" };

        public ZebraCSP()
        {
            Domain<int> houses = new Domain<int>(1, 2, 3, 4, 5);
            foreach (String[] type in new[] { COLORS, PETS, DRINKS, COUNTRIES, SMOKES })
            {
                foreach (String name in type)
                {
                    addVariable(new Variable(name));
                    setDomain(new Variable(name), houses);
                }
                for (int i = 0; i < type.Length; i++)
                {
                    for (int j = i + 1; j < type.Length; j++)
                    {
                        addConstraint(new NotEqualConstraint<Variable, int>(new Variable(type[i]), new Variable(type[j])));
                    }
                }
            }
            setDomain(new Variable("Norwegian"), new Domain<int>(1));
            setDomain(new Variable("Milk"), new Domain<int>(3));
            same("Englishman", "Red");
            same("Spaniard", "Dog");
            nextTo("Chesterfields", "Fox");
            nextTo("Norwegian", "Blue");
            same("Kools", "Yellow");
            same("Winston", "Snails");
            same("LuckyStrike", "OJ");
            same("Ukrainian", "Tea");
            same("Japanese", "Parliaments");
            nextTo("Kools", "Horse");
            same("Coffee", "Green");
            addConstraint(new NaryConstraint<Variable, int>(scope("Green", "Ivory"), v => v[0] - 1 == v[1],
                "rightOf"));
        }

        private void same(String a, String b)
        {
            addConstraint(new NaryConstraint<Variable, int>(scope(a, b), v => v[0] == v[1], "same"));
        }

        private void nextTo(String a, String b)
        {
            addConstraint(new NaryConstraint<Variable, int>(scope(a, b), NaryConstraints.adjacent, "nextTo"));
        }

        private static List<Variable> scope(String a, String b)
        {
            return new List<Variable> { new Variable(a), new Variable(b) };
        }
    }
}
