using System.Text;

namespace aima.core.logic.planning.scheduling
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 11.6 (3rd
     * Edition: section 11.1).<br>
     * <br>
     * An action of a scheduling problem: besides its precondition and effect,
     * it has a duration, and it uses or consumes some quantity of the
     * resources. A resource it uses (e.g. an engine hoist) is needed while the
     * action is executed and is then available again, a resource it consumes
     * (e.g. lug nuts) is gone.
     *
     * @author Donato Meoli
     */
    public class ResourceAction : ActionSchema
    {
        private readonly int duration;
        private readonly Dictionary<String, int> uses;
        private readonly Dictionary<String, int> consumes;

        /**
         * Constructor.
         *
         * @param name
         *            the name of the action.
         * @param precondition
         *            the precondition, as a conjunction of literals.
         * @param effect
         *            the effect, as a conjunction of literals.
         * @param duration
         *            the time it takes to execute the action.
         * @param uses
         *            the quantity of each resource it uses (null for none).
         * @param consumes
         *            the quantity of each resource it consumes (null for none).
         */
        public ResourceAction(String name, String precondition, String effect, int duration,
                Dictionary<String, int> uses, Dictionary<String, int> consumes)
            : base(name, null, precondition, effect)
        {
            this.duration = duration;
            this.uses = uses ?? new Dictionary<String, int>();
            this.consumes = consumes ?? new Dictionary<String, int>();
        }

        public int getDuration()
        {
            return duration;
        }

        public IReadOnlyDictionary<String, int> getUses()
        {
            return uses;
        }

        public IReadOnlyDictionary<String, int> getConsumes()
        {
            return consumes;
        }

        /**
         * @return true if the available resources are enough for the
         *         quantities the action uses and consumes.
         */
        public bool hasResources(IReadOnlyDictionary<String, int> available)
        {
            foreach (KeyValuePair<String, int> use in uses)
            {
                if (available.GetValueOrDefault(use.Key, 0) < use.Value)
                {
                    return false;
                }
            }
            foreach (KeyValuePair<String, int> consume in consumes)
            {
                if (available.GetValueOrDefault(consume.Key, 0) < consume.Value)
                {
                    return false;
                }
            }
            return true;
        }

        public override String ToString()
        {
            StringBuilder result = new StringBuilder(getName());
            result.Append(", DURATION:").Append(duration);
            foreach (KeyValuePair<String, int> consume in consumes)
            {
                result.Append(", CONSUME:").Append(consume.Key).Append("(").Append(consume.Value).Append(")");
            }
            foreach (KeyValuePair<String, int> use in uses)
            {
                result.Append(", USE:").Append(use.Key).Append("(").Append(use.Value).Append(")");
            }
            return result.ToString();
        }
    }
}
