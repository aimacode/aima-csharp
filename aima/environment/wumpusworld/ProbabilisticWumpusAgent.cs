using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 13.31.<br>
     * <br>
     * A hybrid wumpus agent that, when no unvisited square is provably safe,
     * takes the risk with the least probability of death, computed as in
     * Section 13.6: the pits are independent a priori, each with probability
     * pitProbability (except in [1,1]), the wumpus is equally likely in every
     * square that agrees with the stenches perceived, and the posterior of a
     * pit sums the prior of the pit configurations of the frontier that agree
     * with the breezes perceived. The logical part entails exactly what the
     * percepts and the wumpus physics entail, by model checking on the squares
     * next to the breezes. The agent knows where it is by dead reckoning, grabs
     * the gold when it sees it, explores the unvisited squares it proves safe,
     * otherwise takes a risk on an unvisited square next to a visited one that
     * it cannot prove unsafe, and otherwise climbs out of the cave; it never
     * shoots. It records what it perceived in each square, and the squares it
     * took risks on together with the candidates it chose among.
     *
     * @author Donato Meoli
     */
    public class ProbabilisticWumpusAgent : AbstractAgent
    {
        // north, east, south, west: TurnRight goes to the next one
        private static readonly int[][] HEADINGS = { new[] { 0, 1 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { -1, 0 } };

        private readonly int dimrow;
        private readonly double pitProbability;
        private Room location = new Room(1, 1);
        private int heading;
        private bool hasGold;
        private readonly HashSet<Room> visited = new HashSet<Room> { new Room(1, 1) };
        private readonly Dictionary<Room, (bool breeze, bool stench)> observations =
            new Dictionary<Room, (bool breeze, bool stench)>();
        private readonly List<(Room target, List<Room> candidates)> risks = new List<(Room target, List<Room> candidates)>();
        private readonly List<WumpusAction> plan = new List<WumpusAction>();

        /**
         * @param dimrow
         *            the side of the square cave; the agent starts in [1,1]
         *            facing north.
         * @param pitProbability
         *            the prior probability of a pit in each square but [1,1].
         */
        public ProbabilisticWumpusAgent(int dimrow = 4, double pitProbability = 0.2)
        {
            this.dimrow = dimrow;
            this.pitProbability = pitProbability;
        }

        public Room getLocation()
        {
            return location;
        }

        public ISet<Room> getVisited()
        {
            return visited;
        }

        /**
         * @return the breeze and the stench perceived in each square.
         */
        public IDictionary<Room, (bool breeze, bool stench)> getObservations()
        {
            return observations;
        }

        /**
         * @return the squares the agent took risks on, each with the
         *         candidates it chose among.
         */
        public List<(Room target, List<Room> candidates)> getRisks()
        {
            return risks;
        }

        public List<Room> squares()
        {
            List<Room> result = new List<Room>();
            for (int x = 1; x <= dimrow; x++)
            {
                for (int y = 1; y <= dimrow; y++)
                {
                    result.Add(new Room(x, y));
                }
            }
            return result;
        }

        public List<Room> neighbours(Room square)
        {
            List<Room> result = new List<Room>();
            foreach (int[] d in HEADINGS)
            {
                int x = square.getX() + d[0], y = square.getY() + d[1];
                if (x >= 1 && x <= dimrow && y >= 1 && y <= dimrow)
                {
                    result.Add(new Room(x, y));
                }
            }
            return result;
        }

        /**
         * Records what is perceived in a square, which has then neither a pit
         * nor the wumpus.
         */
        public void observe(Room square, bool breeze, bool stench)
        {
            observations[square] = (breeze, stench);
        }

        /**
         * The models of the observations together with the wumpus physics.
         *
         * @param pits
         *            on return, the squares next to a breeze whose pit is not
         *            known to be absent.
         * @param pitModels
         *            on return, the truth values of those pits that agree with
         *            the breezes; every other pit is either known to be absent
         *            (in noPit) or unconstrained.
         * @param noPit
         *            on return, the squares known to have no pit.
         * @param wumpusSquares
         *            on return, the squares where the wumpus can be.
         * @return false if the observations are inconsistent.
         */
        public bool models(out List<Room> pits, out List<bool[]> pitModels, out HashSet<Room> noPit,
            out List<Room> wumpusSquares)
        {
            noPit = new HashSet<Room>(observations.Keys);
            List<List<Room>> constraints = new List<List<Room>>();
            foreach (KeyValuePair<Room, (bool breeze, bool stench)> o in observations)
            {
                if (o.Value.breeze)
                {
                    constraints.Add(neighbours(o.Key));
                }
                else
                {
                    noPit.UnionWith(neighbours(o.Key));
                }
            }
            HashSet<Room> excluded = noPit;
            pits = constraints.SelectMany(c => c).Where(s => !excluded.Contains(s)).Distinct()
                .OrderBy(s => s.getX()).ThenBy(s => s.getY()).ToList();
            pitModels = new List<bool[]>();
            for (int mask = 0; mask < 1 << pits.Count; mask++)
            {
                Dictionary<Room, bool> model = new Dictionary<Room, bool>();
                bool[] values = new bool[pits.Count];
                for (int i = 0; i < pits.Count; i++)
                {
                    values[i] = (mask >> (pits.Count - 1 - i) & 1) == 0;
                    model[pits[i]] = values[i];
                }
                if (constraints.All(c => c.Any(s => model.TryGetValue(s, out bool p) && p)))
                {
                    pitModels.Add(values);
                }
            }
            wumpusSquares = squares().Where(w => !observations.ContainsKey(w) && observations.All(o =>
                neighbours(o.Key).Contains(w) == o.Value.stench)).ToList();
            return pitModels.Count > 0 && wumpusSquares.Count > 0;
        }

        /**
         * @return whether the observations entail that the square has no pit
         *         and no wumpus.
         */
        public bool isSafe(Room square)
        {
            models(out List<Room> pits, out List<bool[]> pitModels, out HashSet<Room> noPit,
                out List<Room> wumpusSquares);
            int i = pits.IndexOf(square);
            bool noPitThere = noPit.Contains(square) || i >= 0 && pitModels.All(m => !m[i]);
            return noPitThere && !wumpusSquares.Contains(square);
        }

        /**
         * @return whether the observations entail a pit or the wumpus in the
         *         square.
         */
        public bool isUnsafe(Room square)
        {
            models(out List<Room> pits, out List<bool[]> pitModels, out HashSet<Room> noPit,
                out List<Room> wumpusSquares);
            int i = pits.IndexOf(square);
            return i >= 0 && pitModels.All(m => m[i]) || wumpusSquares.Count == 1 && wumpusSquares[0].Equals(square);
        }

        /**
         * @return P(pit or wumpus) for every square, given the observations.
         */
        public Dictionary<Room, double> danger()
        {
            if (!models(out List<Room> pits, out List<bool[]> pitModels, out HashSet<Room> noPit,
                out List<Room> wumpusSquares))
            {
                throw new InvalidOperationException("The observations are inconsistent.");
            }
            double p = pitProbability;
            List<double> weights = pitModels.Select(m => m.Aggregate(1.0, (w, v) => w * (v ? p : 1 - p))).ToList();
            double total = weights.Sum();
            Dictionary<Room, double> result = new Dictionary<Room, double>();
            foreach (Room square in squares())
            {
                int i = pits.IndexOf(square);
                double pPit = i >= 0 ? Enumerable.Range(0, pitModels.Count).Where(k => pitModels[k][i])
                    .Sum(k => weights[k]) / total : noPit.Contains(square) ? 0.0 : p;
                double pWumpus = wumpusSquares.Contains(square) ? 1.0 / wumpusSquares.Count : 0.0;
                result[square] = 1 - (1 - pPit) * (1 - pWumpus);
            }
            return result;
        }

        /**
         * @return the candidate with the least probability of death (the first
         *         one among ties).
         */
        public Room chooseRisk(List<Room> candidates)
        {
            Dictionary<Room, double> d = danger();
            Room best = candidates[0];
            foreach (Room c in candidates)
            {
                if (d[c] < d[best])
                {
                    best = c;
                }
            }
            return best;
        }

        public override aima.core.agent.Action execute(Percept percept)
        {
            AgentPercept p = (AgentPercept)percept;
            bool had = observations.TryGetValue(location, out (bool breeze, bool stench) before);
            observe(location, p.isBreeze(), p.isStench());
            bool glitter = p.isGlitter() && !hasGold;
            if (!models(out _, out _, out _, out _))
            {
                // the percept contradicts what the agent believes: forget it
                if (had)
                {
                    observations[location] = before;
                }
                else
                {
                    observations.Remove(location);
                }
                glitter = false;
            }
            HashSet<Room> safe = new HashSet<Room>(squares().Where(isSafe));
            safe.UnionWith(visited);
            if (glitter)
            {
                hasGold = true;
                plan.Clear();
                plan.Add(WumpusAction.GRAB);
                plan.AddRange(route(new HashSet<Room> { new Room(1, 1) }, safe));
                plan.Add(WumpusAction.CLIMB);
            }
            if (plan.Count == 0)
            {
                plan.AddRange(route(new HashSet<Room>(safe.Where(s => !visited.Contains(s))), safe));
            }
            if (plan.Count == 0)
            {
                List<Room> candidates = squares().Where(s => !visited.Contains(s) && !isUnsafe(s) &&
                    neighbours(s).Any(visited.Contains)).ToList();
                if (candidates.Count > 0)
                {
                    Room target = chooseRisk(candidates);
                    risks.Add((target, candidates));
                    plan.AddRange(route(new HashSet<Room> { target }, safe));
                }
            }
            if (plan.Count == 0)
            {
                plan.AddRange(route(new HashSet<Room> { new Room(1, 1) }, safe));
                plan.Add(WumpusAction.CLIMB);
            }
            WumpusAction action = plan[0];
            plan.RemoveAt(0);
            if (action == WumpusAction.FORWARD)
            {
                int x = location.getX() + HEADINGS[heading][0], y = location.getY() + HEADINGS[heading][1];
                if (x >= 1 && x <= dimrow && y >= 1 && y <= dimrow)
                {
                    location = new Room(x, y);
                    visited.Add(location);
                }
            }
            else if (action == WumpusAction.TURN_RIGHT)
            {
                heading = (heading + 1) % 4;
            }
            else if (action == WumpusAction.TURN_LEFT)
            {
                heading = (heading + 3) % 4;
            }
            return action;
        }

        // Turn and Forward actions along a shortest path to one of the goals
        // through the allowed squares
        private List<WumpusAction> route(ISet<Room> goals, ISet<Room> allowed)
        {
            List<Room> frontier = new List<Room> { location };
            Dictionary<Room, Room> parents = new Dictionary<Room, Room> { [location] = null };
            for (int k = 0; k < frontier.Count; k++)
            {
                Room square = frontier[k];
                if (goals.Contains(square))
                {
                    List<Room> path = new List<Room>();
                    while (!square.Equals(location))
                    {
                        path.Insert(0, square);
                        square = parents[square];
                    }
                    return actionsAlong(path);
                }
                foreach (Room n in neighbours(square))
                {
                    if (!parents.ContainsKey(n) && (allowed.Contains(n) || goals.Contains(n)))
                    {
                        parents[n] = square;
                        frontier.Add(n);
                    }
                }
            }
            return new List<WumpusAction>();
        }

        private List<WumpusAction> actionsAlong(List<Room> path)
        {
            List<WumpusAction> actions = new List<WumpusAction>();
            Room square = location;
            int h = heading;
            foreach (Room next in path)
            {
                int dx = next.getX() - square.getX(), dy = next.getY() - square.getY();
                int target = Array.FindIndex(HEADINGS, d => d[0] == dx && d[1] == dy);
                int turns = ((target - h) % 4 + 4) % 4;
                if (turns < 3)
                {
                    for (int t = 0; t < turns; t++)
                    {
                        actions.Add(WumpusAction.TURN_RIGHT);
                    }
                }
                else
                {
                    actions.Add(WumpusAction.TURN_LEFT);
                }
                actions.Add(WumpusAction.FORWARD);
                square = next;
                h = target;
            }
            return actions;
        }
    }
}
