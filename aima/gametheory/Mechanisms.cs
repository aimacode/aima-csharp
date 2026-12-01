using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.gametheory
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 18.4.
     * <br>
     * <br>
     * Mechanisms for multiagent interaction: the sealed-bid second-price
     * (Vickrey) auction, in which bidding one's true value is a dominant
     * strategy; the contract net protocol for the allocation of tasks
     * (Section 18.4.1), in which a manager announces each task and awards it
     * to the best bidder; and Rubinstein's alternating offers bargaining
     * (Section 18.4.4) over the split of a pie of size 1.
     *
     * @author Donato Meoli
     */
    public static class Mechanisms
    {
        /**
         * @return the highest bidder (the first one in case of ties) and the
         *         price it pays, the second highest bid (its own bid if it is
         *         the only bidder); with no bids nothing is sold, and the
         *         winner is default(B) at price 0 (the book does not discuss
         *         this case).
         */
        public static (B winner, double price) vickreyAuction<B>(List<(B bidder, double bid)> bids)
        {
            if (bids.Count == 0)
            {
                return (default(B), 0.0);
            }
            (B bidder, double bid) winner = bids[0];
            foreach ((B bidder, double bid) b in bids)
            {
                if (b.bid > winner.bid)
                {
                    winner = b;
                }
            }
            List<double> ranked = bids.Select(b => b.bid).OrderByDescending(x => x).ToList();
            double price = ranked.Count > 1 ? ranked[1] : ranked[0];
            return (winner.bidder, price);
        }

        /**
         * The contract net protocol: for each task every agent bids (null if
         * it cannot or will not do it), and the task goes to the best bid, the
         * lowest if the bids are costs, the highest otherwise (the first agent
         * in case of ties).
         *
         * @return for each task, the agent awarded and its bid, or null if
         *         nobody bid.
         */
        public static Dictionary<T, (A agent, double bid)?> contractNet<T, A>(List<T> tasks, List<A> agents,
            Func<A, T, double?> bid, bool costs = true)
        {
            Dictionary<T, (A agent, double bid)?> allocation = new Dictionary<T, (A agent, double bid)?>();
            foreach (T task in tasks)
            {
                (A agent, double bid)? award = null;
                foreach (A agent in agents)
                {
                    double? b = bid(agent, task);
                    if (b.HasValue && (!award.HasValue || (costs ? b.Value < award.Value.bid : b.Value > award.Value.bid)))
                    {
                        award = (agent, b.Value);
                    }
                }
                allocation[task] = award;
            }
            return allocation;
        }

        /**
         * @return the shares of the first proposer A and of B in the unique
         *         subgame perfect equilibrium of the alternating offers game,
         *         with discount factors in [0, 1): A keeps (1 -
         *         &gamma;<sub>B</sub>) / (1 - &gamma;<sub>A</sub>
         *         &gamma;<sub>B</sub>).
         */
        public static (double shareA, double shareB) alternatingOffersBargaining(double discountA, double discountB)
        {
            double shareA = (1 - discountB) / (1 - discountA * discountB);
            return (shareA, 1 - shareA);
        }
    }
}
