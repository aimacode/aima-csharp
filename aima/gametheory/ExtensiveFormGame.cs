using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.gametheory
{
    /**
     * A finite game in extensive form with perfect information: a leaf holds
     * the payoffs, one per player (the players being numbered from 0), and a
     * decision node the player who moves and the subtree of each of its
     * actions, in order.
     *
     * @author Donato Meoli
     */
    public class GameTree<A>
    {
        private readonly double[] payoffs;
        private readonly int player;
        private readonly List<(A action, GameTree<A> subtree)> moves;

        private GameTree(double[] payoffs, int player, List<(A, GameTree<A>)> moves)
        {
            this.payoffs = payoffs;
            this.player = player;
            this.moves = moves;
        }

        public static GameTree<A> leaf(params double[] payoffs)
        {
            return new GameTree<A>((double[])payoffs.Clone(), -1, null);
        }

        public static GameTree<A> decision(int player, params (A action, GameTree<A> subtree)[] moves)
        {
            if (moves.Length == 0)
            {
                throw new ArgumentException("A decision node needs at least one action.");
            }
            return new GameTree<A>(null, player, moves.ToList());
        }

        public bool isLeaf()
        {
            return moves == null;
        }

        public double[] getPayoffs()
        {
            return payoffs;
        }

        public int getPlayer()
        {
            return player;
        }

        public List<(A action, GameTree<A> subtree)> getMoves()
        {
            return moves;
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section
     * 18.2.4.<br>
     * <br>
     * Backward induction on a finite extensive-form game of perfect
     * information: at each decision node, from the leaves up, the player who
     * moves picks the action whose subtree gives it the largest payoff (the
     * first such action, on ties), so that the choices make up a
     * subgame-perfect equilibrium. On a two-player zero-sum game it is
     * minimax.
     *
     * @author Donato Meoli
     */
    public static class ExtensiveFormGame
    {
        /**
         * @return the payoffs of the equilibrium and the strategy, as a map
         *         from the history of each decision node (the list of the
         *         actions that lead to it from the root) to the action chosen
         *         there; the equilibrium path is the sequence of the actions
         *         chosen from the root on.
         */
        public static (double[] payoffs, Dictionary<IList<A>, A> strategy) backwardInduction<A>(GameTree<A> tree)
        {
            Dictionary<IList<A>, A> strategy = new Dictionary<IList<A>, A>(new HistoryComparer<A>());
            double[] payoffs = solve(tree, new List<A>(), strategy);
            return (payoffs, strategy);
        }

        private static double[] solve<A>(GameTree<A> tree, List<A> history, Dictionary<IList<A>, A> strategy)
        {
            if (tree.isLeaf())
            {
                return (double[])tree.getPayoffs().Clone();
            }
            int player = tree.getPlayer();
            A bestAction = default(A);
            double[] best = null;
            foreach ((A action, GameTree<A> subtree) in tree.getMoves())
            {
                List<A> next = new List<A>(history) { action };
                double[] payoffs = solve(subtree, next, strategy);
                if (best == null || payoffs[player] > best[player])
                {
                    bestAction = action;
                    best = payoffs;
                }
            }
            strategy[history] = bestAction;
            return best;
        }

        // histories compared by their actions
        private class HistoryComparer<A> : IEqualityComparer<IList<A>>
        {
            public bool Equals(IList<A> x, IList<A> y)
            {
                return x.SequenceEqual(y);
            }

            public int GetHashCode(IList<A> history)
            {
                int hashCode = 17;
                foreach (A a in history)
                {
                    hashCode = unchecked(37 * hashCode + (a == null ? 0 : a.GetHashCode()));
                }
                return hashCode;
            }
        }
    }
}
