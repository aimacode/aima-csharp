using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 7.35
     * (4th Edition: Exercise 7.1CNF).<br>
     * <br>
     * A hybrid wumpus agent (Figure 7.20) whose belief state is in 1-CNF, a
     * conjunction of literals over the pits P(x, y) and the wumpus W(x, y): after
     * each percept the agent keeps exactly the literals that the old belief
     * state, the percept and the wumpus physics entail
     * (WumpusBeliefs.entailedLiterals). Such a belief state cannot hold a
     * disjunction like P(3, 1) | P(2, 2); with extraSymbols the agent also keeps
     * the literals B(x, y) and S(x, y) of what it perceived, which stand for the
     * disjunctions of the physics (B(2, 1) iff P(1, 1) | P(3, 1) | P(2, 2)), and
     * then knows everything that the full knowledge base entails. The agent
     * starts in [1, 1] facing north and knows where it is by dead reckoning; it
     * grabs the gold when it sees it, explores the unvisited squares it proves
     * safe, otherwise takes a risk on the first unvisited square next to a
     * visited one that it cannot prove unsafe, and otherwise climbs out of the
     * cave; it never shoots. It records what it perceived in each square.
     *
     * @author Donato Meoli
     */
    public class OneCNFWumpusAgent : AbstractAgent
    {
        // east, north, west, south: TurnLeft goes to the next one
        private static readonly (int, int)[] HEADINGS = { (1, 0), (0, 1), (-1, 0), (0, -1) };

        private readonly int dimension;
        private readonly bool extraSymbols;
        private Dictionary<(char, int, int), bool> belief = new Dictionary<(char, int, int), bool>();
        private (int, int) location = (1, 1);
        private int heading = 1;
        private readonly HashSet<(int, int)> visited = new HashSet<(int, int)> { (1, 1) };
        private readonly Dictionary<(int, int), (bool, bool)> observations = new Dictionary<(int, int), (bool, bool)>();
        private readonly List<(int, int)> risks = new List<(int, int)>();
        private List<WumpusAction> plan = new List<WumpusAction>();

        public OneCNFWumpusAgent(int dimension = 4, bool extraSymbols = false)
        {
            this.dimension = dimension;
            this.extraSymbols = extraSymbols;
        }

        public Dictionary<(char, int, int), bool> getBelief()
        {
            return belief;
        }

        public (int, int) getLocation()
        {
            return location;
        }

        /** The breeze and the stench perceived in each square. */
        public Dictionary<(int, int), (bool, bool)> getObservations()
        {
            return observations;
        }

        /** The squares the agent took risks on. */
        public List<(int, int)> getRisks()
        {
            return risks;
        }

        private List<(int, int)> squares()
        {
            List<(int, int)> result = new List<(int, int)>();
            for (int x = 1; x <= dimension; x++)
            {
                for (int y = 1; y <= dimension; y++)
                {
                    result.Add((x, y));
                }
            }
            return result;
        }

        /** The belief state entails that the square has no pit and no wumpus. */
        public bool isSafe((int, int) square)
        {
            return belief.TryGetValue(('P', square.Item1, square.Item2), out bool p) && !p
                && belief.TryGetValue(('W', square.Item1, square.Item2), out bool w) && !w;
        }

        /** The belief state entails a pit or the wumpus in the square. */
        public bool isUnsafe((int, int) square)
        {
            return belief.TryGetValue(('P', square.Item1, square.Item2), out bool p) && p
                || belief.TryGetValue(('W', square.Item1, square.Item2), out bool w) && w;
        }

        /** Updates the belief state with what is perceived in the current square; returns the glitter. */
        private bool tell(AgentPercept percept)
        {
            (int x, int y) = location;
            Dictionary<(char, int, int), bool> literals = new Dictionary<(char, int, int), bool>(belief)
            {
                [('B', x, y)] = percept.isBreeze(),
                [('S', x, y)] = percept.isStench(),
                [('P', x, y)] = false,
                [('W', x, y)] = false
            };
            try
            {
                belief = WumpusBeliefs.entailedLiterals(dimension, literals);
            }
            catch (ArgumentException)
            {
                return false;
            }
            observations[location] = (percept.isBreeze(), percept.isStench());
            if (extraSymbols)
            {
                foreach (KeyValuePair<(char, int, int), bool> l in literals)
                {
                    if (l.Key.Item1 == 'B' || l.Key.Item1 == 'S')
                    {
                        belief[l.Key] = l.Value;
                    }
                }
            }
            return percept.isGlitter();
        }

        /** Turn and Forward actions along a shortest path to one of the goals through the allowed squares. */
        private List<WumpusAction> route(ICollection<(int, int)> goals, ICollection<(int, int)> allowed)
        {
            List<(int, int)> frontier = new List<(int, int)> { location };
            Dictionary<(int, int), (int, int)> parents = new Dictionary<(int, int), (int, int)>();
            HashSet<(int, int)> reached = new HashSet<(int, int)> { location };
            while (frontier.Count > 0)
            {
                (int, int) square = frontier[0];
                frontier.RemoveAt(0);
                if (goals.Contains(square))
                {
                    List<(int, int)> path = new List<(int, int)>();
                    while (!square.Equals(location))
                    {
                        path.Insert(0, square);
                        square = parents[square];
                    }
                    return actionsAlong(path);
                }
                foreach ((int, int) n in WumpusBeliefs.neighbours(square, dimension))
                {
                    if (!reached.Contains(n) && (allowed.Contains(n) || goals.Contains(n)))
                    {
                        reached.Add(n);
                        parents[n] = square;
                        frontier.Add(n);
                    }
                }
            }
            return new List<WumpusAction>();
        }

        private List<WumpusAction> actionsAlong(List<(int, int)> path)
        {
            List<WumpusAction> actions = new List<WumpusAction>();
            (int, int) square = location;
            int h = heading;
            foreach ((int, int) next in path)
            {
                int target = Array.IndexOf(HEADINGS, (next.Item1 - square.Item1, next.Item2 - square.Item2));
                int turns = ((target - h) % 4 + 4) % 4;
                if (turns < 3)
                {
                    for (int i = 0; i < turns; i++)
                    {
                        actions.Add(WumpusAction.TURN_LEFT);
                    }
                }
                else
                {
                    actions.Add(WumpusAction.TURN_RIGHT);
                }
                actions.Add(WumpusAction.FORWARD);
                square = next;
                h = target;
            }
            return actions;
        }

        public override aima.core.agent.Action execute(Percept p)
        {
            bool glitter = tell((AgentPercept)p);
            HashSet<(int, int)> safe = new HashSet<(int, int)>(squares().Where(isSafe));
            safe.UnionWith(visited);
            if (glitter)
            {
                plan = new List<WumpusAction> { WumpusAction.GRAB };
                plan.AddRange(route(new[] { (1, 1) }, safe));
                plan.Add(WumpusAction.CLIMB);
            }
            if (plan.Count == 0)
            {
                plan = route(safe.Where(s => !visited.Contains(s)).ToList(), safe);
            }
            if (plan.Count == 0)
            {
                List<(int, int)> candidates = squares().Where(s => !visited.Contains(s) && !isUnsafe(s)
                    && WumpusBeliefs.neighbours(s, dimension).Any(n => visited.Contains(n))).ToList();
                if (candidates.Count > 0)
                {
                    risks.Add(candidates[0]);
                    plan = route(new[] { candidates[0] }, safe);
                }
            }
            if (plan.Count == 0)
            {
                plan = route(new[] { (1, 1) }, safe);
                plan.Add(WumpusAction.CLIMB);
            }
            WumpusAction action = plan[0];
            plan.RemoveAt(0);
            if (action == WumpusAction.FORWARD)
            {
                (int dx, int dy) = HEADINGS[heading];
                int x = location.Item1 + dx, y = location.Item2 + dy;
                if (x >= 1 && x <= dimension && y >= 1 && y <= dimension)
                {
                    location = (x, y);
                    visited.Add(location);
                }
            }
            else if (action == WumpusAction.TURN_LEFT)
            {
                heading = (heading + 1) % 4;
            }
            else if (action == WumpusAction.TURN_RIGHT)
            {
                heading = (heading + 3) % 4;
            }
            return action;
        }
    }
}
