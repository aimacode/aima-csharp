using System.Collections.Generic;
using aima.core.environment.cellworld;
using aima.core.probability.mdp;
using aima.core.probability.mdp.impl;

namespace aima.core.probability.example
{
    /**
     * The Markov decision processes of the examples of the book.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class MDPFactory
    {
        /**
         * @param cw
         *            the cell world of Figure 17.1.
         * @return the MDP of the 4 x 3 world of Figure 17.1, whose utilities
         *         are those of Figure 17.3.
         */
        public static MarkovDecisionProcess<Cell<double>, CellWorldAction> createMDPForFigure17_3(CellWorld<double> cw)
        {
            return new MDP<Cell<double>, CellWorldAction>(cw.getCells(), cw.getCellAt(1, 1),
                createActionsFunctionForFigure17_1(cw), createTransitionProbabilityFunctionForFigure17_1(cw),
                createRewardFunctionForFigure17_1());
        }

        /**
         * @param cw
         *            the cell world of Figure 17.1.
         * @return the actions of a cell: all of them, except in the terminal
         *         states (4, 3) and (4, 2), which have none.
         */
        public static System.Func<Cell<double>, ISet<CellWorldAction>> createActionsFunctionForFigure17_1(CellWorld<double> cw)
        {
            HashSet<Cell<double>> terminals = new HashSet<Cell<double>> { cw.getCellAt(4, 3), cw.getCellAt(4, 2) };
            ISet<CellWorldAction> all = CellWorldAction.actionObjects();
            ISet<CellWorldAction> none = new HashSet<CellWorldAction>();
            return s => terminals.Contains(s) ? none : all;
        }

        /**
         * Figure 17.1 (b), the transition model of the environment: the
         * intended outcome occurs with probability 0.8, but with probability
         * 0.2 the agent moves at right angles to the intended direction. A
         * collision with a wall results in no movement.
         *
         * @param cw
         *            the cell world of Figure 17.1.
         * @return P(s' | s, a), as a function of (s', s, a).
         */
        public static System.Func<Cell<double>, Cell<double>, CellWorldAction, double> createTransitionProbabilityFunctionForFigure17_1(CellWorld<double> cw)
        {
            double[] distribution = new double[] { 0.8, 0.1, 0.1 };
            return (sDelta, s, a) =>
            {
                // the three possible outcomes of the planned action
                List<Cell<double>> outcomes = new List<Cell<double>>
                {
                    cw.result(s, a),
                    cw.result(s, new CellWorldAction(a.getFirstRightAngledAction())),
                    cw.result(s, new CellWorldAction(a.getSecondRightAngledAction()))
                };
                double prob = 0;
                for (int i = 0; i < outcomes.Count; i++)
                {
                    // the matches are summed, as different outcomes can be
                    // the same cell (e.g. staying in place against a wall)
                    if (sDelta.Equals(outcomes[i]))
                    {
                        prob += distribution[i];
                    }
                }
                return prob;
            };
        }

        /**
         * @return the reward function, which takes the content of the cell as
         *         the reward.
         */
        public static System.Func<Cell<double>, double> createRewardFunctionForFigure17_1()
        {
            return s => s.getContent();
        }
    }
}
