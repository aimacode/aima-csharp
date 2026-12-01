using System.Diagnostics;
using System.Text;
using aima.core.logic.propositional.inference;
using aima.core.logic.propositional.kb;
using aima.core.logic.propositional.parsing.ast;
using aima.core.search.framework;
using aima.core.util;

namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): sections 7.4.3
     * and 7.7.<br>
     * <br>
     * A Knowledge base tailored to the Wumpus World environment: it starts with
     * the atemporal "wumpus physics" and is told, step by step, the temporal
     * physics, the percepts and the actions of the agent.
     *
     * @author Donato Meoli
     * @author Ciaran O'Reilly
     * @author Ruediger Lunde
     * @author Federico Baron
     * @author Alessandro Daniele
     */
    public class WumpusKnowledgeBase : KnowledgeBase
    {
        public const String LOCATION = "L";
        public const String LOCATION_VISITED = "LV"; // tuning...
        public const String BREEZE = "B";
        public const String STENCH = "S";
        public const String PIT = "P";
        public const String WUMPUS = "W";
        public const String WUMPUS_ALIVE = "WumpusAlive";
        public const String HAVE_ARROW = "HaveArrow";
        public static readonly String FACING_NORTH = AgentPosition.Orientation.FACING_NORTH.getSymbol();
        public static readonly String FACING_SOUTH = AgentPosition.Orientation.FACING_SOUTH.getSymbol();
        public static readonly String FACING_EAST = AgentPosition.Orientation.FACING_EAST.getSymbol();
        public static readonly String FACING_WEST = AgentPosition.Orientation.FACING_WEST.getSymbol();
        public const String PERCEPT_STENCH = "Stench";
        public const String PERCEPT_BREEZE = "Breeze";
        public const String PERCEPT_GLITTER = "Glitter";
        public const String PERCEPT_BUMP = "Bump";
        public const String PERCEPT_SCREAM = "Scream";
        public static readonly String ACTION_FORWARD = WumpusAction.FORWARD.getSymbol();
        public static readonly String ACTION_SHOOT = WumpusAction.SHOOT.getSymbol();
        public static readonly String ACTION_TURN_LEFT = WumpusAction.TURN_LEFT.getSymbol();
        public static readonly String ACTION_TURN_RIGHT = WumpusAction.TURN_RIGHT.getSymbol();
        public const String OK_TO_MOVE_INTO = "OK";

        private readonly int caveXDimension;
        private readonly int caveYDimension;
        private readonly AgentPosition start;
        private readonly EntailmentChecker checker;
        private long reasoningTime; // in milliseconds

        public WumpusKnowledgeBase(int caveXDim, int caveYDim) : this(caveXDim, caveYDim, new OptimizedDPLL())
        {

        }

        public WumpusKnowledgeBase(int caveXDim, int caveYDim, EntailmentChecker checker)
            : this(caveXDim, caveYDim, new AgentPosition(1, 1, AgentPosition.Orientation.FACING_NORTH), checker)
        {

        }

        /**
         * Create a Knowledge Base that contains the atemporal "wumpus physics".
         *
         * @param caveXDim
         *            x dimensions of the wumpus world's cave.
         * @param caveYDim
         *            y dimensions of the wumpus world's cave.
         * @param start
         *            the position of the agent at time 0.
         * @param checker
         *            the entailment checker to use for answering 'ask' queries.
         */
        public WumpusKnowledgeBase(int caveXDim, int caveYDim, AgentPosition start, EntailmentChecker checker)
        {
            this.start = start;
            this.checker = checker;
            caveXDimension = caveXDim;
            caveYDimension = caveYDim;
            tellAtemporalPhysicsSentences();
        }

        public int getCaveXDimension()
        {
            return caveXDimension;
        }

        public int getCaveYDimension()
        {
            return caveYDimension;
        }

        public AgentPosition askCurrentPosition(int t)
        {
            int locX = -1, locY = -1;
            for (int x = 1; x <= getCaveXDimension() && locX == -1; x++)
            {
                for (int y = 1; y <= getCaveYDimension() && locY == -1; y++)
                {
                    if (ask(newSymbol(LOCATION, t, x, y)))
                    {
                        locX = x;
                        locY = y;
                    }
                }
            }
            if (locX == -1 || locY == -1)
            {
                throw new InvalidOperationException("Inconsistent KB, unable to determine current room position.");
            }
            AgentPosition current = null;
            foreach (AgentPosition.Orientation orientation in AgentPosition.Orientation.Values)
            {
                if (ask(newSymbol(orientation.getSymbol(), t)))
                {
                    current = new AgentPosition(locX, locY, orientation);
                    break;
                }
            }
            if (current == null)
            {
                throw new InvalidOperationException("Inconsistent KB, unable to determine current room orientation.");
            }
            return current;
        }

        // safe <- {[x, y] : ASK(KB, OK<sup>t</sup><sub>x,y</sub>) = true}
        public LinkedHashSet<Room> askSafeRooms(int t)
        {
            LinkedHashSet<Room> safe = new LinkedHashSet<Room>();
            for (int x = 1; x <= getCaveXDimension(); x++)
            {
                for (int y = 1; y <= getCaveYDimension(); y++)
                {
                    // Correction: Already visited rooms are safe! This is
                    // important because not all pits can be located by
                    // percept. Not-unsafe plan execution adds knowledge about
                    // pit and wumpus locations by surviving dangerous moves but
                    // this knowledge is not covered by OK_TO_MOVE_INTO.
                    if (ask(new ComplexSentence(newSymbol(LOCATION_VISITED, x, y), Connective.OR,
                            newSymbol(OK_TO_MOVE_INTO, t, x, y))))
                    {
                        safe.Add(new Room(x, y));
                    }
                }
            }
            return safe;
        }

        // not_unsafe <- {[x, y] : ASK(KB, ~OK<sup>t</sup><sub>x,y</sub>) = false}
        public LinkedHashSet<Room> askNotUnsafeRooms(int t)
        {
            LinkedHashSet<Room> notUnsafe = new LinkedHashSet<Room>();
            for (int x = 1; x <= getCaveXDimension(); x++)
            {
                for (int y = 1; y <= getCaveYDimension(); y++)
                {
                    if (!ask(new ComplexSentence(Connective.NOT, newSymbol(OK_TO_MOVE_INTO, t, x, y))))
                    {
                        notUnsafe.Add(new Room(x, y));
                    }
                }
            }
            return notUnsafe;
        }

        public bool askGlitter(int t)
        {
            return ask(newSymbol(PERCEPT_GLITTER, t));
        }

        public bool askHaveArrow(int t)
        {
            return ask(newSymbol(HAVE_ARROW, t));
        }

        // possible_wumpus <- {[x, y] : ASK(KB, ~W<sub>x,y</sub>) = false}
        public LinkedHashSet<Room> askPossibleWumpusRooms(int t)
        {
            LinkedHashSet<Room> possible = new LinkedHashSet<Room>();
            for (int x = 1; x <= getCaveXDimension(); x++)
            {
                for (int y = 1; y <= getCaveYDimension(); y++)
                {
                    if (!ask(new ComplexSentence(Connective.NOT, newSymbol(WUMPUS, x, y))))
                    {
                        possible.Add(new Room(x, y));
                    }
                }
            }
            return possible;
        }

        // unvisited <- {[x, y] : ASK(KB, L<sup>t'</sup><sub>x,y</sub>) = false for all t' &le; t}
        public LinkedHashSet<Room> askUnvisitedRooms(int t)
        {
            LinkedHashSet<Room> unvisited = new LinkedHashSet<Room>();
            for (int x = 1; x <= getCaveXDimension(); x++)
            {
                for (int y = 1; y <= getCaveYDimension(); y++)
                {
                    // Note: the location-visited symbols, told for each
                    // location reached, answer this question much faster than
                    // asking L for every t' <= t.
                    if (!ask(newSymbol(LOCATION_VISITED, x, y)))
                    {
                        unvisited.Add(new Room(x, y)); // i.e. is false for all t' <= t
                    }
                }
            }
            return unvisited;
        }

        public bool ask(Sentence query)
        {
            Stopwatch watch = Stopwatch.StartNew();
            bool result = checker.isEntailed(this, query);
            reasoningTime += watch.ElapsedMilliseconds;
            return result;
        }

        /**
         * Add to KB sentences that describe the perception p (only about the
         * current time).
         *
         * @param p
         *            perception that must be added to KB
         * @param time
         *            current time
         */
        public void makePerceptSentence(AgentPercept p, int time)
        {
            tellLiteral(newSymbol(PERCEPT_STENCH, time), p.isStench());
            tellLiteral(newSymbol(PERCEPT_BREEZE, time), p.isBreeze());
            tellLiteral(newSymbol(PERCEPT_GLITTER, time), p.isGlitter());
            tellLiteral(newSymbol(PERCEPT_BUMP, time), p.isBump());
            tellLiteral(newSymbol(PERCEPT_SCREAM, time), p.isScream());
        }

        /**
         * Add to KB sentences that describe the action a
         *
         * @param a
         *            action that must be added to KB
         * @param time
         *            current time
         */
        public void makeActionSentence(WumpusAction a, int time)
        {
            foreach (WumpusAction action in WumpusAction.Values)
            {
                tellLiteral(newSymbol(action.getSymbol(), time), action == a);
            }
        }

        /**
         * TELL the KB the temporal "physics" sentences for time t.
         * As in this version, the agent does not communicate its current
         * position to the knowledge base, general navigation axioms are needed,
         * which entail the current position.
         *
         * @param t
         *            current time step.
         */
        public void tellTemporalPhysicsSentences(int t)
        {
            if (t == 0)
            {
                // temporal rules at time zero
                tell(newSymbol(LOCATION, 0, start.getX(), start.getY()));
                tell(newSymbol(start.getOrientation().getSymbol(), 0));
                tell(newSymbol(HAVE_ARROW, 0));
                tell(newSymbol(WUMPUS_ALIVE, 0));
                // Optimization: Make questions about unvisited locations faster
                tell(newSymbol(LOCATION_VISITED, start.getX(), start.getY()));
            }

            // We can connect stench and breeze percepts directly
            // to the properties of the squares where they are experienced
            // through the location fluent as follows. For any time step t
            // and any square [x,y], we assert
            for (int x = 1; x <= caveXDimension; x++)
            {
                for (int y = 1; y <= caveYDimension; y++)
                {
                    tell(new ComplexSentence(newSymbol(LOCATION, t, x, y), Connective.IMPLICATION,
                            new ComplexSentence(newSymbol(PERCEPT_BREEZE, t), Connective.BICONDITIONAL,
                                    newSymbol(BREEZE, x, y))));
                    tell(new ComplexSentence(newSymbol(LOCATION, t, x, y), Connective.IMPLICATION,
                            new ComplexSentence(newSymbol(PERCEPT_STENCH, t), Connective.BICONDITIONAL,
                                    newSymbol(STENCH, x, y))));
                }
            }

            tellCommonTemporalPhysicsSentences(t);

            for (int x = 1; x <= caveXDimension; x++)
            {
                for (int y = 1; y <= caveYDimension; y++)
                {
                    tellSuccessorStateLocationAxiom(t, x, y);
                    // Optimization to make questions about unvisited locations faster
                    tell(new ComplexSentence(newSymbol(LOCATION, t + 1, x, y), Connective.IMPLICATION,
                            newSymbol(LOCATION_VISITED, x, y)));
                }
            }

            tellSuccessorStateOrientationAxioms(t);
        }

        public override String ToString()
        {
            IReadOnlyList<Sentence> sentences = getSentences();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < sentences.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append("\n");
                }
                sb.Append(sentences[i].ToString());
            }
            return sb.ToString();
        }

        public PropositionSymbol newSymbol(String prefix, int timeStep)
        {
            return new PropositionSymbol(prefix + "_" + timeStep);
        }

        public PropositionSymbol newSymbol(String prefix, int x, int y)
        {
            return new PropositionSymbol(prefix + "_" + x + "_" + y);
        }

        public PropositionSymbol newSymbol(String prefix, int timeStep, int x, int y)
        {
            return newSymbol(newSymbol(prefix, timeStep).ToString(), x, y);
        }

        public Metrics getMetrics()
        {
            Metrics result = new Metrics();
            result.set("kb.size", size());
            result.set("kb.sym.size", getSymbols().Count);
            result.set("kb.cnf.size", asCNF().Count);
            result.set("reasoning.time[s]", reasoningTime / 1000);
            return result;
        }

        // PROTECTED

        /**
         * TELL the KB the atemporal "physics" sentences (used to initialize the
         * KB).
         */
        protected void tellAtemporalPhysicsSentences()
        {
            //
            // 7.7.1 - The current state of the World
            // The agent knows that the starting square contains no pit
            tell(new ComplexSentence(Connective.NOT, newSymbol(PIT, start.getX(), start.getY())));
            // and no wumpus.
            tell(new ComplexSentence(Connective.NOT, newSymbol(WUMPUS, start.getX(), start.getY())));

            // Atemporal rules about breeze and stench
            // For each square, the agent knows that the square is breezy
            // if and only if a neighboring square has a pit; and a square
            // is smelly if and only if a neighboring square has a wumpus.
            for (int y = 1; y <= caveYDimension; y++)
            {
                for (int x = 1; x <= caveXDimension; x++)
                {
                    List<Sentence> pitsIn = new List<Sentence>();
                    List<Sentence> wumpsIn = new List<Sentence>();

                    if (x > 1)
                    {
                        // West room exists
                        pitsIn.Add(newSymbol(PIT, x - 1, y));
                        wumpsIn.Add(newSymbol(WUMPUS, x - 1, y));
                    }
                    if (y < caveYDimension)
                    {
                        // North room exists
                        pitsIn.Add(newSymbol(PIT, x, y + 1));
                        wumpsIn.Add(newSymbol(WUMPUS, x, y + 1));
                    }
                    if (x < caveXDimension)
                    {
                        // East room exists
                        pitsIn.Add(newSymbol(PIT, x + 1, y));
                        wumpsIn.Add(newSymbol(WUMPUS, x + 1, y));
                    }
                    if (y > 1)
                    {
                        // South room exists
                        pitsIn.Add(newSymbol(PIT, x, y - 1));
                        wumpsIn.Add(newSymbol(WUMPUS, x, y - 1));
                    }

                    tell(new ComplexSentence(newSymbol(BREEZE, x, y), Connective.BICONDITIONAL,
                            Sentence.newDisjunction(pitsIn)));
                    tell(new ComplexSentence(newSymbol(STENCH, x, y), Connective.BICONDITIONAL,
                            Sentence.newDisjunction(wumpsIn)));
                }
            }

            // The agent also knows there is exactly one wumpus. This is
            // represented in two parts. First, we have to say that there is at
            // least one wumpus
            List<Sentence> wumpsAtLeast = new List<Sentence>();
            for (int x = 1; x <= caveXDimension; x++)
            {
                for (int y = 1; y <= caveYDimension; y++)
                {
                    wumpsAtLeast.Add(newSymbol(WUMPUS, x, y));
                }
            }
            tell(Sentence.newDisjunction(wumpsAtLeast));

            // Then, we have to say that there is at most one wumpus.
            // For each pair of locations, we add a sentence saying
            // that at least one of them must be wumpus-free.
            int numRooms = (caveXDimension * caveYDimension);
            for (int i = 0; i < numRooms; i++)
            {
                for (int j = i + 1; j < numRooms; j++)
                {
                    tell(new ComplexSentence(Connective.OR,
                            new ComplexSentence(Connective.NOT,
                                    newSymbol(WUMPUS, (i % caveXDimension) + 1, (i / caveXDimension) + 1)),
                            new ComplexSentence(Connective.NOT,
                                    newSymbol(WUMPUS, (j % caveXDimension) + 1, (j / caveXDimension) + 1))));
                }
            }
        }

        // PRIVATE

        private void tellLiteral(PropositionSymbol symbol, bool value)
        {
            if (value)
            {
                tell(symbol);
            }
            else
            {
                tell(new ComplexSentence(Connective.NOT, symbol));
            }
        }

        private void tellCommonTemporalPhysicsSentences(int t)
        {
            for (int x = 1; x <= caveXDimension; x++)
            {
                for (int y = 1; y <= caveYDimension; y++)
                {
                    // The most important question for the agent is whether
                    // a square is OK to move into, that is, the square contains
                    // no pit nor live wumpus.
                    tell(new ComplexSentence(newSymbol(OK_TO_MOVE_INTO, t, x, y), Connective.BICONDITIONAL,
                            new ComplexSentence(new ComplexSentence(Connective.NOT, newSymbol(PIT, x, y)),
                                    Connective.AND,
                                    new ComplexSentence(Connective.NOT,
                                            new ComplexSentence(newSymbol(WUMPUS, x, y), Connective.AND,
                                                    newSymbol(WUMPUS_ALIVE, t))))));
                }
            }

            // Rule about the arrow
            tell(new ComplexSentence(newSymbol(HAVE_ARROW, t + 1), Connective.BICONDITIONAL,
                    new ComplexSentence(newSymbol(HAVE_ARROW, t), Connective.AND,
                            new ComplexSentence(Connective.NOT, newSymbol(ACTION_SHOOT, t)))));

            // Rule about wumpus (dead or alive)
            tell(new ComplexSentence(newSymbol(WUMPUS_ALIVE, t + 1), Connective.BICONDITIONAL,
                    new ComplexSentence(newSymbol(WUMPUS_ALIVE, t), Connective.AND,
                            new ComplexSentence(Connective.NOT, newSymbol(PERCEPT_SCREAM, t + 1)))));
        }

        private void tellSuccessorStateLocationAxiom(int t, int x, int y)
        {
            // Successor state axiom for square [x, y]
            // Rules about current location
            List<Sentence> locDisjuncts = new List<Sentence>();
            locDisjuncts.Add(new ComplexSentence(newSymbol(LOCATION, t, x, y), Connective.AND,
                    new ComplexSentence(new ComplexSentence(Connective.NOT, newSymbol(ACTION_FORWARD, t)),
                            Connective.OR, newSymbol(PERCEPT_BUMP, t + 1))));
            if (x > 1)
            {
                // West room is possible
                locDisjuncts.Add(new ComplexSentence(newSymbol(LOCATION, t, x - 1, y), Connective.AND,
                        new ComplexSentence(newSymbol(FACING_EAST, t), Connective.AND,
                                newSymbol(ACTION_FORWARD, t))));
            }
            if (y < caveYDimension)
            {
                // North room is possible
                locDisjuncts.Add(new ComplexSentence(newSymbol(LOCATION, t, x, y + 1), Connective.AND,
                        new ComplexSentence(newSymbol(FACING_SOUTH, t), Connective.AND,
                                newSymbol(ACTION_FORWARD, t))));
            }
            if (x < caveXDimension)
            {
                // East room is possible
                locDisjuncts.Add(new ComplexSentence(newSymbol(LOCATION, t, x + 1, y), Connective.AND,
                        new ComplexSentence(newSymbol(FACING_WEST, t), Connective.AND,
                                newSymbol(ACTION_FORWARD, t))));
            }
            if (y > 1)
            {
                // South room is possible
                locDisjuncts.Add(new ComplexSentence(newSymbol(LOCATION, t, x, y - 1), Connective.AND,
                        new ComplexSentence(newSymbol(FACING_NORTH, t), Connective.AND,
                                newSymbol(ACTION_FORWARD, t))));
            }

            tell(new ComplexSentence(newSymbol(LOCATION, t + 1, x, y), Connective.BICONDITIONAL,
                    Sentence.newDisjunction(locDisjuncts)));
        }

        private void tellSuccessorStateOrientationAxioms(int t)
        {
            // Successor state axioms (independent of location)
            // Rules about current orientation
            // Facing North
            tellSuccessorStateOrientationAxiom(t, FACING_NORTH, FACING_WEST, FACING_EAST);
            // Facing South
            tellSuccessorStateOrientationAxiom(t, FACING_SOUTH, FACING_EAST, FACING_WEST);
            // Facing East
            tellSuccessorStateOrientationAxiom(t, FACING_EAST, FACING_NORTH, FACING_SOUTH);
            // Facing West
            tellSuccessorStateOrientationAxiom(t, FACING_WEST, FACING_SOUTH, FACING_NORTH);
        }

        // The agent faces the given direction at t + 1 iff it turned right from
        // the direction on its left, or left from the direction on its right, or
        // it already faced the direction and did not turn.
        private void tellSuccessorStateOrientationAxiom(int t, String facing, String onTheLeft, String onTheRight)
        {
            tell(new ComplexSentence(newSymbol(facing, t + 1), Connective.BICONDITIONAL,
                    Sentence.newDisjunction(
                            new ComplexSentence(newSymbol(onTheLeft, t), Connective.AND,
                                    newSymbol(ACTION_TURN_RIGHT, t)),
                            new ComplexSentence(newSymbol(onTheRight, t), Connective.AND,
                                    newSymbol(ACTION_TURN_LEFT, t)),
                            new ComplexSentence(newSymbol(facing, t), Connective.AND,
                                    new ComplexSentence(
                                            new ComplexSentence(Connective.NOT, newSymbol(ACTION_TURN_LEFT, t)),
                                            Connective.AND,
                                            new ComplexSentence(Connective.NOT, newSymbol(ACTION_TURN_RIGHT, t)))))));
        }
    }
}
