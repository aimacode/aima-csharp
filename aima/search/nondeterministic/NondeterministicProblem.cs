using aima.core.search.framework.problem;

namespace aima.core.search.nondeterministic
{
    /**
     * Non-deterministic problems may have multiple results for a given state and
     * action; this class handles these results by mimicking Problem and replacing
     * ResultFunction (one result) with ResultsFunction (a set of results).
     * 
     * @author Donato Meoli
     * @author Andrew Brown
     * @author Ruediger Lunde
     */
    public class NondeterministicProblem
    {
        protected Object initialState;
        protected ActionsFunction actionsFunction;
        protected ResultsFunction resultsFunction;
        protected GoalTest goalTest;
        protected StepCostFunction stepCostFunction;

        /**
         * Constructs a non-deterministic problem with the specified components,
         * and a default step cost function (i.e. 1 per step).
         */
        public NondeterministicProblem(Object initialState, ActionsFunction actionsFunction,
            ResultsFunction resultsFunction, GoalTest goalTest)
            : this(initialState, actionsFunction, resultsFunction, goalTest, new DefaultStepCostFunction())
        {

        }

        public NondeterministicProblem(Object initialState, ActionsFunction actionsFunction,
            ResultsFunction resultsFunction, GoalTest goalTest, StepCostFunction stepCostFunction)
        {
            this.initialState = initialState;
            this.actionsFunction = actionsFunction;
            this.resultsFunction = resultsFunction;
            this.goalTest = goalTest;
            this.stepCostFunction = stepCostFunction;
        }

        public Object getInitialState()
        {
            return initialState;
        }

        public bool isGoalState(Object state)
        {
            return goalTest.isGoalState(state);
        }

        public ActionsFunction getActionsFunction()
        {
            return actionsFunction;
        }

        public ResultsFunction getResultsFunction()
        {
            return resultsFunction;
        }

        public StepCostFunction getStepCostFunction()
        {
            return stepCostFunction;
        }
    }
}
