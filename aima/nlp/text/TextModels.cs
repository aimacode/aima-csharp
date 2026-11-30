using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using aima.core.probability.util;

namespace aima.core.nlp.text
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.1
     * (3rd Edition: Section 22.1.1).<br>
     * <br>
     * A sequence of n tokens (words or characters), the key of an n-gram
     * model.
     *
     * @author Donato Meoli
     */
    public class NGram
    {
        private readonly string[] tokens;

        public NGram(params string[] tokens)
        {
            this.tokens = tokens;
        }

        public NGram(IEnumerable<string> tokens) : this(tokens.ToArray())
        {

        }

        public int size()
        {
            return tokens.Length;
        }

        public string get(int i)
        {
            return tokens[i];
        }

        public List<string> getTokens()
        {
            return tokens.ToList();
        }

        /**
         * @return the n-gram without its last token.
         */
        public NGram prefix()
        {
            return new NGram(tokens.Take(tokens.Length - 1));
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            return tokens.SequenceEqual(((NGram)o).tokens);
        }

        public override int GetHashCode()
        {
            int hashCode = 17;
            foreach (string t in tokens)
            {
                hashCode = unchecked(31 * hashCode + t.GetHashCode());
            }
            return hashCode;
        }

        public override string ToString()
        {
            return "(" + string.Join(", ", tokens) + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1
     * (3rd Edition: Section 22.1).<br>
     * <br>
     * A unigram model of words, the frequencies of the words of a corpus,
     * which can generate random text.
     *
     * @author Donato Meoli
     */
    public class UnigramWordModel : CountingProbDist<string>
    {
        public UnigramWordModel(IEnumerable<string> observations, double defaultCount = 0)
            : base(observations, defaultCount)
        {

        }

        /**
         * @return n words sampled from the model, separated by blanks.
         */
        public string samples(int n, Random random)
        {
            return string.Join(" ", Enumerable.Range(0, n).Select(i => sample(random)));
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.1
     * (3rd Edition: Section 22.1.1).<br>
     * <br>
     * An n-gram model of words: the distribution of the n-grams of a corpus,
     * taken with a sliding window, and the conditional distributions
     * P(w<sub>n</sub> | w<sub>1</sub>, ..., w<sub>n-1</sub>), with which it
     * generates random text as a Markov chain of order n - 1.
     *
     * @author Donato Meoli
     */
    public class NgramWordModel : CountingProbDist<NGram>
    {
        protected readonly int n;
        private readonly Dictionary<NGram, CountingProbDist<string>> condProb = new Dictionary<NGram, CountingProbDist<string>>();

        public NgramWordModel(int n, IEnumerable<string> words = null, double defaultCount = 0) : base(null, defaultCount)
        {
            this.n = n;
            if (words != null)
            {
                addSequence(words.ToList());
            }
        }

        /**
         * Adds each n-gram of the words, with a sliding window.
         */
        public virtual void addSequence(List<string> words)
        {
            for (int i = 0; i + n <= words.Count; i++)
            {
                NGram t = new NGram(words.Skip(i).Take(n));
                add(t);
                addCondProb(t);
            }
        }

        private void addCondProb(NGram ngram)
        {
            NGram prefix = ngram.prefix();
            if (!condProb.TryGetValue(prefix, out CountingProbDist<string> dist))
            {
                dist = new CountingProbDist<string>();
                condProb[prefix] = dist;
            }
            dist.add(ngram.get(ngram.size() - 1));
        }

        /**
         * @return P(w<sub>n</sub> | w<sub>1</sub>, ..., w<sub>n-1</sub>), or
         *         null if the prefix has never been seen.
         */
        public CountingProbDist<string> getCondProb(params string[] prefix)
        {
            return condProb.GetValueOrDefault(new NGram(prefix));
        }

        /**
         * @return nwords words generated from a random n-gram, each next one
         *         sampled given the last n - 1 (at least n words).
         */
        public string samples(int nwords, Random random)
        {
            List<string> output = sample(random).getTokens();
            for (int i = n; i < nwords; i++)
            {
                CountingProbDist<string> next = condProb.GetValueOrDefault(new NGram(output.Skip(output.Count - n + 1)));
                if (next == null)
                {
                    break;
                }
                output.Add(next.sample(random));
            }
            return string.Join(" ", output);
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.2
     * (3rd Edition: Section 22.1.1).<br>
     * <br>
     * An n-gram model of characters, trained on the characters of each word
     * preceded by a blank, which marks the beginning of the words.
     *
     * @author Donato Meoli
     */
    public class NgramCharModel : NgramWordModel
    {
        public NgramCharModel(int n, IEnumerable<string> words = null, double defaultCount = 0) : base(n, null, defaultCount)
        {
            if (words != null)
            {
                addSequence(words.ToList());
            }
        }

        public override void addSequence(List<string> words)
        {
            foreach (string word in words)
            {
                base.addSequence((" " + word).Select(c => c.ToString()).ToList());
            }
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.2
     * (3rd Edition: Section 22.1.1).<br>
     * <br>
     * A unigram model of characters, the frequencies of the characters of
     * the words.
     *
     * @author Donato Meoli
     */
    public class UnigramCharModel : CountingProbDist<char>
    {
        public UnigramCharModel(IEnumerable<string> words = null, double defaultCount = 0) : base(null, defaultCount)
        {
            foreach (string word in words ?? Enumerable.Empty<string>())
            {
                foreach (char c in word)
                {
                    add(c);
                }
            }
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.3
     * (3rd Edition: Section 22.1.2).<br>
     * <br>
     * Word segmentation with the Viterbi algorithm: best[i] is the
     * probability of the most likely segmentation of the first i characters
     * by a unigram word model, best[i] = max<sub>j</sub> P(text[j..i))
     * best[j], and the words are read back from the end.
     *
     * @author Donato Meoli
     */
    public static class ViterbiSegmentation
    {
        /**
         * @param probability
         *            on return, the probability of the segmentation.
         * @return the most likely sequence of words of the text.
         */
        public static List<string> segment(string text, CountingProbDist<string> P, out double probability)
        {
            int n = text.Length;
            string[] words = new string[n + 1];
            double[] best = new double[n + 1];
            best[0] = 1.0;
            words[0] = "";
            for (int i = 1; i <= n; i++)
            {
                words[i] = text.Substring(i - 1, 1);
            }
            for (int i = 0; i <= n; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    string w = text.Substring(j, i - j);
                    double score = P.probability(w) * best[i - w.Length];
                    if (score >= best[i])
                    {
                        best[i] = score;
                        words[i] = w;
                    }
                }
            }
            List<string> sequence = new List<string>();
            int k = n;
            while (k > 0)
            {
                sequence.Insert(0, words[k]);
                k -= words[k].Length;
            }
            probability = best[n];
            return sequence;
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1
     * (3rd Edition: Section 22.1).<br>
     * <br>
     * The tokenization of aima-python: the words of a text are its maximal
     * runs of lowercase letters and digits, after lowering the case.
     *
     * @author Donato Meoli
     */
    public static class TextUtils
    {
        private static readonly Regex WORD = new Regex("[a-z0-9]+");

        public static List<string> words(string text)
        {
            return WORD.Matches(text.ToLowerInvariant()).Select(m => m.Value).ToList();
        }

        /**
         * @return the words of the text separated by single blanks.
         */
        public static string canonicalize(string text)
        {
            return string.Join(" ", words(text));
        }

        /**
         * @return the pairs of consecutive characters of the text.
         */
        public static List<string> bigrams(string text)
        {
            return Enumerable.Range(0, Math.Max(0, text.Length - 1)).Select(i => text.Substring(i, 2)).ToList();
        }

        /**
         * @return the pairs of consecutive elements of the sequence.
         */
        public static List<List<T>> bigrams<T>(List<T> seq)
        {
            return Enumerable.Range(0, Math.Max(0, seq.Count - 1)).Select(i => new List<T> { seq[i], seq[i + 1] }).ToList();
        }
    }
}
