using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.nlp.text
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.5
     * (3rd Edition: Section 22.3).<br>
     * <br>
     * The metadata of an indexed document: its title, its url and its number
     * of words.
     *
     * @author Donato Meoli
     */
    public class Document
    {
        public readonly string title;
        public readonly string url;
        public readonly int nwords;

        public Document(string title, string url, int nwords)
        {
            this.title = title;
            this.url = url;
            this.nwords = nwords;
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
            Document other = (Document)o;
            return title == other.title && url == other.url && nwords == other.nwords;
        }

        public override int GetHashCode()
        {
            return (title + "|" + url).GetHashCode() ^ nwords;
        }

        public override string ToString()
        {
            return "Document(" + title + ", " + url + ", " + nwords + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.1.5
     * (3rd Edition: Section 22.3).<br>
     * <br>
     * A very simple information retrieval system: an inverted index from
     * each word, except the stopwords, to the number of its occurrences in
     * each document. A query returns the n documents of best score among
     * those that contain its rarest word, the score of a document being the
     * sum over the words of the query of log(1 + count) / log(1 + the number
     * of words of the document). The title of a document is its first line.
     *
     * @author Donato Meoli
     */
    public class IRSystem
    {
        private readonly Dictionary<string, Dictionary<int, int>> index = new Dictionary<string, Dictionary<int, int>>();
        private readonly HashSet<string> stopwords;
        private readonly List<Document> documents = new List<Document>();

        public IRSystem(string stopwords = "the a of")
        {
            this.stopwords = new HashSet<string>(TextUtils.words(stopwords));
        }

        /**
         * Indexes the text of a document.
         */
        public void indexDocument(string text, string url)
        {
            int newline = text.IndexOf('\n');
            string title = (newline >= 0 ? text.Substring(0, newline) : text).Trim();
            List<string> docwords = TextUtils.words(text);
            int docid = documents.Count;
            documents.Add(new Document(title, url, docwords.Count));
            foreach (string word in docwords)
            {
                if (stopwords.Contains(word))
                {
                    continue;
                }
                if (!index.TryGetValue(word, out Dictionary<int, int> postings))
                {
                    postings = new Dictionary<int, int>();
                    index[word] = postings;
                }
                postings[docid] = postings.GetValueOrDefault(docid) + 1;
            }
        }

        /**
         * @return the (score, docid) pairs of the n best documents, the best
         *         first (the ties to the larger docid, as in aima-python).
         */
        public List<(double score, int docid)> query(string queryText, int n = 10)
        {
            List<string> qwords = TextUtils.words(queryText).Where(w => !stopwords.Contains(w)).ToList();
            if (qwords.Count == 0)
            {
                return new List<(double, int)>();
            }
            string shortest = qwords[0];
            foreach (string w in qwords)
            {
                if (postingsOf(w).Count < postingsOf(shortest).Count)
                {
                    shortest = w;
                }
            }
            return postingsOf(shortest).Keys.Select(docid => (totalScore(qwords, docid), docid))
                .OrderByDescending(r => r.Item1).ThenByDescending(r => r.docid).Take(n).ToList();
        }

        /**
         * @return the score of the word for the document.
         */
        public double score(string word, int docid)
        {
            return Math.Log(1 + postingsOf(word).GetValueOrDefault(docid)) / Math.Log(1 + documents[docid].nwords);
        }

        public double totalScore(List<string> words, int docid)
        {
            return words.Sum(w => score(w, docid));
        }

        public List<Document> getDocuments()
        {
            return new List<Document>(documents);
        }

        private Dictionary<int, int> postingsOf(string word)
        {
            return index.GetValueOrDefault(word) ?? new Dictionary<int, int>();
        }

        public override string ToString()
        {
            return "IRSystem(" + documents.Count + " documents)";
        }
    }
}
