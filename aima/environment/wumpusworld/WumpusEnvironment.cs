using aima.core.agent;
using aima.core.agent.impl;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 236.<br>
     * <br>
     * Implementation of the Wumpus World environment, in which agents perceive
     * a stench next to the wumpus, a breeze next to a pit, a glitter where the
     * gold is, a bump when they walk into a wall and a scream when the wumpus
     * is killed; an agent dies if it enters a room with a pit or with the
     * living wumpus, and leaves the cave when it climbs out.
     *
     * @author Donato Meoli
     * @author Ruediger Lunde
     */
    public class WumpusEnvironment : AbstractEnvironment
    {
        private readonly WumpusCave cave;
        private bool wumpusAlive = true;
        private bool isGoldGrabbed;
        private readonly Dictionary<Agent, AgentPosition> agentPositions = new Dictionary<Agent, AgentPosition>();
        private readonly HashSet<Agent> bumpedAgents = new HashSet<Agent>();
        private readonly HashSet<Agent> agentsWithoutArrow = new HashSet<Agent>();
        private Agent agentJustKillingWumpus;

        public WumpusEnvironment(WumpusCave cave)
        {
            this.cave = cave;
        }

        public WumpusCave getCave()
        {
            return cave;
        }

        public bool isWumpusAlive()
        {
            return wumpusAlive;
        }

        public bool isGoalGrabbed()
        {
            return isGoldGrabbed;
        }

        /**
         * @return the position of the agent, which is the start of the cave
         *         until the agent acts.
         */
        public AgentPosition getAgentPosition(Agent agent)
        {
            return agentPositions.GetValueOrDefault(agent, cave.getStart());
        }

        public override EnvironmentState getCurrentState()
        {
            return null;
        }

        public override EnvironmentState executeAction(Agent agent, aima.core.agent.Action action)
        {
            bumpedAgents.Remove(agent);
            if (agent == agentJustKillingWumpus)
            {
                agentJustKillingWumpus = null;
            }
            AgentPosition pos = getAgentPosition(agent);
            if (action == WumpusAction.FORWARD)
            {
                AgentPosition newPos = cave.moveForward(pos);
                agentPositions[agent] = newPos;
                if (newPos.Equals(pos))
                {
                    bumpedAgents.Add(agent);
                }
                else if (cave.isPit(newPos.getRoom()) || newPos.getRoom().Equals(cave.getWumpus()) && wumpusAlive)
                {
                    agent.setAlive(false);
                }
            }
            else if (action == WumpusAction.TURN_LEFT)
            {
                agentPositions[agent] = cave.turnLeft(pos);
            }
            else if (action == WumpusAction.TURN_RIGHT)
            {
                agentPositions[agent] = cave.turnRight(pos);
            }
            else if (action == WumpusAction.GRAB)
            {
                if (!isGoldGrabbed && pos.getRoom().Equals(cave.getGold()))
                {
                    isGoldGrabbed = true;
                }
            }
            else if (action == WumpusAction.SHOOT)
            {
                if (!agentsWithoutArrow.Contains(agent) && isAgentFacingWumpus(pos))
                {
                    wumpusAlive = false;
                    agentsWithoutArrow.Add(agent);
                    agentJustKillingWumpus = agent;
                }
            }
            else if (action == WumpusAction.CLIMB)
            {
                agent.setAlive(false);
            }
            return getCurrentState();
        }

        public override Percept getPerceptSeenBy(Agent anAgent)
        {
            AgentPosition pos = getAgentPosition(anAgent);
            bool stench = false;
            bool breeze = false;
            List<Room> adjacentRooms = new List<Room>
            {
                new Room(pos.getX() - 1, pos.getY()), new Room(pos.getX() + 1, pos.getY()),
                new Room(pos.getX(), pos.getY() - 1), new Room(pos.getX(), pos.getY() + 1)
            };
            foreach (Room r in adjacentRooms)
            {
                if (r.Equals(cave.getWumpus()))
                {
                    stench = true;
                }
                if (cave.isPit(r))
                {
                    breeze = true;
                }
            }
            bool glitter = pos.getRoom().Equals(cave.getGold());
            bool bump = bumpedAgents.Contains(anAgent);
            bool scream = agentJustKillingWumpus != null;
            return new AgentPercept(stench, breeze, glitter, bump, scream);
        }

        // PRIVATE

        private bool isAgentFacingWumpus(AgentPosition pos)
        {
            Room wumpus = cave.getWumpus();
            if (wumpus == null)
            {
                return false;
            }
            AgentPosition.Orientation orientation = pos.getOrientation();
            if (orientation == AgentPosition.Orientation.FACING_NORTH)
            {
                return pos.getX() == wumpus.getX() && pos.getY() < wumpus.getY();
            }
            if (orientation == AgentPosition.Orientation.FACING_SOUTH)
            {
                return pos.getX() == wumpus.getX() && pos.getY() > wumpus.getY();
            }
            if (orientation == AgentPosition.Orientation.FACING_EAST)
            {
                return pos.getY() == wumpus.getY() && pos.getX() < wumpus.getX();
            }
            if (orientation == AgentPosition.Orientation.FACING_WEST)
            {
                return pos.getY() == wumpus.getY() && pos.getX() > wumpus.getX();
            }
            return false;
        }
    }
}
