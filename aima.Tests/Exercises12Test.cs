using System;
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
            // as in the community answer: the roads out of Arad, a path the query
            // returns, and a 1000-mile range
            Assert.Equal("Sibiu 140, Timisoara 118, Zerind 75", string.Join(", ", romania.getPossibleNextLocations("Arad")
                .OrderBy(c => c, StringComparer.Ordinal).Select(c => c + " " + romania.getDistance("Arad", c).Value)));
            Assert.True(kb.ask("Path(Arad,Bucharest,Cons(Arad,Cons(Sibiu,Cons(Fagaras,Cons(Bucharest,Nil)))),S(S(S(Zero))))").isTrue());
            Assert.Equal(1000.0, 20 / 0.02, 9);
            Assert.True(1000 >= 140 + 80 + 97 + 101);
        }

        // 12-Knowledge-Representation/ex_15
        [Fact]
        public void Ch12Ex15AllenRelationsBetweenTheIntervalsOfTheKennedys()
        {
            // as in the community answer: Allen's relations between the six intervals,
            // from their dates
            var intervals = new Dictionary<string, (DateTime, DateTime)>
            {
                ["LK"] = (new DateTime(1917, 5, 29), new DateTime(1963, 11, 22)),
                ["IK"] = (new DateTime(1917, 5, 29), new DateTime(1919, 5, 29)),
                ["PK"] = (new DateTime(1961, 1, 20), new DateTime(1963, 11, 22)),
                ["LJ"] = (new DateTime(1908, 8, 27), new DateTime(1973, 1, 22)),
                ["PJ"] = (new DateTime(1963, 11, 22), new DateTime(1969, 1, 20)),
                ["LO"] = (new DateTime(1961, 8, 4), new DateTime(2026, 12, 1))
            };
            Func<string, string, string> relation = (i, j) =>
            {
                var (bi, ei) = intervals[i];
                var (bj, ej) = intervals[j];
                if (ei < bj)
                {
                    return "Before";
                }
                if (ei == bj)
                {
                    return "Meet";
                }
                if (bi == bj && ei == ej)
                {
                    return "Equals";
                }
                if (bi == bj && ei < ej)
                {
                    return "Starts";
                }
                if (ei == ej && bi > bj)
                {
                    return "Finishes";
                }
                if (bj < bi && ei < ej)
                {
                    return "During";
                }
                if (bi < bj && bj < ei && ei < ej)
                {
                    return "Overlap";
                }
                return null;
            };
            string[][] expected =
            {
                new[] { "Starts", "IK", "LK" }, new[] { "Finishes", "PK", "LK" }, new[] { "During", "LK", "LJ" },
                new[] { "Meet", "LK", "PJ" }, new[] { "Overlap", "LK", "LO" }, new[] { "Before", "IK", "PK" },
                new[] { "During", "IK", "LJ" }, new[] { "Before", "IK", "PJ" }, new[] { "Before", "IK", "LO" },
                new[] { "During", "PK", "LJ" }, new[] { "Meet", "PK", "PJ" }, new[] { "Overlap", "PK", "LO" },
                new[] { "During", "PJ", "LJ" }, new[] { "Overlap", "LJ", "LO" }, new[] { "During", "PJ", "LO" }
            };
            Assert.Equal(15, expected.Select(e => string.Join(",", new[] { e[1], e[2] }.OrderBy(x => x, StringComparer.Ordinal)))
                .Distinct().Count());
            foreach (string[] e in expected)
            {
                Assert.Equal(e[0], relation(e[1], e[2]));
            }
        }

        // 12-Knowledge-Representation/ex_28
        [Fact]
        public void Ch12Ex28CompatibilityConflictsAndReplacementsOfTheParts()
        {
            // as in the community answer: compatibility through interfaces, conflicts
            // and replacements
            FOLDomain domain = new FOLDomain();
            foreach (string c in new[] { "CamA", "CamB", "Bat1", "Bat2", "Card1", "Card2", "Battery", "Card", "BT40", "BT60",
                "SD", "CFexpress", "O1" })
            {
                domain.addConstant(c);
            }
            foreach (string p in new[] { "Accepts", "Provides", "Compatible", "InOrder", "Different", "Conflict", "Replacement" })
            {
                domain.addPredicate(p);
            }
            FOLKnowledgeBase kb = new FOLKnowledgeBase(domain, new FOLBCAsk());
            kb.tell("((Accepts(x,k,i) AND Provides(y,k,i)) => Compatible(y,x))");
            kb.tell("(((((InOrder(o,x) AND InOrder(o,y)) AND Accepts(x,k,j)) AND Provides(y,k,i)) AND Different(i,j)) => Conflict(o,y,x))");
            kb.tell("((((Conflict(o,y,x) AND Provides(y,k,i)) AND Accepts(x,k,j)) AND Provides(z,k,j)) => Replacement(o,y,z))");
            foreach (string fact in new[]
            {
                "Accepts(CamA,Battery,BT40)", "Accepts(CamA,Card,SD)", "Accepts(CamB,Battery,BT60)", "Accepts(CamB,Card,CFexpress)",
                "Provides(Bat1,Battery,BT40)", "Provides(Bat2,Battery,BT60)", "Provides(Card1,Card,SD)",
                "Provides(Card2,Card,CFexpress)", "Different(BT40,BT60)", "Different(BT60,BT40)", "Different(SD,CFexpress)",
                "Different(CFexpress,SD)", "InOrder(O1,CamA)", "InOrder(O1,Bat2)"
            })
            {
                kb.tell(fact);
            }
            Func<string, string, HashSet<string>> answers = (query, variable) => new HashSet<string>(kb.ask(query).getProofs()
                .Select(proof => fullSubst(proof.getAnswerBindings(), new Variable(variable)).ToString()));
            Assert.Equal(new HashSet<string> { "Bat1", "Card1" }, answers("Compatible(y,CamA)", "y"));
            Assert.Equal(new HashSet<string> { "Bat2" }, answers("Conflict(O1,y,x)", "y"));
            Assert.Equal(new HashSet<string> { "Bat1" }, answers("Replacement(O1,Bat2,z)", "z"));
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
            // as in the community answer: 19 deals, and in every order of play someone
            // knows his hand at the latest on the 5th turn
            Assert.Equal(19, deals().Count);
            int longest = 0;
            foreach (int[] order in new[]
            {
                new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 }
            })
            {
                foreach (string[] deal in deals())
                {
                    worlds = deals();
                    int turn = 0;
                    while (!knows(order[turn % 3], deal, worlds))
                    {
                        worlds = announceDontKnow(order[turn % 3], worlds);
                        turn++;
                    }
                    longest = Math.Max(longest, turn + 1);
                }
            }
            Assert.Equal(5, longest);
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
            // as in the community answer: a modifier may be a bare attribute
            var (computer, bare) = parseDescription("computer with CPU");
            Assert.Equal("computer", computer);
            Assert.Equal(new List<(string, string, double)> { ("CPU", null, 0) }, bare);
        }
    }
}
