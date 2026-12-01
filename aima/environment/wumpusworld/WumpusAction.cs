namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): page 237.<br>
     * <br>
     * The actions of the agent in the wumpus world: it can move Forward, turn
     * left or right by 90 degrees, Grab the gold, Shoot its only arrow in the
     * direction it is facing, and Climb out of the cave from square [1,1].
     *
     * @author Donato Meoli
     * @author Federico Baron
     * @author Alessandro Daniele
     * @author Ciaran O'Reilly
     */
    public sealed class WumpusAction : aima.core.agent.Action
    {
        public static readonly WumpusAction FORWARD = new WumpusAction("FORWARD", "Forward");
        public static readonly WumpusAction TURN_LEFT = new WumpusAction("TURN_LEFT", "TurnLeft");
        public static readonly WumpusAction TURN_RIGHT = new WumpusAction("TURN_RIGHT", "TurnRight");
        public static readonly WumpusAction GRAB = new WumpusAction("GRAB", "Grab");
        public static readonly WumpusAction SHOOT = new WumpusAction("SHOOT", "Shoot");
        public static readonly WumpusAction CLIMB = new WumpusAction("CLIMB", "Climb");

        public static IEnumerable<WumpusAction> Values
        {
            get
            {
                yield return FORWARD;
                yield return TURN_LEFT;
                yield return TURN_RIGHT;
                yield return GRAB;
                yield return SHOOT;
                yield return CLIMB;
            }
        }

        private readonly String name;
        private readonly String symbol;

        private WumpusAction(String name, String symbol)
        {
            this.name = name;
            this.symbol = symbol;
        }

        /**
         * @return the name of the proposition symbol standing for the action in
         *         the knowledge base of the agent.
         */
        public String getSymbol()
        {
            return symbol;
        }

        public bool isNoOp()
        {
            return false;
        }

        public override String ToString()
        {
            return name;
        }
    }
}
