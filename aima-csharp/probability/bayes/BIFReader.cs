using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.util;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2
     * (3rd Edition: Section 14.2).<br>
     * <br>
     * Reads a Bayesian network with discrete, possibly multi-valued, variables
     * from the Bayesian Interchange Format (BIF) of the Bayesian Network
     * Repository, the format of the car insurance network of Section 16.1 of
     * aima-data. Each variable becomes a random variable over an arbitrary
     * token domain (its name must then start with an upper case letter) and
     * each probability block a full conditional probability table.
     *
     * @author Donato Meoli
     */
    public class BIFReader
    {
        private static readonly Regex VARIABLE = new Regex(@"variable\s+(\w+)\s*\{[^}]*?\{([^}]*)\}");
        private static readonly Regex PROBABILITY = new Regex(@"probability\s*\(\s*([^)]*?)\s*\)\s*\{(.*?)\}", RegexOptions.Singleline);
        private static readonly Regex TABLE = new Regex(@"table\s+([^;]+);");
        private static readonly Regex ROW = new Regex(@"\(([^)]*)\)\s*([^;]+);");

        private readonly Dictionary<string, RandVar> variables = new Dictionary<string, RandVar>();
        private readonly Dictionary<string, List<string>> parentsOf = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, string> bodyOf = new Dictionary<string, string>();
        private readonly Dictionary<string, FiniteNode> nodes = new Dictionary<string, FiniteNode>();
        // the variables in the order of the file
        private readonly List<string> names = new List<string>();

        /**
         * @param text
         *            the network in BIF.
         * @return the Bayesian network.
         */
        public static BayesianNetwork read(string text)
        {
            return new BIFReader().parse(text);
        }

        private BayesianNetwork parse(string text)
        {
            foreach (Match m in VARIABLE.Matches(text))
            {
                string name = m.Groups[1].Value;
                object[] values = m.Groups[2].Value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0)
                    .Cast<object>().ToArray();
                variables[name] = new RandVar(name, new ArbitraryTokenDomain(values));
                names.Add(name);
            }
            foreach (Match m in PROBABILITY.Matches(text))
            {
                string header = m.Groups[1].Value;
                string child = header;
                List<string> parents = new List<string>();
                int bar = header.IndexOf('|');
                if (bar >= 0)
                {
                    child = header.Substring(0, bar);
                    parents = header.Substring(bar + 1).Split(',').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                }
                child = child.Trim();
                parentsOf[child] = parents;
                bodyOf[child] = m.Groups[2].Value;
            }
            List<Node> roots = new List<Node>();
            foreach (string name in names)
            {
                FiniteNode node = nodeFor(name);
                if (node.isRoot())
                {
                    roots.Add(node);
                }
            }
            return new BayesNet(roots.ToArray());
        }

        // builds the node of a variable after those of its parents, as the
        // order of the file need not be topological
        private FiniteNode nodeFor(string name)
        {
            if (nodes.TryGetValue(name, out FiniteNode built))
            {
                return built;
            }
            if (!variables.TryGetValue(name, out RandVar rv) || !parentsOf.TryGetValue(name, out List<string> parents))
            {
                throw new ArgumentException("No variable or no probability block for " + name);
            }
            Node[] parentNodes = parents.Select(p => (Node)nodeFor(p)).ToArray();
            FiniteDomain domain = (FiniteDomain)rv.getDomain();
            int rowSize = domain.size();
            double[] values = new double[ProbUtil.expectedSizeOfProbabilityTable(
                parents.Select(p => (RandomVariable)variables.GetValueOrDefault(p)).Append(rv).ToArray())];
            string body = bodyOf.GetValueOrDefault(name);
            Match table = TABLE.Match(body);
            if (table.Success)
            {
                // the whole table, row by row (a single row for a root)
                double[] probs = parseNumbers(table.Groups[1].Value);
                Array.Copy(probs, values, probs.Length);
            }
            else
            {
                foreach (Match row in ROW.Matches(body))
                {
                    string[] key = row.Groups[1].Value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0).ToArray();
                    int index = 0;
                    for (int i = 0; i < parents.Count; i++)
                    {
                        FiniteDomain parentDomain = (FiniteDomain)variables.GetValueOrDefault(parents[i]).getDomain();
                        index = index * parentDomain.size() + parentDomain.getOffset(key[i]);
                    }
                    double[] probs = parseNumbers(row.Groups[2].Value);
                    Array.Copy(probs, 0, values, index * rowSize, rowSize);
                }
            }
            FiniteNode node = new FullCPTNode(rv, values, parentNodes);
            nodes[name] = node;
            return node;
        }

        private static double[] parseNumbers(string s)
        {
            return s.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0)
                .Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        }
    }
}
