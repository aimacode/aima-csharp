using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.nlp.parsing
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 23.3
     * (3rd Edition: Section 22.2.1).<br>
     * <br>
     * A chart parser, which keeps in a chart the edges [i, j, A, found,
     * expects]: the words i..j-1 have been found to be the beginning found of
     * a rule A -&gt; found expects. The scanner extends the edges that expect
     * the category of the next word, the predictor adds the rules of the
     * category an edge expects, and the extender completes the edges that
     * expect the category of a complete edge. The parses are the complete
     * edges of S over all the words.
     *
     * @author Donato Meoli
     */
    public class Chart
    {
        /**
         * An edge of the chart. A found constituent is either a complete edge
         * or a word with its lexical category.
         */
        public class Edge
        {
            public readonly int start;
            public readonly int end;
            public readonly String lhs;
            public readonly List<object> found;
            public readonly List<String> expects;

            public Edge(int start, int end, String lhs, List<object> found, List<String> expects)
            {
                this.start = start;
                this.end = end;
                this.lhs = lhs;
                this.found = found;
                this.expects = expects;
            }

            public bool isComplete()
            {
                return expects.Count == 0;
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
                Edge other = (Edge)o;
                return start == other.start && end == other.end && lhs == other.lhs
                    && found.SequenceEqual(other.found) && expects.SequenceEqual(other.expects);
            }

            public override int GetHashCode()
            {
                int hashCode = start * 31 + end;
                hashCode = unchecked(hashCode * 31 + lhs.GetHashCode());
                foreach (object f in found)
                {
                    hashCode = unchecked(hashCode * 31 + f.GetHashCode());
                }
                foreach (String e in expects)
                {
                    hashCode = unchecked(hashCode * 31 + e.GetHashCode());
                }
                return hashCode;
            }

            public override String ToString()
            {
                return "[" + start + ", " + end + ", " + lhs + ", [" + string.Join(", ", found) + "], ["
                    + string.Join(", ", expects) + "]]";
            }
        }

        private readonly Grammar grammar;
        // chart[i]: the edges that end just before the i-th word
        private List<List<Edge>> chart;
        private List<HashSet<Edge>> inChart;

        public Chart(Grammar grammar)
        {
            this.grammar = grammar;
        }

        /**
         * @return the parses of the words (separated by blanks) as S.
         */
        public List<Edge> parses(String words, String S = "S")
        {
            return parses(words.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList(), S);
        }

        public List<Edge> parses(List<String> words, String S = "S")
        {
            parse(words, S);
            return chart[words.Count].Where(e => e.start == 0 && e.lhs == S && e.isComplete())
                .Select(e => new Edge(0, words.Count, S, e.found, new List<String>())).ToList();
        }

        /**
         * Fills the chart for the words.
         */
        public List<List<Edge>> parse(List<String> words, String S = "S")
        {
            chart = Enumerable.Range(0, words.Count + 1).Select(i => new List<Edge>()).ToList();
            inChart = Enumerable.Range(0, words.Count + 1).Select(i => new HashSet<Edge>()).ToList();
            addEdge(new Edge(0, 0, "S_", new List<object>(), new List<String> { S }));
            for (int i = 0; i < words.Count; i++)
            {
                scanner(i, words[i]);
            }
            return chart;
        }

        private void addEdge(Edge edge)
        {
            if (inChart[edge.end].Add(edge))
            {
                chart[edge.end].Add(edge);
                if (edge.isComplete())
                {
                    extender(edge);
                }
                else
                {
                    predictor(edge);
                }
            }
        }

        // for each edge expecting a word of this category here, extends it
        private void scanner(int j, String word)
        {
            List<Edge> edges = chart[j];
            for (int x = 0; x < edges.Count; x++)
            {
                Edge e = edges[x];
                if (!e.isComplete() && grammar.isa(word, e.expects[0]))
                {
                    List<object> found = new List<object>(e.found) { (e.expects[0], word) };
                    addEdge(new Edge(e.start, j + 1, e.lhs, found, e.expects.Skip(1).ToList()));
                }
            }
        }

        // adds the rules of the category the edge expects
        private void predictor(Edge edge)
        {
            String B = edge.expects[0];
            foreach (List<String> rhs in grammar.rewritesFor(B))
            {
                addEdge(new Edge(edge.end, edge.end, B, new List<object>(), rhs));
            }
            // B already derived the empty string here, before this edge was
            // added: the extender has run for it, so extend this edge too
            foreach (Edge empty in chart[edge.end].Where(e => e.start == edge.end && e.lhs == B && e.isComplete()).ToList())
            {
                addEdge(new Edge(edge.start, edge.end, edge.lhs, new List<object>(edge.found) { empty },
                    edge.expects.Skip(1).ToList()));
            }
        }

        // extends the edges that expect the category of the complete edge
        private void extender(Edge edge)
        {
            List<Edge> edges = chart[edge.start];
            for (int x = 0; x < edges.Count; x++)
            {
                Edge e = edges[x];
                if (!e.isComplete() && e.expects[0] == edge.lhs)
                {
                    List<object> found = new List<object>(e.found) { edge };
                    addEdge(new Edge(e.start, edge.end, e.lhs, found, e.expects.Skip(1).ToList()));
                }
            }
        }

        public override String ToString()
        {
            return "Chart(" + grammar + ")";
        }
    }
}
