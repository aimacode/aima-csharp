using aima.core.agent;
using aima.core.agent.impl;
using aima.core.logic.propositional.inference;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;
using aima.core.util;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 7.20 (3rd
     * Edition: Figure 7.20, page 270).<br>
     * <br>
     *
     * <pre>
     * <code>
     * function HYBRID-WUMPUS-AGENT(percept) returns an action
     *   inputs: percept, a list, [stench, breeze, glitter, bump, scream]
     *   persistent: KB, a knowledge base, initially the atemporal "wumpus physics"
     *               t, a counter, initially 0, indicating time
     *               plan, an action sequence, initially empty
     *
     *   TELL(KB, MAKE-PERCEPT-SENTENCE(percept, t))
     *   TELL the KB the temporal "physics" sentences for time t
     *   safe &larr; {[x, y] : ASK(KB, OK<sup>t</sup><sub>x,y</sub>) = true}
     *   if ASK(KB, Glitter<sup>t</sup>) = true then
     *      plan &larr; [Grab] + PLAN-ROUTE(current, {[1,1]}, safe) + [Climb]
     *   if plan is empty then
     *      unvisited &larr; {[x, y] : ASK(KB, L<sup>t'</sup><sub>x,y</sub>) = false for all t' &le; t}
     *      plan &larr; PLAN-ROUTE(current, unvisited &cap; safe, safe)
     *   if plan is empty and ASK(KB, HaveArrow<sup>t</sup>) = true then
     *      possible_wumpus &larr; {[x, y] : ASK(KB, &not; W<sub>x,y</sub>) = false}
     *      plan &larr; PLAN-SHOT(current, possible_wumpus, safe)
     *   if plan is empty then // no choice but to take a risk
     *      not_unsafe &larr; {[x, y] : ASK(KB, &not; OK<sup>t</sup><sub>x,y</sub>) = false}
     *      plan &larr; PLAN-ROUTE(current, unvisited &cap; not_unsafe, safe)
     *   if plan is empty then
     *      plan &larr; PLAN-ROUTE(current, {[1, 1]}, safe) + [Climb]
     *   action &larr; POP(plan)
     *   TELL(KB, MAKE-ACTION-SENTENCE(action, t))
     *   t &larr; t + 1
     *   return action
     *
     * --------------------------------------------------------------------------------
     *
     * function PLAN-ROUTE(current, goals, allowed) returns an action sequence
     *   inputs: current, the agent's current position
     *           goals, a set of squares; try to plan a route to one of them
     *           allowed, a set of squares that can form part of the route
     *
     *   problem &larr; ROUTE-PROBLEM(current, goals, allowed)
     *   return SEARCH(problem) // Any search algorithm from Chapter 3
     * </code>
     * </pre>
     *
     * Figure 7.20 A hybrid agent program for the wumpus world. It uses a
     * propositional knowledge base to infer the state of the world, and a
     * combination of problem-solving search and domain-specific code to choose
     * actions. Each time HYBRID-WUMPUS-AGENT is called, it adds the percept to
     * the knowledge base, and then either relies on a previously-defined plan
     * or creates a new plan, and pops off the first step of the plan as the
     * action to do next.<br>
     * <br>
     * Note: PLAN-ROUTE uses breadth-first graph search (a graph search with a
     * FIFO frontier), which finds a shortest route since every action costs 1
     * (the 3rd edition, and aima-java, use A* graph search, which finds a route
     * of the same length). As in aima-java, the reasoning is skipped while a
     * plan is being executed, the rooms already visited count as safe, and the
     * risky route of the last but one step is planned through the not unsafe
     * rooms.
     *
     * @author Donato Meoli
     * @author Federico Baron
     * @author Alessandro Daniele
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class HybridWumpusAgent : AbstractAgent
    {
        // persistent: KB, a knowledge base, initially the atemporal "wumpus physics"
        private readonly WumpusKnowledgeBase kb;
        protected AgentPosition start;
        // The agent's current position.
        protected AgentPosition currentPosition;
        // t, a counter, initially 0, indicating time
        protected int t = 0;
        // plan, an action sequence, initially empty
        protected Queue<WumpusAction> plan = new Queue<WumpusAction>(); // FIFOQueue

        public HybridWumpusAgent()
            : this(4, 4, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH))
        {
            // i.e. default is a 4x4 world as depicted in figure 7.2
        }

        public HybridWumpusAgent(int caveXDim, int caveYDim, AgentPosition start)
            : this(caveXDim, caveYDim, start, new OptimizedDPLL())
        {

        }

        public HybridWumpusAgent(int caveXDim, int caveYDim, AgentPosition start, EntailmentChecker checker)
            : this(start, new WumpusKnowledgeBase(caveXDim, caveYDim, start, checker))
        {

        }

        public HybridWumpusAgent(AgentPosition start, WumpusKnowledgeBase kb)
        {
            this.kb = kb;
            this.start = start;
            this.currentPosition = start;
        }

        public WumpusKnowledgeBase getKB()
        {
            return kb;
        }

        /**
         * function HYBRID-WUMPUS-AGENT(percept) returns an action<br>
         *
         * @param percept
         *            a list, [stench, breeze, glitter, bump, scream]
         *
         * @return an action the agent should take.
         */
        public override aima.core.agent.Action execute(Percept percept)
        {
            AgentPercept wumpusPercept = (AgentPercept)percept;

            // TELL(KB, MAKE-PERCEPT-SENTENCE(percept, t))
            kb.makePerceptSentence(wumpusPercept, t);
            // TELL the KB the temporal "physics" sentences for time t
            kb.tellTemporalPhysicsSentences(t);

            ISet<Room> safe = null;
            ISet<Room> unvisited = null;

            // Optimization: Do not ask anything during plan execution
            // (different from pseudo-code)
            if (plan.Count == 0)
            {
                currentPosition = kb.askCurrentPosition(t);
                // safe <- {[x, y] : ASK(KB, OK<sup>t</sup><sub>x,y</sub>) = true}
                safe = kb.askSafeRooms(t);
            }

            // if ASK(KB, Glitter<sup>t</sup>) = true then (can only be true when
            // plan is empty!)
            if (plan.Count == 0 && kb.askGlitter(t))
            {
                // plan <- [Grab] + PLAN-ROUTE(current, {[1,1]}, safe) + [Climb]
                ISet<Room> goals = new LinkedHashSet<Room>();
                goals.Add(start.getRoom());

                plan.Enqueue(WumpusAction.GRAB);
                enqueueAll(planRouteToRooms(goals, safe));
                plan.Enqueue(WumpusAction.CLIMB);
            }

            // if plan is empty then
            if (plan.Count == 0)
            {
                // unvisited <- {[x, y] : ASK(KB, L<sup>t'</sup><sub>x,y</sub>) =
                // false for all t' &le; t}
                unvisited = kb.askUnvisitedRooms(t);
                // plan <- PLAN-ROUTE(current, unvisited &cap; safe, safe)
                LinkedHashSet<Room> unvisitedAndSafe = new LinkedHashSet<Room>(unvisited);
                unvisitedAndSafe.IntersectWith(safe);
                enqueueAll(planRouteToRooms(unvisitedAndSafe, safe));
            }

            // if plan is empty and ASK(KB, HaveArrow<sup>t</sup>) = true then
            if (plan.Count == 0 && kb.askHaveArrow(t))
            {
                // possible_wumpus <- {[x, y] : ASK(KB, ~W<sub>x,y</sub>) = false}
                ISet<Room> possibleWumpus = kb.askPossibleWumpusRooms(t);
                // plan <- PLAN-SHOT(current, possible_wumpus, safe)
                enqueueAll(planShot(possibleWumpus, safe));
            }

            // if plan is empty then (no choice but to take a risk)
            if (plan.Count == 0)
            {
                // not_unsafe <- {[x, y] : ASK(KB, ~OK<sup>t</sup><sub>x,y</sub>) =
                // false}
                ISet<Room> notUnsafe = kb.askNotUnsafeRooms(t);
                // plan <- PLAN-ROUTE(current, unvisited &cap; not_unsafe, safe)
                // Correction: the route must be allowed through the not unsafe
                // rooms, as the goals are among them.
                LinkedHashSet<Room> unvisitedAndNotUnsafe = new LinkedHashSet<Room>(unvisited);
                unvisitedAndNotUnsafe.IntersectWith(notUnsafe);
                enqueueAll(planRouteToRooms(unvisitedAndNotUnsafe, notUnsafe));
            }

            // if plan is empty then
            if (plan.Count == 0)
            {
                // plan PLAN-ROUTE(current, {[1,1]}, safe) + [Climb]
                ISet<Room> goal = new LinkedHashSet<Room>();
                goal.Add(start.getRoom());
                enqueueAll(planRouteToRooms(goal, safe));
                plan.Enqueue(WumpusAction.CLIMB);
            }
            // action <- POP(plan)
            WumpusAction action = plan.Dequeue();
            // TELL(KB, MAKE-ACTION-SENTENCE(action, t))
            kb.makeActionSentence(action, t);
            // t <- t+1
            t = t + 1;
            // return action
            return action;
        }

        /**
         * Returns a sequence of actions using breadth-first graph search.
         *
         * @param goals
         *            a set of squares; try to plan a route to one of them
         * @param allowed
         *            a set of squares that can form part of the route
         *
         * @return the shortest sequence of actions that the agent has to do to
         *         reach a goal from the current position, empty if the agent is
         *         already in a goal room or if there is no route.
         */
        public List<WumpusAction> planRouteToRooms(ISet<Room> goals, ISet<Room> allowed)
        {
            LinkedHashSet<AgentPosition> goalPositions = new LinkedHashSet<AgentPosition>();
            foreach (Room goalRoom in goals)
            {
                int x = goalRoom.getX();
                int y = goalRoom.getY();
                foreach (AgentPosition.Orientation orientation in AgentPosition.Orientation.Values)
                {
                    goalPositions.Add(new AgentPosition(x, y, orientation));
                }
            }
            return planRoute(goalPositions, allowed);
        }

        /**
         * Returns a sequence of actions using breadth-first graph search.
         *
         * @param goals
         *            a set of agent positions; try to plan a route to one of
         *            them
         * @param allowed
         *            a set of squares that can form part of the route
         *
         * @return the shortest sequence of actions that the agent has to do to
         *         reach a goal from the current position, empty if the agent is
         *         already in a goal position or if there is no route.
         */
        public List<WumpusAction> planRoute(ISet<AgentPosition> goals, ISet<Room> allowed)
        {
            WumpusCave cave = new WumpusCave(kb.getCaveXDimension(), kb.getCaveYDimension()).setAllowed(allowed);
            Problem problem = new Problem(currentPosition, WumpusFunctions.createActionsFunction(cave),
                    WumpusFunctions.createResultFunction(cave), WumpusFunctions.createGoalTest(goals));
            List<aima.core.agent.Action> actions = new AStarSearch(new GraphSearch(), new ManhattanDistanceToGoals(goals)).search(problem);

            // Note: a route to the current position is the single NoOp action,
            // and a failure is the empty list
            return actions.OfType<WumpusAction>().ToList();
        }

        /**
         * @param possibleWumpus
         *            a set of squares where we don't know that there isn't the
         *            wumpus.
         * @param allowed
         *            a set of squares that can form part of the route
         *
         * @return the sequence of actions to reach the nearest square that is in
         *         line with a possible wumpus position, whose last action is a
         *         shot, or the empty sequence if no such square can be reached.
         */
        public List<WumpusAction> planShot(ISet<Room> possibleWumpus, ISet<Room> allowed)
        {
            LinkedHashSet<AgentPosition> shootingPositions = new LinkedHashSet<AgentPosition>();

            foreach (Room room in possibleWumpus)
            {
                int x = room.getX();
                int y = room.getY();

                for (int i = 1; i <= kb.getCaveXDimension(); i++)
                {
                    if (i < x)
                    {
                        shootingPositions.Add(new AgentPosition(i, y, AgentPosition.Orientation.FACING_EAST));
                    }
                    if (i > x)
                    {
                        shootingPositions.Add(new AgentPosition(i, y, AgentPosition.Orientation.FACING_WEST));
                    }
                }
                for (int i = 1; i <= kb.getCaveYDimension(); i++)
                {
                    if (i < y)
                    {
                        shootingPositions.Add(new AgentPosition(x, i, AgentPosition.Orientation.FACING_NORTH));
                    }
                    if (i > y)
                    {
                        shootingPositions.Add(new AgentPosition(x, i, AgentPosition.Orientation.FACING_SOUTH));
                    }
                }
            }

            // Can't have a shooting position from any of the rooms the wumpus
            // could reside
            foreach (Room room in possibleWumpus)
            {
                foreach (AgentPosition.Orientation orientation in AgentPosition.Orientation.Values)
                {
                    shootingPositions.Remove(new AgentPosition(room.getX(), room.getY(), orientation));
                }
            }

            List<WumpusAction> actions = new List<WumpusAction>(planRoute(shootingPositions, allowed));
            // no route to a shooting position, and none to stand on: no shot
            if (actions.Count == 0 && !shootingPositions.Contains(currentPosition))
            {
                return actions;
            }
            actions.Add(WumpusAction.SHOOT);
            return actions;
        }

        public Metrics getMetrics()
        {
            return kb.getMetrics();
        }

        // PRIVATE

        private void enqueueAll(IEnumerable<WumpusAction> actions)
        {
            foreach (WumpusAction a in actions)
            {
                plan.Enqueue(a);
            }
        }
    }

    /// <summary>
    ///     The heuristic of PLAN-ROUTE: the Manhattan distance from a position to the
    ///     nearest goal square, which never overestimates the number of moves.
    /// </summary>
    public class ManhattanDistanceToGoals : HeuristicFunction
    {
        private readonly ISet<AgentPosition> goals;

        public ManhattanDistanceToGoals(ISet<AgentPosition> goals)
        {
            this.goals = goals;
        }

        public double h(object state)
        {
            AgentPosition position = (AgentPosition)state;
            if (goals.Count == 0)
            {
                return 0;
            }
            return goals.Min(g => Math.Abs(g.getX() - position.getX()) + Math.Abs(g.getY() - position.getY()));
        }
    }
}
