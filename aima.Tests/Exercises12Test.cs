using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using aima.core.environment.map;
using aima.core.logic.fol;
using aima.core.logic.fol.domain;
using aima.core.logic.fol.inference;
using aima.core.logic.fol.inference.proof;
using aima.core.logic.fol.kb;
using aima.core.logic.fol.parsing.ast;
using Xunit;

namespace aima.test
{
    // The exercises of chapter 12 (Knowledge Representation) of
    // aima-exercises.
    /**
     * @author Donato Meoli
     */
    public class Exercises12Test
    {
        // applies theta until nothing changes, as the bindings of a proof may
        // refer to one another
        private static Term fullSubst(Dictionary<Variable, Term> theta, Term term)
        {
            SubstVisitor subst = new SubstVisitor();
            for (int i = 0; i < 100; i++)
            {
                Term next = subst.subst(theta, term);
                if (next.ToString() == term.ToString())
                {
                    return next;
                }
                term = next;
            }
            return term;
        }

        // 12-Knowledge-Representation/ex_16
        [Fact]
        public void Ch12Ex16RoutesFromAradToBucharestByBackwardChaining()
        {
            Map romania = new SimplifiedRoadMapOfPartOfRomania();
            FOLDomain domain = new FOLDomain();
            foreach (string city in romania.getLocations())
            {
                domain.addConstant(city);
            }
            domain.addConstant("Nil");
            domain.addConstant("Zero");
            domain.addPredicate("Road");
            domain.addPredicate("Path");
            domain.addFunction("Cons");
            domain.addFunction("S");
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLBCAsk());
            foreach (string a in romania.getLocations())
            {
                foreach (string b in romania.getPossibleNextLocations(a))
                {
                    kb.tell("Road(" + a + "," + b + ")");
                }
            }
            // Path(x,y,p,n): p is a path of at most n roads from x to y, with n
            // in successor notation
            kb.tell("Path(x,x,Cons(x,Nil),n)");
            kb.tell("((Road(x,y) AND Path(y,z,p,n)) => Path(x,z,Cons(x,p),S(n)))");
            InferenceResult result = kb.ask("Path(Arad,Bucharest,route,S(S(S(Zero))))");
            Assert.True(result.isTrue());
            List<string> routes = new List<string>();
            foreach (Proof proof in result.getProofs())
            {
                Term path = fullSubst(proof.getAnswerBindings(), new Variable("route"));
                List<string> cities = new List<string>();
                while (path is Function cons && cons.getFunctionName() == "Cons")
                {
                    cities.Add(cons.getArgs()[0].ToString());
                    path = cons.getArgs()[1];
                }
                Assert.Equal("Nil", path.ToString());
                Assert.Equal("Arad", cities[0]);
                Assert.Equal("Bucharest", cities[cities.Count - 1]);
                Assert.True(cities.Count - 1 <= 3);
                double miles = 0;
                for (int i = 0; i + 1 < cities.Count; i++)
                {
                    Assert.Contains(cities[i + 1], romania.getPossibleNextLocations(cities[i]));
                    miles += romania.getDistance(cities[i], cities[i + 1]).Value;
                }
                // 0.02 gallons per mile from a 20-gallon tank
                Assert.True(0.02 * miles <= 20);
                routes.Add(string.Join(",", cities));
            }
            Assert.Contains("Arad,Sibiu,Fagaras,Bucharest", routes);
            // no route of at most two roads
            Assert.False(kb.ask("Path(Arad,Bucharest,route,S(S(Zero)))").isTrue());
        }

        private static readonly string[] HANDS = { "AA", "AK", "KK" };

        // the deals of two cards to each of three players from 4 aces and 4
        // kings
        private static List<string[]> deals()
        {
            List<string[]> result = new List<string[]>();
            foreach (string a in HANDS)
            {
                foreach (string b in HANDS)
                {
                    foreach (string c in HANDS)
                    {
                        string all = a + b + c;
                        if (all.Count(ch => ch == 'A') <= 4 && all.Count(ch => ch == 'K') <= 4)
                        {
                            result.Add(new[] { a, b, c });
                        }
                    }
                }
            }
            return result;
        }

        // a player knows their own hand if every world they cannot tell apart
        // from the deal agrees on it
        private static bool knows(int player, string[] deal, List<string[]> worlds)
        {
            return worlds.Where(w => Enumerable.Range(0, 3).All(i => i == player || w[i] == deal[i]))
                .Select(w => w[player]).Distinct().Count() == 1;
        }

        private static List<string[]> announceDontKnow(int player, List<string[]> worlds)
        {
            return worlds.Where(w => !knows(player, w, worlds)).ToList();
        }

        // whether every announcement of the turns is a truthful "I don't
        // know" on the deal, and the worlds left after them
        private static bool truthful(int[] turns, string[] deal, out List<string[]> worlds)
        {
            worlds = deals();
            bool result = true;
            foreach (int player in turns)
            {
                result = result && !knows(player, deal, worlds);
                worlds = announceDontKnow(player, worlds);
            }
            return result;
        }

        // 12-Knowledge-Representation/ex_22
        [Fact]
        public void Ch12Ex22CarlosKnowsHisCardsAfterTheAnnouncements()
        {
            const int alice = 0, bob = 1, carlos = 2;
            List<string[]> worlds;
            // Game 1: Alice and Bob do not know, Carlos sees A-A and K-K
            string[] game1 = { "AA", "KK", "AK" };
            Assert.True(truthful(new[] { alice, bob }, game1, out worlds));
            Assert.True(knows(carlos, game1, worlds));
            Assert.Equal(new[] { "AK" }, worlds.Where(w => w[0] == "AA" && w[1] == "KK").Select(w => w[2]).Distinct());
            // with A-A or K-K Alice or Bob would have known
            foreach (string wrong in new[] { "AA", "KK" })
            {
                Assert.False(truthful(new[] { alice, bob }, new[] { "AA", "KK", wrong }, out worlds));
            }
            // Game 2: Carlos, Alice and Bob do not know; Alice K-K, Bob A-K.
            // Game 3: Alice, Carlos, Bob and Alice again do not know; both A-K
            foreach (var game in new[] { (new[] { carlos, alice, bob }, "KK", "AK"),
                (new[] { alice, carlos, bob, alice }, "AK", "AK") })
            {
                foreach (string[] deal in deals().Where(d => d[0] == game.Item2 && d[1] == game.Item3))
                {
                    bool consistent = truthful(game.Item1, deal, out worlds);
                    // only A-K for Carlos is consistent with the announcements
                    Assert.Equal(deal[2] == "AK", consistent);
                    if (consistent)
                    {
                        Assert.True(knows(carlos, deal, worlds));
                    }
                }
            }
        }

        private static readonly Regex TOKEN = new Regex(@"\s*(with|and|,|=|>|<|\$?[\d.]+\s*(?:GHz|GB)?|[A-Za-z]+)");

        // Description -> Category [Connector Modifier]*,
        // Modifier -> Attribute [Op Value]
        private static (string, List<(string, string, double)>) parseDescription(string text)
        {
            List<string> tokens = TOKEN.Matches(text).Select(m => m.Groups[1].Value.Trim())
                .Where(t => t.Length > 0).ToList();
            string category = tokens[0];
            List<(string, string, double)> modifiers = new List<(string, string, double)>();
            int i = 1;
            while (i < tokens.Count)
            {
                Assert.Contains(tokens[i], new[] { "with", "and", "," });
                string attribute = tokens[i + 1];
                i += 2;
                if (i < tokens.Count && (tokens[i] == "=" || tokens[i] == ">" || tokens[i] == "<"))
                {
                    double value = double.Parse(Regex.Replace(tokens[i + 1], @"[^\d.]", ""),
                        System.Globalization.CultureInfo.InvariantCulture);
                    modifiers.Add((attribute, tokens[i], value));
                    i += 2;
                }
                else
                {
                    modifiers.Add((attribute, null, 0));
                }
            }
            return (category, modifiers);
        }

        private static bool matches(Dictionary<string, double> product, List<(string, string, double)> modifiers)
        {
            return modifiers.All(m => product.ContainsKey(m.Item1)
                && (m.Item2 == null || (m.Item2 == "=" && product[m.Item1] == m.Item3)
                    || (m.Item2 == ">" && product[m.Item1] > m.Item3) || (m.Item2 == "<" && product[m.Item1] < m.Item3)));
        }

        // 12-Knowledge-Representation/ex_29
        [Fact]
        public void Ch12Ex29TheShoppingAgentParsesAndMatchesDescriptions()
        {
            var (category, modifiers) = parseDescription("computer with CPU > 2.5 GHz and price < $500");
            Assert.Equal("computer", category);
            Assert.Equal(new List<(string, string, double)> { ("CPU", ">", 2.5), ("price", "<", 500.0) }, modifiers);
            var offers = new List<Dictionary<string, double>>
            {
                new Dictionary<string, double> { ["CPU"] = 3.0, ["price"] = 450 },
                new Dictionary<string, double> { ["CPU"] = 2.0, ["price"] = 300 },
                new Dictionary<string, double> { ["CPU"] = 3.2, ["price"] = 700 }
            };
            Assert.Equal(new[] { offers[0] }, offers.Where(o => matches(o, modifiers)));
            // an attribute without an operator only asks for the attribute
            var (laptop, wanted) = parseDescription("laptop with SSD, CPU = 2 GHz");
            Assert.Equal("laptop", laptop);
            Assert.Equal(new List<(string, string, double)> { ("SSD", null, 0), ("CPU", "=", 2.0) }, wanted);
            Assert.True(matches(new Dictionary<string, double> { ["SSD"] = 1, ["CPU"] = 2 }, wanted));
            Assert.False(matches(new Dictionary<string, double> { ["CPU"] = 2 }, wanted));
        }
    }
}
