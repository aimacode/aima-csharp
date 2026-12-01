using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.connectfour;
using aima.core.environment.eightpuzzle;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;
using aima.core.search.framework;
using aima.core.util;
using aima.test.adversarial;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 5 (adversarial search), checking with
     * the games of the library the claims the exercises ask to prove or compute.
     *
     * @author Donato Meoli
     */
    public class Exercises05Test
    {
        // a player which follows a fixed rule instead of searching
        private class ScriptedPlayer<S, A> : AdversarialSearch<S, A>
        {
            private readonly Func<S, A> rule;

            public ScriptedPlayer(Func<S, A> rule)
            {
                this.rule = rule;
            }

            public A makeDecision(S state)
            {
                return rule(state);
            }

            public Metrics getMetrics()
            {
                return new Metrics();
            }
        }

        // the same game with the actions generated in the opposite order
        private class ReversedGame<S, A, P> : Game<S, A, P>
        {
            private readonly Game<S, A, P> game;

            public ReversedGame(Game<S, A, P> game)
            {
                this.game = game;
            }

            public S getInitialState()
            {
                return game.getInitialState();
            }

            public P[] getPlayers()
            {
                return game.getPlayers();
            }

            public P getPlayer(S state)
            {
                return game.getPlayer(state);
            }

            public List<A> getActions(S state)
            {
                List<A> actions = new List<A>(game.getActions(state));
                actions.Reverse();
                return actions;
            }

            public S getResult(S state, A action)
            {
                return game.getResult(state, action);
            }

            public bool isTerminal(S state)
            {
                return game.isTerminal(state);
            }

            public double getUtility(S state, P player)
            {
                return game.getUtility(state, player);
            }
        }

        // the minimax value of a state with the cutoff convention of
        // AlphaBetaCutoffSearch: the states deeper than maxDepth are evaluated
        private static double cutoffMinimax<S, A, P>(Game<S, A, P> game, S state, P player, int depth, int maxDepth,
            Func<S, P, double> eval)
        {
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            if (depth > maxDepth)
            {
                return eval(state, player);
            }
            bool isMax = EqualityComparer<P>.Default.Equals(game.getPlayer(state), player);
            double v = isMax ? double.NegativeInfinity : double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                double value = cutoffMinimax<S, A, P>(game, game.getResult(state, action), player, depth + 1, maxDepth,
                    eval);
                v = isMax ? Math.Max(v, value) : Math.Min(v, value);
            }
            return v;
        }

        // the action of the root with the largest cutoff minimax value, the first one on ties
        private static A cutoffMinimaxDecision<S, A, P>(Game<S, A, P> game, S state, int maxDepth,
            Func<S, P, double> eval)
        {
            P player = game.getPlayer(state);
            A best = default(A);
            double bestValue = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                double value = cutoffMinimax<S, A, P>(game, game.getResult(state, action), player, 1, maxDepth, eval);
                if (value > bestValue)
                {
                    best = action;
                    bestValue = value;
                }
            }
            return best;
        }

        /**
         * A game tree given explicitly: MAX ('X'), MIN ('N') and chance ('C')
         * nodes and leaves ('L'), whose states are the indices of the nodes and
         * whose leaves are transformed by x -> a x + b.
         */
        private class ChanceTree : StochasticGame<int, int, string, int>
        {
            public const string MAX = "MAX";
            public const string MIN = "MIN";
            public const string CHANCE = "CHANCE";

            private readonly List<char> kinds;
            private readonly List<List<int>> children;
            private readonly List<List<double>> probabilities;
            private readonly List<double> values;
            private readonly double a;
            private readonly double b;

            public ChanceTree()
            {
                kinds = new List<char>();
                children = new List<List<int>>();
                probabilities = new List<List<double>>();
                values = new List<double>();
                a = 1;
                b = 0;
            }

            private ChanceTree(ChanceTree other, double a, double b)
            {
                kinds = other.kinds;
                children = other.children;
                probabilities = other.probabilities;
                values = other.values;
                this.a = a;
                this.b = b;
            }

            public ChanceTree transformed(double a, double b)
            {
                return new ChanceTree(this, a, b);
            }

            public int addLeaf(double value)
            {
                return add('L', new List<int>(), new List<double>(), value);
            }

            public int addNode(char kind, params int[] nodes)
            {
                return add(kind, nodes.ToList(), new List<double>(), 0);
            }

            public int addChance(int[] nodes, double[] probs)
            {
                return add('C', nodes.ToList(), probs.ToList(), 0);
            }

            private int add(char kind, List<int> nodes, List<double> probs, double value)
            {
                kinds.Add(kind);
                children.Add(nodes);
                probabilities.Add(probs);
                values.Add(value);
                return kinds.Count - 1;
            }

            public char kind(int node)
            {
                return kinds[node];
            }

            public List<int> childrenOf(int node)
            {
                return children[node];
            }

            public double probability(int node, int i)
            {
                return probabilities[node][i];
            }

            public double leafValue(int node)
            {
                return a * values[node] + b;
            }

            // the root is the last node added
            public int getInitialState()
            {
                return kinds.Count - 1;
            }

            public string[] getPlayers()
            {
                return new[] { MAX, MIN };
            }

            public string getPlayer(int state)
            {
                return kinds[state] == 'X' ? MAX : kinds[state] == 'N' ? MIN : CHANCE;
            }

            public List<int> getActions(int state)
            {
                return kinds[state] == 'X' || kinds[state] == 'N'
                    ? Enumerable.Range(0, children[state].Count).ToList()
                    : new List<int>();
            }

            public int getResult(int state, int action)
            {
                return children[state][action];
            }

            public bool isTerminal(int state)
            {
                return kinds[state] == 'L';
            }

            public double getUtility(int state, string player)
            {
                return player == MAX ? leafValue(state) : -leafValue(state);
            }

            public bool isChanceNode(int state)
            {
                return kinds[state] == 'C';
            }

            public List<int> getChances(int state)
            {
                return Enumerable.Range(0, children[state].Count).ToList();
            }

            public int getOutcome(int state, int chance)
            {
                return children[state][chance];
            }

            public double getProbability(int state, int chance)
            {
                return probabilities[state][chance];
            }
        }

        // a random tree whose levels follow the pattern (e.g. "XCNCL"), with
        // integer leaves and dyadic probabilities, so that x -> a x + b is exact
        private static int randomTree(ChanceTree tree, string pattern, int level, Random random)
        {
            char kind = pattern[level];
            if (kind == 'L')
            {
                return tree.addLeaf(random.Next(-10, 11));
            }
            int[] nodes = new int[kind == 'X' ? 3 : 2];
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i] = randomTree(tree, pattern, level + 1, random);
            }
            if (kind == 'C')
            {
                double p = new[] { 0.25, 0.5, 0.75 }[random.Next(3)];
                return tree.addChance(nodes, new[] { p, 1 - p });
            }
            return tree.addNode(kind, nodes);
        }

        // 5-Adversarial-Search/ex_7
        [Fact]
        public void Ch05Ex07MinimaxDecisionsNeverDoWorseAgainstASuboptimalMin()
        {
            var figure52 = new Figure52Game();
            double rootValue = new MinimaxSearch<string, string, string>(figure52).maxValue("A", Figure52Game.MAX);
            for (int seed = 0; seed < 20; seed++)
            {
                double utility = GamePlay.playGame(figure52, new MinimaxSearch<string, string, string>(figure52),
                    new RandomPlayer<string, string, string>(figure52, new Random(seed)));
                Assert.True(utility >= rootValue);
            }

            // alpha-beta takes the same decisions as minimax, faster
            var ticTacToe = new TicTacToeGame();
            var alphaBeta = new AlphaBetaSearch<TicTacToeState, XYLocation, string>(ticTacToe);
            double ticTacToeValue = alphaBeta.maxValue(ticTacToe.getInitialState(), TicTacToeState.X,
                double.NegativeInfinity, double.PositiveInfinity);
            for (int seed = 0; seed < 5; seed++)
            {
                double utility = GamePlay.playGame(ticTacToe, alphaBeta,
                    new RandomPlayer<TicTacToeState, XYLocation, string>(ticTacToe, new Random(seed)));
                Assert.True(utility >= ticTacToeValue);
            }

            // against a MIN which always takes its first move, MAX does better
            // than the minimax value by leaving the minimax decision
            var firstMove = new ScriptedPlayer<string, string>(s => figure52.getActions(s)[0]);
            var greedyMax = new ScriptedPlayer<string, string>(s => "a3");
            Assert.True(GamePlay.playGame(figure52, greedyMax, firstMove) > GamePlay.playGame(figure52,
                new MinimaxSearch<string, string, string>(figure52), firstMove));
        }

        // the eight lines of tic-tac-toe
        private static readonly int[][] LINES =
        {
            new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 3, 6 },
            new[] { 1, 4, 7 }, new[] { 2, 5, 8 }, new[] { 0, 4, 8 }, new[] { 2, 4, 6 }
        };

        // Eval(s) = 3 X2 + X1 - (3 O2 + O1), from the point of view of the player
        private static double linearEval(TicTacToeState state, string player)
        {
            double eval = 0;
            foreach (int[] line in LINES)
            {
                int xs = line.Count(i => state.getValue(i % 3, i / 3) == TicTacToeState.X);
                int os = line.Count(i => state.getValue(i % 3, i / 3) == TicTacToeState.O);
                if (os == 0)
                {
                    eval += xs == 2 ? 3 : xs == 1 ? 1 : 0;
                }
                if (xs == 0)
                {
                    eval -= os == 2 ? 3 : os == 1 ? 1 : 0;
                }
            }
            return player == TicTacToeState.X ? eval : -eval;
        }

        private static long countGames(TicTacToeGame game, TicTacToeState state)
        {
            if (game.isTerminal(state))
            {
                return 1;
            }
            long count = 0;
            foreach (XYLocation action in game.getActions(state))
            {
                count += countGames(game, game.getResult(state, action));
            }
            return count;
        }

        // 5-Adversarial-Search/ex_9
        [Fact]
        public void Ch05Ex09LinearEvaluationAtDepthTwo()
        {
            var game = new TicTacToeGame();
            // depth 1 evaluates the positions with one X and one O on the board
            foreach (TicTacToeState state in new[] { game.getInitialState(), new TicTacToeState("X--------"),
                new TicTacToeState("----X----") })
            {
                var search = new AlphaBetaCutoffSearch<TicTacToeState, XYLocation, string>(game, 1, linearEval);
                Assert.Equal(cutoffMinimaxDecision<TicTacToeState, XYLocation, string>(game, state, 1, linearEval),
                    search.makeDecision(state));
            }
            // the decision at depth 2 is the centre, worth 1, and the twelve positions
            // at depth 2 have the values of the community answer; a square is (x, y)
            // with x and y from 1 to 3
            Func<(int, int)[], TicTacToeState> board = marks =>
            {
                char[] cells = "---------".ToCharArray();
                for (int i = 0; i < marks.Length; i++)
                {
                    cells[(marks[i].Item1 - 1) * 3 + marks[i].Item2 - 1] = i % 2 == 0 ? 'X' : 'O';
                }
                return new TicTacToeState(new string(cells));
            };
            var depth2 = new Dictionary<((int, int), (int, int)), double>
            {
                [((2, 2), (1, 1))] = 1, [((2, 2), (1, 2))] = 2,
                [((1, 1), (1, 2))] = 1, [((1, 1), (1, 3))] = 0, [((1, 1), (2, 2))] = -1,
                [((1, 1), (2, 3))] = 1, [((1, 1), (3, 3))] = 0,
                [((1, 2), (1, 1))] = -1, [((1, 2), (2, 2))] = -2, [((1, 2), (2, 1))] = 0,
                [((1, 2), (3, 1))] = -1, [((1, 2), (3, 2))] = 0
            };
            foreach (var entry in depth2)
            {
                Assert.Equal(entry.Value, linearEval(board(new[] { entry.Key.Item1, entry.Key.Item2 }), TicTacToeState.X));
            }
            // the value of a first move of X is the least of the positions O can reply with
            Func<(int, int), double> firstMove = x =>
            {
                var replies = new List<double>();
                for (int ox = 1; ox <= 3; ox++)
                {
                    for (int oy = 1; oy <= 3; oy++)
                    {
                        if ((ox, oy) != x)
                        {
                            replies.Add(linearEval(board(new[] { x, (ox, oy) }), TicTacToeState.X));
                        }
                    }
                }
                return replies.Min();
            };
            // as in the community answer
            Assert.Equal(1.0, firstMove((2, 2)));
            Assert.Equal(-1.0, firstMove((1, 1)));
            Assert.Equal(-2.0, firstMove((1, 2)));
            Assert.Equal(new XYLocation(1, 1), new AlphaBetaCutoffSearch<TicTacToeState, XYLocation, string>(game, 1, linearEval)
                .makeDecision(game.getInitialState()));
            // the number of complete games is far below the 9! move sequences
            long games = countGames(game, game.getInitialState());
            Assert.Equal(255168, games);
            Assert.True(games < 362880);
        }

        // the n-square line game: A starts on 1, B on n, and a state is (A, B, player to move)
        private class LineGame : Game<(int a, int b, char turn), int, string>
        {
            private readonly int n;

            public LineGame(int n)
            {
                this.n = n;
            }

            public (int a, int b, char turn) getInitialState()
            {
                return (1, n, 'A');
            }

            public string[] getPlayers()
            {
                return new[] { "A", "B" };
            }

            public string getPlayer((int a, int b, char turn) state)
            {
                return state.turn.ToString();
            }

            public List<int> getActions((int a, int b, char turn) state)
            {
                List<int> result = new List<int>();
                if (isTerminal(state))
                {
                    return result;
                }
                int mine = state.turn == 'A' ? state.a : state.b;
                int other = state.turn == 'A' ? state.b : state.a;
                foreach (int dir in new[] { -1, 1 })
                {
                    int to = mine + dir;
                    if (to == other)
                    {
                        // jump over the opponent
                        to += dir;
                    }
                    if (to >= 1 && to <= n)
                    {
                        result.Add(to);
                    }
                }
                return result;
            }

            public (int a, int b, char turn) getResult((int a, int b, char turn) state, int action)
            {
                return state.turn == 'A' ? (action, state.b, 'B') : (state.a, action, 'A');
            }

            public bool isTerminal((int a, int b, char turn) state)
            {
                return state.a == n || state.b == 1;
            }

            public double getUtility((int a, int b, char turn) state, string player)
            {
                double forA = state.a == n ? 1 : -1;
                return player == "A" ? forA : -forA;
            }
        }

        // the value for A of every state reached from the initial one, computed by
        // retrograde analysis, which handles the loops of the game: a state is won
        // for the player to move if some move wins, and lost if every move loses;
        // the states left undecided are draws (0)
        private static double loopAwareValue(LineGame game)
        {
            return loopAwareValues(game).TryGetValue(game.getInitialState(), out double value) ? value : 0;
        }

        private static Dictionary<(int a, int b, char turn), double> loopAwareValues(LineGame game)
        {
            var states = new List<(int a, int b, char turn)> { game.getInitialState() };
            var seen = new HashSet<(int a, int b, char turn)>(states);
            for (int i = 0; i < states.Count; i++)
            {
                foreach (int action in game.getActions(states[i]))
                {
                    var next = game.getResult(states[i], action);
                    if (seen.Add(next))
                    {
                        states.Add(next);
                    }
                }
            }
            var values = new Dictionary<(int a, int b, char turn), double>();
            foreach (var state in states.Where(game.isTerminal))
            {
                values[state] = game.getUtility(state, "A");
            }
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var state in states.Where(s => !values.ContainsKey(s)))
                {
                    double win = state.turn == 'A' ? 1 : -1;
                    List<double?> children = game.getActions(state)
                        .Select(action => values.TryGetValue(game.getResult(state, action), out double v)
                            ? (double?)v
                            : null)
                        .ToList();
                    if (children.Any(v => v == win))
                    {
                        values[state] = win;
                        changed = true;
                    }
                    else if (children.All(v => v == -win))
                    {
                        values[state] = -win;
                        changed = true;
                    }
                }
            }
            return values;
        }

        // 5-Adversarial-Search/ex_8
        [Fact]
        public void Ch05Ex08LineGameIsWonByAExactlyForEvenN()
        {
            for (int n = 3; n <= 8; n++)
            {
                Assert.Equal(n % 2 == 0 ? 1.0 : -1.0, loopAwareValue(new LineGame(n)));
            }
            // from (3, 2) A may jump back to 1
            Assert.Equal(new List<int> { 1, 4 }, new LineGame(4).getActions((3, 2, 'A')));
            // the backed-up values of the tree for n = 4, as in the community answer; a
            // state is (A, B, player to move)
            Dictionary<(int a, int b, char turn), double> values = loopAwareValues(new LineGame(4));
            foreach (var state in new[] { (1, 4, 'A'), (2, 4, 'B'), (2, 3, 'A') })
            {
                Assert.Equal(1.0, values[state]);
            }
            foreach (var state in new[] { (1, 3, 'B'), (1, 2, 'A'), (3, 2, 'B') })
            {
                Assert.Equal(-1.0, values[state]);
            }
        }

        // tic-tac-toe on n squares with the given winning sets
        private class GeneralizedTicTacToe : Game<string, int, string>
        {
            private readonly int n;
            private readonly int[][] winning;

            public GeneralizedTicTacToe(int n, int[][] winning)
            {
                this.n = n;
                this.winning = winning;
            }

            public string getInitialState()
            {
                return new string('-', n);
            }

            public string[] getPlayers()
            {
                return new[] { "X", "O" };
            }

            public string getPlayer(string state)
            {
                return state.Count(c => c == 'X') > state.Count(c => c == 'O') ? "O" : "X";
            }

            public List<int> getActions(string state)
            {
                return isTerminal(state)
                    ? new List<int>()
                    : Enumerable.Range(0, n).Where(i => state[i] == '-').ToList();
            }

            public string getResult(string state, int action)
            {
                char[] cells = state.ToCharArray();
                cells[action] = getPlayer(state)[0];
                return new string(cells);
            }

            private bool hasWon(string state, char mark)
            {
                return winning.Any(set => set.All(i => state[i] == mark));
            }

            public bool isTerminal(string state)
            {
                return hasWon(state, 'X') || hasWon(state, 'O') || state.IndexOf('-') < 0;
            }

            public double getUtility(string state, string player)
            {
                if (hasWon(state, player[0]))
                {
                    return 1;
                }
                return hasWon(state, 'X') || hasWon(state, 'O') ? 0 : 0.5;
            }
        }

        // the sum over k of N!/(N-k)!, the nodes of the tree without winning positions
        private static long treeBound(int n)
        {
            long sum = 0;
            long product = 1;
            for (int k = 0; k <= n; k++)
            {
                sum += product;
                product *= n - k;
            }
            return sum;
        }

        // 5-Adversarial-Search/ex_10
        [Fact]
        public void Ch05Ex10GameTreeOfGeneralizedTicTacToe()
        {
            for (int n = 1; n <= 7; n++)
            {
                var game = new GeneralizedTicTacToe(n, new int[0][]);
                var search = new MinimaxSearch<string, int, string>(game);
                search.maxValue(game.getInitialState(), "X");
                Assert.Equal(treeBound(n),
                    search.getMetrics().getInt(MinimaxSearch<string, int, string>.METRICS_NODES_EXPANDED));
            }
            // the winning positions of tic-tac-toe cut the tree below the bound
            var ticTacToe = new GeneralizedTicTacToe(9, LINES);
            var minimax = new MinimaxSearch<string, int, string>(ticTacToe);
            Assert.Equal(0.5, minimax.maxValue(ticTacToe.getInitialState(), "X"));
            int nodes = minimax.getMetrics().getInt(MinimaxSearch<string, int, string>.METRICS_NODES_EXPANDED);
            Assert.Equal(549946, nodes);
            Assert.True(nodes < treeBound(9));
            // as in the community answer
            var counts = new List<int>();
            for (int n = 1; n <= 6; n++)
            {
                var game = new GeneralizedTicTacToe(n, new int[0][]);
                var search = new MinimaxSearch<string, int, string>(game);
                search.maxValue(game.getInitialState(), "X");
                counts.Add(search.getMetrics().getInt(MinimaxSearch<string, int, string>.METRICS_NODES_EXPANDED));
            }
            Assert.Equal(new List<int> { 2, 5, 16, 65, 326, 1957 }, counts);
            var sets = new GeneralizedTicTacToe(5, new[] { new[] { 0, 1 }, new[] { 2, 3 } });
            var setsSearch = new MinimaxSearch<string, int, string>(sets);
            setsSearch.maxValue(sets.getInitialState(), "X");
            Assert.Equal(262, setsSearch.getMetrics().getInt(MinimaxSearch<string, int, string>.METRICS_NODES_EXPANDED));
            // the largest N searched in 1 second, 1 minute and 1 hour at 2 GHz and 100 N
            // instructions per node, visiting the whole tree or its square root (the size
            // of the tree in doubles, as it exceeds a long beyond N = 20)
            Func<int, double> size = k =>
            {
                double sum = 0, product = 1;
                for (int i = 0; i <= k; i++)
                {
                    sum += product;
                    product *= k - i;
                }
                return sum;
            };
            Func<double, Func<double, double>, int> largest = (seconds, visited) =>
                Enumerable.Range(1, 39).Where(k => visited(size(k)) * 100 * k <= 2e9 * seconds).Max();
            Assert.Equal(new List<int> { 9, 11, 12 }, new[] { 1.0, 60, 3600 }.Select(t => largest(t, s => s)).ToList());
            Assert.Equal(new List<int> { 14, 17, 20 }, new[] { 1.0, 60, 3600 }.Select(t => largest(t, Math.Sqrt)).ToList());
        }

        // 5-Adversarial-Search/ex_2
        [Fact]
        public void Ch05Ex02EightPuzzleStatesAsAGraphOfTwoColours()
        {
            var actions = EightPuzzleFunctionFactory.getActionsFunction();
            var result = EightPuzzleFunctionFactory.getResultFunction();
            Func<EightPuzzleBoard, List<EightPuzzleBoard>> neighbors = s =>
                actions.actions(s).Select(a => (EightPuzzleBoard)result.result(s, a)).ToList();
            var goal = new EightPuzzleBoard(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            var distance = new Dictionary<EightPuzzleBoard, int> { [goal] = 0 };
            var frontier = new Queue<EightPuzzleBoard>();
            frontier.Enqueue(goal);
            while (frontier.Count > 0)
            {
                EightPuzzleBoard state = frontier.Dequeue();
                foreach (EightPuzzleBoard child in neighbors(state))
                {
                    if (!distance.ContainsKey(child))
                    {
                        distance[child] = distance[state] + 1;
                        frontier.Enqueue(child);
                    }
                }
            }
            Assert.Equal(181440, distance.Count); // 9!/2, as in the community answer
            Assert.Equal(32920473600L, (long)distance.Count * distance.Count); // as in the community answer
            // bipartite, as in the community answer
            Assert.True(distance.All(e => neighbors(e.Key).All(n => Math.Abs(distance[n] - e.Value) == 1)));
            // as in the community answer
            Assert.True(distance.Where(e => e.Value == 2).All(e => neighbors(e.Key).Any(n => distance[n] == 3)));
        }

        // a uniform tree of random leaves whose moves come in the best order for the
        // player to move; a state is the string of the moves made
        private class OrderedTree : Game<string, int, string>
        {
            private readonly int b, m;
            public readonly Dictionary<string, double> value = new Dictionary<string, double>();
            private readonly Dictionary<string, List<int>> order = new Dictionary<string, List<int>>();
            public int leaves;

            public OrderedTree(int b, int m, Random random)
            {
                this.b = b;
                this.m = m;
                build("", random);
            }

            private double build(string path, Random random)
            {
                if (path.Length == m)
                {
                    value[path] = random.NextDouble();
                    return value[path];
                }
                List<double> values = Enumerable.Range(0, b).Select(i => build(path + i, random)).ToList();
                bool max = path.Length % 2 == 0;
                value[path] = max ? values.Max() : values.Min();
                order[path] = Enumerable.Range(0, b).OrderBy(i => max ? -values[i] : values[i]).ToList();
                return value[path];
            }

            public string getInitialState()
            {
                return "";
            }

            public string[] getPlayers()
            {
                return new[] { "MAX", "MIN" };
            }

            public string getPlayer(string state)
            {
                return state.Length % 2 == 0 ? "MAX" : "MIN";
            }

            public List<int> getActions(string state)
            {
                return state.Length < m ? order[state] : new List<int>();
            }

            public string getResult(string state, int action)
            {
                return state + action;
            }

            public bool isTerminal(string state)
            {
                return state.Length == m;
            }

            public double getUtility(string state, string player)
            {
                leaves++;
                return player == "MAX" ? value[state] : -value[state];
            }
        }

        // 5-Adversarial-Search/ex_15
        [Fact]
        public void Ch05Ex15AlphaBetaWithPerfectOrderingExaminesTheMinimalTree()
        {
            // as in the community answer: with perfect move ordering alpha-beta examines
            // b^ceil(m/2) + b^floor(m/2) - 1 leaves of a uniform tree of branching b and
            // depth m
            foreach (var (b, m) in new[] { (2, 3), (3, 4), (3, 5), (4, 4), (2, 8) })
            {
                var game = new OrderedTree(b, m, new Random(b * 10 + m));
                int move = new AlphaBetaSearch<string, int, string>(game).makeDecision("");
                Assert.Equal(game.value[""], game.value[move.ToString()]);
                Assert.Equal((int)Math.Pow(b, (m + 1) / 2) + (int)Math.Pow(b, m / 2) - 1, game.leaves);
            }
        }

        // 5-Adversarial-Search/ex_16
        [Fact]
        public void Ch05Ex16TranspositionTableOfOneGigabyte()
        {
            // as in the community answer: 16-byte entries in 1 GB, nodes in three
            // minutes, evaluations per disk seek
            long entries = (1L << 30) / 16;
            Assert.Equal(1L << 26, entries);
            Assert.Equal(6.7, Math.Round(entries / 1e7, 1));
            long nodes = 5000000L * 180;
            Assert.Equal(900000000L, nodes);
            Assert.Equal(13.0, Math.Round((double)nodes / entries));
            Assert.Equal(5e4, 10e-3 * 5000000, 6);
            Assert.Equal(500.0, Math.Round(0.1e-3 * 5000000));
        }

        // 5-Adversarial-Search/ex_17
        [Fact]
        public void Ch05Ex17TranspositionTableOfTwoGigabytes()
        {
            // as in the community answer: 16-byte entries in 2 GB, nodes in three
            // minutes, evaluations per disk seek
            long entries = (1L << 31) / 16;
            Assert.Equal(1L << 27, entries);
            Assert.Equal(1.34, Math.Round(entries / 1e8, 2));
            long nodes = 10000000L * 180;
            Assert.Equal(1800000000L, nodes);
            Assert.Equal(13.0, Math.Round((double)nodes / entries));
            Assert.Equal(1e5, 10e-3 * 10000000, 6);
            Assert.Equal(1000.0, Math.Round(0.1e-3 * 10000000));
        }

        // a simple evaluation of Connect Four, which prefers the central columns
        private static double centralEval(ConnectFourState state, string player)
        {
            double eval = 0;
            for (int row = 0; row < state.getRows(); row++)
            {
                for (int col = 0; col < state.getCols(); col++)
                {
                    string disc = state.getValue(row, col);
                    if (disc != ConnectFourState.EMPTY)
                    {
                        double weight = 4 - Math.Abs(col - 3);
                        eval += disc == player ? weight : -weight;
                    }
                }
            }
            return eval / 100;
        }

        // 5-Adversarial-Search/ex_11
        [Fact]
        public void Ch05Ex11AlphaBetaCutoffMatchesMinimaxWhateverTheMoveOrdering()
        {
            var game = new ConnectFourGame();
            var positions = new List<ConnectFourState> { game.getInitialState() };
            foreach (int[] moves in new[] { new[] { 3, 3, 2 }, new[] { 0, 6, 1, 5, 2 }, new[] { 3, 4, 3, 4, 3 } })
            {
                ConnectFourState state = game.getInitialState();
                foreach (int col in moves)
                {
                    state = game.getResult(state, col);
                }
                positions.Add(state);
            }
            var reversed = new ReversedGame<ConnectFourState, int, string>(game);
            foreach (ConnectFourState state in positions)
            {
                string player = game.getPlayer(state);
                double best = game.getActions(state).Max(a =>
                    cutoffMinimax<ConnectFourState, int, string>(game, game.getResult(state, a), player, 1, 3,
                        centralEval));
                foreach (Game<ConnectFourState, int, string> ordering in
                         new Game<ConnectFourState, int, string>[] { game, reversed })
                {
                    int move = new AlphaBetaCutoffSearch<ConnectFourState, int, string>(ordering, 3, centralEval)
                        .makeDecision(state);
                    Assert.Equal(best, cutoffMinimax<ConnectFourState, int, string>(game, game.getResult(state, move),
                        player, 1, 3, centralEval), 9);
                }
            }
        }

        // expectiminimax with pruning when the leaves are known to lie in
        // [lower, upper]: a chance node is cut off as soon as the bounds of its
        // average leave the window (alpha, beta)
        private static double boundedExpectiminimax(ChanceTree tree, int node, double alpha, double beta,
            double lower, double upper, ref int leaves)
        {
            char kind = tree.kind(node);
            if (kind == 'L')
            {
                leaves++;
                return tree.leafValue(node);
            }
            List<int> children = tree.childrenOf(node);
            if (kind == 'X')
            {
                double v = double.NegativeInfinity;
                foreach (int child in children)
                {
                    v = Math.Max(v, boundedExpectiminimax(tree, child, Math.Max(alpha, v), beta, lower, upper,
                        ref leaves));
                    if (v >= beta)
                    {
                        return v;
                    }
                }
                return v;
            }
            if (kind == 'N')
            {
                double v = double.PositiveInfinity;
                foreach (int child in children)
                {
                    v = Math.Min(v, boundedExpectiminimax(tree, child, alpha, Math.Min(beta, v), lower, upper,
                        ref leaves));
                    if (v <= alpha)
                    {
                        return v;
                    }
                }
                return v;
            }
            double sum = 0;
            double rest = 1;
            for (int i = 0; i < children.Count; i++)
            {
                double p = tree.probability(node, i);
                rest -= p;
                double childAlpha = Math.Max(lower, (alpha - sum - rest * upper) / p);
                double childBeta = Math.Min(upper, (beta - sum - rest * lower) / p);
                sum += p * boundedExpectiminimax(tree, children[i], childAlpha, childBeta, lower, upper, ref leaves);
                if (sum + rest * upper <= alpha)
                {
                    return sum + rest * upper;
                }
                if (sum + rest * lower >= beta)
                {
                    return sum + rest * lower;
                }
            }
            return sum;
        }

        // the expectiminimax value computed directly on the explicit tree
        private static double treeValue(ChanceTree tree, int node)
        {
            char kind = tree.kind(node);
            if (kind == 'L')
            {
                return tree.leafValue(node);
            }
            List<double> values = tree.childrenOf(node).Select(child => treeValue(tree, child)).ToList();
            if (kind == 'X')
            {
                return values.Max();
            }
            if (kind == 'N')
            {
                return values.Min();
            }
            return values.Select((v, i) => v * tree.probability(node, i)).Sum();
        }

        // 5-Adversarial-Search/ex_18
        [Fact]
        public void Ch05Ex18PruningInTheTrivialChanceGame()
        {
            // MAX chooses between two chance nodes of probability 0.5 each, above
            // MIN nodes with two leaves each
            var tree = new ChanceTree();
            double[] leafValues = { 2, 2, 1, 2, 0, 2, -1, 0 };
            int[] mins = new int[4];
            for (int i = 0; i < 4; i++)
            {
                mins[i] = tree.addNode('N', tree.addLeaf(leafValues[2 * i]), tree.addLeaf(leafValues[2 * i + 1]));
            }
            int left = tree.addChance(new[] { mins[0], mins[1] }, new[] { 0.5, 0.5 });
            int right = tree.addChance(new[] { mins[2], mins[3] }, new[] { 0.5, 0.5 });
            int root = tree.addNode('X', left, right);

            var search = new ExpectiminimaxSearch<int, int, string, int>(tree);
            double value = search.expectiminimax(root, ChanceTree.MAX);
            Assert.Equal(treeValue(tree, root), value, 9);
            Assert.Equal(0, search.makeDecision(root));

            // with the leaves known to lie in [-2, 2] some leaves need not be evaluated
            int leaves = 0;
            Assert.Equal(value, boundedExpectiminimax(tree, root, double.NegativeInfinity, double.PositiveInfinity,
                -2, 2, ref leaves), 9);
            Assert.True(leaves < leafValues.Length);
            // as in the community answer: the internal values, and the leaves 6, 7 and 8
            // pruned (the leaves are searched from left to right, so the 5 evaluated are
            // the first 5)
            Assert.Equal(new List<double> { 2, 1, 0, -1 }, mins.Select(node => treeValue(tree, node)).ToList());
            Assert.Equal(new List<double> { 1.5, -0.5 }, new[] { left, right }.Select(node => treeValue(tree, node)).ToList());
            Assert.Equal(1.5, value, 9);
            Assert.Equal(5, leaves);
        }

        // 5-Adversarial-Search/ex_20
        [Fact]
        public void Ch05Ex20PositiveLinearTransformationsKeepTheExpectiminimaxMove()
        {
            var random = new Random(20);
            for (int t = 0; t < 30; t++)
            {
                var tree = new ChanceTree();
                int root = randomTree(tree, "XCNCL", 0, random);
                double a = random.Next(1, 6);
                double b = random.Next(-10, 11);
                ChanceTree transformed = tree.transformed(a, b);
                var search = new ExpectiminimaxSearch<int, int, string, int>(tree);
                var transformedSearch = new ExpectiminimaxSearch<int, int, string, int>(transformed);
                Assert.Equal(search.makeDecision(root), transformedSearch.makeDecision(root));
                Assert.Equal(a * search.expectiminimax(root, ChanceTree.MAX) + b,
                    transformedSearch.expectiminimax(root, ChanceTree.MAX), 9);
            }
        }

        // pursuit-evasion on an undirected unit-cost map: the pursuer P moves
        // first, the game ends when P and the evader E meet (payoff to P minus
        // the number of moves) or after maxDepth moves (payoff -(maxDepth + 1))
        private class PursuitEvasion : Game<(String p, String e, bool pursuerToMove, int depth), String, String>
        {
            private readonly Dictionary<String, List<String>> neighbors = new Dictionary<String, List<String>>();
            public readonly int maxDepth;
            private readonly String pursuer;
            private readonly String evader;

            public PursuitEvasion(String[][] edges, String pursuer, String evader, int maxDepth)
            {
                foreach (String[] edge in edges)
                {
                    neighborsOf(edge[0]).Add(edge[1]);
                    neighborsOf(edge[1]).Add(edge[0]);
                }
                this.pursuer = pursuer;
                this.evader = evader;
                this.maxDepth = maxDepth;
            }

            private List<String> neighborsOf(String node)
            {
                if (!neighbors.TryGetValue(node, out List<String> list))
                {
                    list = new List<String>();
                    neighbors[node] = list;
                }
                return list;
            }

            public (String p, String e, bool pursuerToMove, int depth) getInitialState()
            {
                return (pursuer, evader, true, 0);
            }

            public String[] getPlayers()
            {
                return new[] { "P", "E" };
            }

            public String getPlayer((String p, String e, bool pursuerToMove, int depth) state)
            {
                return state.pursuerToMove ? "P" : "E";
            }

            public List<String> getActions((String p, String e, bool pursuerToMove, int depth) state)
            {
                return isTerminal(state)
                    ? new List<String>()
                    : new List<String>(neighbors[state.pursuerToMove ? state.p : state.e]);
            }

            public (String p, String e, bool pursuerToMove, int depth) getResult(
                (String p, String e, bool pursuerToMove, int depth) state, String node)
            {
                return state.pursuerToMove
                    ? (node, state.e, false, state.depth + 1)
                    : (state.p, node, true, state.depth + 1);
            }

            public bool isTerminal((String p, String e, bool pursuerToMove, int depth) state)
            {
                return state.p == state.e || state.depth >= maxDepth;
            }

            public double getUtility((String p, String e, bool pursuerToMove, int depth) state, String player)
            {
                double u = state.p == state.e ? -state.depth : -(maxDepth + 1);
                return player == "P" ? u : -u;
            }
        }

        // the exact minimax value of a state to the player, searching to the leaves
        private static double minimaxValue<S, A, P>(Game<S, A, P> game, S state, P player)
        {
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            List<double> values = game.getActions(state)
                .Select(a => minimaxValue(game, game.getResult(state, a), player)).ToList();
            return EqualityComparer<P>.Default.Equals(game.getPlayer(state), player) ? values.Max() : values.Min();
        }

        // 5-Adversarial-Search/ex_3
        [Fact]
        public void Ch05Ex03PursuitEvasionWithMinimaxAndAlphaBeta()
        {
            // the map of the figure: the path a-b-c-d, with e and f hanging from d
            String[][] figure =
            {
                new[] { "a", "b" }, new[] { "b", "c" }, new[] { "c", "d" }, new[] { "d", "e" }, new[] { "d", "f" }
            };
            var path = new PursuitEvasion(figure, "a", "d", 9);
            foreach (PursuitEvasion game in new[]
            {
                new PursuitEvasion(figure, "a", "f", 6), new PursuitEvasion(figure, "b", "e", 6),
                new PursuitEvasion(figure, "a", "d", 6), path
            })
            {
                var initial = game.getInitialState();
                double root = minimaxValue(game, initial, "P");
                String byMinimax = new MinimaxSearch<(String p, String e, bool pursuerToMove, int depth), String,
                    String>(game).makeDecision(initial);
                String byAlphaBeta = new AlphaBetaSearch<(String p, String e, bool pursuerToMove, int depth), String,
                    String>(game).makeDecision(initial);
                Assert.Equal(root, minimaxValue(game, game.getResult(initial, byMinimax), "P"));
                Assert.Equal(root, minimaxValue(game, game.getResult(initial, byAlphaBeta), "P"));
            }
            // on the tree map the pursuer catches the evader within the bound
            Assert.True(minimaxValue(path, path.getInitialState(), "P") > -(path.maxDepth + 1));
            // P on b, E on d: the root is worth -4 and P moves to c; cc is -2, de and df
            // are -4, as in the community answer
            var chase = new PursuitEvasion(figure, "b", "d", 10);
            Assert.Equal(-4.0, minimaxValue(chase, chase.getInitialState(), "P"));
            Assert.Equal("c", new MinimaxSearch<(String p, String e, bool pursuerToMove, int depth), String, String>(chase)
                .makeDecision(chase.getInitialState()));
            Assert.Equal("c", new AlphaBetaSearch<(String p, String e, bool pursuerToMove, int depth), String, String>(chase)
                .makeDecision(chase.getInitialState()));
            Assert.Equal(-4.0, minimaxValue(chase, ("c", "d", false, 1), "P"));
            Assert.Equal(-2.0, chase.getUtility(("c", "c", true, 2), "P"));
            Assert.Equal(-4.0, minimaxValue(chase, ("d", "e", false, 3), "P"));
            Assert.Equal(-4.0, minimaxValue(chase, ("d", "f", false, 3), "P"));
        }

        // 5-Adversarial-Search/ex_19
        [Fact]
        public void Ch05Ex19StarAlphaBetaPrunesTheExpectiminimaxTree()
        {
            var random = new Random(19);
            int evaluated = 0, total = 0;
            for (int t = 0; t < 20; t++)
            {
                var tree = new ChanceTree();
                int root = randomTree(tree, "XCNCL", 0, random);
                var search = new ExpectiminimaxSearch<int, int, string, int>(tree);
                double exact = search.expectiminimax(root, ChanceTree.MAX);
                Assert.Equal(treeValue(tree, root), exact, 9);
                // the leaves lie in [-10, 10]: *-alpha-beta returns the same value
                // and evaluates no more leaves than the tree has
                int leaves = 0;
                Assert.Equal(exact, boundedExpectiminimax(tree, root, double.NegativeInfinity, double.PositiveInfinity,
                    -10, 10, ref leaves), 9);
                int treeLeaves = Enumerable.Range(0, root + 1).Count(node => tree.kind(node) == 'L');
                Assert.True(leaves <= treeLeaves);
                evaluated += leaves;
                total += treeLeaves;
            }
            Assert.True(evaluated < total);
        }
    }
}
