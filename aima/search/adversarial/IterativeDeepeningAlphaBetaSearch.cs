using System.Diagnostics;
using aima.core.search.framework;

namespace aima.core.search.adversarial
{
    /// <summary>
    ///     Iterative deepening alpha-beta search with a time limit and a heuristic evaluation function.
    /// </summary>
    /// <remarks>
    ///     Artificial Intelligence A Modern Approach (3rd Edition): Section 5.4, page 171.
    ///     <para />
    ///     Searching the whole game tree is not feasible for most games, so the search is
    ///     cut off early and a heuristic evaluation function is applied to the states at
    ///     the cutoff, which turns non-terminal nodes into terminal leaves:
    ///     <code>
    ///     H-MINIMAX(s, d) =
    ///         EVAL(s)                                         if CUTOFF-TEST(s, d)
    ///         max_[a in ACTIONS(s)] H-MINIMAX(RESULT(s, a), d + 1)  if PLAYER(s) = MAX
    ///         min_[a in ACTIONS(s)] H-MINIMAX(RESULT(s, a), d + 1)  if PLAYER(s) = MIN
    ///     </code>
    ///     The book suggests applying iterative deepening to control the amount of search:
    ///     "When time runs out, the program returns the move selected by the deepest
    ///     completed search." The ALPHA-BETA-SEARCH of Figure 5.7 is used at each depth,
    ///     with TERMINAL-TEST replaced by CUTOFF-TEST and UTILITY replaced by EVAL. As the
    ///     book also suggests, the moves found best by the previous iteration are tried
    ///     first, which improves the pruning.
    ///     <para />
    ///     The search stops when:
    ///     <list type="bullet">
    ///         <item>the time limit is reached (the result of the deepest completed depth is returned);</item>
    ///         <item>a depth completes without needing EVAL, so the result is the exact minimax decision;</item>
    ///         <item>a forced win (<c>utilMax</c>) or a forced loss for every move (<c>utilMin</c>) is found;</item>
    ///         <item>the optional maximum depth is reached.</item>
    ///     </list>
    ///     The first depth is always completed, so a legal action is returned even with a
    ///     very short time limit. The time limit is checked at every node, without threads,
    ///     so no work is left running after <see cref="makeDecision" /> returns.
    ///     <para />
    ///     Override <see cref="eval" /> to provide a game specific heuristic.
    ///     <para />
    ///     @author Ruediger Lunde
    ///     @author Federico Stella
    /// </remarks>
    /// <typeparam name="S">Type which is used for states in the game.</typeparam>
    /// <typeparam name="A">Type which is used for actions in the game.</typeparam>
    /// <typeparam name="P">Type which is used for players in the game.</typeparam>
    /// @author Federico Stella
    public class IterativeDeepeningAlphaBetaSearch<S, A, P> : AdversarialSearch<S, A>
    {
        public const string METRICS_NODES_EXPANDED = "nodesExpanded";
        public const string METRICS_MAX_DEPTH = "maxDepth";

        protected readonly Game<S, A, P> game;
        protected readonly double utilMin;
        protected readonly double utilMax;
        private readonly long timeLimitMillis;
        private readonly int maxDepth;

        private Metrics metrics = new Metrics();
        private readonly Stopwatch stopwatch = new Stopwatch();
        private int currDepthLimit;
        private bool heuristicEvaluationUsed;
        private bool timedOut;

        /// <summary>
        ///     Creates a new search.
        /// </summary>
        /// <param name="game">The game.</param>
        /// <param name="utilMin">Utility value of lost games.</param>
        /// <param name="utilMax">Utility value of won games.</param>
        /// <param name="timeLimitMillis">Maximum time for a decision in milliseconds. Zero or negative means no limit.</param>
        /// <param name="maxDepth">Maximum depth of the search in plies. Zero means no limit.</param>
        public IterativeDeepeningAlphaBetaSearch(Game<S, A, P> game, double utilMin, double utilMax,
            long timeLimitMillis, int maxDepth = 0)
        {
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            if (!(utilMin < utilMax))
            {
                throw new ArgumentException("utilMin must be smaller than utilMax.", nameof(utilMin));
            }
            if (maxDepth < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDepth), "maxDepth must be non-negative.");
            }
            this.utilMin = utilMin;
            this.utilMax = utilMax;
            this.timeLimitMillis = timeLimitMillis;
            this.maxDepth = maxDepth;
            resetMetrics();
        }

        public A makeDecision(S state)
        {
            resetMetrics();

            List<A> actions = new List<A>(MinimaxSearch<S, A, P>.legalActionsOf(game, state));
            P player = game.getPlayer(state);
            stopwatch.Restart();
            currDepthLimit = 0;
            A result = actions[0];

            while (true)
            {
                currDepthLimit++;
                heuristicEvaluationUsed = false;
                timedOut = false;

                List<double> values = new List<double>(actions.Count);
                double alpha = double.NegativeInfinity;
                foreach (A action in actions)
                {
                    double value = minValue(game.getResult(state, action), player, alpha, double.PositiveInfinity, 1);
                    if (timedOut)
                    {
                        break;
                    }
                    values.Add(value);
                    alpha = Math.Max(alpha, value);
                }
                if (timedOut)
                {
                    // Discard the incomplete depth: the deepest completed search decides.
                    break;
                }

                // Order the actions for the next iteration, best first. The sort is stable,
                // so ties keep the order of ACTIONS and the first best action is chosen.
                actions = actions
                    .Select((action, i) => (action, value: values[i]))
                    .OrderByDescending(av => av.value)
                    .Select(av => av.action)
                    .ToList();
                result = actions[0];
                metrics.set(METRICS_MAX_DEPTH, currDepthLimit);

                if (!heuristicEvaluationUsed || alpha >= utilMax || alpha <= utilMin
                    || (maxDepth > 0 && currDepthLimit >= maxDepth))
                {
                    break;
                }
            }
            stopwatch.Stop();
            return result;
        }

        /// <summary>
        ///     MAX-VALUE(state, alpha, beta) of Figure 5.7 with CUTOFF-TEST and EVAL.
        /// </summary>
        public double maxValue(S state, P player, double alpha, double beta, int depth)
        {
            if (hasTimedOut())
            {
                return 0;
            }
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            if (depth >= currDepthLimit)
            {
                heuristicEvaluationUsed = true;
                return eval(state, player);
            }
            double v = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Max(v, minValue(game.getResult(state, action), player, alpha, beta, depth + 1));
                if (timedOut || v >= beta)
                {
                    return v;
                }
                alpha = Math.Max(alpha, v);
            }
            return v;
        }

        /// <summary>
        ///     MIN-VALUE(state, alpha, beta) of Figure 5.7 with CUTOFF-TEST and EVAL.
        /// </summary>
        public double minValue(S state, P player, double alpha, double beta, int depth)
        {
            if (hasTimedOut())
            {
                return 0;
            }
            metrics.incrementInt(METRICS_NODES_EXPANDED);
            if (game.isTerminal(state))
            {
                return game.getUtility(state, player);
            }
            if (depth >= currDepthLimit)
            {
                heuristicEvaluationUsed = true;
                return eval(state, player);
            }
            double v = double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Min(v, maxValue(game.getResult(state, action), player, alpha, beta, depth + 1));
                if (timedOut || v <= alpha)
                {
                    return v;
                }
                beta = Math.Min(beta, v);
            }
            return v;
        }

        public Metrics getMetrics()
        {
            return metrics;
        }

        /// <summary>
        ///     EVAL(s, p): heuristic estimate of the utility of a non-terminal state at the
        ///     cutoff, from the point of view of <paramref name="player" />.
        ///     <para>
        ///         Overrides must return values strictly between <c>utilMin</c> and
        ///         <c>utilMax</c>, otherwise a heuristic estimate could be taken for a
        ///         certain win or loss. This default implementation knows nothing about the
        ///         game and returns the value in the middle.
        ///     </para>
        /// </summary>
        protected virtual double eval(S state, P player)
        {
            return (utilMin + utilMax) / 2;
        }

        private void resetMetrics()
        {
            metrics = new Metrics();
            metrics.set(METRICS_NODES_EXPANDED, 0);
            metrics.set(METRICS_MAX_DEPTH, 0);
        }

        private bool hasTimedOut()
        {
            // The first depth is always completed, so that there is always a decision.
            if (!timedOut && timeLimitMillis > 0 && currDepthLimit > 1
                && stopwatch.ElapsedMilliseconds >= timeLimitMillis)
            {
                timedOut = true;
            }
            return timedOut;
        }
    }
}
