using aima.core.search.local;
using aima.core.util;

namespace aima.core.environment.nqueens
{
    /**
     * A class whose purpose is to provide static utility methods for solving the
     * n-queens problem with genetic algorithms. This includes fitness function,
     * goal test, random creation of individuals and convenience methods for
     * translating between an NQueensBoard representation and the integer list
     * representation used by the GeneticAlgorithm.
     * 
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     */
    public class NQueensGenAlgoUtil
    {
        public static FitnessFunction<int> getFitnessFunction()
        {
            return new NQueensFitnessFunction();
        }

        public static Predicate<Individual<int>> getGoalTest()
        {
            NQueensGoalTest goalTest = new NQueensGoalTest();
            return individual => goalTest.isGoalState(getBoardForIndividual(individual));
        }

        public static Individual<int> generateRandomIndividual(int boardSize, Random random)
        {
            List<int> individualRepresentation = new List<int>();
            for (int i = 0; i < boardSize; i++)
            {
                individualRepresentation.Add(random.Next(boardSize));
            }
            return new Individual<int>(individualRepresentation);
        }

        public static List<int> getFiniteAlphabetForBoardOfSize(int size)
        {
            return Enumerable.Range(0, size).ToList();
        }

        public static NQueensBoard getBoardForIndividual(Individual<int> individual)
        {
            int boardSize = individual.length();
            NQueensBoard board = new NQueensBoard(boardSize);
            for (int i = 0; i < boardSize; i++)
            {
                int pos = individual.getRepresentation()[i];
                board.addQueenAt(new XYLocation(i, pos));
            }
            return board;
        }

        public class NQueensFitnessFunction : FitnessFunction<int>
        {
            public double apply(Individual<int> individual)
            {
                double fitness = 0;
                NQueensBoard board = getBoardForIndividual(individual);
                int boardSize = board.getSize();
                // Calculate the number of non-attacking pairs of queens (refer to
                // AIMA page 117).
                List<XYLocation> qPositions = board.getQueenPositions();
                for (int fromX = 0; fromX < boardSize - 1; fromX++)
                {
                    for (int toX = fromX + 1; toX < boardSize; toX++)
                    {
                        int fromY = qPositions[fromX].getYCoOrdinate();
                        bool nonAttackingPair = true;
                        // Check right beside
                        int toY = fromY;
                        if (board.queenExistsAt(new XYLocation(toX, toY)))
                        {
                            nonAttackingPair = false;
                        }
                        // Check right and above
                        toY = fromY - (toX - fromX);
                        if (toY >= 0 && board.queenExistsAt(new XYLocation(toX, toY)))
                        {
                            nonAttackingPair = false;
                        }
                        // Check right and below
                        toY = fromY + (toX - fromX);
                        if (toY < boardSize && board.queenExistsAt(new XYLocation(toX, toY)))
                        {
                            nonAttackingPair = false;
                        }
                        if (nonAttackingPair)
                        {
                            fitness += 1.0;
                        }
                    }
                }
                return fitness;
            }
        }
    }
}
