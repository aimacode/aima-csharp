using aima.core.logic.fol.kb.data;
using aima.core.logic.fol.parsing.ast;

namespace aima.core.logic.planning.hierarchicalsearch
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): section 11.4 (3rd
     * Edition: section 11.2).<br>
     * <br>
     * A high-level action with angelic semantics: instead of a single
     * precondition and effect it has an optimistic description, whose
     * reachable set REACH<sup>+</sup> contains every state the HLA can reach,
     * and a pessimistic description, whose reachable set REACH<sup>&minus;</sup>
     * contains only states the HLA can surely reach. Besides adding (A) and
     * deleting (~A) a fluent, the effect of a description can possibly add
     * ($+A), possibly delete ($-A), and possibly add or delete ($$A) it, the
     * agent choosing which.<br>
     * <br>
     * For example, the description with effect $+A^$$B reaches from a state s
     * the six states obtained from s by the effects A^B, A^~B, A, B, ~B and
     * nothing.
     *
     * @author Donato Meoli
     */
    public class AngelicHighLevelAction : HighLevelAction
    {
        /**
         * The kinds of the effect of an angelic description on a fluent.
         */
        public enum EffectKind
        {
            ADD,
            DELETE,
            POSSIBLY_ADD,
            POSSIBLY_DELETE,
            POSSIBLY_ADD_OR_DELETE
        }

        private readonly List<Literal> optimisticPrecondition;
        private readonly List<KeyValuePair<Literal, EffectKind>> optimisticEffect;
        private readonly List<Literal> pessimisticPrecondition;
        private readonly List<KeyValuePair<Literal, EffectKind>> pessimisticEffect;

        /**
         * Constructor.
         *
         * @param name
         *            the name of the HLA.
         * @param variables
         *            the variables, or the constants, of the HLA.
         * @param optimisticPrecondition
         *            the precondition of the optimistic description, which is
         *            also the precondition of the HLA.
         * @param optimisticEffect
         *            the effect of the optimistic description, e.g.
         *            "$+At(SFO)^$-At(Home)".
         * @param pessimisticPrecondition
         *            the precondition of the pessimistic description.
         * @param pessimisticEffect
         *            the effect of the pessimistic description, e.g.
         *            "$+At(SFO)^~At(Home)".
         * @param refinements
         *            the refinements of the HLA.
         */
        public AngelicHighLevelAction(String name, List<Term> variables, String optimisticPrecondition,
                String optimisticEffect, String pessimisticPrecondition, String pessimisticEffect,
                List<List<ActionSchema>> refinements)
            : base(name, variables, optimisticPrecondition, "", refinements)
        {
            this.optimisticPrecondition = Utils.parse(optimisticPrecondition);
            this.optimisticEffect = parseEffect(optimisticEffect);
            this.pessimisticPrecondition = Utils.parse(pessimisticPrecondition);
            this.pessimisticEffect = parseEffect(pessimisticEffect);
        }

        /**
         * @return the actions with a definite effect into which the optimistic
         *         description expands, one for each combination of the possible
         *         effects on the fluents.
         */
        public List<ActionSchema> getOptimisticActions()
        {
            return expand(optimisticPrecondition, optimisticEffect);
        }

        /**
         * @return the actions with a definite effect into which the
         *         pessimistic description expands, one for each combination of
         *         the possible effects on the fluents.
         */
        public List<ActionSchema> getPessimisticActions()
        {
            return expand(pessimisticPrecondition, pessimisticEffect);
        }

        // PRIVATE

        private List<ActionSchema> expand(List<Literal> precondition, List<KeyValuePair<Literal, EffectKind>> effect)
        {
            // the effects of the combinations made so far
            List<List<Literal>> effects = new List<List<Literal>> { new List<Literal>() };
            foreach (KeyValuePair<Literal, EffectKind> e in effect)
            {
                Literal add = e.Key;
                Literal delete = e.Key.getComplementaryLiteral();
                List<List<Literal>> options = new List<List<Literal>>();
                switch (e.Value)
                {
                    case EffectKind.ADD:
                        options.Add(new List<Literal> { add });
                        break;
                    case EffectKind.DELETE:
                        options.Add(new List<Literal> { delete });
                        break;
                    case EffectKind.POSSIBLY_ADD:
                        options.Add(new List<Literal> { add });
                        options.Add(new List<Literal>());
                        break;
                    case EffectKind.POSSIBLY_DELETE:
                        options.Add(new List<Literal> { delete });
                        options.Add(new List<Literal>());
                        break;
                    case EffectKind.POSSIBLY_ADD_OR_DELETE:
                        options.Add(new List<Literal> { add });
                        options.Add(new List<Literal> { delete });
                        options.Add(new List<Literal>());
                        break;
                }
                List<List<Literal>> combined = new List<List<Literal>>();
                foreach (List<Literal> option in options)
                {
                    foreach (List<Literal> sofar in effects)
                    {
                        List<Literal> next = new List<Literal>(sofar);
                        next.AddRange(option);
                        combined.Add(next);
                    }
                }
                effects = combined;
            }
            return effects.Select(eff => new ActionSchema(getName(), getVariables(), precondition, eff)).ToList();
        }

        // Parse the effect of a description, a conjunction of fluents each
        // preceded by nothing (add), ~ (delete), $+ (possibly add), $-
        // (possibly delete) or $$ (possibly add or delete).
        private static List<KeyValuePair<Literal, EffectKind>> parseEffect(String effect)
        {
            List<KeyValuePair<Literal, EffectKind>> result = new List<KeyValuePair<Literal, EffectKind>>();
            String s = new String(effect.Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (s.Length == 0)
            {
                return result;
            }
            foreach (String token in s.Split('^'))
            {
                EffectKind kind;
                String fluent = token;
                if (token.StartsWith("$+"))
                {
                    kind = EffectKind.POSSIBLY_ADD;
                    fluent = token.Substring(2);
                }
                else if (token.StartsWith("$-"))
                {
                    kind = EffectKind.POSSIBLY_DELETE;
                    fluent = token.Substring(2);
                }
                else if (token.StartsWith("$$"))
                {
                    kind = EffectKind.POSSIBLY_ADD_OR_DELETE;
                    fluent = token.Substring(2);
                }
                else if (token.StartsWith("~"))
                {
                    kind = EffectKind.DELETE;
                    fluent = token.Substring(1);
                }
                else
                {
                    kind = EffectKind.ADD;
                }
                result.Add(new KeyValuePair<Literal, EffectKind>(Utils.parse(fluent)[0], kind));
            }
            return result;
        }
    }
}
