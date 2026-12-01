using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.environment.tictactoe;
using aima.core.search.adversarial;

namespace aima.core.learning.reinforcement
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Exercise 21.9.<br>
     * <br>
     * TD learning of a linear evaluation function by self-play: two agents,
     * sharing one evaluation U(s) = &theta; &middot; f(s), play each other,
     * and after every move the weights take the generalized TD step of Equation
     * 21.13 (with &gamma; = 1) towards the evaluation of the next state,
     * &theta;<sub>i</sub> &larr; &theta;<sub>i</sub> + &alpha; (R + U(s') -
     * U(s)) f<sub>i</sub>(s), where the game gives a reward only when it ends.
     * The evaluation is from the point of view of the first player, and the
     * utility of a final state is that of the game rescaled from [0, 1] to
     * [-1, 1] (1 a win, 0 a draw, -1 a loss of the first player), as in
     * aima-python.
     *
     * @author Donato Meoli
     */
    public static class TDSelfPlay
    {
        // the rows, the columns and the diagonals of the board, as (col, row)
        private static readonly int[][][] LINES = Enumerable.Range(0, 3)
            .Select(r => Enumerable.Range(0, 3).Select(c => new[] { c, r }).ToArray())
            .Concat(Enumerable.Range(0, 3).Select(c => Enumerable.Range(0, 3).Select(r => new[] { c, r }).ToArray()))
            .Concat(new[]
            {
                Enumerable.Range(0, 3).Select(i => new[] { i, i }).ToArray(),
                Enumerable.Range(0, 3).Select(i => new[] { i, 2 - i }).ToArray()
            }).ToArray();

        /**
         * The features of a tic-tac-toe state, for an evaluation from the point
         * of view of X: [0] the lines holding one X and no O, [1] one O and no
         * X; [2] X holds the centre, [3] O holds it; [4] the lines holding two X
         * and no O and [5] two O and no X with X to move, [6] and [7] the same
         * with O to move (a pair of the player to move wins at once).
         */
        public static double[] ticTacToeFeatures(TicTacToeState state)
        {
            double[] f = new double[8];
            int turn = state.getPlayerToMove() == TicTacToeState.X ? 0 : 2;
            foreach (int[][] line in LINES)
            {
                int x = line.Count(sq => state.getValue(sq[0], sq[1]) == TicTacToeState.X);
                int o = line.Count(sq => state.getValue(sq[0], sq[1]) == TicTacToeState.O);
                if (x == 1 && o == 0)
                {
                    f[0]++;
                }
                else if (x == 0 && o == 1)
                {
                    f[1]++;
                }
                else if (x == 2 && o == 0)
                {
                    f[4 + turn]++;
                }
                else if (x == 0 && o == 2)
                {
                    f[5 + turn]++;
                }
            }
            f[2] = state.getValue(1, 1) == TicTacToeState.X ? 1 : 0;
            f[3] = state.getValue(1, 1) == TicTacToeState.O ? 1 : 0;
            return f;
        }

        /**
         * @return the utility of the state for the first player: the rescaled
         *         utility of the game in a terminal state, weights &middot;
         *         features(state) otherwise.
         */
        public static double linearEvaluation<S, A, P>(Game<S, A, P> game, double[] weights, Func<S, double[]> features,
            S state)
        {
            if (game.isTerminal(state))
            {
                return 2 * game.getUtility(state, game.getPlayer(game.getInitialState())) - 1;
            }
            double[] f = features(state);
            double value = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                value += weights[i] * f[i];
            }
            return value;
        }

        /**
         * @return a player that chooses its move by alpha-beta search cut off
         *         after depth replies (with depth 0 it just looks one move
         *         ahead), evaluating the states with the linear function from
         *         the point of view of the player to move; ties go to the first
         *         action.
         */
        public static Func<S, A> linearEvaluationPlayer<S, A, P>(Game<S, A, P> game, double[] weights,
            Func<S, double[]> features, int depth = 0)
        {
            double[] w = (double[])weights.Clone();
            P first = game.getPlayer(game.getInitialState());
            return state =>
            {
                double sign = Equals(game.getPlayer(state), first) ? 1 : -1;
                Func<S, double> evaluate = s => sign * linearEvaluation(game, w, features, s);
                List<A> actions = game.getActions(state);
                if (actions.Count == 0)
                {
                    throw new ArgumentException("The state has no legal moves.", nameof(state));
                }
                A best = actions[0];
                double alpha = double.NegativeInfinity;
                foreach (A action in actions)
                {
                    S next = game.getResult(state, action);
                    double value = depth == 0
                        ? evaluate(next)
                        : minValue(game, evaluate, next, alpha, double.PositiveInfinity, 1, depth);
                    if (value > alpha)
                    {
                        alpha = value;
                        best = action;
                    }
                }
                return best;
            };
        }

        private static double maxValue<S, A, P>(Game<S, A, P> game, Func<S, double> evaluate, S state, double alpha,
            double beta, int d, int depth)
        {
            if (d > depth || game.isTerminal(state))
            {
                return evaluate(state);
            }
            double v = double.NegativeInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Max(v, minValue(game, evaluate, game.getResult(state, action), alpha, beta, d + 1, depth));
                if (v >= beta)
                {
                    return v;
                }
                alpha = Math.Max(alpha, v);
            }
            return v;
        }

        private static double minValue<S, A, P>(Game<S, A, P> game, Func<S, double> evaluate, S state, double alpha,
            double beta, int d, int depth)
        {
            if (d > depth || game.isTerminal(state))
            {
                return evaluate(state);
            }
            double v = double.PositiveInfinity;
            foreach (A action in game.getActions(state))
            {
                v = Math.Min(v, maxValue(game, evaluate, game.getResult(state, action), alpha, beta, d + 1, depth));
                if (v <= alpha)
                {
                    return v;
                }
                beta = Math.Min(beta, v);
            }
            return v;
        }

        /**
         * Plays the given number of games of self-play, each agent moving
         * greedily on the current evaluation or at random with probability
         * epsilon, and updates the weights after every move.
         *
         * @return the learned weights.
         */
        public static double[] tdSelfPlay<S, A, P>(Game<S, A, P> game, Func<S, double[]> features, Random random,
            int episodes = 2000, double alpha = 0.01, double epsilon = 0.1, double[] weights = null)
        {
            double[] w = weights != null
                ? (double[])weights.Clone()
                : new double[features(game.getInitialState()).Length];
            for (int episode = 0; episode < episodes; episode++)
            {
                S state = game.getInitialState();
                while (!game.isTerminal(state))
                {
                    List<A> moves = game.getActions(state);
                    A move = random.NextDouble() < epsilon
                        ? moves[random.Next(moves.Count)]
                        : linearEvaluationPlayer(game, w, features)(state);
                    S successor = game.getResult(state, move);
                    double[] f = features(state);
                    double delta = linearEvaluation(game, w, features, successor) -
                                   linearEvaluation(game, w, features, state);
                    for (int i = 0; i < w.Length; i++)
                    {
                        w[i] += alpha * delta * f[i];
                    }
                    state = successor;
                }
            }
            return w;
        }
    }
}
