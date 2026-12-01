using aima.core.search.framework.problem;

namespace aima.core.environment.pour
{
    /**
     * The problem of pouring water between jugs to measure out a given level,
     * the PourProblem of aima-python (the water-jug puzzles of Exercise 3.4 of the
     * book). A state is the tuple of the levels of the jugs; the actions fill a
     * jug to its capacity, dump it, or pour it into another jug until the first
     * is empty or the second is full. The goal is reached when any jug holds one
     * of the goal levels. Every action costs 1.
     *
     * @author Donato Meoli
     */
    public class PourProblem : Problem, ActionsFunction, ResultFunction, GoalTest
    {
        private readonly int[] capacities;
        private readonly HashSet<int> goals;

        public PourProblem(int[] initial, int[] capacities, IEnumerable<int> goals)
        {
            if (initial.Length != capacities.Length)
            {
                throw new ArgumentException("There must be a level for each jug.", nameof(initial));
            }
            this.capacities = (int[])capacities.Clone();
            this.goals = new HashSet<int>(goals);
            initialState = new JugLevels(initial);
            actionsFunction = this;
            resultFunction = this;
            goalTest = this;
            stepCostFunction = new DefaultStepCostFunction();
        }

        public HashSet<agent.Action> actions(Object s)
        {
            JugLevels state = (JugLevels)s;
            int n = state.getCount();
            HashSet<agent.Action> result = new HashSet<agent.Action>();
            for (int i = 0; i < n; i++)
            {
                if (state.getLevel(i) != capacities[i])
                {
                    result.Add(new PourAction(PourAction.FILL, i, i));
                }
            }
            for (int i = 0; i < n; i++)
            {
                if (state.getLevel(i) != 0)
                {
                    result.Add(new PourAction(PourAction.DUMP, i, i));
                }
            }
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (i != j)
                    {
                        result.Add(new PourAction(PourAction.POUR, i, j));
                    }
                }
            }
            return result;
        }

        public Object result(Object s, agent.Action a)
        {
            int[] levels = ((JugLevels)s).toArray();
            PourAction action = (PourAction)a;
            int i = action.getFrom();
            int j = action.getTo();
            if (action.getKind() == PourAction.FILL)
            {
                levels[i] = capacities[i];
            }
            else if (action.getKind() == PourAction.DUMP)
            {
                levels[i] = 0;
            }
            else
            {
                int total = levels[i] + levels[j];
                if (total <= capacities[j])
                {
                    levels[i] = 0;
                    levels[j] = total;
                }
                else
                {
                    levels[i] = total - capacities[j];
                    levels[j] = capacities[j];
                }
            }
            return new JugLevels(levels);
        }

        public new bool isGoalState(Object state)
        {
            JugLevels levels = (JugLevels)state;
            for (int i = 0; i < levels.getCount(); i++)
            {
                if (goals.Contains(levels.getLevel(i)))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /** The levels of the jugs, a state of the {@link PourProblem}. */
    public class JugLevels
    {
        private readonly int[] levels;

        public JugLevels(params int[] levels)
        {
            this.levels = (int[])levels.Clone();
        }

        public int getCount()
        {
            return levels.Length;
        }

        public int getLevel(int jug)
        {
            return levels[jug];
        }

        public int[] toArray()
        {
            return (int[])levels.Clone();
        }

        public override bool Equals(Object obj)
        {
            return obj is JugLevels other && levels.SequenceEqual(other.levels);
        }

        public override int GetHashCode()
        {
            int hash = 17;
            foreach (int level in levels)
            {
                hash = hash * 31 + level;
            }
            return hash;
        }

        public override String ToString()
        {
            return "(" + string.Join(", ", levels) + ")";
        }
    }

    /** An action of the {@link PourProblem}: fill or dump a jug, or pour a jug into another. */
    public class PourAction : agent.Action
    {
        public const String FILL = "Fill";
        public const String DUMP = "Dump";
        public const String POUR = "Pour";

        private readonly String kind;
        private readonly int fromJug;
        private readonly int toJug;

        /** For Fill and Dump the two jugs are the same. */
        public PourAction(String kind, int fromJug, int toJug)
        {
            this.kind = kind;
            this.fromJug = fromJug;
            this.toJug = toJug;
        }

        public String getKind()
        {
            return kind;
        }

        public int getFrom()
        {
            return fromJug;
        }

        public int getTo()
        {
            return toJug;
        }

        public bool isNoOp()
        {
            return false;
        }

        public override bool Equals(Object obj)
        {
            return obj is PourAction other && kind == other.kind && fromJug == other.fromJug && toJug == other.toJug;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(kind, fromJug, toJug);
        }

        public override String ToString()
        {
            return kind == POUR ? "(" + kind + ", " + fromJug + ", " + toJug + ")" : "(" + kind + ", " + fromJug + ")";
        }
    }
}
