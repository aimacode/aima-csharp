using System.Text;
using aima.core.util;

namespace aima.core.environment.nqueens
{
    /**
     * Represents a quadratic board with a matrix of squares on which queens can be
     * placed (only one per square) and moved.
     * 
     * @author Donato Meoli
     * @author Ravi Mohan
     * @author Ruediger Lunde
     */
    public class NQueensBoard
    {
        /** Parameters for initialization. */
        public enum Config
        {
            EMPTY, QUEENS_IN_FIRST_ROW, QUEEN_IN_EVERY_COL
        }

        /**
         * X (first index, col) increases left to right with zero based index, Y
         * (second index, row) increases top to bottom with zero based index. A
         * queen at position (x, y) is indicated by value true.
         */
        private readonly bool[,] squares;
        private readonly int size;

        /**
         * Creates a board with <code>size</code> rows and size columns. Column and
         * row indices start with 0.
         */
        public NQueensBoard(int size)
        {
            this.size = size;
            squares = new bool[size, size];
        }

        /**
         * Creates a board with <code>size</code> rows and size columns, which is
         * initially empty or contains some queens; random placements are drawn
         * from the given random number generator.
         */
        public NQueensBoard(int size, Config config, Random random) : this(size)
        {
            if (config == Config.QUEENS_IN_FIRST_ROW)
            {
                for (int col = 0; col < size; col++)
                {
                    addQueenAt(new XYLocation(col, 0));
                }
            }
            else if (config == Config.QUEEN_IN_EVERY_COL)
            {
                for (int col = 0; col < size; col++)
                {
                    addQueenAt(new XYLocation(col, random.Next(size)));
                }
            }
        }

        public NQueensBoard(int size, Config config) : this(size, config, new Random())
        {

        }

        public int getSize()
        {
            return size;
        }

        public void clear()
        {
            Array.Clear(squares);
        }

        public void setQueensAt(List<XYLocation> locations)
        {
            clear();
            foreach (XYLocation l in locations)
            {
                addQueenAt(l);
            }
        }

        /** Column and row indices start with 0! */
        public void addQueenAt(XYLocation l)
        {
            squares[l.getXCoOrdinate(), l.getYCoOrdinate()] = true;
        }

        public void removeQueenFrom(XYLocation l)
        {
            squares[l.getXCoOrdinate(), l.getYCoOrdinate()] = false;
        }

        /**
         * Moves the queen in the specified column (x-value of <code>l</code>) to
         * the specified row (y-value of <code>l</code>). The action assumes a
         * complete-state formulation of the n-queens problem.
         */
        public void moveQueenTo(XYLocation l)
        {
            for (int row = 0; row < size; row++)
            {
                squares[l.getXCoOrdinate(), row] = false;
            }
            squares[l.getXCoOrdinate(), l.getYCoOrdinate()] = true;
        }

        public void moveQueen(XYLocation from, XYLocation to)
        {
            if (queenExistsAt(from) && !queenExistsAt(to))
            {
                removeQueenFrom(from);
                addQueenAt(to);
            }
        }

        public bool queenExistsAt(XYLocation l)
        {
            return queenExistsAt(l.getXCoOrdinate(), l.getYCoOrdinate());
        }

        private bool queenExistsAt(int x, int y)
        {
            return squares[x, y];
        }

        public int getNumberOfQueensOnBoard()
        {
            int count = 0;
            foreach (bool b in squares)
            {
                if (b)
                {
                    count++;
                }
            }
            return count;
        }

        public List<XYLocation> getQueenPositions()
        {
            List<XYLocation> result = new List<XYLocation>();
            for (int col = 0; col < size; col++)
            {
                for (int row = 0; row < size; row++)
                {
                    if (queenExistsAt(col, row))
                    {
                        result.Add(new XYLocation(col, row));
                    }
                }
            }
            return result;
        }

        public int getNumberOfAttackingPairs()
        {
            return getQueenPositions().Sum(l => getNumberOfAttacksOn(l)) / 2;
        }

        public int getNumberOfAttacksOn(XYLocation l)
        {
            int x = l.getXCoOrdinate();
            int y = l.getYCoOrdinate();
            return numberOfHorizontalAttacksOn(x, y) + numberOfVerticalAttacksOn(x, y)
                + numberOfDiagonalAttacksOn(x, y);
        }

        public bool isSquareUnderAttack(XYLocation l)
        {
            return getNumberOfAttacksOn(l) > 0;
        }

        private int numberOfHorizontalAttacksOn(int x, int y)
        {
            int result = 0;
            for (int col = 0; col < size; col++)
            {
                if (queenExistsAt(col, y) && col != x)
                {
                    result++;
                }
            }
            return result;
        }

        private int numberOfVerticalAttacksOn(int x, int y)
        {
            int result = 0;
            for (int row = 0; row < size; row++)
            {
                if (queenExistsAt(x, row) && row != y)
                {
                    result++;
                }
            }
            return result;
        }

        private int numberOfDiagonalAttacksOn(int x, int y)
        {
            int result = 0;
            int col;
            int row;
            // forward up diagonal
            for (col = x + 1, row = y - 1; col < size && row > -1; col++, row--)
            {
                if (queenExistsAt(col, row))
                {
                    result++;
                }
            }
            // forward down diagonal
            for (col = x + 1, row = y + 1; col < size && row < size; col++, row++)
            {
                if (queenExistsAt(col, row))
                {
                    result++;
                }
            }
            // backward up diagonal
            for (col = x - 1, row = y - 1; col > -1 && row > -1; col--, row--)
            {
                if (queenExistsAt(col, row))
                {
                    result++;
                }
            }
            // backward down diagonal
            for (col = x - 1, row = y + 1; col > -1 && row < size; col--, row++)
            {
                if (queenExistsAt(col, row))
                {
                    result++;
                }
            }
            return result;
        }

        public override int GetHashCode()
        {
            int result = 0;
            for (int col = 0; col < size; col++)
            {
                for (int row = 0; row < size; row++)
                {
                    if (queenExistsAt(col, row))
                    {
                        result = 17 * result + 7 * col + row;
                    }
                }
            }
            return result;
        }

        public override bool Equals(Object o)
        {
            if (o is NQueensBoard aBoard && GetType() == o.GetType() && size == aBoard.size)
            {
                for (int col = 0; col < size; col++)
                {
                    for (int row = 0; row < size; row++)
                    {
                        if (queenExistsAt(col, row) != aBoard.queenExistsAt(col, row))
                        {
                            return false;
                        }
                    }
                }
                return true;
            }
            return false;
        }

        public override String ToString()
        {
            StringBuilder builder = new StringBuilder();
            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    builder.Append(queenExistsAt(col, row) ? 'Q' : '-');
                }
                builder.Append('\n');
            }
            return builder.ToString();
        }
    }
}
