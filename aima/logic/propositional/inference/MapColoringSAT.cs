using aima.core.logic.propositional.kb.data;
using aima.core.logic.propositional.parsing.ast;
using aima.core.util;

namespace aima.core.logic.propositional.inference
{
    /**
     * The map-coloring problem of section 6.1 (Figure 6.1) as a SAT problem, as
     * MapColoringSAT of aima-python: the symbol R_c says that the region R has
     * the color c, every region has at least one color and at most one, and two
     * adjacent regions never have the same color.
     *
     * @author Donato Meoli
     */
    public static class MapColoringSAT
    {
        /** The map of Australia of Figure 6.1, with 3 colors. */
        public static IReadOnlySet<Clause> australia()
        {
            return create(new[] { "R", "G", "B" }, "SA: WA NT Q NSW V; NT: WA Q; NSW: Q V; T: ");
        }

        /** The regions of France, with 4 colors. */
        public static IReadOnlySet<Clause> france()
        {
            return create(new[] { "R", "G", "B", "Y" },
                    "AL: LO FC; AQ: MP LI PC; AU: LI CE BO RA LR MP; BO: CE IF CA FC RA AU; BR: NB PL; "
                    + "CA: IF PI LO FC BO; CE: PL NB NH IF BO AU LI PC; FC: BO CA LO AL RA; IF: NH PI CA BO CE; "
                    + "LI: PC CE AU MP AQ; LO: CA AL FC; LR: MP AU RA PA; MP: AQ LI AU LR; NB: NH CE PL BR; "
                    + "NH: PI IF CE NB; NO: PI; PA: LR RA; PC: PL CE LI AQ; PI: NH NO CA IF; PL: BR NB CE PC; "
                    + "RA: AU BO FC PA LR");
        }

        /**
         * @param colors
         *            the colors every region can take.
         * @param neighbors
         *            the adjacencies, in the form "X: Y Z; Y: Z" (the relation
         *            is made symmetric).
         * @return the clauses of the problem.
         */
        public static IReadOnlySet<Clause> create(IList<String> colors, String neighbors)
        {
            Dictionary<String, List<String>> adjacent = parseNeighbors(neighbors, out List<String> regions);
            LinkedHashSet<Clause> clauses = new LinkedHashSet<Clause>();
            foreach (String region in regions)
            {
                List<PropositionSymbol> has = colors.Select(c => new PropositionSymbol(region + "_" + c)).ToList();
                // at least one color
                clauses.Add(new Clause(has.Select(p => new Literal(p, true))));
                // at most one color
                for (int i = 0; i < has.Count; i++)
                {
                    for (int j = i + 1; j < has.Count; j++)
                    {
                        clauses.Add(new Clause(new Literal(has[i], false), new Literal(has[j], false)));
                    }
                }
                // a color different from those of the neighbors
                foreach (String other in adjacent[region])
                {
                    foreach (String c in colors)
                    {
                        clauses.Add(new Clause(new Literal(new PropositionSymbol(region + "_" + c), false),
                                new Literal(new PropositionSymbol(other + "_" + c), false)));
                    }
                }
            }
            return clauses;
        }

        // The symmetric adjacency of the regions, listed in the order they appear.
        private static Dictionary<String, List<String>> parseNeighbors(String neighbors, out List<String> regions)
        {
            Dictionary<String, List<String>> adjacent = new Dictionary<String, List<String>>();
            List<String> order = new List<String>();
            void addRegion(String r)
            {
                if (!adjacent.ContainsKey(r))
                {
                    adjacent[r] = new List<String>();
                    order.Add(r);
                }
            }
            foreach (String spec in neighbors.Split(';'))
            {
                String[] parts = spec.Split(':');
                if (parts.Length < 2)
                {
                    continue;
                }
                String a = parts[0].Trim();
                addRegion(a);
                foreach (String b in parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    addRegion(b);
                    if (!adjacent[a].Contains(b))
                    {
                        adjacent[a].Add(b);
                    }
                    if (!adjacent[b].Contains(a))
                    {
                        adjacent[b].Add(a);
                    }
                }
            }
            regions = order;
            return adjacent;
        }
    }

    /**
     * The DIMACS CNF format of the SAT competitions, as
     * parse_clauses_from_dimacs of aima-python: the comment lines start with c,
     * the problem line with p, and every clause is a list of nonzero integers
     * ended by 0, i for the symbol Xi and -i for its negation.
     */
    public static class DimacsParser
    {
        public static IReadOnlySet<Clause> parse(String dimacs)
        {
            LinkedHashSet<Clause> clauses = new LinkedHashSet<Clause>();
            List<Literal> current = new List<Literal>();
            foreach (String rawLine in dimacs.Replace('\t', ' ').Split('\n'))
            {
                String line = rawLine.Trim();
                if (line.Length == 0 || line[0] == 'c' || line[0] == 'p' || line[0] == '%')
                {
                    continue;
                }
                foreach (String token in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    int l = int.Parse(token);
                    if (l == 0)
                    {
                        clauses.Add(new Clause(current));
                        current = new List<Literal>();
                    }
                    else
                    {
                        current.Add(new Literal(new PropositionSymbol("X" + Math.Abs(l)), l > 0));
                    }
                }
            }
            if (current.Count > 0)
            {
                clauses.Add(new Clause(current));
            }
            return clauses;
        }
    }
}
