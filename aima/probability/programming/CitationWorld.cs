using System;
using System.Collections.Generic;
using System.Text;

namespace aima.core.probability.programming
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 15.5.<br>
     * <br>
     *
     * <pre>
     * type Researcher, Paper, Citation
     * random String Name(Researcher)
     * random String Title(Paper)
     * random Paper PubCited(Citation)
     * random String Text(Citation)
     * random Boolean Professor(Researcher)
     * origin Researcher Author(Paper)
     *
     * #Researcher ~ OM(3, 1)
     * Name(r) ~ NamePrior()
     * Professor(r) ~ Boolean(0.2)
     * #Paper(Author = r) ~ if Professor(r) then OM(1.5, 0.5) else OM(1, 0.5)
     * Title(p) ~ PaperTitlePrior()
     * CitedPaper(c) ~ UniformChoice({Paper p})
     * Text(c) ~ HMMGrammar(Name(Author(CitedPaper(c))), Title(CitedPaper(c)))
     * </pre>
     *
     * Figure 15.5 An OUPM for citation information extraction. For simplicity
     * the model assumes one author per paper and omits details of the grammar
     * and error models.<br>
     * <br>
     * <b>Note:</b> generate() samples one possible world of the model. The
     * text of a citation stands in for the HMM grammar of the figure: the name
     * of the author and the title, with a typo now and then.
     *
     * @author Donato Meoli
     */
    public class CitationWorld
    {
        private const string LETTERS = "abcdefghijklmnopqrstuvwxyz";

        public class Researcher
        {
            public readonly string name;
            public readonly bool professor;

            public Researcher(string name, bool professor)
            {
                this.name = name;
                this.professor = professor;
            }

            public override string ToString()
            {
                return name + (professor ? " (professor)" : "");
            }
        }

        public class Paper
        {
            public readonly Researcher author;
            public readonly string title;

            public Paper(Researcher author, string title)
            {
                this.author = author;
                this.title = title;
            }

            public override string ToString()
            {
                return author.name + ". " + title + ".";
            }
        }

        public class Citation
        {
            public readonly Paper citedPaper;
            public readonly string text;

            public Citation(Paper citedPaper, string text)
            {
                this.citedPaper = citedPaper;
                this.text = text;
            }

            public override string ToString()
            {
                return text;
            }
        }

        public readonly List<Researcher> researchers = new List<Researcher>();
        public readonly List<Paper> papers = new List<Paper>();
        public readonly List<Citation> citations = new List<Citation>();

        /**
         * Sample a world of the citation model: #Researcher ~ OM(3, 1)
         * researchers, each a professor with probability 0.2 and with #Paper ~
         * OM(1.5, 0.5) papers if a professor and OM(1, 0.5) otherwise, and
         * nCitations citations that each pick a paper uniformly (none if there
         * is no paper).
         */
        public static CitationWorld generate(int nCitations, Random rng)
        {
            CitationWorld world = new CitationWorld();
            int nResearchers = Math.Max(1, Distributions.om(3, 1, rng));
            for (int i = 0; i < nResearchers; i++)
            {
                world.researchers.Add(new Researcher(randomName(rng), Distributions.boolean(0.2, rng)));
            }
            foreach (Researcher r in world.researchers)
            {
                int nPapers = Math.Max(0, r.professor ? Distributions.om(1.5, 0.5, rng) : Distributions.om(1, 0.5, rng));
                for (int j = 0; j < nPapers; j++)
                {
                    world.papers.Add(new Paper(r, randomTitle(rng)));
                }
            }
            if (world.papers.Count > 0)
            {
                for (int c = 0; c < nCitations; c++)
                {
                    Paper p = Distributions.uniformChoice(world.papers, rng);
                    world.citations.Add(new Citation(p, noisyText(p.ToString(), rng, 0.02)));
                }
            }
            return world;
        }

        /**
         * NamePrior(): a capitalized surname of 4 to 9 letters.
         */
        public static string randomName(Random rng)
        {
            string name = randomWord(rng.Next(4, 10), rng);
            return char.ToUpper(name[0]) + name.Substring(1);
        }

        /**
         * PaperTitlePrior(): 2 to 6 words of 3 to 8 letters, the first
         * capitalized.
         */
        public static string randomTitle(Random rng)
        {
            int nWords = rng.Next(2, 7);
            List<string> words = new List<string>();
            for (int i = 0; i < nWords; i++)
            {
                words.Add(randomWord(rng.Next(3, 9), rng));
            }
            string title = string.Join(" ", words);
            return char.ToUpper(title[0]) + title.Substring(1);
        }

        /**
         * @return the text with each letter replaced by a random one with
         *         probability pTypo.
         */
        public static string noisyText(string text, Random rng, double pTypo)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
            {
                if (char.IsLetter(c) && rng.NextDouble() < pTypo)
                {
                    sb.Append(LETTERS[rng.Next(LETTERS.Length)]);
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string randomWord(int length, Random rng)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                sb.Append(LETTERS[rng.Next(LETTERS.Length)]);
            }
            return sb.ToString();
        }
    }
}
