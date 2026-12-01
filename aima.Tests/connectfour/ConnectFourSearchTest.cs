using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using aima.core.environment.connectfour;
using aima.core.search.adversarial;
using Xunit;

namespace aima.test.connectfour
{
    /// <summary>
    ///     The adversarial searches playing Connect Four. The standard board is far too large
    ///     for a complete search, so the iterative deepening searches are used on it, with a
    ///     depth or time limit and the default EVAL; the complete searches are checked on the
    ///     small 4x4 board.
    /// </summary>
    /// @author Federico Stella
    public class ConnectFourSearchTest
    {
        private const string ITERATIVE_DEEPENING_MINIMAX = "IterativeDeepeningMinimaxSearch";
        private const string ITERATIVE_DEEPENING_ALPHA_BETA = "IterativeDeepeningAlphaBetaSearch";

        private readonly ConnectFourGame game = new ConnectFourGame();
        private readonly ConnectFourGame small = new ConnectFourGame(4, 4);

        public static IEnumerable<object[]> IterativeDeepeningSearches()
        {
            yield return new object[] { ITERATIVE_DEEPENING_MINIMAX };
            yield return new object[] { ITERATIVE_DEEPENING_ALPHA_BETA };
        }

        private static AdversarialSearch<ConnectFourState, int> create(string search, ConnectFourGame game,
            long timeLimitMillis = 0, int maxDepth = 0)
        {
            if (search == ITERATIVE_DEEPENING_MINIMAX)
            {
                return new IterativeDeepeningMinimaxSearch<ConnectFourState, int, string>(
                    game, ConnectFourGame.UTILITY_LOSS, ConnectFourGame.UTILITY_WIN, timeLimitMillis, maxDepth);
            }
            return new IterativeDeepeningAlphaBetaSearch<ConnectFourState, int, string>(
                game, ConnectFourGame.UTILITY_LOSS, ConnectFourGame.UTILITY_WIN, timeLimitMillis, maxDepth);
        }

        [Fact]
        public void AlphaBetaSolvesTheFourByFourBoardAsADraw()
        {
            // Plain minimax agrees, but needs about 130 million nodes, too many for a unit test.
            AlphaBetaSearch<ConnectFourState, int, string> search = new AlphaBetaSearch<ConnectFourState, int, string>(small);
            Assert.Equal(ConnectFourGame.UTILITY_DRAW, search.maxValue(small.getInitialState(), ConnectFourState.BLUE,
                double.NegativeInfinity, double.PositiveInfinity));
        }

        [Fact]
        public void AlphaBetaDecidesLikeMinimaxOnTheFourByFourBoard()
        {
            MinimaxSearch<ConnectFourState, int, string> minimax = new MinimaxSearch<ConnectFourState, int, string>(small);
            AlphaBetaSearch<ConnectFourState, int, string> alphaBeta = new AlphaBetaSearch<ConnectFourState, int, string>(small);

            // An evenly spread sample of the positions after 8 moves, each with up to 8 moves left.
            List<ConnectFourState> all = positionsAfter(small, 8);
            List<ConnectFourState> positions = all.Where((_, i) => i % (all.Count / 100 + 1) == 0).ToList();
            Assert.True(positions.Count >= 50, $"only {positions.Count} positions");
            foreach (ConnectFourState state in positions)
            {
                Assert.Equal(minimax.makeDecision(state), alphaBeta.makeDecision(state));
            }
        }

        [Fact]
        public void IterativeDeepeningAlphaBetaSolvesTheFourByFourBoardWithoutLimits()
        {
            AdversarialSearch<ConnectFourState, int> search = create(ITERATIVE_DEEPENING_ALPHA_BETA, small);
            AlphaBetaSearch<ConnectFourState, int, string> alphaBeta = new AlphaBetaSearch<ConnectFourState, int, string>(small);
            ConnectFourState initial = small.getInitialState();

            int column = search.makeDecision(initial);

            // The chosen move keeps the draw, and the deepest depth is at most the 16 cells of the board.
            Assert.Equal(ConnectFourGame.UTILITY_DRAW, alphaBeta.minValue(small.getResult(initial, column),
                ConnectFourState.BLUE, double.NegativeInfinity, double.PositiveInfinity));
            Assert.InRange(search.getMetrics().getInt("maxDepth"), 1, 16);
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void TakesAnImmediateWin(string search)
        {
            ConnectFourState state = new ConnectFourState(6, 7,
                "------- ------- ------- ------- RRR---- BBB----");
            Assert.Equal(3, create(search, game, maxDepth: 4).makeDecision(state));
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void BlocksTheOpponentsWinAsRed(string search)
        {
            // Red to move: Blue threatens to complete the bottom row in column 3.
            ConnectFourState state = new ConnectFourState(6, 7,
                "------- ------- ------- ------- RR----- BBB----");
            Assert.Equal(3, create(search, game, maxDepth: 4).makeDecision(state));
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void FindsAForcedWinByADoubleThreat(string search)
        {
            // Blue to move: column 3 makes an open three on the bottom row, threatening
            // columns 0 and 4; Red can block only one. No other move wins by force.
            ConnectFourState state = new ConnectFourState(6, 7,
                "------- ------- ------- ------- -RR---- -BB----");
            AdversarialSearch<ConnectFourState, int> player = create(search, game);

            Assert.Equal(3, player.makeDecision(state));
            // The win is certain after Blue, Red and Blue have moved, so the search stops at depth 3.
            Assert.Equal(3, player.getMetrics().getInt("maxDepth"));
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void DoesNotDropADiscUnderTheOpponentsWinningCell(string search)
        {
            // Red to move: Blue would complete the second row at (1, 0) or (1, 4), which
            // become playable as soon as a disc is dropped into column 0 or column 4.
            ConnectFourState state = new ConnectFourState(6, 7,
                "------- ------- ------- ------- -BBB--- -RBR--R");

            int column = create(search, game, maxDepth: 2).makeDecision(state);

            Assert.NotEqual(0, column);
            Assert.NotEqual(4, column);
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void DecidesWithinTheTimeLimit(string search)
        {
            AdversarialSearch<ConnectFourState, int> player = create(search, game, timeLimitMillis: 100);
            ConnectFourState initial = game.getInitialState();

            Stopwatch watch = Stopwatch.StartNew();
            int column = player.makeDecision(initial);
            watch.Stop();

            Assert.Contains(column, game.getActions(initial));
            Assert.True(watch.ElapsedMilliseconds < 2000, $"took {watch.ElapsedMilliseconds} ms");
        }

        [Theory]
        [MemberData(nameof(IterativeDeepeningSearches))]
        public void PlaysAWholeGameAgainstItselfWithLegalMoves(string search)
        {
            AdversarialSearch<ConnectFourState, int> player = create(search, game, timeLimitMillis: 10);
            ConnectFourState state = game.getInitialState();

            while (!game.isTerminal(state))
            {
                int column = player.makeDecision(state);
                Assert.Contains(column, game.getActions(state));
                state = game.getResult(state, column);
            }
            Assert.True(state.hasWinner() || state.isBoardFull());
        }

        private static List<ConnectFourState> positionsAfter(ConnectFourGame game, int moves)
        {
            List<ConnectFourState> states = new List<ConnectFourState> { game.getInitialState() };
            for (int i = 0; i < moves; i++)
            {
                states = states.Where(s => !game.isTerminal(s))
                    .SelectMany(s => game.getActions(s).Select(a => game.getResult(s, a))).Distinct().ToList();
            }
            return states.Where(s => !game.isTerminal(s)).ToList();
        }
    }
}
