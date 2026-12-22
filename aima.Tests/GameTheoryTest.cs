using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.twoply;
using aima.core.gametheory;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class GameTheoryTest
    {
        // the prisoner's dilemma, payoffs as minus the years in prison; 0 =
        // testify, 1 = refuse, indexed [Ali (row)][Bo (column)]
        private static readonly double[][] ALI = { new double[] { -5, 0 }, new double[] { -10, -1 } };
        private static readonly double[][] BO = { new double[] { -5, -10 }, new double[] { 0, -1 } };
        private static readonly double[][] PENNIES1 = { new double[] { 1, -1 }, new double[] { -1, 1 } };
        private static readonly double[][] PENNIES2 = { new double[] { -1, 1 }, new double[] { 1, -1 } };

        private static double[][] G(params double[][] rows)
        {
            return rows;
        }

        private static void AssertClose(double[] expected, double[] actual)
        {
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], actual[i], 9);
            }
        }

        [Fact]
        public void Dominance()
        {
            Assert.True(NormalFormGame.dominates(ALI, 0, 1));
            Assert.False(NormalFormGame.dominates(ALI, 1, 0));
            Assert.Equal(0, NormalFormGame.dominantStrategy(ALI));
            // Bo's strategies are the columns of its matrix
            double[][] boT = { new double[] { -5, 0 }, new double[] { -10, -1 } };
            Assert.Equal(0, NormalFormGame.dominantStrategy(boT));
            Assert.Null(NormalFormGame.dominantStrategy(PENNIES1));
            Assert.True(NormalFormGame.dominates(G(new double[] { 1, 1 }, new double[] { 1, 0 }), 0, 1, false));
            Assert.False(NormalFormGame.dominates(G(new double[] { 1, 1 }, new double[] { 1, 0 }), 0, 1, true));
        }

        [Fact]
        public void IteratedDominance()
        {
            var survivors = NormalFormGame.iteratedDominance(ALI, BO);
            Assert.Equal(new List<int> { 0 }, survivors.rows);
            Assert.Equal(new List<int> { 0 }, survivors.cols);
            survivors = NormalFormGame.iteratedDominance(PENNIES1, PENNIES2);
            Assert.Equal(new List<int> { 0, 1 }, survivors.rows);
            Assert.Equal(new List<int> { 0, 1 }, survivors.cols);
        }

        [Fact]
        public void PureNashEquilibria()
        {
            Assert.Equal(new List<(int, int)> { (0, 0) }, NormalFormGame.pureNashEquilibria(ALI, BO));
            Assert.Empty(NormalFormGame.pureNashEquilibria(PENNIES1, PENNIES2));
            double[][] coordination = { new double[] { 2, 0 }, new double[] { 0, 1 } };
            Assert.Equal(new List<(int, int)> { (0, 0), (1, 1) }, NormalFormGame.pureNashEquilibria(coordination, coordination));
            // the battle of the sexes and the stag hunt
            Assert.Equal(new List<(int, int)> { (0, 0), (1, 1) }, NormalFormGame.pureNashEquilibria(coordination,
                G(new double[] { 1, 0 }, new double[] { 0, 2 })));
            Assert.Equal(new List<(int, int)> { (0, 0), (1, 1) }, NormalFormGame.pureNashEquilibria(
                G(new double[] { 3, 0 }, new double[] { 2, 2 }), G(new double[] { 3, 2 }, new double[] { 0, 2 })));
        }

        [Fact]
        public void MixedNashEquilibria()
        {
            // the prisoner's dilemma: only (testify, testify)
            List<(double[] row, double[] col)> equilibria = NormalFormGame.mixedNashEquilibria(ALI, BO);
            Assert.Single(equilibria);
            AssertClose(new double[] { 1, 0 }, equilibria[0].row);
            AssertClose(new double[] { 1, 0 }, equilibria[0].col);
            // two-finger Morra as a general-sum game, with the payoff of O the
            // negation of that of E: the unique equilibrium is the maximin
            // one, [7/12, 5/12] for both
            double[][] morra = G(new double[] { 2, -3 }, new double[] { -3, 4 });
            equilibria = NormalFormGame.mixedNashEquilibria(morra, morra.Select(r => r.Select(x => -x).ToArray()).ToArray());
            Assert.Single(equilibria);
            AssertClose(new[] { 7.0 / 12, 5.0 / 12 }, equilibria[0].row);
            AssertClose(new[] { 7.0 / 12, 5.0 / 12 }, equilibria[0].col);
            // the coordination game: the two pure equilibria and a mixed one,
            // in which each player is indifferent, 2 y_0 = y_1 and 2 x_0 = x_1
            double[][] A = G(new double[] { 2, 0 }, new double[] { 0, 1 });
            equilibria = NormalFormGame.mixedNashEquilibria(A, A);
            Assert.Equal(3, equilibria.Count);
            Assert.Equal(new double[] { 1, 0 }, equilibria[0].row);
            Assert.Equal(new double[] { 1, 0 }, equilibria[0].col);
            Assert.Equal(new double[] { 0, 1 }, equilibria[1].row);
            Assert.Equal(new double[] { 0, 1 }, equilibria[1].col);
            AssertClose(new[] { 1.0 / 3, 2.0 / 3 }, equilibria[2].row);
            AssertClose(new[] { 1.0 / 3, 2.0 / 3 }, equilibria[2].col);
            // every equilibrium found is one: no pure deviation pays
            foreach ((double[] x, double[] y) in equilibria)
            {
                double value = Enumerable.Range(0, 2).Sum(i => Enumerable.Range(0, 2).Sum(j => x[i] * A[i][j] * y[j]));
                double bestRow = Enumerable.Range(0, 2).Max(i => Enumerable.Range(0, 2).Sum(j => A[i][j] * y[j]));
                double bestCol = Enumerable.Range(0, 2).Max(j => Enumerable.Range(0, 2).Sum(i => x[i] * A[i][j]));
                Assert.Equal(value, bestRow, 9);
                Assert.Equal(value, bestCol, 9);
            }
        }

        [Fact]
        public void ZeroSumGames()
        {
            // two-finger Morra: value -1/12, both play [7/12, 5/12]
            var morra = NormalFormGame.solveZeroSumGame(G(new double[] { 2, -3 }, new double[] { -3, 4 }));
            Assert.Equal(-1.0 / 12, morra.value, 9);
            AssertClose(new[] { 7.0 / 12, 5.0 / 12 }, morra.rowStrategy);
            AssertClose(new[] { 7.0 / 12, 5.0 / 12 }, morra.colStrategy);

            var pennies = NormalFormGame.solveZeroSumGame(PENNIES1);
            Assert.Equal(0, pennies.value, 9);
            AssertClose(new[] { 0.5, 0.5 }, pennies.rowStrategy);
            AssertClose(new[] { 0.5, 0.5 }, pennies.colStrategy);

            // rock, paper, scissors, fire, water: r = p = s = 1/9, f = w = 1/3
            var rpsfw = NormalFormGame.solveZeroSumGame(G(
                new double[] { 0, -1, 1, -1, 1 },
                new double[] { 1, 0, -1, -1, 1 },
                new double[] { -1, 1, 0, -1, 1 },
                new double[] { 1, 1, 1, 0, -1 },
                new double[] { -1, -1, -1, 1, 0 }));
            Assert.Equal(0, rpsfw.value, 9);
            double[] expected = { 1.0 / 9, 1.0 / 9, 1.0 / 9, 1.0 / 3, 1.0 / 3 };
            AssertClose(expected, rpsfw.rowStrategy);
            AssertClose(expected, rpsfw.colStrategy);

            // a saddle point: row 0 against column 1
            var saddle = NormalFormGame.solveZeroSumGame(G(new double[] { 4, 3 }, new double[] { 2, 1 }));
            Assert.Equal(3, saddle.value, 9);
            AssertClose(new[] { 1.0, 0.0 }, saddle.rowStrategy);
            AssertClose(new[] { 0.0, 1.0 }, saddle.colStrategy);
        }

        // the glove market: players 1 and 2 hold a left glove, player 3 a
        // right one, and a coalition is worth the pairs it can make
        private static double Gloves(ISet<int> coalition)
        {
            int lefts = (coalition.Contains(1) ? 1 : 0) + (coalition.Contains(2) ? 1 : 0);
            int rights = coalition.Contains(3) ? 1 : 0;
            return Math.Min(lefts, rights);
        }

        [Fact]
        public void ShapleyValue()
        {
            CooperativeGame<int> game = new CooperativeGame<int>(new[] { 1, 2, 3 }, Gloves);
            Dictionary<int, double> phi = game.shapleyValue();
            Assert.Equal(1.0 / 6, phi.GetValueOrDefault(1), 9);
            Assert.Equal(1.0 / 6, phi.GetValueOrDefault(2), 9);
            Assert.Equal(2.0 / 3, phi.GetValueOrDefault(3), 9);
            Assert.Equal(game.value(new[] { 1, 2, 3 }), phi.Values.Sum(), 9);
        }

        [Fact]
        public void Core()
        {
            CooperativeGame<int> game = new CooperativeGame<int>(new[] { 1, 2, 3 }, Gloves);
            Assert.True(game.isInCore(new Dictionary<int, double> { { 1, 0 }, { 2, 0 }, { 3, 1 } }));
            // the coalition {2, 3} can make a pair on its own
            Assert.False(game.isInCore(new Dictionary<int, double> { { 1, 0.5 }, { 2, 0 }, { 3, 0.5 } }));
            Assert.False(game.isInCore(new Dictionary<int, double> { { 1, 0 }, { 2, 0 }, { 3, 0.5 } }));
        }

        private static List<List<string>> Ballots(params (int count, string ranking)[] groups)
        {
            List<List<string>> ballots = new List<List<string>>();
            foreach ((int count, string ranking) g in groups)
            {
                for (int i = 0; i < g.count; i++)
                {
                    ballots.Add(g.ranking.Split(' ').ToList());
                }
            }
            return ballots;
        }

        [Fact]
        public void Voting()
        {
            // plurality, Borda and Condorcet disagree on this election
            List<List<string>> election = Ballots((4, "a b c"), (3, "b c a"), (2, "c b a"));
            Assert.Equal("a", SocialChoice.pluralityWinner(election));
            Assert.Equal("b", SocialChoice.bordaWinner(election));
            Assert.True(SocialChoice.condorcetWinner(election, out string winner));
            Assert.Equal("b", winner);
            // Condorcet's paradox: the majority preference is cyclic
            List<List<string>> paradox = Ballots((1, "a b c"), (1, "c a b"), (1, "b c a"));
            Assert.False(SocialChoice.condorcetWinner(paradox, out winner));
        }

        [Fact]
        public void VickreyAuction()
        {
            var result = Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 10), ("b", 8), ("c", 5) });
            Assert.Equal("a", result.winner);
            Assert.Equal(8, result.price);
            // a single bidder pays the reserve price, 0 by default
            Assert.Equal(0, Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 7) }).price);
        }

        [Fact]
        public void VickreyAuctionWithReservePrice()
        {
            Assert.Equal(5, Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 10) }, 5).price);
            // a bid below the reserve price is not taken
            Assert.Null(Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 4) }, 5).winner);
            // the second highest bid is below the reserve price, which the
            // winner pays
            var result = Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 10), ("b", 3) }, 5);
            Assert.Equal("a", result.winner);
            Assert.Equal(5, result.price);
            Assert.Equal(8, Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 10), ("b", 8) }, 5).price);
        }

        [Fact]
        public void ContractNet()
        {
            Dictionary<(string, string), double?> costs = new Dictionary<(string, string), double?>
            {
                { ("painter", "paint"), 10 },
                { ("painter", "wire"), null },
                { ("cheap_painter", "paint"), 7 },
                { ("cheap_painter", "wire"), null },
                { ("electrician", "paint"), null },
                { ("electrician", "wire"), 5 }
            };
            var allocation = Mechanisms.contractNet(new List<string> { "paint", "wire" },
                new List<string> { "painter", "cheap_painter", "electrician" },
                (agent, task) => costs.GetValueOrDefault((agent, task)));
            Assert.Equal(("cheap_painter", 7.0), allocation.GetValueOrDefault("paint"));
            Assert.Equal(("electrician", 5.0), allocation.GetValueOrDefault("wire"));
            var nobody = Mechanisms.contractNet(new List<string> { "fly" }, new List<string> { "painter" },
                (agent, task) => (double?)null);
            Assert.True(nobody.ContainsKey("fly"));
            Assert.Null(nobody.GetValueOrDefault("fly"));
            // with values instead of costs, the highest bid wins
            var values = Mechanisms.contractNet(new List<string> { "paint" }, new List<string> { "painter", "cheap_painter" },
                (agent, task) => costs.GetValueOrDefault((agent, task)), false);
            Assert.Equal(("painter", 10.0), values.GetValueOrDefault("paint"));
        }

        [Fact]
        public void AlternatingOffersBargaining()
        {
            var equal = Mechanisms.alternatingOffersBargaining(0.5, 0.5);
            Assert.Equal(1 / 1.5, equal.shareA, 9);
            Assert.Equal(0.5 / 1.5, equal.shareB, 9);
            var ultimatum = Mechanisms.alternatingOffersBargaining(0, 0);
            Assert.Equal(1, ultimatum.shareA, 9);
            Assert.Equal(0, ultimatum.shareB, 9);
            var patient = Mechanisms.alternatingOffersBargaining(0.9, 0.5);
            Assert.True(patient.shareA > patient.shareB);
            Assert.Equal(1, patient.shareA + patient.shareB, 9);
        }

        [Fact]
        public void EdgeCases()
        {
            // a single strategy for each player
            double[][] one = { new double[] { -2 } };
            Assert.Equal(0, NormalFormGame.dominantStrategy(one));
            Assert.Equal(new List<(int, int)> { (0, 0) }, NormalFormGame.pureNashEquilibria(one, one));
            var survivors = NormalFormGame.iteratedDominance(one, one);
            Assert.Equal(new List<int> { 0 }, survivors.rows);
            Assert.Equal(new List<int> { 0 }, survivors.cols);
            var solution = NormalFormGame.solveZeroSumGame(one);
            Assert.Equal(-2, solution.value, 9);
            AssertClose(new[] { 1.0 }, solution.rowStrategy);
            AssertClose(new[] { 1.0 }, solution.colStrategy);

            // ties: identical strategies dominate neither strongly nor
            // weakly, and every profile is an equilibrium
            double[][] flat = { new double[] { 1, 1 }, new double[] { 1, 1 } };
            Assert.False(NormalFormGame.dominates(flat, 0, 1));
            Assert.False(NormalFormGame.dominates(flat, 0, 1, false));
            Assert.Null(NormalFormGame.dominantStrategy(flat, false));
            Assert.Equal(4, NormalFormGame.pureNashEquilibria(flat, flat).Count);
            Assert.Equal(1, NormalFormGame.solveZeroSumGame(flat).value, 9);

            // a tie in an auction: the first of the highest bidders wins and
            // pays the tied bid
            var tie = Mechanisms.vickreyAuction(new List<(string, double)> { ("a", 5), ("b", 5), ("c", 1) });
            Assert.Equal("a", tie.winner);
            Assert.Equal(5, tie.price);

            // a single ballot elects its first choice by every rule, while two
            // opposite ballots have no Condorcet winner
            List<List<string>> single = Ballots((1, "a b c"));
            Assert.Equal("a", SocialChoice.pluralityWinner(single));
            Assert.Equal("a", SocialChoice.bordaWinner(single));
            Assert.True(SocialChoice.condorcetWinner(single, out string winner));
            Assert.Equal("a", winner);
            Assert.False(SocialChoice.condorcetWinner(Ballots((1, "a b"), (1, "b a")), out winner));

            // a single player receives the value of its coalition
            CooperativeGame<int> alone = new CooperativeGame<int>(new[] { 1 }, c => 3.0 * c.Count);
            Assert.Equal(3, alone.shapleyValue()[1], 9);
            Assert.True(alone.isInCore(new Dictionary<int, double> { { 1, 3 } }));

            // with no agents a task is not allocated
            var nobody = Mechanisms.contractNet(new List<string> { "paint" }, new List<string>(), (agent, task) => (double?)1.0);
            Assert.Null(nobody["paint"]);
        }

        [Fact]
        public void IteratedDominanceOnTies()
        {
            // identical strategies dominate each other neither strongly nor
            // weakly, so all of them survive
            double[][] flat = { new double[] { 1, 1 }, new double[] { 1, 1 } };
            foreach (bool strongly in new[] { true, false })
            {
                var survivors = NormalFormGame.iteratedDominance(flat, flat, strongly);
                Assert.Equal(new List<int> { 0, 1 }, survivors.rows);
                Assert.Equal(new List<int> { 0, 1 }, survivors.cols);
            }
            // a row equal to another in one column and worse in the other is
            // removed only by weak dominance
            double[][] rows = { new double[] { 1, 1 }, new double[] { 1, 0 } };
            Assert.Equal(new List<int> { 0, 1 }, NormalFormGame.iteratedDominance(rows, flat).rows);
            var weak = NormalFormGame.iteratedDominance(rows, flat, false);
            Assert.Equal(new List<int> { 0 }, weak.rows);
            Assert.Equal(new List<int> { 0, 1 }, weak.cols);
        }

        [Fact]
        public void ShapleyValueAndCoreOfAGameWorthNothing()
        {
            CooperativeGame<int> zero = new CooperativeGame<int>(new[] { 1, 2, 3 }, c => 0.0);
            Dictionary<int, double> phi = zero.shapleyValue();
            Assert.All(new[] { 1, 2, 3 }, p => Assert.Equal(0.0, phi[p], 9));
            Assert.True(zero.isInCore(phi));
            Assert.False(zero.isInCore(new Dictionary<int, double> { { 1, 1 }, { 2, -1 }, { 3, 0 } }));
        }

        [Fact]
        public void TheMajorityGameHasAnEmptyCore()
        {
            // any two of three players win 1: whatever the division of 1, some
            // pair receives less than 1, so no payoff is in the core
            CooperativeGame<int> majority = new CooperativeGame<int>(new[] { 1, 2, 3 }, c => c.Count >= 2 ? 1.0 : 0.0);
            Dictionary<int, double> phi = majority.shapleyValue();
            Assert.All(new[] { 1, 2, 3 }, p => Assert.Equal(1.0 / 3, phi[p], 9));
            Assert.False(majority.isInCore(phi));
            Assert.False(majority.isInCore(new Dictionary<int, double> { { 1, 0.5 }, { 2, 0.5 }, { 3, 0 } }));
            Assert.False(majority.isInCore(new Dictionary<int, double> { { 1, 1 }, { 2, 0 }, { 3, 0 } }));
        }

        [Fact]
        public void CorePoint()
        {
            // in the glove market the core is the single point that gives
            // everything to 3
            CooperativeGame<int> gloves = new CooperativeGame<int>(new[] { 1, 2, 3 }, Gloves);
            Dictionary<int, double> x = gloves.corePoint();
            Assert.Equal(0.0, x[1], 9);
            Assert.Equal(0.0, x[2], 9);
            Assert.Equal(1.0, x[3], 9);
            Assert.True(gloves.isInCore(x));
            Assert.False(gloves.isCoreEmpty());
            // in the majority game some pair always gets less than 1, so the
            // core is empty
            CooperativeGame<int> majority = new CooperativeGame<int>(new[] { 1, 2, 3 }, c => c.Count >= 2 ? 1.0 : 0.0);
            Assert.Null(majority.corePoint());
            Assert.True(majority.isCoreEmpty());
            // a superadditive game with a large core: the point found is in it
            CooperativeGame<char> square = new CooperativeGame<char>("abc", c => c.Count * c.Count);
            Assert.True(square.isInCore(square.corePoint()));
        }

        // the game tree of the two-player zero-sum game of Figure 5.2, in the
        // form of backwardInduction, with the actions named by the nodes they
        // lead to
        private static GameTree<string> AsTree(TwoPlyGame game, TwoPlyGameState state)
        {
            if (game.isTerminal(state))
            {
                double u = game.getUtility(state, TwoPlyGame.MAX);
                return GameTree<string>.leaf(u, -u);
            }
            int player = game.getPlayer(state) == TwoPlyGame.MAX ? 0 : 1;
            return GameTree<string>.decision(player, game.getActions(state)
                .Select(a => (a.getToLocation(), AsTree(game, game.getResult(state, a)))).ToArray());
        }

        [Fact]
        public void BackwardInduction()
        {
            // [Figure 5.2] on a zero-sum game backward induction is minimax:
            // MAX plays a1 (to B) for the value 3, and MIN answers b1 (to E),
            // c1 (to H) and d3 (to M)
            TwoPlyGame game = new TwoPlyGame();
            var (payoffs, strategy) = ExtensiveFormGame.backwardInduction(AsTree(game, game.getInitialState()));
            Assert.Equal(new double[] { 3, -3 }, payoffs);
            Assert.Equal(4, strategy.Count);
            Assert.Equal("B", strategy[new string[0]]);
            Assert.Equal("E", strategy[new[] { "B" }]);
            Assert.Equal("H", strategy[new[] { "C" }]);
            Assert.Equal("M", strategy[new[] { "D" }]);
            // the prisoner's dilemma played in turn, Ali first: refusing never
            // pays
            GameTree<string> tree = GameTree<string>.decision(0,
                ("testify", GameTree<string>.decision(1,
                    ("testify", GameTree<string>.leaf(-5, -5)), ("refuse", GameTree<string>.leaf(0, -10)))),
                ("refuse", GameTree<string>.decision(1,
                    ("testify", GameTree<string>.leaf(-10, 0)), ("refuse", GameTree<string>.leaf(-1, -1)))));
            (payoffs, strategy) = ExtensiveFormGame.backwardInduction(tree);
            Assert.Equal(new double[] { -5, -5 }, payoffs);
            Assert.Equal(3, strategy.Count);
            Assert.Equal("testify", strategy[new string[0]]);
            Assert.Equal("testify", strategy[new[] { "testify" }]);
            Assert.Equal("testify", strategy[new[] { "refuse" }]);
            // a leaf is its own solution
            (payoffs, strategy) = ExtensiveFormGame.backwardInduction(GameTree<string>.leaf(1, 2));
            Assert.Equal(new double[] { 1, 2 }, payoffs);
            Assert.Empty(strategy);
        }

        [Fact]
        public void ContractNetBreaksTiesInFavourOfTheFirstAgent()
        {
            var agents = new List<string> { "first", "second" };
            var costs = Mechanisms.contractNet(new List<string> { "paint" }, agents, (agent, task) => (double?)3.0);
            Assert.Equal(("first", 3.0), costs["paint"].Value);
            var values = Mechanisms.contractNet(new List<string> { "paint" }, agents, (agent, task) => (double?)3.0, false);
            Assert.Equal(("first", 3.0), values["paint"].Value);
        }

        [Fact]
        public void NoBidsAndNoBallots()
        {
            // no bids: nothing is sold
            var auction = Mechanisms.vickreyAuction(new List<(string, double)>());
            Assert.Null(auction.winner);
            Assert.Equal(0, auction.price);
            // no ballots: nobody is elected
            var none = new List<List<string>>();
            Assert.Null(SocialChoice.pluralityWinner(none));
            Assert.Null(SocialChoice.bordaWinner(none));
            Assert.False(SocialChoice.condorcetWinner(none, out string winner));
            Assert.Null(winner);
        }

        [Fact]
        public void VotingTiesGoToTheCandidateMetFirst()
        {
            // one vote each, and equal Borda scores: the first candidate in
            // the ballots wins under both rules
            List<List<string>> tie = Ballots((1, "a b"), (1, "b a"));
            Assert.Equal("a", SocialChoice.pluralityWinner(tie));
            Assert.Equal("a", SocialChoice.bordaWinner(tie));
            Assert.Equal("b", SocialChoice.pluralityWinner(Ballots((1, "b a"), (1, "a b"))));
        }
    }
}
