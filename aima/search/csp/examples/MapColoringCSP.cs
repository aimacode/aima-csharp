namespace aima.core.search.csp.examples
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 6.1.1.<br>
     * <br>
     * The CSP of coloring a map with different colors for any two adjacent
     * regions (MapColoringCSP in aima-python). The map is given as a string of the
     * form "X: Y Z; Y: Z", i.e., each region followed by a colon and some of its
     * neighbors, the regions separated by semicolons; "X: Y" makes Y a neighbor of
     * X and X a neighbor of Y. {@link #AUSTRALIA}, {@link #USA} and {@link #FRANCE}
     * are the maps of aima-python.
     *
     * @author Donato Meoli
     */
    public class MapColoringCSP : CSP<Variable, String>
    {
        public const String AUSTRALIA = "SA: WA NT Q NSW V; NT: WA Q; NSW: Q V; T: ";

        public const String USA = "WA: OR ID; OR: ID NV CA; CA: NV AZ; NV: ID UT AZ; ID: MT WY UT;"
            + " UT: WY CO AZ; MT: ND SD WY; WY: SD NE CO; CO: NE KA OK NM; NM: OK TX AZ;"
            + " ND: MN SD; SD: MN IA NE; NE: IA MO KA; KA: MO OK; OK: MO AR TX;"
            + " TX: AR LA; MN: WI IA; IA: WI IL MO; MO: IL KY TN AR; AR: MS TN LA;"
            + " LA: MS; WI: MI IL; IL: IN KY; IN: OH KY; MS: TN AL; AL: TN GA FL;"
            + " MI: OH IN; OH: PA WV KY; KY: WV VA TN; TN: VA NC GA; GA: NC SC FL;"
            + " PA: NY NJ DE MD WV; WV: MD VA; VA: MD DC NC; NC: SC; NY: VT MA CT NJ;"
            + " NJ: DE; DE: MD; MD: DC; VT: NH MA; MA: NH RI CT; CT: RI; ME: NH;"
            + " HI: ; AK: ";

        public const String FRANCE = "AL: LO FC; AQ: MP LI PC; AU: LI CE BO RA LR MP; BO: CE IF CA FC RA"
            + " AU; BR: NB PL; CA: IF PI LO FC BO; CE: PL NB NH IF BO AU LI PC; FC: BO"
            + " CA LO AL RA; IF: NH PI CA BO CE; LI: PC CE AU MP AQ; LO: CA AL FC; LR:"
            + " MP AU RA PA; MP: AQ LI AU LR; NB: NH CE PL BR; NH: PI IF CE NB; NO:"
            + " PI; PA: LR RA; PC: PL CE LI AQ; PI: NH NO CA IF; PL: BR NB CE PC; RA:"
            + " AU BO FC PA LR";

        public MapColoringCSP(IEnumerable<String> colors, String neighbors)
        {
            List<(String region, String neighbor)> edges = parseEdges(neighbors);
            foreach ((String region, String neighbor) in edges)
            {
                addRegion(region);
                if (neighbor != null)
                {
                    addRegion(neighbor);
                }
            }
            Domain<String> domain = new Domain<String>(colors.ToList());
            foreach (Variable var in getVariables())
            {
                setDomain(var, domain);
            }
            foreach ((String region, String neighbor) in edges)
            {
                if (neighbor != null)
                {
                    addConstraint(new NotEqualConstraint<Variable, String>(new Variable(region), new Variable(neighbor)));
                }
            }
        }

        /**
         * Returns, for each region of the map, its neighbors (parse_neighbors in
         * aima-python).
         */
        public static Dictionary<String, List<String>> parseNeighbors(String neighbors)
        {
            Dictionary<String, List<String>> result = new Dictionary<String, List<String>>();
            foreach ((String region, String neighbor) in parseEdges(neighbors))
            {
                neighborsOf(result, region);
                if (neighbor != null)
                {
                    neighborsOf(result, region).Add(neighbor);
                    neighborsOf(result, neighbor).Add(region);
                }
            }
            return result;
        }

        // the pairs (region, neighbor) in the order of the string, with a null
        // neighbor for the regions without neighbors after the colon
        private static List<(String region, String neighbor)> parseEdges(String neighbors)
        {
            List<(String region, String neighbor)> result = new List<(String region, String neighbor)>();
            foreach (String spec in neighbors.Split(';'))
            {
                String[] parts = spec.Split(':');
                String region = parts[0].Trim();
                if (region.Length == 0)
                {
                    continue;
                }
                String[] others = parts.Length > 1
                    ? parts[1].Split(new char[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                    : new String[0];
                result.Add((region, null));
                foreach (String neighbor in others)
                {
                    result.Add((region, neighbor));
                }
            }
            return result;
        }

        private static List<String> neighborsOf(Dictionary<String, List<String>> neighbors, String region)
        {
            if (!neighbors.TryGetValue(region, out List<String> result))
            {
                result = new List<String>();
                neighbors[region] = result;
            }
            return result;
        }

        private void addRegion(String region)
        {
            Variable var = new Variable(region);
            if (!getVariables().Contains(var))
            {
                addVariable(var);
            }
        }
    }
}
