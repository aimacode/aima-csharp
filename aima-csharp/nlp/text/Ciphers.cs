using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using aima.core.probability.util;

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
}
