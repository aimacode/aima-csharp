using System;
using System.Collections.Generic;

namespace aima.core.probability.bayes.impl
{
    /**
     * Base implementation of the Node interface: creating a node with its
     * parents also makes it a child of each of them.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ravi Mohan
     */
    public abstract class AbstractNode : Node
    {
        private readonly RandomVariable variable;
        private readonly List<Node> parents = new List<Node>();
        private readonly List<Node> children = new List<Node>();

        protected AbstractNode(RandomVariable rv, params Node[] parents)
        {
            if (null == rv)
            {
                throw new ArgumentException("Random Variable for Node must be specified.");
            }
            this.variable = rv;
            if (null != parents)
            {
                foreach (Node p in parents)
                {
                    if (!this.parents.Contains(p))
                    {
                        ((AbstractNode)p).addChild(this);
                        this.parents.Add(p);
                    }
                }
            }
        }

        // START-Node

        public RandomVariable getRandomVariable()
        {
            return variable;
        }

        public bool isRoot()
        {
            return 0 == parents.Count;
        }

        public IList<Node> getParents()
        {
            return parents.AsReadOnly();
        }

        public IList<Node> getChildren()
        {
            return children.AsReadOnly();
        }

        public IList<Node> getMarkovBlanket()
        {
            List<Node> mb = new List<Node>();
            // given its parents,
            addAllNew(mb, parents);
            // children,
            addAllNew(mb, children);
            // and children's parents
            foreach (Node cn in children)
            {
                addAllNew(mb, cn.getParents());
            }
            mb.Remove(this);
            return mb;
        }

        public abstract ConditionalProbabilityDistribution getCPD();

        // END-Node

        public override string ToString()
        {
            return variable.getName();
        }

        public override bool Equals(object o)
        {
            if (ReferenceEquals(this, o))
            {
                return true;
            }
            if (o is Node)
            {
                return variable.Equals(((Node)o).getRandomVariable());
            }
            return false;
        }

        public override int GetHashCode()
        {
            return variable.GetHashCode();
        }

        protected void addChild(Node childNode)
        {
            if (!children.Contains(childNode))
            {
                children.Add(childNode);
            }
        }

        private static void addAllNew(List<Node> to, IEnumerable<Node> nodes)
        {
            foreach (Node n in nodes)
            {
                if (!to.Contains(n))
                {
                    to.Add(n);
                }
            }
        }
    }
}
