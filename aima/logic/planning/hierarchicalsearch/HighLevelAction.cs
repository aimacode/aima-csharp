using System.Text;
using aima.core.logic.fol.parsing.ast;

namespace aima.core.logic.planning.hierarchicalsearch
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 11.7 (3rd
     * Edition: Figure 11.4, page 407).<br>
     * <br>
     *
     * <pre>
     * Refinement(Go(Home, SFO),
     *   STEPS: [Drive(Home, SFOLongTermParking),
     *           Shuttle(SFOLongTermParking, SFO)] )
     * Refinement(Go(Home, SFO),
     *   STEPS: [Taxi(Home, SFO)] )
     *
     * Refinement(Navigate([a, b], [x, y]),
     *   PRECOND: a = x &and; b = y
     *   STEPS: [ ] )
     * Refinement(Navigate([a, b], [x, y]),
     *   PRECOND: Connected([a, b], [a - 1, b])
     *   STEPS: [Left, Navigate([a - 1, b], [x, y])] )
     * Refinement(Navigate([a, b], [x, y]),
     *   PRECOND: Connected([a, b], [a + 1, b])
     *   STEPS: [Right, Navigate([a + 1, b], [x, y])] )
     * ...
     * </pre>
     *
     * Figure 11.7 Definitions of possible refinements for two high-level
     * actions: going to San Francisco airport and navigating in the vacuum
     * world. In the latter case, note the recursive nature of the refinements
     * and the use of preconditions.<br>
     * <br>
     * Each HLA has one or more possible refinements, into a sequence of
     * actions, each of which may be an HLA or a primitive action (which has no
     * refinements by definition). The precondition and the effect of the HLA
     * describe it as a whole; see
     * {@link aima.core.logic.planning.PlanningProblemFactory#getHlaGoHomeToSFO}
     * for the refinements of Go(Home, SFO).
     *
     * @author Donato Meoli
     * @author Samagra Sharma
     * @author Ruediger Lunde
     */
    public class HighLevelAction : ActionSchema
    {
        private readonly List<List<ActionSchema>> refinements;

        public HighLevelAction(String name, List<Term> variables, String precondition, String effects,
                List<List<ActionSchema>> refinements)
            : base(name, variables, precondition, effects)
        {
            this.refinements = refinements ?? new List<List<ActionSchema>>();
        }

        public void addRefinement(List<ActionSchema> newRefinement)
        {
            refinements.Add(newRefinement);
        }

        public List<List<ActionSchema>> getRefinements()
        {
            return refinements;
        }

        public override String ToString()
        {
            StringBuilder result = new StringBuilder(base.ToString());
            result.Append("\nREFINEMENTS:");
            foreach (List<ActionSchema> refinement in getRefinements())
            {
                result.Append("\n\t");
                String sep = "";
                foreach (ActionSchema action in refinement)
                {
                    result.Append(sep).Append(action.getName());
                    sep = ", ";
                }
            }
            return result.ToString();
        }
    }
}
