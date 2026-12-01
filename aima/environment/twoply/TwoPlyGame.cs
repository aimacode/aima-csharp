using aima.core.environment.map;
using aima.core.search.adversarial;

namespace aima.core.environment.twoply
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 5.2.<br>
     * <br>
     * A two-ply game tree. The nodes are "MAX nodes," in which it is MAX's turn
     * to move, and "MIN nodes." The terminal nodes show the utility values for
     * MAX; the other nodes are labeled with their minimax values. MAX's best move
     * at the root is a1, because it leads to the state with the highest minimax
     * value, and MIN's best reply is b1, because it leads to the state with the
     * lowest minimax value.
     * 
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class TwoPlyGame : Game<TwoPlyGameState, MoveToAction, String>
    {
        public const String MAX = "MAX";
        public const String MIN = "MIN";

        // the successors of each node, in the order of the figure
        private static readonly Dictionary<String, String[]> successors = new Dictionary<String, String[]>
        {
            ["A"] = new[] { "B", "C", "D" },
            ["B"] = new[] { "E", "F", "G" },
            ["C"] = new[] { "H", "I", "J" },
            ["D"] = new[] { "K", "L", "M" }
        };

        // the utilities of the terminal nodes for MAX
        private static readonly Dictionary<String, double> utilities = new Dictionary<String, double>
        {
            ["E"] = 3, ["F"] = 12, ["G"] = 8,
            ["H"] = 2, ["I"] = 4, ["J"] = 6,
            ["K"] = 14, ["L"] = 5, ["M"] = 2
        };

        public TwoPlyGameState getInitialState()
        {
            return new TwoPlyGameState("A");
        }

        public String[] getPlayers()
        {
            return new String[] { MAX, MIN };
        }

        public String getPlayer(TwoPlyGameState state)
        {
            return state.getLocation() == "B" || state.getLocation() == "C" || state.getLocation() == "D" ? MIN : MAX;
        }

        public List<MoveToAction> getActions(TwoPlyGameState state)
        {
            List<MoveToAction> actions = new List<MoveToAction>();
            if (successors.TryGetValue(state.getLocation(), out String[] next))
            {
                foreach (String location in next)
                {
                    actions.Add(new MoveToAction(location));
                }
            }
            return actions;
        }

        public TwoPlyGameState getResult(TwoPlyGameState state, MoveToAction action)
        {
            return new TwoPlyGameState(action.getToLocation());
        }

        public bool isTerminal(TwoPlyGameState state)
        {
            return utilities.ContainsKey(state.getLocation());
        }

        public double getUtility(TwoPlyGameState state, String player)
        {
            if (!utilities.TryGetValue(state.getLocation(), out double utility))
            {
                throw new ArgumentException("State " + state.getLocation() + " unexpected.");
            }
            return utility;
        }
    }
}
