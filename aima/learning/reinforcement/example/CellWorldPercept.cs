using aima.core.environment.cellworld;

namespace aima.core.learning.reinforcement.example
{
    /**
     * A percept of the cell world: the cell of the agent and the reward of
     * the cell, its content.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     */
    public class CellWorldPercept : PerceptStateReward<Cell<double>>
    {
        private readonly Cell<double> cell;

        /**
         * @param cell
         *            the cell within the environment that the percept refers
         *            to.
         */
        public CellWorldPercept(Cell<double> cell)
        {
            this.cell = cell;
        }

        public double reward()
        {
            return cell.getContent();
        }

        public Cell<double> state()
        {
            return cell;
        }

        public override String ToString()
        {
            return cell.ToString();
        }
    }
}
