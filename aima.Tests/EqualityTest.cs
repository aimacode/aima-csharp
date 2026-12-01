using System.Collections.Generic;
using aima.core.environment.eightpuzzle;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class EqualityTest
    {
        [Fact]
        public void EqualBoardsAreOneStateInASet()
        {
            var a = new EightPuzzleBoard(new[] { 1, 2, 5, 3, 4, 0, 6, 7, 8 });
            var b = new EightPuzzleBoard(new[] { 1, 2, 5, 3, 4, 0, 6, 7, 8 });
            Assert.Equal(a, b);
            Assert.Single(new HashSet<EightPuzzleBoard> { a, b });
        }

        [Fact]
        public void LocationsAndPairsCompareByValue()
        {
            Assert.Equal(new XYLocation(2, 3), new XYLocation(2, 3));
            Assert.Equal(new XYLocation(2, 3).GetHashCode(), new XYLocation(2, 3).GetHashCode());
            var d = new Dictionary<Pair<string, string>, int> { [new Pair<string, string>("A", "B")] = 1 };
            Assert.True(d.ContainsKey(new Pair<string, string>("A", "B")));
        }

        [Fact]
        public void TripletsDifferingOnlyInTheThirdElementDiffer()
        {
            Assert.NotEqual(new Triplet<int, int, int>(1, 2, 3), new Triplet<int, int, int>(1, 2, 4));
        }
    }
}
