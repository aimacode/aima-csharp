using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.probability.programming
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 15.15.<br>
     * <br>
     *
     * <pre>
     * function GENERATE-MARKOV-LETTERS(&lambda;) returns a vector of letters
     *   n ~ Poisson(&lambda;)
     *   letters &lt;- [ ]
     *   letter_probs &lt;- MARKOV-INITIAL()
     *   for i = 1 to n do
     *       letters[i] ~ Categorical(letter_probs)
     *       letter_probs &lt;- MARKOV-TRANSITION(letters[i])
     *   return letters
     * </pre>
     *
     * Figure 15.15 Generative program for an improved optical character
     * recognition model that generates letters according to a letter bigram
     * model whose pairwise letter frequencies are estimated from a list of
     * English words.<br>
     * <br>
     * <b>Note:</b> after a letter with no recorded successor, the next letter
     * is drawn from MARKOV-INITIAL again.
     *
     * @author Donato Meoli
     */
    public class GenerateMarkovLetters
    {
        private readonly Dictionary<char, double> initial = new Dictionary<char, double>();
        private readonly Dictionary<char, Dictionary<char, double>> transition = new Dictionary<char, Dictionary<char, double>>();

        /**
         * Estimate MARKOV-INITIAL, the distribution of the first letters, and
         * MARKOV-TRANSITION, for each letter the distribution of the letter
         * that follows it, from a list of words (the words that are not made
         * of ASCII letters only are skipped).
         */
        public GenerateMarkovLetters(IEnumerable<string> words)
        {
            Dictionary<char, int> initialCounts = new Dictionary<char, int>();
            Dictionary<char, Dictionary<char, int>> transitionCounts = new Dictionary<char, Dictionary<char, int>>();
            foreach (string word in words)
            {
                if (word.Length == 0 || !word.All(c => c < 128 && char.IsLetter(c)))
                {
                    continue;
                }
                string w = word.ToLowerInvariant();
                initialCounts[w[0]] = initialCounts.GetValueOrDefault(w[0]) + 1;
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    Dictionary<char, int> next;
                    if (!transitionCounts.TryGetValue(w[i], out next))
                    {
                        next = new Dictionary<char, int>();
                        transitionCounts[w[i]] = next;
                    }
                    next[w[i + 1]] = next.GetValueOrDefault(w[i + 1]) + 1;
                }
            }
            initial = normalize(initialCounts);
            foreach (KeyValuePair<char, Dictionary<char, int>> entry in transitionCounts)
            {
                transition[entry.Key] = normalize(entry.Value);
            }
        }

        /**
         * @return MARKOV-INITIAL(), the distribution of the first letter.
         */
        public Dictionary<char, double> markovInitial()
        {
            return initial;
        }

        /**
         * @return MARKOV-TRANSITION(letter), the distribution of the letter
         *         after the given one (MARKOV-INITIAL if it has no recorded
         *         successor).
         */
        public Dictionary<char, double> markovTransition(char letter)
        {
            Dictionary<char, double> probs;
            if (transition.TryGetValue(letter, out probs))
            {
                return probs;
            }
            return initial;
        }

        // function GENERATE-MARKOV-LETTERS(lambda) returns a vector of letters
        public List<char> generateMarkovLetters(double lambda, Random rng)
        {
            // n ~ Poisson(lambda)
            int n = Distributions.poisson(lambda, rng);
            // letters <- [ ]
            List<char> letters = new List<char>();
            // letter_probs <- MARKOV-INITIAL()
            Dictionary<char, double> letterProbs = markovInitial();
            // for i = 1 to n do
            for (int i = 0; i < n; i++)
            {
                // letters[i] ~ Categorical(letter_probs)
                letters.Add(Distributions.categorical(letterProbs, rng));
                // letter_probs <- MARKOV-TRANSITION(letters[i])
                letterProbs = markovTransition(letters[i]);
            }
            return letters;
        }

        private static Dictionary<char, double> normalize(Dictionary<char, int> counts)
        {
            double total = counts.Values.Sum();
            Dictionary<char, double> probs = new Dictionary<char, double>();
            foreach (KeyValuePair<char, int> entry in counts)
            {
                probs[entry.Key] = entry.Value / total;
            }
            return probs;
        }
    }
}
