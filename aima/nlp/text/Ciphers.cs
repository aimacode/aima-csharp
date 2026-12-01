using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using aima.core.probability.util;
using aima.core.search.framework;
using aima.core.search.framework.problem;
using aima.core.search.framework.qsearch;
using aima.core.search.informed;

namespace aima.core.nlp.text
{
    /**
     * Shift ciphers (an example application of aima-python, not in the
     * book): a shift cipher rotates the letters of the alphabet by n, as
     * rot13. Decoding tries the 26 shifts and keeps the most likely one
     * according to a bigram model of the characters of a training text, with
     * add-one smoothing.
     *
     * @author Donato Meoli
     */
    public class ShiftDecoder
    {
        public const string ALPHABET = "abcdefghijklmnopqrstuvwxyz";

        private readonly CountingProbDist<string> P2;

        public ShiftDecoder(string trainingText)
        {
            P2 = new CountingProbDist<string>(TextUtils.bigrams(TextUtils.canonicalize(trainingText)), 1);
        }

        /**
         * @return the product of the probabilities of the bigrams of the text.
         */
        public double score(string plaintext)
        {
            double s = 1.0;
            foreach (string bigram in TextUtils.bigrams(plaintext))
            {
                s *= P2.probability(bigram);
            }
            return s;
        }

        /**
         * @return the shift of the ciphertext of best score (the smallest
         *         shift in case of ties).
         */
        public string decode(string ciphertext)
        {
            string best = ciphertext;
            double bestScore = double.NegativeInfinity;
            for (int i = 0; i < ALPHABET.Length; i++)
            {
                string candidate = shiftEncode(ciphertext, i);
                double s = score(candidate);
                if (s > bestScore)
                {
                    best = candidate;
                    bestScore = s;
                }
            }
            return best;
        }

        /**
         * @return the text with each letter moved up by n letters, keeping
         *         its case.
         */
        public static string shiftEncode(string plaintext, int n)
        {
            return encode(plaintext, ALPHABET.Substring(n) + ALPHABET.Substring(0, n));
        }

        public static string rot13(string plaintext)
        {
            return shiftEncode(plaintext, 13);
        }

        /**
         * @return the text encoded with a permutation of the alphabet, for
         *         lowercase and uppercase letters.
         */
        public static string encode(string plaintext, string code)
        {
            string from = ALPHABET + ALPHABET.ToUpperInvariant();
            string to = code + code.ToUpperInvariant();
            Dictionary<char, char> table = new Dictionary<char, char>();
            for (int i = 0; i < from.Length; i++)
            {
                table[from[i]] = to[i];
            }
            return translate(plaintext, c => table.TryGetValue(c, out char t) ? t.ToString() : c.ToString());
        }

        /**
         * @return the text with each character replaced by the function.
         */
        public static string translate(string plaintext, Func<char, string> function)
        {
            StringBuilder result = new StringBuilder();
            foreach (char c in plaintext)
            {
                result.Append(function(c));
            }
            return result.ToString();
        }
    }

    /**
     * Permutation ciphers (an example application of aima-python, not in the
     * book): a permutation cipher replaces each letter by another, as a
     * permutation of the alphabet. As there are 26! permutations, decoding is a
     * search: a state is a partial map from the letters of the ciphertext to
     * letters of the plaintext, and an action extends it with a pair, mapping
     * the most frequent letter not yet mapped to each letter not yet used. A
     * greedy best-first graph search, guided by minus the log probability of
     * the text decoded so far, stops at the first complete map. The
     * probability of a text is the product of the probabilities of its words,
     * of its characters and of its bigrams of characters, according to models
     * of a training text, each increased by a small constant against log(0).
     *
     * @author Donato Meoli
     */
    public class PermutationDecoder
    {
        private readonly UnigramWordModel Pwords;
        private readonly CountingProbDist<char> P1;
        private readonly NgramCharModel P2;
        private string ciphertext;
        private List<char> chardomain;

        public PermutationDecoder(string trainingText)
        {
            List<string> words = TextUtils.words(trainingText);
            Pwords = new UnigramWordModel(words);
            P1 = new CountingProbDist<char>(trainingText);
            P2 = new NgramCharModel(2, words);
        }

        /**
         * @return a decoding of the ciphertext, canonicalized.
         */
        public string decode(string ciphertext)
        {
            this.ciphertext = TextUtils.canonicalize(ciphertext);
            // the domain of the search: the letters of the ciphertext
            chardomain = this.ciphertext.Where(c => c != ' ').Distinct().OrderBy(c => c).ToList();
            DecoderFunctions functions = new DecoderFunctions(this);
            Problem problem = new Problem("", functions, functions, functions);
            List<agent.Action> actions = new GreedyBestFirstSearch(new GraphSearch(), functions).search(problem);
            Dictionary<char, char> code = new Dictionary<char, char>();
            foreach (agent.Action action in actions)
            {
                if (action is MapAction m)
                {
                    code[m.fromChar] = m.toChar;
                }
            }
            return decodeWith(code);
        }

        /**
         * @return minus the log probability of the text decoded by the
         *         (partial) code, letters not in the code staying as they are
         *         (the probability itself underflows to 0 on long texts).
         */
        public double score(Dictionary<char, char> code)
        {
            string text = decodeWith(code);
            double logP = 0;
            foreach (string w in TextUtils.words(text))
            {
                logP += Math.Log(Pwords.probability(w) + 1e-20);
            }
            foreach (char c in text)
            {
                logP += Math.Log(P1.probability(c) + 1e-5);
            }
            foreach (string b in TextUtils.bigrams(text))
            {
                logP += Math.Log(P2.probability(new NGram(b.Substring(0, 1), b.Substring(1))) + 1e-10);
            }
            return -logP;
        }

        private string decodeWith(Dictionary<char, char> code)
        {
            return ShiftDecoder.translate(ciphertext, c => (code.TryGetValue(c, out char d) ? d : c).ToString());
        }

        // a state is the string of the pairs (ciphertext letter, plaintext
        // letter) of the map, sorted by the first one
        private static Dictionary<char, char> codeOf(object state)
        {
            string pairs = (string)state;
            Dictionary<char, char> code = new Dictionary<char, char>();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                code[pairs[i]] = pairs[i + 1];
            }
            return code;
        }

        private static string stateOf(Dictionary<char, char> code)
        {
            return string.Concat(code.OrderBy(e => e.Key).Select(e => e.Key.ToString() + e.Value));
        }

        /** The action of mapping a letter of the ciphertext to a letter of the plaintext. */
        private class MapAction : agent.Action
        {
            public readonly char fromChar;
            public readonly char toChar;

            public MapAction(char fromChar, char toChar)
            {
                this.fromChar = fromChar;
                this.toChar = toChar;
            }

            public bool isNoOp()
            {
                return false;
            }

            public override string ToString()
            {
                return fromChar + "->" + toChar;
            }
        }

        private class DecoderFunctions : ActionsFunction, ResultFunction, GoalTest, HeuristicFunction
        {
            private readonly PermutationDecoder decoder;

            public DecoderFunctions(PermutationDecoder decoder)
            {
                this.decoder = decoder;
            }

            public HashSet<agent.Action> actions(object state)
            {
                Dictionary<char, char> code = codeOf(state);
                // the most frequent letter not yet mapped (the first in case of ties)
                char? fromChar = null;
                foreach (char c in decoder.chardomain)
                {
                    if (!code.ContainsKey(c) && (fromChar == null || decoder.P1.probability(c) > decoder.P1.probability(fromChar.Value)))
                    {
                        fromChar = c;
                    }
                }
                HashSet<agent.Action> actions = new HashSet<agent.Action>();
                if (fromChar.HasValue)
                {
                    foreach (char toChar in ShiftDecoder.ALPHABET)
                    {
                        if (!code.ContainsValue(toChar))
                        {
                            actions.Add(new MapAction(fromChar.Value, toChar));
                        }
                    }
                }
                return actions;
            }

            public object result(object state, agent.Action action)
            {
                MapAction m = (MapAction)action;
                Dictionary<char, char> code = codeOf(state);
                code[m.fromChar] = m.toChar;
                return stateOf(code);
            }

            public bool isGoalState(object state)
            {
                return ((string)state).Length / 2 >= decoder.chardomain.Count;
            }

            public double h(object state)
            {
                return decoder.score(codeOf(state));
            }
        }
    }
}
