using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability;
using aima.core.probability.bayes;
using aima.core.probability.bayes.exact;
using aima.core.probability.bayes.impl;
using aima.core.probability.domain;
using aima.core.probability.full;
using aima.core.probability.proposition;
using aima.core.probability.util;

namespace aima.test
{
    /**
     * A Bayesian network given by name, as the BayesNet of aima-python: each
     * node by its parents and its CPT, the variables Boolean (true first) or
     * with the given values. The queries and the joint distribution are those
     * of the library, with the variables and the evidence given by name.
     *
     * @author Donato Meoli
     */
    public sealed class Net
    {
        public sealed class Spec
        {
            public readonly string name;
            public readonly string[] parents;
            public readonly object[] values;
            public readonly Func<object[], double[]> cpt;

            public Spec(string name, string parents, object[] values, Func<object[], double[]> cpt)
            {
                this.name = name;
                this.parents = parents.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                this.values = values;
                this.cpt = cpt;
            }
        }

        public static readonly object[] BOOL = { true, false };

        public readonly BayesNet bn;
        public readonly List<string> variables = new List<string>();
        private readonly Dictionary<string, RandVar> rvs = new Dictionary<string, RandVar>();
        private readonly Dictionary<string, FullCPTNode> nodes = new Dictionary<string, FullCPTNode>();
        private readonly Dictionary<string, string[]> parents = new Dictionary<string, string[]>();
        private readonly Dictionary<string, object[]> domains = new Dictionary<string, object[]>();

        /**
         * A Boolean node: ptrue[i] is the probability of true given the i-th row
         * of the values of the parents, the first parent varying slowest and
         * true first.
         */
        public static Spec B(string name, string parents, params double[] ptrue)
        {
            int k = parents.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (ptrue.Length != 1 << k)
            {
                throw new ArgumentException("A row of the CPT of " + name + " for each value of its parents.");
            }
            return new Spec(name, parents, BOOL, row =>
            {
                int index = 0;
                foreach (object v in row)
                {
                    index = 2 * index + ((bool)v ? 0 : 1);
                }
                return new[] { ptrue[index], 1 - ptrue[index] };
            });
        }

        /** A node with the given values and the distribution over them given the values of the parents. */
        public static Spec D(string name, string parents, object[] values, Func<object[], double[]> cpt)
        {
            return new Spec(name, parents, values, cpt);
        }

        public Net(params Spec[] specs) : this((IEnumerable<Spec>)specs)
        {
        }

        public Net(IEnumerable<Spec> specs)
        {
            List<Node> roots = new List<Node>();
            foreach (Spec s in specs)
            {
                Domain domain = s.values.SequenceEqual(BOOL)
                    ? (Domain)new BooleanDomain()
                    : new ArbitraryTokenDomain(s.values);
                RandVar rv = new RandVar(s.name, domain);
                List<double> table = new List<double>();
                foreach (object[] row in rows(s.parents.Select(p => domains[p]).ToList()))
                {
                    table.AddRange(s.cpt(row));
                }
                FullCPTNode node = new FullCPTNode(rv, table.ToArray(), s.parents.Select(p => (Node)nodes[p]).ToArray());
                if (s.parents.Length == 0)
                {
                    roots.Add(node);
                }
                variables.Add(s.name);
                rvs[s.name] = rv;
                nodes[s.name] = node;
                parents[s.name] = s.parents;
                domains[s.name] = s.values;
            }
            bn = new BayesNet(roots.ToArray());
        }

        /**
         * The network with the edges "A->B C->B ..." and the isolated nodes, its
         * Boolean CPTs taken from cpts or else drawn uniformly in [0.1, 0.9] from
         * rng; the nodes are added parents first.
         */
        public static Net dag(string edges, string isolated = "", Random rng = null,
            IDictionary<string, double[]> cpts = null)
        {
            List<(string, string)> pairs = edges.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Split("->")).Select(e => (e[0], e[1])).ToList();
            List<string> names = new List<string>();
            foreach (string v in pairs.SelectMany(p => new[] { p.Item1, p.Item2 })
                         .Concat(isolated.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
            {
                if (!names.Contains(v))
                {
                    names.Add(v);
                }
            }
            Dictionary<string, List<string>> parentsOf = names.ToDictionary(v => v,
                v => pairs.Where(p => p.Item2 == v).Select(p => p.Item1).ToList());
            rng = rng ?? new Random(0);
            List<string> order = new List<string>();
            while (order.Count < names.Count)
            {
                List<string> ready = names.Where(v => !order.Contains(v) && parentsOf[v].All(order.Contains)).ToList();
                if (ready.Count == 0)
                {
                    throw new ArgumentException("The edges make a cycle: " + edges);
                }
                order.AddRange(ready);
            }
            List<Spec> specs = new List<Spec>();
            foreach (string v in order)
            {
                double[] cpt = cpts != null && cpts.ContainsKey(v)
                    ? cpts[v]
                    : Enumerable.Range(0, 1 << parentsOf[v].Count).Select(i => 0.1 + 0.8 * rng.NextDouble()).ToArray();
                specs.Add(B(v, string.Join(" ", parentsOf[v]), cpt));
            }
            return new Net(specs);
        }

        // the rows of the values of the variables, the first one varying slowest
        public static List<object[]> rows(IList<object[]> domains)
        {
            List<object[]> result = new List<object[]> { new object[0] };
            foreach (object[] domain in domains)
            {
                result = result.SelectMany(r => domain.Select(v => r.Append(v).ToArray())).ToList();
            }
            return result;
        }

        public RandVar rv(string name)
        {
            return rvs[name];
        }

        public string[] parentsOf(string name)
        {
            return parents[name];
        }

        public object[] domain(string name)
        {
            return domains[name];
        }

        /** The CPT of the node of X as a list of P(X = true | row), in the order of B. */
        public double[] cpt(string X)
        {
            return rows(parents[X].Select(p => domains[p]).ToList()).Select(r => p(X, true,
                parents[X].Select((name, i) => (name, r[i])).ToDictionary(x => x.name, x => x.Item2))).ToArray();
        }

        public ISet<(string, string)> edges()
        {
            return new HashSet<(string, string)>(variables.SelectMany(v => parents[v].Select(p => (p, v))));
        }

        /** P(X = x | the values of the parents of X in e), the entry of the CPT of the library. */
        public double p(string X, object x, IDictionary<string, object> e)
        {
            object[] values = parents[X].Select(q => e[q]).Append(x).ToArray();
            return nodes[X].getCPT().getValue(values);
        }

        public AssignmentProposition[] props(IDictionary<string, object> e)
        {
            return e.Select(kv => new AssignmentProposition(rvs[kv.Key], kv.Value)).ToArray();
        }

        public CategoricalDistribution enumeration(string X, IDictionary<string, object> e)
        {
            return new EnumerationAsk().enumerationAsk(new RandomVariable[] { rvs[X] }, props(e), bn);
        }

        /** P(X = x | e) by ENUMERATION-ASK. */
        public double ask(string X, object x, IDictionary<string, object> e = null)
        {
            return enumeration(X, e ?? new Dictionary<string, object>()).getValue(x);
        }

        /** P(X = x | e) by ELIMINATION-ASK, with the given order and trace if any. */
        public double eliminate(string X, object x, IDictionary<string, object> e = null, IEnumerable<string> order = null,
            List<(string, ISet<string>)> trace = null)
        {
            var steps = trace == null ? null : new List<(RandomVariable var, ISet<RandomVariable> scope)>();
            CategoricalDistribution d = new EliminationAsk().eliminationAsk(new RandomVariable[] { rvs[X] },
                props(e ?? new Dictionary<string, object>()), bn, order?.Select(v => (RandomVariable)rvs[v]).ToList(), steps);
            if (trace != null)
            {
                trace.AddRange(steps.Select(s => (s.var.getName(),
                    (ISet<string>)new HashSet<string>(s.scope.Select(v => v.getName())))));
            }
            return d.getValue(x);
        }

        public bool dsep(IEnumerable<string> X, IEnumerable<string> Y, IEnumerable<string> Z = null)
        {
            return DSeparation.isDSeparated(bn, X.Select(v => (RandomVariable)rvs[v]), Y.Select(v => (RandomVariable)rvs[v]),
                (Z ?? new string[0]).Select(v => (RandomVariable)rvs[v]));
        }

        public bool dsep(string X, string Y, string Z = "")
        {
            return dsep(new[] { X }, new[] { Y }, names(Z));
        }

        /** The names in a string of names, either one letter each or separated by spaces. */
        public static string[] names(string s)
        {
            return s.Contains(' ') ? s.Split(' ', StringSplitOptions.RemoveEmptyEntries) : s.Select(c => c.ToString()).ToArray();
        }

        public List<string> blanket(string X)
        {
            return bn.getNode(rvs[X]).getMarkovBlanket().Select(n => n.getRandomVariable().getName())
                .OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        /** The joint distribution of the network. */
        public FullJointDistribution joint()
        {
            List<object[]> worlds = rows(variables.Select(v => domains[v]).ToList());
            double[] values = worlds.Select(w =>
            {
                Dictionary<string, object> e = variables.Select((v, i) => (v, w[i])).ToDictionary(x => x.v, x => x.Item2);
                return variables.Aggregate(1.0, (prod, v) => prod * p(v, e[v], e));
            }).ToArray();
            return new FullJointDistribution(values, variables.Select(v => (RandomVariable)rvs[v]).ToArray());
        }
    }

    /**
     * A decision network on a Net whose decision node is a root, with the
     * utility given as a function of the action and of the value of each
     * parent of the utility node by name; the inference is ENUMERATION-ASK.
     *
     * @author Donato Meoli
     */
    public sealed class NetDecisionNetwork : DecisionNetwork
    {
        private readonly Func<object, Func<string, object>, double> utility;

        public NetDecisionNetwork(Net net, string decision, string[] utilityParents,
            Func<object, Func<string, object>, double> utility)
            : base(net.bn, net.rv(decision), utilityParents.Select(p => (RandomVariable)net.rv(p)).ToArray(),
                new EnumerationAsk())
        {
            this.utility = utility;
        }

        /** A decision node with the given actions, each with the same prior probability. */
        public static Net.Spec decision(string name, params object[] actions)
        {
            return Net.D(name, "", actions, row => actions.Select(a => 1.0 / actions.Length).ToArray());
        }

        public override double getUtility(object action, Dictionary<RandomVariable, object> outcome)
        {
            return utility(action, name => outcome.First(kv => kv.Key.getName() == name).Value);
        }
    }

    /**
     * Queries by name on a FullJointDistribution, as those of aima-python on a
     * JointProbDist.
     *
     * @author Donato Meoli
     */
    public static class Joint
    {
        public const bool T = true, F = false;

        /** The evidence {name: value, ...} from the pairs name, value, ... */
        public static Dictionary<string, object> E(params object[] pairs)
        {
            Dictionary<string, object> e = new Dictionary<string, object>();
            for (int i = 0; i < pairs.Length; i += 2)
            {
                e[(string)pairs[i]] = pairs[i + 1];
            }
            return e;
        }

        public static Dictionary<string, object> union(IDictionary<string, object> a, IDictionary<string, object> b)
        {
            Dictionary<string, object> e = new Dictionary<string, object>(a);
            foreach (var kv in b)
            {
                e[kv.Key] = kv.Value;
            }
            return e;
        }

        /** The part of the event on the given names. */
        public static Dictionary<string, object> on(IDictionary<string, object> e, IEnumerable<string> names)
        {
            return names.ToDictionary(n => n, n => e[n]);
        }

        public static RandomVariable rvOf(FullJointDistribution P, string name)
        {
            return P.getVariables().First(v => v.getName() == name);
        }

        /** A joint over Boolean variables from its value on each event. */
        public static FullJointDistribution of(IList<string> names, Func<Dictionary<string, object>, double> p)
        {
            double[] values = events(names).Select(p).ToArray();
            return new FullJointDistribution(values,
                names.Select(n => (RandomVariable)new RandVar(n, new BooleanDomain())).ToArray());
        }

        /** The Boolean events over the names, true first and the first name varying slowest. */
        public static List<Dictionary<string, object>> events(IEnumerable<string> names)
        {
            List<string> list = names.ToList();
            return Net.rows(list.Select(n => Net.BOOL).ToList())
                .Select(r => list.Select((n, i) => (n, r[i])).ToDictionary(x => x.n, x => x.Item2)).ToList();
        }

        public static AssignmentProposition[] props(FullJointDistribution P, IDictionary<string, object> e)
        {
            return e.Select(kv => new AssignmentProposition(rvOf(P, kv.Key), kv.Value)).ToArray();
        }

        /** P(event) for a partial event, by summing out the other variables. */
        public static double prob(FullJointDistribution P, IDictionary<string, object> e)
        {
            return P.enumerateJoint(props(P, e));
        }

        public static double cond(FullJointDistribution P, IDictionary<string, object> e, IDictionary<string, object> given)
        {
            return prob(P, union(e, given)) / prob(P, given);
        }

        /** The value of P on a complete event. */
        public static double at(FullJointDistribution P, IDictionary<string, object> e)
        {
            return P.getValue(P.getVariables().Select(v => e[v.getName()]).ToArray());
        }

        public static bool close(double a, double b, double tol = 1e-9)
        {
            return Math.Abs(a - b) <= Math.Max(tol, tol * Math.Max(Math.Abs(a), Math.Abs(b)));
        }

        /** Whether lhs(e) = rhs(e) for every complete event e of P. */
        public static bool holds(FullJointDistribution P, Func<Dictionary<string, object>, double> lhs,
            Func<Dictionary<string, object>, double> rhs)
        {
            return events(P.getVariables().Select(v => v.getName())).All(e => close(lhs(e), rhs(e)));
        }

        /**
         * Whether X and Y are independent given every value of the variables in
         * Z, by isIndependent on the slices of the joint.
         */
        public static bool independent(FullJointDistribution P, string X, string Y, IEnumerable<string> Z = null)
        {
            foreach (Dictionary<string, object> z in events(Z ?? new string[0]))
            {
                FullJointDistribution S = of(new[] { X, Y }, e => cond(P, e, z));
                if (!S.isIndependent(rvOf(S, X), rvOf(S, Y)))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool independent(FullJointDistribution P, string X, string Y, string Z)
        {
            return independent(P, X, Y, Net.names(Z));
        }
    }
}
