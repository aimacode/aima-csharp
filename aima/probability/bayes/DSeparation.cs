using System.Collections.Generic;
using System.Linq;

namespace aima.core.probability.bayes
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 13.2.1.
     * <br>
     * <br>
     * D-separation: the sets of variables X and Y of a Bayesian network are
     * d-separated by the set Z when every trail between them is blocked given
     * Z, in which case X and Y are conditionally independent given Z in every
     * distribution the network can carry. The search is the reachability one
     * of Koller and Friedman (2009, Algorithm 3.1), a form of the Bayes ball
     * of Shachter (1998): a trail from X is followed node by node, remembering
     * whether it entered the node from a child (going up) or from a parent
     * (going down). A node not in Z lets the trail through, except that a
     * trail going down cannot turn up again; a node in Z blocks it, except
     * that a trail going down into a node with a descendant in Z (a
     * v-structure X &rarr; W &larr; Y whose common effect W, or one of its
     * descendants, is observed) turns up to the parents. X and Y are
     * d-separated when no node of Y is reached. The Markov blanket of a
     * variable, the other criterion of the section, is Node.getMarkovBlanket.
     *
     * @author Donato Meoli
     */
    public static class DSeparation
    {
        /**
         * @return true if the variables X and Y of bn are d-separated by the
         *         variables Z.
         */
        public static bool isDSeparated(BayesianNetwork bn, IEnumerable<RandomVariable> X,
            IEnumerable<RandomVariable> Y, IEnumerable<RandomVariable> Z)
        {
            HashSet<RandomVariable> observed = new HashSet<RandomVariable>(Z);
            HashSet<RandomVariable> targets = new HashSet<RandomVariable>(Y);
            // the nodes of Z and their ancestors: those through which a
            // v-structure is active
            HashSet<RandomVariable> ancestors = new HashSet<RandomVariable>();
            Stack<RandomVariable> frontier = new Stack<RandomVariable>(observed);
            while (frontier.Count > 0)
            {
                RandomVariable v = frontier.Pop();
                if (ancestors.Add(v))
                {
                    foreach (RandomVariable p in parents(bn, v))
                    {
                        frontier.Push(p);
                    }
                }
            }
            HashSet<(RandomVariable, bool)> visited = new HashSet<(RandomVariable, bool)>();
            // a trail is (node, up), up being true if it entered from a child
            Stack<(RandomVariable v, bool up)> trails = new Stack<(RandomVariable, bool)>(X.Select(x => (x, true)));
            while (trails.Count > 0)
            {
                (RandomVariable v, bool up) = trails.Pop();
                if (!visited.Add((v, up)))
                {
                    continue;
                }
                if (!observed.Contains(v) && targets.Contains(v))
                {
                    return false;
                }
                if (up && !observed.Contains(v))
                {
                    foreach (RandomVariable p in parents(bn, v))
                    {
                        trails.Push((p, true));
                    }
                    foreach (RandomVariable c in children(bn, v))
                    {
                        trails.Push((c, false));
                    }
                }
                else if (!up)
                {
                    if (!observed.Contains(v))
                    {
                        foreach (RandomVariable c in children(bn, v))
                        {
                            trails.Push((c, false));
                        }
                    }
                    if (ancestors.Contains(v))
                    {
                        foreach (RandomVariable p in parents(bn, v))
                        {
                            trails.Push((p, true));
                        }
                    }
                }
            }
            return true;
        }

        /**
         * @return true if the variables x and y of bn are d-separated by the
         *         variables Z.
         */
        public static bool isDSeparated(BayesianNetwork bn, RandomVariable x, RandomVariable y,
            params RandomVariable[] Z)
        {
            return isDSeparated(bn, new[] { x }, new[] { y }, Z);
        }

        private static IEnumerable<RandomVariable> parents(BayesianNetwork bn, RandomVariable v)
        {
            return bn.getNode(v).getParents().Select(n => n.getRandomVariable());
        }

        private static IEnumerable<RandomVariable> children(BayesianNetwork bn, RandomVariable v)
        {
            return bn.getNode(v).getChildren().Select(n => n.getRandomVariable());
        }
    }
}
