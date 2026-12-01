namespace aima.core.util
{
    /**
     * Note: If looking at a rectangle - the coordinate (x=0, y=0) will be the top
     * left hand corner. This corresponds with Java's AWT coordinate system.
     * 
     * @author Shobhit Lamba
     * @author Ravi Mohan
     * @author Mike Stampone
     */
    public class XYLocation
    {
        public enum Direction
        {
            North, South, East, West
        };

        int xCoOrdinate, yCoOrdinate;

        /**
         * Constructs and initializes a location at the specified (<em>x</em>,
         * <em>y</em>) location in the coordinate space.
         * 
         * @param x
         *            the x coordinate
         * @param y
         *            the y coordinate
         */
        public XYLocation(int x, int y)
        {
            xCoOrdinate = x;
            yCoOrdinate = y;
        }

        /**
         * Returns the X coordinate of the location in integer precision.
         * 
         * @return the X coordinate of the location in double precision.
         */
        public int getXCoOrdinate()
        {
            return xCoOrdinate;
        }

        public int getYCoOrdinate()
        {
            return yCoOrdinate;
        }

        /**
         * Returns the location one unit left of this location.
         * 
         * @return the location one unit left of this location.
         */
        public XYLocation west()
        {
            return new XYLocation(xCoOrdinate - 1, yCoOrdinate);
        }

        /**
         * Returns the location one unit right of this location.
         * 
         * @return the location one unit right of this location.
         */
        public XYLocation east()
        {
            return new XYLocation(xCoOrdinate + 1, yCoOrdinate);
        }

        /**
         * Returns the location one unit ahead of this location.
         * 
         * @return the location one unit ahead of this location.
         */
        public XYLocation north()
        {
            return new XYLocation(xCoOrdinate, yCoOrdinate - 1);
        }

        /**
         * Returns the location one unit behind, this location.
         * 
         * @return the location one unit behind this location.
         */
        public XYLocation south()
        {
            return new XYLocation(xCoOrdinate, yCoOrdinate + 1);
        }

        /**
         * Returns the location one unit left of this location.
         * 
         * @return the location one unit left of this location.
         */
        public XYLocation left()
        {
            return west();
        }

        /**
         * Returns the location one unit right of this location.
         * 
         * @return the location one unit right of this location.
         */
        public XYLocation right()
        {
            return east();
        }

        /**
         * Returns the location one unit above this location.
         * 
         * @return the location one unit above this location.
         */
        public XYLocation up()
        {
            return north();
        }

        /**
         * Returns the location one unit below this location.
         * 
         * @return the location one unit below this location.
         */
        public XYLocation down()
        {
            return south();
        }

        /**
         * Returns the location one unit from this location in the specified
         * direction.
         * 
         * @return the location one unit from this location in the specified
         *         direction.
         */
        public XYLocation locationAt(Direction direction)
        {
            if (direction.Equals(Direction.North))
            {
                return north();
            }
            if (direction.Equals(Direction.South))
            {
                return south();
            }
            if (direction.Equals(Direction.East))
            {
                return east();
            }
            if (direction.Equals(Direction.West))
            {
                return west();
            }
            else
            {
                throw new SystemException("Unknown direction " + direction);
            }
        }

        public override bool Equals(object o)
        {
            if (null == o || !(o is XYLocation))
            {
                return base.Equals(o);
            }
            XYLocation anotherLoc = (XYLocation)o;
            return ((anotherLoc.getXCoOrdinate() == xCoOrdinate) && (anotherLoc
                    .getYCoOrdinate() == yCoOrdinate));
        }

        public override string ToString()
        {
            return " ( " + xCoOrdinate + " , " + yCoOrdinate + " ) ";
        }

        public override int GetHashCode()
        {
            int result = 17;
            result = 37 * result + xCoOrdinate;
            result = 43 * result + yCoOrdinate;
            return result;
        }
    }
}
