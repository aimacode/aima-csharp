namespace aima.core.environment.wumpusworld
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 7.7.3 and
     * Exercise 7.35 (4th Edition: Section 7.7.3 and Exercise 7.1CNF).<br>
     * <br>
     * Inference on conjunctions of literals over the symbols P(x, y) (a pit in
     * [x, y]), W(x, y) (the wumpus in [x, y]), B(x, y) (a breeze in [x, y]) and
     * S(x, y) (a stench in [x, y]) of a dimension x dimension cave, together with
     * the atemporal wumpus physics: B(x, y) iff a pit is next to [x, y], S(x, y)
     * iff the wumpus is next to [x, y], and there is exactly one wumpus. A literal
     * is a symbol, written (kind, x, y) with kind one of 'P', 'W', 'B' and 'S',
     * mapped to its truth value.
     *
     * @author Donato Meoli
     */
    public static class WumpusBeliefs
    {
        /** The squares next to the square in a dimension x dimension cave. */
        public static List<(int, int)> neighbours((int, int) square, int dimension)
        {
            (int x, int y) = square;
            return new List<(int, int)> { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) }
                .Where(n => n.Item1 >= 1 && n.Item1 <= dimension && n.Item2 >= 1 && n.Item2 <= dimension).ToList();
        }

        private static List<(int, int)> squares(int dimension)
        {
            List<(int, int)> result = new List<(int, int)>();
            for (int x = 1; x <= dimension; x++)
            {
                for (int y = 1; y <= dimension; y++)
                {
                    result.Add((x, y));
                }
            }
            return result;
        }

        private static bool? valueOf(Dictionary<(char, int, int), bool> literals, char kind, (int, int) square)
        {
            return literals.TryGetValue((kind, square.Item1, square.Item2), out bool v) ? v : (bool?)null;
        }

        /**
         * The models of the literals together with the wumpus physics, by model
         * checking on the symbols that the literals constrain.
         *
         * @param pits
         *            set to the unknown pits next to a breeze
         * @param pitModels
         *            set to the consistent truth values of those pits, every
         *            other pit being false if a literal says so and
         *            unconstrained otherwise
         * @param wumpusSquares
         *            set to the squares where the wumpus can be
         * @throws ArgumentException
         *             if the literals are inconsistent.
         */
        public static void models(int dimension, Dictionary<(char, int, int), bool> literals,
            out List<(int, int)> pits, out List<bool[]> pitModels, out List<(int, int)> wumpusSquares)
        {
            List<(int, int)> all = squares(dimension);
            Dictionary<(int, int), bool> known = new Dictionary<(int, int), bool>();
            foreach ((int, int) s in all)
            {
                bool? p = valueOf(literals, 'P', s);
                if (p.HasValue)
                {
                    known[s] = p.Value;
                }
            }
            List<List<(int, int)>> constraints = new List<List<(int, int)>>();
            foreach ((int, int) s in all)
            {
                bool? b = valueOf(literals, 'B', s);
                if (b == false)
                {
                    foreach ((int, int) n in neighbours(s, dimension))
                    {
                        if (known.TryGetValue(n, out bool k) && k)
                        {
                            throw new ArgumentException("inconsistent literals");
                        }
                        known[n] = false;
                    }
                }
                else if (b == true)
                {
                    constraints.Add(neighbours(s, dimension));
                }
            }
            pits = constraints.SelectMany(c => c).Where(n => !known.ContainsKey(n)).Distinct()
                .OrderBy(n => n.Item1).ThenBy(n => n.Item2).ToList();
            pitModels = new List<bool[]>();
            for (long bits = 0; bits < 1L << pits.Count; bits++)
            {
                bool[] values = new bool[pits.Count];
                Dictionary<(int, int), bool> model = new Dictionary<(int, int), bool>(known);
                for (int i = 0; i < pits.Count; i++)
                {
                    values[i] = (bits >> i & 1) == 0;
                    model[pits[i]] = values[i];
                }
                if (constraints.All(c => c.Any(n => model.TryGetValue(n, out bool v) && v)))
                {
                    pitModels.Add(values);
                }
            }
            List<(int, int)> candidates = all.Where(s => valueOf(literals, 'W', s) != false
                && all.All(t => t.Equals(s) || valueOf(literals, 'W', t) != true)).ToList();
            foreach ((int, int) s in all)
            {
                bool? stench = valueOf(literals, 'S', s);
                if (stench.HasValue)
                {
                    List<(int, int)> near = neighbours(s, dimension);
                    candidates = candidates.Where(w => near.Contains(w) == stench.Value).ToList();
                }
            }
            wumpusSquares = candidates;
            if (pitModels.Count == 0 || wumpusSquares.Count == 0)
            {
                throw new ArgumentException("inconsistent literals");
            }
        }

        /**
         * @return the literals over P(x, y) and W(x, y) that the literals entail
         *         together with the wumpus physics: the 1-CNF belief state that
         *         follows from them.
         * @throws ArgumentException
         *             if the literals are inconsistent.
         */
        public static Dictionary<(char, int, int), bool> entailedLiterals(int dimension,
            Dictionary<(char, int, int), bool> literals)
        {
            models(dimension, literals, out List<(int, int)> pits, out List<bool[]> pitModels,
                out List<(int, int)> wumpusSquares);
            Dictionary<(char, int, int), bool> result = literals.Where(l => l.Key.Item1 == 'P')
                .ToDictionary(l => l.Key, l => l.Value);
            List<(int, int)> all = squares(dimension);
            foreach ((int, int) s in all)
            {
                if (valueOf(literals, 'B', s) == false)
                {
                    foreach ((int, int) n in neighbours(s, dimension))
                    {
                        result[('P', n.Item1, n.Item2)] = false;
                    }
                }
            }
            for (int i = 0; i < pits.Count; i++)
            {
                if (pitModels.All(m => m[i] == pitModels[0][i]))
                {
                    result[('P', pits[i].Item1, pits[i].Item2)] = pitModels[0][i];
                }
            }
            foreach ((int, int) s in all)
            {
                if (!wumpusSquares.Contains(s))
                {
                    result[('W', s.Item1, s.Item2)] = false;
                }
                else if (wumpusSquares.Count == 1)
                {
                    result[('W', s.Item1, s.Item2)] = true;
                }
            }
            return result;
        }
    }
}
