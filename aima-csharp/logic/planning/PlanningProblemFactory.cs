using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;
using aima.core.logic.planning.hierarchicalsearch;

namespace aima.core.logic.planning
{
    /**
     * A problem factory to generate planning problems.
     *
     * @author samagra
     */
    public class PlanningProblemFactory
    {
        /**
         * Generates air cargo problem. Artificial Intelligence A Modern Approach
         * (4th Edition): Figure 11.1 (3rd Edition: Figure 10.1, page 369).<br>
         *
         * <pre>
         * Init(At(C1, SFO) &and; At(C2, JFK) &and; At(P1, SFO) &and; At(P2, JFK)
         *   &and; Cargo(C1) &and; Cargo(C2) &and; Plane(P1) &and; Plane(P2)
         *   &and; Airport(JFK) &and; Airport(SFO))
         * Goal(At(C1, JFK) &and; At(C2, SFO))
         * Action(Load(c, p, a),
         *   PRECOND: At(c, a) &and; At(p, a) &and; Cargo(c) &and; Plane(p) &and; Airport(a)
         *   EFFECT: &not; At(c, a) &and; In(c, p))
         * Action(Unload(c, p, a),
         *   PRECOND: In(c, p) &and; At(p, a) &and; Cargo(c) &and; Plane(p) &and; Airport(a)
         *   EFFECT: At(c, a) &and; &not; In(c, p))
         * Action(Fly(p, from, to),
         *   PRECOND: At(p, from) &and; Plane(p) &and; Airport(from) &and; Airport(to)
         *   EFFECT: &not; At(p, from) &and; At(p, to))
         * </pre>
         *
         * Figure 11.1 A PDDL description of an air cargo transportation
         * planning problem.
         *
         * @return A PDDL description of an air cargo transportation planning
         *         problem.
         */
        public static PlanningProblem airCargoTransportProblem()
        {
            State initialState = new State("At(C1,SFO)^At(C2,JFK)^At(P1,SFO)"
                    + "^At(P2,JFK)^Cargo(C1)^Cargo(C2)^Plane(P1)^Plane(P2)^Airport(JFK)^Airport(SFO)");
            List<Literal> goal = Utils.parse("At(C1,JFK)^At(C2,SFO)");
            Variable c = new Variable("c");
            Variable p = new Variable("p");
            Variable a = new Variable("a");
            Variable from = new Variable("from");
            Variable to = new Variable("to");
            List<Term> loadVars = new List<Term> { c, p, a };
            List<Term> flyVars = new List<Term> { p, from, to };
            ActionSchema loadAction = new ActionSchema("Load", loadVars,
                    "At(c,a)^At(p,a)^Cargo(c)^Plane(p)^Airport(a)",
                    "~At(c,a)^In(c,p)");
            ActionSchema unloadAction = new ActionSchema("Unload", loadVars,
                    "In(c,p)^At(p,a)^Cargo(c)^Plane(p)^Airport(a)",
                    "At(c,a)^~In(c,p)");
            ActionSchema flyAction = new ActionSchema("Fly", flyVars,
                    "At(p,from)^Plane(p)^Airport(from)^Airport(to)",
                    "~At(p,from)^At(p,to)");

            return new PlanningProblem(initialState, goal, loadAction, unloadAction, flyAction);
        }

        /**
         * Generates spare tire problem. Artificial Intelligence A Modern
         * Approach (4th Edition): Figure 11.2 (3rd Edition: Figure 10.2, page
         * 370).<br>
         *
         * <pre>
         * Init(Tire(Flat) &and; Tire(Spare) &and; At(Flat, Axle) &and; At(Spare, Trunk))
         * Goal(At(Spare, Axle))
         * Action(Remove(obj, loc),
         *   PRECOND: At(obj, loc)
         *   EFFECT: &not; At(obj, loc) &and; At(obj, Ground))
         * Action(PutOn(t, Axle),
         *   PRECOND: Tire(t) &and; At(t, Ground) &and; &not; At(Flat, Axle) &and; &not; At(Spare, Axle)
         *   EFFECT: &not; At(t, Ground) &and; At(t, Axle))
         * Action(LeaveOvernight,
         *   PRECOND:
         *   EFFECT: &not; At(Spare, Ground) &and; &not; At(Spare, Axle) &and; &not; At(Spare, Trunk)
         *     &and; &not; At(Flat, Ground) &and; &not; At(Flat, Axle) &and; &not; At(Flat, Trunk))
         * </pre>
         *
         * Figure 11.2 The simple spare tire problem.<br>
         * <br>
         * Note: This problem goes beyond STRIPS in that it uses negated
         * preconditions (the 3rd edition does not have the precondition
         * &not; At(Spare, Axle) of PutOn).
         *
         * @return The spare tire problem.
         */
        public static PlanningProblem spareTireProblem()
        {
            State initialState = new State("Tire(Flat)^Tire(Spare)^At(Flat,Axle)^At(Spare,Trunk)");
            List<Literal> goal = Utils.parse("At(Spare,Axle)");
            Variable obj = new Variable("obj");
            Variable loc = new Variable("loc");
            Variable t = new Variable("t");
            List<Term> removeVars = new List<Term> { obj, loc };
            List<Term> putOnVars = new List<Term> { t };
            ActionSchema removeAction = new ActionSchema("Remove", removeVars,
                    "At(obj,loc)",
                    "~At(obj,loc)^At(obj,Ground)");
            ActionSchema putOnAction = new ActionSchema("PutOn", putOnVars,
                    "Tire(t)^At(t,Ground)^~At(Flat,Axle)^~At(Spare,Axle)",
                    "~At(t,Ground)^At(t,Axle)");
            ActionSchema leaveOvernightAction = new ActionSchema("LeaveOvernight", null,
                    "",
                    "~At(Spare,Ground)^~At(Spare,Axle)^~At(Spare,Trunk)"
                    + "^~At(Flat,Ground)^~At(Flat,Axle)^~At(Flat,Trunk)");
            return new PlanningProblem(initialState, goal, removeAction, putOnAction, leaveOvernightAction);
        }

        /**
         * Generates the three-block tower problem of the blocks world.
         * Artificial Intelligence A Modern Approach (4th Edition): Figure 11.4
         * (3rd Edition: Figure 10.3).<br>
         *
         * <pre>
         * Init(On(A, Table) &and; On(B, Table) &and; On(C, A)
         *   &and; Block(A) &and; Block(B) &and; Block(C) &and; Clear(B) &and; Clear(C) &and; Clear(Table))
         * Goal(On(A, B) &and; On(B, C))
         * Action(Move(b, x, y),
         *   PRECOND: On(b, x) &and; Clear(b) &and; Clear(y) &and; Block(b) &and; Block(y) &and;
         *            (b &ne; x) &and; (b &ne; y) &and; (x &ne; y),
         *   EFFECT: On(b, y) &and; Clear(x) &and; &not; On(b, x) &and; &not; Clear(y))
         * Action(MoveToTable(b, x),
         *   PRECOND: On(b, x) &and; Clear(b) &and; Block(b) &and; Block(x),
         *   EFFECT: On(b, Table) &and; Clear(x) &and; &not; On(b, x))
         * </pre>
         *
         * Figure 11.4 A planning problem in the blocks world: building a
         * three-block tower. One solution is the sequence [MoveToTable(C, A),
         * Move(B, Table, C), Move(A, Table, B)].
         *
         * @return The three-block tower problem.
         */
        public static PlanningProblem threeBlockTowerProblem()
        {
            return blocksWorldProblem("On(A,Table)^On(B,Table)^On(C,A)^Clear(B)^Clear(C)",
                    "On(A,B)^On(B,C)", "A", "B", "C");
        }

        /**
         * Generates a problem of the blocks world of Figure 11.4 (3rd Edition:
         * Figure 10.3) with any blocks and any initial and goal configurations.
         * Note: the inequalities of the precondition of Move are not written,
         * as the ground actions substitute different constants for different
         * variables.
         *
         * @param initial
         *            the On and Clear fluents of the initial state; Block(b)
         *            for each block and Clear(Table) are added.
         * @param goal
         *            the goal configuration.
         * @param blocks
         *            the names of the blocks.
         * @return The blocks world problem.
         */
        public static PlanningProblem blocksWorldProblem(String initial, String goal, params String[] blocks)
        {
            String domain = String.Join("^", blocks.Select(block => "Block(" + block + ")"));
            State initialState = new State(initial + "^" + domain + "^Clear(Table)");
            Variable b = new Variable("b");
            Variable x = new Variable("x");
            Variable y = new Variable("y");
            ActionSchema moveAction = new ActionSchema("Move", new List<Term> { b, x, y },
                    "On(b,x)^Clear(b)^Clear(y)^Block(b)^Block(y)",
                    "On(b,y)^Clear(x)^~On(b,x)^~Clear(y)");
            ActionSchema moveToTableAction = new ActionSchema("MoveToTable", new List<Term> { b, x },
                    "On(b,x)^Clear(b)^Block(b)^Block(x)",
                    "On(b,Table)^Clear(x)^~On(b,x)");
            return new PlanningProblem(initialState, Utils.parse(goal), moveAction, moveToTableAction);
        }

        /**
         * Generates the doubles tennis problem. Artificial Intelligence A
         * Modern Approach (4th Edition): Figure 18.1 (3rd Edition: Figure
         * 11.10).<br>
         *
         * <pre>
         * Actors(A, B)
         * Init(At(A, LeftBaseline) &and; At(B, RightNet) &and;
         *      Approaching(Ball, RightBaseline) &and; Partner(A, B) &and; Partner(B, A))
         * Goal(Returned(Ball) &and; (At(x, RightNet) &or; At(x, LeftNet)))
         * Action(Hit(actor, Ball),
         *   PRECOND: Approaching(Ball, loc) &and; At(actor, loc)
         *   EFFECT: Returned(Ball))
         * Action(Go(actor, to),
         *   PRECOND: At(actor, loc) &and; to &ne; loc,
         *   EFFECT: At(actor, to) &and; &not; At(actor, loc))
         * </pre>
         *
         * Figure 18.1 The doubles tennis problem. Two actors, A and B, are
         * playing together and can be in one of four locations: LeftBaseline,
         * RightBaseline, LeftNet, and RightNet. The ball can be returned only
         * if a player is in the right place. The NoOp action is a dummy, which
         * has no effect. Note that each action must include the actor as an
         * argument.<br>
         * <br>
         * Note: the planning classes ground every variable of an action, so
         * loc is an argument of Hit(actor, loc) and Go(actor, to, loc), and the
         * actors and the locations are given by the fluents Actor(x) and
         * Location(x) of the initial state (the inequality to &ne; loc holds
         * because different variables take different constants). Their goals
         * are conjunctions of ground literals, so the disjunction
         * &exist;x At(x, RightNet) &or; At(x, LeftNet) is written as
         * At(B, RightNet), the disjunct that the joint plan of the book,
         * A: [Go(A, RightBaseline), Hit(A, Ball)] and B: [NoOp(B), NoOp(B)],
         * keeps true.
         *
         * @return The doubles tennis problem.
         */
        public static PlanningProblem doublesTennisProblem()
        {
            State initialState = new State("At(A,LeftBaseline)^At(B,RightNet)^Approaching(Ball,RightBaseline)"
                    + "^Partner(A,B)^Partner(B,A)^Actor(A)^Actor(B)^Location(LeftBaseline)"
                    + "^Location(RightBaseline)^Location(LeftNet)^Location(RightNet)");
            List<Literal> goal = Utils.parse("Returned(Ball)^At(B,RightNet)");
            Variable actor = new Variable("actor");
            Variable to = new Variable("to");
            Variable loc = new Variable("loc");
            ActionSchema hitAction = new ActionSchema("Hit", new List<Term> { actor, loc },
                    "Approaching(Ball,loc)^At(actor,loc)^Actor(actor)",
                    "Returned(Ball)");
            ActionSchema goAction = new ActionSchema("Go", new List<Term> { actor, to, loc },
                    "At(actor,loc)^Actor(actor)^Location(to)",
                    "At(actor,to)^~At(actor,loc)");
            ActionSchema noOpAction = new ActionSchema("NoOp", new List<Term> { actor },
                    "Actor(actor)",
                    "");
            return new PlanningProblem(initialState, goal, hitAction, goAction, noOpAction);
        }

        /**
         * Generates go to SanFrancisco airport problem, whose primitive actions
         * are the steps of the refinements of Go(Home, SFO). Artificial
         * Intelligence A Modern Approach (4th Edition): Figure 11.7 (3rd
         * Edition: Figure 11.4, page 407).<br>
         *
         * <pre>
         * Refinement(Go(Home, SFO),
         *   STEPS: [Drive(Home, SFOLongTermParking),
         *           Shuttle(SFOLongTermParking, SFO)] )
         * Refinement(Go(Home, SFO),
         *   STEPS: [Taxi(Home, SFO)] )
         * </pre>
         *
         * @return The San Francisco Airport problem.
         */
        public static PlanningProblem goHomeToSFOProblem()
        {
            State initialState = new State("At(Home)");
            List<Literal> goal = Utils.parse("At(SFO)");
            ActionSchema driveAction = new ActionSchema("Drive", null,
                    "At(Home)",
                    "~At(Home)^At(SFOLongTermParking)");
            ActionSchema shuttleAction = new ActionSchema("Shuttle", null,
                    "At(SFOLongTermParking)",
                    "~At(SFOLongTermParking)^At(SFO)");
            ActionSchema taxiAction = new ActionSchema("Taxi", null,
                    "At(Home)",
                    "~At(Home)^At(SFO)");
            return new PlanningProblem(initialState, goal, driveAction, shuttleAction, taxiAction);
        }

        /**
         * Generates the Go(Home, SFO) HLA of Figure 11.7 (3rd Edition: Figure
         * 11.4), with its two refinements into the actions of the problem
         * returned by {@link #goHomeToSFOProblem()}.
         *
         * @param problem
         *            the go to San Francisco airport problem.
         * @return The Go(Home, SFO) HLA.
         */
        public static HighLevelAction getHlaGoHomeToSFO(PlanningProblem problem)
        {
            ActionSchema drive = findActionSchema(problem, "Drive");
            ActionSchema shuttle = findActionSchema(problem, "Shuttle");
            ActionSchema taxi = findActionSchema(problem, "Taxi");
            List<List<ActionSchema>> refinements = new List<List<ActionSchema>>
            {
                new List<ActionSchema> { drive, shuttle },
                new List<ActionSchema> { taxi }
            };
            return new HighLevelAction("Go", new List<Term> { new Constant("Home"), new Constant("SFO") },
                    "At(Home)", "~At(Home)^At(SFO)", refinements);
        }

        /**
         * Generates the Act HLA for a problem, which refines to any primitive
         * action of the problem followed by Act, or to the empty plan.
         *
         * @param problem
         *            the planning problem.
         * @return The Act HLA.
         */
        public static HighLevelAction getHlaAct(PlanningProblem problem)
        {
            List<List<ActionSchema>> refinements = new List<List<ActionSchema>>();
            HighLevelAction act = new HighLevelAction("Act", null, "", "", refinements);
            foreach (ActionSchema primitiveAction in problem.getPropositionalisedActions())
            {
                act.addRefinement(new List<ActionSchema> { primitiveAction, act });
            }
            act.addRefinement(new List<ActionSchema>());
            return act;
        }

        // PRIVATE

        private static ActionSchema findActionSchema(PlanningProblem problem, String name)
        {
            foreach (ActionSchema actionSchema in problem.getActionSchemas())
            {
                if (actionSchema.getName().Equals(name))
                {
                    return actionSchema;
                }
            }
            throw new ArgumentException("No action schema named " + name);
        }
    }
}
