using aima.core.environment.cellworld;
using aima.core.learning.reinforcement.agent;
using ActionEnum = aima.core.environment.cellworld.CellWorldAction.ActionEnum;

namespace aima.core.learning.reinforcement.example
{
    /**
     * The 4 x 3 world of Figure 17.1 as an environment for the trials of the
     * reinforcement learning agents of chapter 22 (3rd Edition: chapter 21).
     * In each state the actions are Up, Down, Left and Right, except in the
     * terminal states (4, 3) and (4, 2), and each action achieves the
     * intended effect with probability 0.8, but the rest of the time it moves
     * the agent at right angles to the intended direction (0.1 each); moving
     * into a wall leaves the agent where it is. The reward of a cell is its
     * content, -0.04 in the nonterminal cells, +1 and -1 in the terminal
     * ones.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class CellWorldEnvironment
    {
        private readonly CellWorld<double> cellWorld;
        private readonly Cell<double> startingCell;
        private readonly HashSet<Cell<double>> terminals;
        private readonly Random random;

        private static readonly IList<ActionEnum> moves = new List<ActionEnum>
        {
            ActionEnum.Up, ActionEnum.Down, ActionEnum.Left, ActionEnum.Right
        };
        private static readonly IList<ActionEnum> noMoves = new List<ActionEnum>();

        /**
         * @param cellWorld
         *            the cell world.
         * @param startingCell
         *            the cell where the agent starts each trial.
         * @param terminals
         *            the terminal cells, where a trial ends.
         * @param random
         *            the generator used to sample the outcomes of the actions.
         */
        public CellWorldEnvironment(CellWorld<double> cellWorld, Cell<double> startingCell,
                IEnumerable<Cell<double>> terminals, Random random)
        {
            this.cellWorld = cellWorld;
            this.startingCell = startingCell;
            this.terminals = new HashSet<Cell<double>>(terminals);
            this.random = random;
        }

        /**
         * @return the environment of Figure 17.1, with the agent starting each
         *         trial in (1, 1).
         */
        public static CellWorldEnvironment createForFig17_1(Random random)
        {
            CellWorld<double> cw = CellWorldFactory.createCellWorldForFig17_1();
            return new CellWorldEnvironment(cw, cw.getCellAt(1, 1),
                    new List<Cell<double>> { cw.getCellAt(4, 3), cw.getCellAt(4, 2) }, random);
        }

        public CellWorld<double> getCellWorld()
        {
            return cellWorld;
        }

        /**
         * The policy of Figure 17.2 (the optimal policy when the reward of the
         * nonterminal states is -0.04), without actions in the terminal
         * states.
         */
        public Dictionary<Cell<double>, ActionEnum> getPolicyOfFig17_2()
        {
            return new Dictionary<Cell<double>, ActionEnum>
            {
                [cellWorld.getCellAt(1, 1)] = ActionEnum.Up,
                [cellWorld.getCellAt(1, 2)] = ActionEnum.Up,
                [cellWorld.getCellAt(1, 3)] = ActionEnum.Right,
                [cellWorld.getCellAt(2, 1)] = ActionEnum.Left,
                [cellWorld.getCellAt(2, 3)] = ActionEnum.Right,
                [cellWorld.getCellAt(3, 1)] = ActionEnum.Left,
                [cellWorld.getCellAt(3, 2)] = ActionEnum.Up,
                [cellWorld.getCellAt(3, 3)] = ActionEnum.Right,
                [cellWorld.getCellAt(4, 1)] = ActionEnum.Left
            };
        }

        /**
         * @return the actions in a state, none in a terminal state.
         */
        public IList<ActionEnum> actions(Cell<double> s)
        {
            return terminals.Contains(s) ? noMoves : moves;
        }

        /**
         * @return the probability P(s'|s, a) of the transition model.
         */
        public double transitionProbability(Cell<double> sDelta, Cell<double> s, ActionEnum a)
        {
            double probability = 0.0;
            if (terminals.Contains(s))
            {
                return probability;
            }
            CellWorldAction action = new CellWorldAction(a);
            if (sDelta.Equals(cellWorld.result(s, action)))
            {
                probability += 0.8;
            }
            if (sDelta.Equals(cellWorld.result(s, new CellWorldAction(action.getFirstRightAngledAction()))))
            {
                probability += 0.1;
            }
            if (sDelta.Equals(cellWorld.result(s, new CellWorldAction(action.getSecondRightAngledAction()))))
            {
                probability += 0.1;
            }
            return probability;
        }

        /**
         * Samples the outcome of an action in a state from the transition
         * model.
         */
        public Cell<double> execute(Cell<double> s, ActionEnum a)
        {
            CellWorldAction action = new CellWorldAction(a);
            double probabilityChoice = random.NextDouble();
            if (probabilityChoice < 0.8)
            {
                return cellWorld.result(s, action);
            }
            if (probabilityChoice < 0.9)
            {
                return cellWorld.result(s, new CellWorldAction(action.getFirstRightAngledAction()));
            }
            return cellWorld.result(s, new CellWorldAction(action.getSecondRightAngledAction()));
        }

        /**
         * Executes a trial: the agent starts in the starting cell and acts
         * until it returns no action, in a terminal state.
         *
         * @return the number of actions executed.
         */
        public int executeTrial(ReinforcementAgent<Cell<double>, ActionEnum> agent)
        {
            Cell<double> s = startingCell;
            int steps = 0;
            ActionEnum? a = agent.act(new CellWorldPercept(s));
            while (a.HasValue)
            {
                s = execute(s, a.Value);
                steps++;
                a = agent.act(new CellWorldPercept(s));
            }
            return steps;
        }

        /**
         * Executes n trials.
         */
        public void executeTrials(ReinforcementAgent<Cell<double>, ActionEnum> agent, int n)
        {
            for (int i = 0; i < n; i++)
            {
                executeTrial(agent);
            }
        }
    }
}
