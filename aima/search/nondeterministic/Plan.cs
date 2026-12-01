using System.Text;

namespace aima.core.search.nondeterministic
{
    /**
     * Represents a solution plan for an AND-OR search; according to page 135
     * AIMA3e, the plan must be "a subtree that (1) has a goal node at every leaf,
     * (2) specifies one action at each of its OR nodes, and (3) includes every
     * outcome branch at each of its AND nodes." As demonstrated on page 136, this
     * plan can be implemented as a sequence of actions followed by a list of
     * if-then-else statements, each of which leads to a further plan.
     * 
     * @author Donato Meoli
     * @author Andrew Brown
     * @author Ruediger Lunde
     */
    public class Plan
    {
        private readonly List<agent.Action> actionSteps = new List<agent.Action>();
        private readonly List<IfStatement> ifStatements = new List<IfStatement>();

        public bool isEmpty()
        {
            return actionSteps.Count == 0 && ifStatements.Count == 0;
        }

        /** Returns the number of steps, the if-then-else statements counting as one. */
        public int size()
        {
            return ifStatements.Count == 0 ? actionSteps.Count : actionSteps.Count + 1;
        }

        public bool isActionStep(int step)
        {
            return step < actionSteps.Count;
        }

        public agent.Action getAction(int step)
        {
            return actionSteps[step];
        }

        /**
         * Returns the plan to follow at the specified (conditional) step if the
         * current state is the specified one, or null if no plan matches.
         */
        public Plan getPlan(int step, Object state)
        {
            if (isActionStep(step) || step != actionSteps.Count)
            {
                throw new ArgumentException("Specified step is not conditional.");
            }
            foreach (IfStatement ifStatement in ifStatements)
            {
                if (ifStatement.testCondition(state))
                {
                    return ifStatement.getPlan();
                }
            }
            // no matching plan found for the given state.
            return null;
        }

        /** Prepends an action to the plan and returns the plan. */
        public Plan prepend(agent.Action action)
        {
            actionSteps.Insert(0, action);
            return this;
        }

        public void addIfStatement(Object state, Plan plan)
        {
            ifStatements.Add(new IfStatement(state, plan));
        }

        public override String ToString()
        {
            StringBuilder s = new StringBuilder();
            s.Append('[');
            int count = 0;
            foreach (agent.Action step in actionSteps)
            {
                if (count++ > 0)
                {
                    s.Append(", ");
                }
                s.Append(step);
            }
            foreach (IfStatement ifStatement in ifStatements)
            {
                if (count++ > 0)
                {
                    s.Append(", ");
                }
                s.Append(ifStatement);
            }
            s.Append(']');
            return s.ToString();
        }

        /** Represents an if-state-then-plan statement for use with AND-OR search. */
        private class IfStatement
        {
            private readonly Object state;
            private readonly Plan plan;

            public IfStatement(Object state, Plan plan)
            {
                this.state = state;
                this.plan = plan;
            }

            public bool testCondition(Object state)
            {
                return this.state.Equals(state);
            }

            public Plan getPlan()
            {
                return plan;
            }

            public override String ToString()
            {
                return "if " + state + " then " + plan;
            }
        }
    }
}
