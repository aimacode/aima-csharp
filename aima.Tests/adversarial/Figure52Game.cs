using System.Collections.Generic;
using aima.core.search.adversarial;

namespace aima.test.adversarial
{
    /// <summary>
    ///     The two-ply game tree of Figure 5.2 (AIMA 3rd Edition, page 164).
    ///     MAX moves in A with a1, a2, a3; MIN replies in B, C and D. The leaves hold
    ///     the utilities for MAX; MIN's utilities are their opposite.
    /// </summary>
    /// @author Federico Stella
    public class Figure52Game : Game<string, string, string>
    {
        public const string MAX = "MAX";
        public const string MIN = "MIN";

        private static readonly Dictionary<string, List<string>> Moves = new Dictionary<string, List<string>>
        {
            { "A", new List<string> { "a1", "a2", "a3" } },
            { "B", new List<string> { "b1", "b2", "b3" } },
            { "C", new List<string> { "c1", "c2", "c3" } },
            { "D", new List<string> { "d1", "d2", "d3" } },
        };

        private static readonly Dictionary<string, double> Leaves = new Dictionary<string, double>
        {
            { "b1", 3 }, { "b2", 12 }, { "b3", 8 },
            { "c1", 2 }, { "c2", 4 }, { "c3", 6 },
            { "d1", 14 }, { "d2", 5 }, { "d3", 2 },
        };

        public string getInitialState()
        {
            return "A";
        }

        public string[] getPlayers()
        {
            return new[] { MAX, MIN };
        }

        public string getPlayer(string state)
        {
            return state == "A" ? MAX : MIN;
        }

        public List<string> getActions(string state)
        {
            return Moves.TryGetValue(state, out List<string> actions) ? new List<string>(actions) : new List<string>();
        }

        public string getResult(string state, string action)
        {
            // From A the actions lead to B, C and D; below them the leaf is named after the action.
            return state == "A" ? ((char)('B' + (action[1] - '1'))).ToString() : action;
        }

        public bool isTerminal(string state)
        {
            return Leaves.ContainsKey(state);
        }

        public double getUtility(string state, string player)
        {
            return player == MAX ? Leaves[state] : -Leaves[state];
        }
    }
}
