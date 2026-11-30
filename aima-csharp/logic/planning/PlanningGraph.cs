using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;

namespace aima.core.logic.planning
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): section 10.3,
     * page 379 (4th Edition: section 11.3.1).<br>
     * <br>
     * A planning graph is a directed graph organized into levels: first a
     * level S<sub>0</sub> for the initial state, consisting of nodes
     * representing each fluent that holds in S<sub>0</sub>; then a level
     * A<sub>0</sub> consisting of nodes for each ground action that might be
     * applicable in S<sub>0</sub>; then alternating levels S<sub>i</sub>
     * followed by A<sub>i</sub>; until we reach a termination condition.
     * Each action at level A<sub>i</sub> is connected to its preconditions at
     * S<sub>i</sub> and its effects at S<sub>i+1</sub>, and a literal persists
     * from S<sub>i</sub> to S<sub>i+1</sub> by a persistence action (a no-op,
     * named {@link ActionSchema#NO_OP}).<br>
     * <br>
     * Mutex links connect the actions of a level that cannot occur together:
     * because of inconsistent effects (an effect of one negates an effect of
     * the other), interference (an effect of one negates a precondition of the
     * other) or competing needs (a precondition of one is mutex with a
     * precondition of the other); and the literals of a level that cannot be
     * true together: because one is the negation of the other, or because of
     * inconsistent support (each pair of actions that could achieve them is
     * mutex). An action is added at level A<sub>i</sub> only if its
     * preconditions are in S<sub>i</sub> and pairwise not mutex.<br>
     * <br>
     * The literals of S<sub>0</sub> are those of the initial state under the
     * closed-world assumption: its fluents, and the negation of every other
     * atom of the problem (as &not;Eaten(Cake) in Figure 10.8).
     *
     * @author Donato Meoli
     */
    public class PlanningGraph
    {
        private readonly PlanningProblem problem;
        private readonly List<HashSet<Literal>> stateLevels = new List<HashSet<Literal>>();
        private readonly List<Dictionary<Literal, HashSet<Literal>>> stateMutexes =
                new List<Dictionary<Literal, HashSet<Literal>>>();
        private readonly List<List<ActionSchema>> actionLevels = new List<List<ActionSchema>>();
        private readonly List<Dictionary<ActionSchema, HashSet<ActionSchema>>> actionMutexes =
                new List<Dictionary<ActionSchema, HashSet<ActionSchema>>>();
        // achievers[i][l]: the actions of A_i that have l as effect
        private readonly List<Dictionary<Literal, List<ActionSchema>>> achievers =
                new List<Dictionary<Literal, List<ActionSchema>>>();
        private readonly Dictionary<Literal, ActionSchema> persistenceActions = new Dictionary<Literal, ActionSchema>();

        public PlanningGraph(PlanningProblem problem)
        {
            this.problem = problem;
            stateLevels.Add(new HashSet<Literal>(problem.getClosedWorldLiterals(problem.getInitialState())));
            stateMutexes.Add(new Dictionary<Literal, HashSet<Literal>>());
        }

        public PlanningProblem getProblem()
        {
            return problem;
        }

        /**
         * @return the number of state levels S<sub>0</sub>, ...,
         *         S<sub>n</sub>.
         */
        public int numLevels()
        {
            return stateLevels.Count;
        }

        /**
         * @return the literals of the state level S<sub>i</sub>.
         */
        public IReadOnlySet<Literal> getStateLevel(int i)
        {
            return stateLevels[i];
        }

        /**
         * @return the actions of the action level A<sub>i</sub>, persistence
         *         actions included.
         */
        public List<ActionSchema> getActionLevel(int i)
        {
            return actionLevels[i];
        }

        /**
         * @return true if the literals are mutex at the state level
         *         S<sub>i</sub>.
         */
        public bool areMutex(int i, Literal l1, Literal l2)
        {
            return stateMutexes[i].TryGetValue(l1, out HashSet<Literal> mutexes) && mutexes.Contains(l2);
        }

        /**
         * @return true if the actions are mutex at the action level
         *         A<sub>i</sub>.
         */
        public bool areMutex(int i, ActionSchema a1, ActionSchema a2)
        {
            return actionMutexes[i].TryGetValue(a1, out HashSet<ActionSchema> mutexes) && mutexes.Contains(a2);
        }

        /**
         * @return the actions of the action level A<sub>i</sub> that achieve
         *         the literal at S<sub>i+1</sub>, the persistence action first.
         */
        public List<ActionSchema> getAchievers(int i, Literal literal)
        {
            return achievers[i].GetValueOrDefault(literal, new List<ActionSchema>());
        }

        /**
         * @return the number of pairs of mutex literals at the state level
         *         S<sub>i</sub>.
         */
        public int numStateMutexes(int i)
        {
            return stateMutexes[i].Values.Sum(s => s.Count) / 2;
        }

        /**
         * @return true if the literals are all in the state level S<sub>i</sub>
         *         and pairwise not mutex.
         */
        public bool containsNonMutex(int i, List<Literal> literals)
        {
            for (int j = 0; j < literals.Count; j++)
            {
                if (!stateLevels[i].Contains(literals[j]))
                {
                    return false;
                }
                for (int k = j + 1; k < literals.Count; k++)
                {
                    if (areMutex(i, literals[j], literals[k]))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /**
         * The graph has leveled off when two consecutive state levels have the
         * same literals and the same mutexes.
         */
        public bool hasLeveledOff()
        {
            int n = stateLevels.Count;
            return n >= 2 && stateLevels[n - 1].Count == stateLevels[n - 2].Count
                    && numStateMutexes(n - 1) == numStateMutexes(n - 2);
        }

        /**
         * @return the persistence action of a literal.
         */
        public ActionSchema getPersistenceAction(Literal literal)
        {
            if (!persistenceActions.TryGetValue(literal, out ActionSchema action))
            {
                action = new ActionSchema(ActionSchema.NO_OP, new List<Term>(),
                        new List<Literal> { literal }, new List<Literal> { literal });
                persistenceActions[literal] = action;
            }
            return action;
        }

        /**
         * EXPAND-GRAPH: adds the action level A<sub>n</sub> and the state level
         * S<sub>n+1</sub> to a graph whose last state level is S<sub>n</sub>.
         */
        public void expandGraph()
        {
            int n = stateLevels.Count - 1;
            HashSet<Literal> state = stateLevels[n];
            List<Literal> sortedState = state.OrderBy(l => l.ToString(), StringComparer.Ordinal).ToList();

            // the actions of A_n: the persistence actions, then the actions
            // whose preconditions are in S_n and pairwise not mutex
            List<ActionSchema> actions = new List<ActionSchema>();
            foreach (Literal literal in sortedState)
            {
                actions.Add(getPersistenceAction(literal));
            }
            foreach (ActionSchema action in problem.getReachableActions())
            {
                if (containsNonMutex(n, action.getPrecondition()))
                {
                    actions.Add(action);
                }
            }

            Dictionary<ActionSchema, HashSet<ActionSchema>> aMutexes = new Dictionary<ActionSchema, HashSet<ActionSchema>>();
            for (int i = 0; i < actions.Count; i++)
            {
                for (int j = i + 1; j < actions.Count; j++)
                {
                    if (inconsistentEffects(actions[i], actions[j]) || interference(actions[i], actions[j])
                            || competingNeeds(n, actions[i], actions[j]))
                    {
                        addMutex(aMutexes, actions[i], actions[j]);
                    }
                }
            }

            // the literals of S_n+1 and their achievers
            Dictionary<Literal, List<ActionSchema>> levelAchievers = new Dictionary<Literal, List<ActionSchema>>();
            List<Literal> nextState = new List<Literal>();
            foreach (ActionSchema action in actions)
            {
                foreach (Literal effect in action.getEffect())
                {
                    if (!levelAchievers.TryGetValue(effect, out List<ActionSchema> list))
                    {
                        list = new List<ActionSchema>();
                        levelAchievers[effect] = list;
                        nextState.Add(effect);
                    }
                    if (!list.Contains(action))
                    {
                        list.Add(action);
                    }
                }
            }
            nextState = nextState.OrderBy(l => l.ToString(), StringComparer.Ordinal).ToList();

            Dictionary<Literal, HashSet<Literal>> sMutexes = new Dictionary<Literal, HashSet<Literal>>();
            for (int i = 0; i < nextState.Count; i++)
            {
                for (int j = i + 1; j < nextState.Count; j++)
                {
                    Literal l1 = nextState[i];
                    Literal l2 = nextState[j];
                    if (l1.Equals(l2.getComplementaryLiteral())
                            || inconsistentSupport(aMutexes, levelAchievers[l1], levelAchievers[l2]))
                    {
                        addMutex(sMutexes, l1, l2);
                    }
                }
            }

            actionLevels.Add(actions);
            actionMutexes.Add(aMutexes);
            achievers.Add(levelAchievers);
            stateLevels.Add(new HashSet<Literal>(nextState));
            stateMutexes.Add(sMutexes);
        }

        // PRIVATE

        private static bool inconsistentEffects(ActionSchema a1, ActionSchema a2)
        {
            return a1.getEffect().Any(e => a2.getEffect().Contains(e.getComplementaryLiteral()));
        }

        private static bool interference(ActionSchema a1, ActionSchema a2)
        {
            return a1.getEffect().Any(e => a2.getPrecondition().Contains(e.getComplementaryLiteral()))
                    || a2.getEffect().Any(e => a1.getPrecondition().Contains(e.getComplementaryLiteral()));
        }

        private bool competingNeeds(int n, ActionSchema a1, ActionSchema a2)
        {
            return a1.getPrecondition().Any(p => a2.getPrecondition().Any(q => areMutex(n, p, q)));
        }

        // Two literals are mutex if each pair of their achievers is mutex
        // (an action that achieves both is not mutex with itself).
        private static bool inconsistentSupport(Dictionary<ActionSchema, HashSet<ActionSchema>> aMutexes,
                List<ActionSchema> achievers1, List<ActionSchema> achievers2)
        {
            foreach (ActionSchema a1 in achievers1)
            {
                foreach (ActionSchema a2 in achievers2)
                {
                    if (a1.Equals(a2) || !(aMutexes.TryGetValue(a1, out HashSet<ActionSchema> mutexes)
                            && mutexes.Contains(a2)))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static void addMutex<T>(Dictionary<T, HashSet<T>> mutexes, T x, T y)
        {
            if (!mutexes.TryGetValue(x, out HashSet<T> xs))
            {
                xs = new HashSet<T>();
                mutexes[x] = xs;
            }
            xs.Add(y);
            if (!mutexes.TryGetValue(y, out HashSet<T> ys))
            {
                ys = new HashSet<T>();
                mutexes[y] = ys;
            }
            ys.Add(x);
        }
    }
}
