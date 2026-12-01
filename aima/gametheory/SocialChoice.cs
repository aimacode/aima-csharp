using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.gametheory
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 18.4.
     * <br>
     * <br>
     * Voting procedures, which make a collective decision from the
     * preferences of the voters, each a ballot ranking the candidates from the
     * most to the least preferred: plurality voting, the Borda count and the
     * Condorcet winner, which beats every other candidate in a pairwise
     * majority vote and may not exist (Condorcet's paradox). Ties go to the
     * candidate that appears first in the ballots, and no ballots elect nobody
     * (default(T), and no Condorcet winner), a case the book does not discuss.
     *
     * @author Donato Meoli
     */
    public static class SocialChoice
    {
        /**
         * @return the candidate ranked first by the most voters.
         */
        public static T pluralityWinner<T>(List<List<T>> preferences)
        {
            List<T> candidates = new List<T>();
            Dictionary<T, int> firsts = new Dictionary<T, int>();
            foreach (List<T> ballot in preferences)
            {
                if (!firsts.ContainsKey(ballot[0]))
                {
                    candidates.Add(ballot[0]);
                }
                firsts[ballot[0]] = firsts.GetValueOrDefault(ballot[0]) + 1;
            }
            return best(candidates, firsts);
        }

        /**
         * @return the winner of the Borda count: with k candidates, each voter
         *         gives k points to its first choice, k - 1 to the second,
         *         down to 1 to the last.
         */
        public static T bordaWinner<T>(List<List<T>> preferences)
        {
            List<T> candidates = new List<T>();
            Dictionary<T, int> scores = new Dictionary<T, int>();
            foreach (List<T> ballot in preferences)
            {
                for (int rank = 0; rank < ballot.Count; rank++)
                {
                    if (!scores.ContainsKey(ballot[rank]))
                    {
                        candidates.Add(ballot[rank]);
                    }
                    scores[ballot[rank]] = scores.GetValueOrDefault(ballot[rank]) + ballot.Count - rank;
                }
            }
            return best(candidates, scores);
        }

        /**
         * @param winner
         *            on return, the Condorcet winner if there is one.
         * @return true if a candidate beats every other one in a pairwise
         *         majority vote.
         */
        public static bool condorcetWinner<T>(List<List<T>> preferences, out T winner)
        {
            if (preferences.Count == 0)
            {
                winner = default(T);
                return false;
            }
            List<T> candidates = preferences[0];
            foreach (T a in candidates)
            {
                bool beatsAll = true;
                foreach (T b in candidates)
                {
                    if (!a.Equals(b))
                    {
                        int votes = preferences.Count(ballot => ballot.IndexOf(a) < ballot.IndexOf(b));
                        if (votes <= preferences.Count / 2.0)
                        {
                            beatsAll = false;
                            break;
                        }
                    }
                }
                if (beatsAll)
                {
                    winner = a;
                    return true;
                }
            }
            winner = default(T);
            return false;
        }

        private static T best<T>(List<T> candidates, Dictionary<T, int> scores)
        {
            if (candidates.Count == 0)
            {
                return default(T);
            }
            T winner = candidates[0];
            foreach (T c in candidates)
            {
                if (scores.GetValueOrDefault(c) > scores.GetValueOrDefault(winner))
                {
                    winner = c;
                }
            }
            return winner;
        }
    }
}
