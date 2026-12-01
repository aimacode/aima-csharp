using aima.core.search.framework;
using aima.core.search.framework.problem;

namespace aima.core.environment.tsp
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 3.2.2
     * (3rd Edition: Section 3.2.2, page 74).<br>
     * <br>
     * The traveling salesperson problem, the TravelingSalesman of aima-python: the
     * shortest tour which starts from city 0, visits every city exactly once and
     * returns to city 0. A state is the sequence of the cities visited so far, an
     * action visits a city not yet visited, or city 0 once all the cities are
     * visited, and its cost is the Euclidean distance between the two cities. As
     * a heuristic function it gives the total weight of the minimum spanning tree
     * of the cities not yet visited (the MST heuristic of the exercises of chapter 3), computed with
     * Kruskal's algorithm; this underestimates the cost of the rest of the tour,
     * so it is admissible.
     *
     * @author Donato Meoli
     */
    public class TravelingSalesmanProblem : Problem, ActionsFunction, ResultFunction, GoalTest, StepCostFunction,
        HeuristicFunction
    {
        private readonly double[,] distances;
        private readonly int count;
        private readonly VisitCityAction[] visits;

        /**
         * @param coordinates
         *            the coordinates of the cities, one row (x, y) for each city.
         */
        public TravelingSalesmanProblem(double[,] coordinates)
        {
            count = coordinates.GetLength(0);
            distances = new double[count, count];
            visits = new VisitCityAction[count];
            for (int i = 0; i < count; i++)
            {
                visits[i] = new VisitCityAction(i);
                for (int j = 0; j < count; j++)
                {
                    double dx = coordinates[i, 0] - coordinates[j, 0];
                    double dy = coordinates[i, 1] - coordinates[j, 1];
                    distances[i, j] = Math.Sqrt(dx * dx + dy * dy);
                }
            }
            initialState = new Tour(0);
            actionsFunction = this;
            resultFunction = this;
            goalTest = this;
            stepCostFunction = this;
        }

        /** The number of cities. */
        public int getCount()
        {
            return count;
        }

        /** The distance between two cities. */
        public double getDistance(int city1, int city2)
        {
            return distances[city1, city2];
        }

        /** The total length of the path through the cities of the tour, in order. */
        public double length(Tour tour)
        {
            double total = 0;
            for (int i = 0; i + 1 < tour.getCount(); i++)
            {
                total += distances[tour.getCity(i), tour.getCity(i + 1)];
            }
            return total;
        }

        public HashSet<agent.Action> actions(Object s)
        {
            Tour tour = (Tour)s;
            HashSet<agent.Action> result = new HashSet<agent.Action>();
            if (tour.getCount() == count)
            {
                result.Add(visits[tour.getCity(0)]);
            }
            else if (tour.getCount() < count)
            {
                foreach (int city in unvisited(tour))
                {
                    result.Add(visits[city]);
                }
            }
            return result;
        }

        public Object result(Object s, agent.Action a)
        {
            return ((Tour)s).extend(((VisitCityAction)a).getCity());
        }

        public new bool isGoalState(Object state)
        {
            Tour tour = (Tour)state;
            return tour.getCount() == count + 1 && tour.getCity(0) == tour.getCity(count);
        }

        public double c(Object s, agent.Action a, Object sDelta)
        {
            Tour tour = (Tour)s;
            return distances[tour.getCity(tour.getCount() - 1), ((VisitCityAction)a).getCity()];
        }

        public double h(Object state)
        {
            List<int> cities = unvisited((Tour)state);
            // Kruskal's algorithm on the complete graph of the unvisited cities
            List<(int, int)> edges = new List<(int, int)>();
            foreach (int u in cities)
            {
                foreach (int v in cities)
                {
                    if (u < v)
                    {
                        edges.Add((u, v));
                    }
                }
            }
            edges = edges.OrderBy(e => distances[e.Item1, e.Item2]).ToList();
            int[] parent = new int[count];
            for (int i = 0; i < count; i++)
            {
                parent[i] = i;
            }
            double weight = 0;
            foreach ((int u, int v) in edges)
            {
                int ru = find(parent, u);
                int rv = find(parent, v);
                if (ru != rv)
                {
                    parent[ru] = rv;
                    weight += distances[u, v];
                }
            }
            return weight;
        }

        private List<int> unvisited(Tour tour)
        {
            List<int> cities = new List<int>();
            for (int city = 0; city < count; city++)
            {
                if (!tour.contains(city))
                {
                    cities.Add(city);
                }
            }
            return cities;
        }

        private static int find(int[] parent, int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }
    }

    /** The sequence of the cities visited so far, a state of the {@link TravelingSalesmanProblem}. */
    public class Tour
    {
        private readonly List<int> cities;

        public Tour(params int[] cities)
        {
            this.cities = new List<int>(cities);
        }

        private Tour(List<int> cities)
        {
            this.cities = cities;
        }

        public int getCount()
        {
            return cities.Count;
        }

        public int getCity(int i)
        {
            return cities[i];
        }

        public bool contains(int city)
        {
            return cities.Contains(city);
        }

        /** The tour followed by one more city. */
        public Tour extend(int city)
        {
            List<int> extended = new List<int>(cities);
            extended.Add(city);
            return new Tour(extended);
        }

        public List<int> getCities()
        {
            return new List<int>(cities);
        }

        public override bool Equals(Object obj)
        {
            return obj is Tour other && cities.SequenceEqual(other.cities);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (int city in cities)
            {
                hash = hash * 31 + city;
            }
            return hash;
        }

        public override String ToString()
        {
            return "(" + string.Join(", ", cities) + ")";
        }
    }

    /** The action of visiting a city in the {@link TravelingSalesmanProblem}. */
    public class VisitCityAction : agent.Action
    {
        private readonly int city;

        public VisitCityAction(int city)
        {
            this.city = city;
        }

        public int getCity()
        {
            return city;
        }

        public bool isNoOp()
        {
            return false;
        }

        public override bool Equals(Object obj)
        {
            return obj is VisitCityAction other && city == other.city;
        }

        public override int GetHashCode()
        {
            return city.GetHashCode();
        }

        public override String ToString()
        {
            return "Visit(" + city + ")";
        }
    }
}
