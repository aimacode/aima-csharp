using aima.core.logic.fol.kb.data;

namespace aima.core.logic.planning.scheduling
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 11.13 (3rd
     * Edition: Figure 11.1).<br>
     * <br>
     *
     * <pre>
     * Jobs({AddEngine1 &#8826; AddWheels1 &#8826; Inspect1},
     *      {AddEngine2 &#8826; AddWheels2 &#8826; Inspect2})
     *
     * Resources(EngineHoists(1), WheelStations(1), Inspectors(2), LugNuts(500))
     *
     * Action(AddEngine1, DURATION:30,
     *   USE:EngineHoists(1))
     * Action(AddEngine2, DURATION:60,
     *   USE:EngineHoists(1))
     * Action(AddWheels1, DURATION:30,
     *   CONSUME:LugNuts(20), USE:WheelStations(1))
     * Action(AddWheels2, DURATION:15,
     *   CONSUME:LugNuts(20), USE:WheelStations(1))
     * Action(Inspect<sub>i</sub>, DURATION:10,
     *   USE:Inspectors(1))
     * </pre>
     *
     * Figure 11.13 A job-shop scheduling problem for assembling two cars, with
     * resource constraints. The notation A &#8826; B means that action A must
     * precede action B.<br>
     * <br>
     * A job-shop scheduling problem is a planning problem whose actions
     * are grouped into jobs, the actions of a job having to be executed in
     * their order, and which use and consume resources. The problem keeps the
     * current state and the available resources, so that a schedule can be
     * executed action by action: as in aima-python, each action has a
     * precondition and an effect saying that it has not been and that it has
     * been done.
     *
     * @author Donato Meoli
     */
    public class JobShopSchedulingProblem : PlanningProblem
    {
        private readonly List<List<ResourceAction>> jobs;
        private readonly Dictionary<String, int> resources;
        private readonly HashSet<ResourceAction> completed = new HashSet<ResourceAction>();
        private State currentState;

        public JobShopSchedulingProblem(State initialState, List<Literal> goal, List<List<ResourceAction>> jobs,
                Dictionary<String, int> resources)
            : base(initialState, goal, jobs.SelectMany(job => job))
        {
            this.jobs = jobs;
            this.resources = new Dictionary<String, int>(resources);
            this.currentState = initialState;
        }

        /**
         * Generates the job-shop scheduling problem of Figure 11.13 (3rd
         * Edition: Figure 11.1) for assembling two cars.
         *
         * @return The job-shop scheduling problem.
         */
        public static JobShopSchedulingProblem jobShopProblem()
        {
            Dictionary<String, int> resources = new Dictionary<String, int>
            {
                ["EngineHoists"] = 1,
                ["WheelStations"] = 1,
                ["Inspectors"] = 2,
                ["LugNuts"] = 500
            };

            ResourceAction addEngine1 = new ResourceAction("AddEngine1", "~Has(C1,E1)", "Has(C1,E1)", 30,
                    new Dictionary<String, int> { ["EngineHoists"] = 1 }, null);
            ResourceAction addEngine2 = new ResourceAction("AddEngine2", "~Has(C2,E2)", "Has(C2,E2)", 60,
                    new Dictionary<String, int> { ["EngineHoists"] = 1 }, null);
            ResourceAction addWheels1 = new ResourceAction("AddWheels1", "~Has(C1,W1)", "Has(C1,W1)", 30,
                    new Dictionary<String, int> { ["WheelStations"] = 1 },
                    new Dictionary<String, int> { ["LugNuts"] = 20 });
            ResourceAction addWheels2 = new ResourceAction("AddWheels2", "~Has(C2,W2)", "Has(C2,W2)", 15,
                    new Dictionary<String, int> { ["WheelStations"] = 1 },
                    new Dictionary<String, int> { ["LugNuts"] = 20 });
            ResourceAction inspect1 = new ResourceAction("Inspect1", "~Inspected(C1)", "Inspected(C1)", 10,
                    new Dictionary<String, int> { ["Inspectors"] = 1 }, null);
            ResourceAction inspect2 = new ResourceAction("Inspect2", "~Inspected(C2)", "Inspected(C2)", 10,
                    new Dictionary<String, int> { ["Inspectors"] = 1 }, null);

            List<List<ResourceAction>> jobs = new List<List<ResourceAction>>
            {
                new List<ResourceAction> { addEngine1, addWheels1, inspect1 },
                new List<ResourceAction> { addEngine2, addWheels2, inspect2 }
            };

            return new JobShopSchedulingProblem(
                    new State("Car(C1)^Car(C2)^Wheels(W1)^Wheels(W2)^Engine(E1)^Engine(E2)"),
                    Utils.parse("Has(C1,W1)^Has(C1,E1)^Inspected(C1)^Has(C2,W2)^Has(C2,E2)^Inspected(C2)"),
                    jobs, resources);
        }

        /**
         * @return the jobs, each a list of actions to be executed in their
         *         order.
         */
        public List<List<ResourceAction>> getJobs()
        {
            return jobs;
        }

        /**
         * @return the quantities of the resources available now.
         */
        public IReadOnlyDictionary<String, int> getResources()
        {
            return resources;
        }

        public State getCurrentState()
        {
            return currentState;
        }

        /**
         * Executes the action in the current state, consuming the resources it
         * consumes.
         *
         * @param action
         *            an action of the problem.
         * @throws InvalidOperationException
         *             if the resources are not enough, if an action preceding
         *             it in its job has not been executed, or if its
         *             precondition does not hold.
         */
        public void act(ResourceAction action)
        {
            if (!action.hasResources(resources))
            {
                throw new InvalidOperationException("Not enough resources to execute " + action.getName());
            }
            if (!inOrder(action))
            {
                throw new InvalidOperationException("Can't execute " + action.getName()
                        + " - execute prerequisite actions first");
            }
            if (!currentState.isApplicable(action))
            {
                throw new InvalidOperationException("The precondition of " + action.getName() + " does not hold");
            }
            currentState = currentState.result(action);
            foreach (KeyValuePair<String, int> consume in action.getConsumes())
            {
                resources[consume.Key] = resources.GetValueOrDefault(consume.Key, 0) - consume.Value;
            }
            completed.Add(action);
        }

        /**
         * @return true if the current state satisfies the goal.
         */
        public bool goalTest()
        {
            return currentState.satisfies(getGoal());
        }

        // PRIVATE

        // All the actions which precede the given one in its job have been
        // executed.
        private bool inOrder(ResourceAction action)
        {
            foreach (List<ResourceAction> job in jobs)
            {
                int index = job.IndexOf(action);
                if (index >= 0)
                {
                    return job.Take(index).All(completed.Contains);
                }
            }
            return true;
        }
    }
}
