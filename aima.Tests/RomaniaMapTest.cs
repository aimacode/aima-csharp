using aima.core.environment.map;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class RomaniaMapTest
    {
        private readonly SimplifiedRoadMapOfPartOfRomania map = new SimplifiedRoadMapOfPartOfRomania();

        [Fact]
        public void LinkedCitiesHaveTheirRoadDistance()
        {
            Assert.Equal(140.0, map.getDistance(SimplifiedRoadMapOfPartOfRomania.ARAD, SimplifiedRoadMapOfPartOfRomania.SIBIU));
            Assert.Equal(140.0, map.getDistance(SimplifiedRoadMapOfPartOfRomania.SIBIU, SimplifiedRoadMapOfPartOfRomania.ARAD));
            Assert.Equal(211.0, map.getDistance(SimplifiedRoadMapOfPartOfRomania.FAGARAS, SimplifiedRoadMapOfPartOfRomania.BUCHAREST));
        }

        [Fact]
        public void UnlinkedCitiesHaveNoDistance()
        {
            Assert.Null(map.getDistance(SimplifiedRoadMapOfPartOfRomania.ARAD, SimplifiedRoadMapOfPartOfRomania.BUCHAREST));
        }
    }
}
