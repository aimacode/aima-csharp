using System;
using System.Collections.Generic;

namespace aima.core.probability.bayes.impl
{
    /**
     * Default implementation of the BayesianNetwork interface, built from its
     * root nodes (the other nodes are reached through their children).
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public class BayesNet : BayesianNetwork
    {
        protected List<Node> rootNodes = new List<Node>();
        protected List<RandomVariable> variables = new List<RandomVariable>();
        protected Dictionary<RandomVariable, Node> varToNodeMap = new Dictionary<RandomVariable, Node>();

        public BayesNet(params Node[] rootNodes)
        {
            if (null == rootNodes)
            {
                throw new ArgumentException("Root Nodes need to be specified.");
            }
            foreach (Node n in rootNodes)
            {
                if (this.rootNodes.Contains(n))
                {
                    throw new ArgumentException("Duplicate Root Nodes Passed in.");
                }
                this.rootNodes.Add(n);
            }
            // Ensure is a DAG
            checkIsDAGAndCollectVariablesInTopologicalOrder();
        }

        // START-BayesianNetwork

        public IList<RandomVariable> getVariablesInTopologicalOrder()
        {
            return variables.AsReadOnly();
        }

        public Node getNode(RandomVariable rv)
        {
            return varToNodeMap.GetValueOrDefault(rv);
        }

        // END-BayesianNetwork

        // Kahn's topological sort of the nodes reachable from the roots.
        private void checkIsDAGAndCollectVariablesInTopologicalOrder()
        {
            HashSet<Node> seenAlready = new HashSet<Node>();
            Dictionary<Node, List<Node>> incomingEdges = new Dictionary<Node, List<Node>>();
            List<Node> s = new List<Node>();
            foreach (Node n in rootNodes)
            {
                walkNode(n, seenAlready, incomingEdges, s);
            }
            while (s.Count > 0)
            {
                Node n = s[0];
                s.RemoveAt(0);
                variables.Add(n.getRandomVariable());
                varToNodeMap[n.getRandomVariable()] = n;
                foreach (Node m in n.getChildren())
                {
                    List<Node> edges = incomingEdges.GetValueOrDefault(m);
                    edges.Remove(n);
                    if (edges.Count == 0)
                    {
                        s.Add(m);
                    }
                }
            }
            foreach (List<Node> edges in incomingEdges.Values)
            {
                if (edges.Count > 0)
                {
                    throw new ArgumentException("Network contains at least one cycle in it, must be a DAG.");
                }
            }
        }

        private void walkNode(Node n, HashSet<Node> seenAlready, Dictionary<Node, List<Node>> incomingEdges, List<Node> roots)
        {
            if (seenAlready.Add(n))
            {
                // Check if has no incoming edges
                if (n.isRoot())
                {
                    roots.Add(n);
                }
                incomingEdges[n] = new List<Node>(n.getParents());
                foreach (Node c in n.getChildren())
                {
                    walkNode(c, seenAlready, incomingEdges, roots);
                }
            }
        }
    }
}
