using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.probability.programming;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class ProbabilisticProgrammingTest
    {
        [Fact]
        public void OrderOfMagnitudeIsAboutTenToTheA()
        {
            Random rng = new Random(0);
            List<int> samples = new List<int>();
            for (int i = 0; i < 2001; i++)
            {
                samples.Add(Distributions.om(3, 1, rng));
            }
            samples.Sort();
            Assert.InRange(samples[1000], 500, 2000);
        }

        [Fact]
        public void DistributionsHaveTheirMeans()
        {
            Random rng = new Random(1);
            int n = 20000;
            double poisson = 0, exponential = 0, laplace = 0, normal = 0;
            for (int i = 0; i < n; i++)
            {
                poisson += Distributions.poisson(4.0, rng);
                exponential += Distributions.exponential(2.0, rng);
                laplace += Distributions.laplace(1.0, 1.0, rng);
                normal += Distributions.normal(-2.0, 3.0, rng);
            }
            Assert.InRange(poisson / n, 3.9, 4.1);
            Assert.InRange(exponential / n, 0.48, 0.52);
            Assert.InRange(laplace / n, 0.95, 1.05);
            Assert.InRange(normal / n, -2.1, -1.9);
        }

        [Fact]
        public void MultivariateNormalHasTheGivenCovariance()
        {
            Random rng = new Random(2);
            double[,] cov = { { 2.0, 1.0 }, { 1.0, 2.0 } };
            int n = 20000;
            double sxy = 0, sxx = 0;
            for (int i = 0; i < n; i++)
            {
                double[] x = Distributions.multivariateNormal(new double[] { 0, 0 }, cov, rng);
                sxy += x[0] * x[1];
                sxx += x[0] * x[0];
            }
            Assert.InRange(sxx / n, 1.9, 2.1);
            Assert.InRange(sxy / n, 0.9, 1.1);
        }

        [Fact]
        public void CitationWorldIsConsistent()
        {
            CitationWorld world = CitationWorld.generate(20, new Random(1));
            Assert.Equal(20, world.citations.Count);
            Assert.NotEmpty(world.papers);
            foreach (CitationWorld.Citation c in world.citations)
            {
                Assert.Contains(world.papers, p => ReferenceEquals(p, c.citedPaper));
                Assert.Contains(world.researchers, r => ReferenceEquals(r, c.citedPaper.author));
                Assert.Equal(c.citedPaper.ToString().Length, c.text.Length);
            }
        }

        [Fact]
        public void SeismicWorldIsConsistent()
        {
            List<double[]> stations = new List<double[]> { new double[] { 0.0, 0.0 }, new double[] { 45.0, 90.0 } };
            SeismicWorld world = SeismicWorld.generate(stations, 36000.0, new Random(2));
            Assert.NotEmpty(world.events);
            Assert.NotEmpty(world.detections);
            foreach (SeismicWorld.Detection d in world.detections)
            {
                if (null != d.evnt)
                {
                    // the wave needs time to travel, up to the Laplace noise
                    Assert.True(d.onsetTime > d.evnt.time - 20);
                }
            }
            Assert.Contains(world.detections, d => null == d.evnt);
            Assert.InRange(SeismicWorld.greatCircleDistance(new double[] { 0, 0 }, new double[] { 0, 180 }),
                Math.PI * 6371.0 - 1e-6, Math.PI * 6371.0 + 1e-6);
        }

        [Fact]
        public void RadarWorldIsConsistent()
        {
            int T = 30;
            RadarWorld world = RadarWorld.generate(T, new Random(3));
            Assert.NotEmpty(world.aircraft);
            Assert.NotEmpty(world.blips);
            Assert.All(world.blips, b => Assert.InRange(b.time, 0, T - 1));
            foreach (RadarWorld.Aircraft a in world.aircraft)
            {
                List<int> times = a.track.Keys.ToList();
                Assert.Equal(a.entryTime, times[0]);
                Assert.True(Enumerable.Range(times[0], times.Count).SequenceEqual(times));
            }
            Assert.Contains(world.blips, b => null == b.source);
            Assert.Contains(world.blips, b => null != b.source);
            // a blip of an aircraft observes it when it is in flight
            Assert.All(world.blips.Where(b => null != b.source), b => Assert.True(b.source.track.ContainsKey(b.time)));
        }

        [Fact]
        public void RenderAndNoisyImage()
        {
            double[,] clean = GenerateImage.render(new List<char> { 'l' }, 32, 128, 10, 10);
            Assert.Equal(32, clean.GetLength(0));
            Assert.Equal(128, clean.GetLength(1));
            int ones = GenerateImage.FONT.GetValueOrDefault('l').Count(c => c == '1');
            double inside = 0, total = 0;
            for (int row = 0; row < 32; row++)
            {
                for (int col = 0; col < 128; col++)
                {
                    total += clean[row, col];
                    if (row >= 10 && row < 15 && col >= 10 && col < 13)
                    {
                        inside += clean[row, col];
                    }
                }
            }
            Assert.Equal(ones, inside);
            Assert.Equal(ones, total);

            Tuple<List<char>, double[,]> letters_image = GenerateImage.generateImage(new Random(4));
            double[,] image = letters_image.Item2;
            Assert.Equal(32, image.GetLength(0));
            Assert.Equal(128, image.GetLength(1));
            // the noise has zero mean: the difference from the clean image
            // averages out
            double[,] rendered = GenerateImage.render(letters_image.Item1, 32, 128, 10, 10);
            double diff = 0;
            for (int row = 0; row < 32; row++)
            {
                for (int col = 0; col < 128; col++)
                {
                    diff += image[row, col] - rendered[row, col];
                }
            }
            Assert.InRange(diff / (32 * 128), -0.05, 0.05);
        }

        [Fact]
        public void MarkovLettersFollowTheBigrams()
        {
            GenerateMarkovLetters model = new GenerateMarkovLetters(new string[] { "ab", "ab", "a-b" });
            Assert.Single(model.markovInitial());
            Assert.Equal(1.0, model.markovInitial().GetValueOrDefault('a'));
            Assert.Single(model.markovTransition('a'));
            Assert.Equal(1.0, model.markovTransition('a').GetValueOrDefault('b'));
            // 'b' has no successor, so the next letter is drawn from the
            // initial distribution
            Assert.Same(model.markovInitial(), model.markovTransition('b'));
            List<char> letters = model.generateMarkovLetters(20, new Random(5));
            Assert.NotEmpty(letters);
            for (int i = 0; i < letters.Count; i++)
            {
                Assert.Equal(i % 2 == 0 ? 'a' : 'b', letters[i]);
            }
        }

        [Fact]
        public void MarkovLettersOfEnglishWords()
        {
            string[] words = { "the", "quick", "brown", "fox", "jumps", "over", "the", "lazy", "dog" };
            GenerateMarkovLetters model = new GenerateMarkovLetters(words);
            // P(first = 't') = 2/9 and P('h' | 't') = 1
            Assert.InRange(model.markovInitial().GetValueOrDefault('t'), 2.0 / 9 - 1e-12, 2.0 / 9 + 1e-12);
            Assert.Equal(1.0, model.markovTransition('t').GetValueOrDefault('h'));
            Random rng = new Random(6);
            for (int k = 0; k < 50; k++)
            {
                List<char> letters = model.generateMarkovLetters(8, rng);
                for (int i = 0; i + 1 < letters.Count; i++)
                {
                    Assert.True(model.markovTransition(letters[i]).ContainsKey(letters[i + 1]));
                }
            }
        }

        [Fact]
        public void CitationWorldWithNoCitationOrOne()
        {
            CitationWorld none = CitationWorld.generate(0, new Random(7));
            Assert.Empty(none.citations);
            Assert.NotEmpty(none.researchers);
            for (int seed = 0; seed < 10; seed++)
            {
                CitationWorld one = CitationWorld.generate(1, new Random(seed));
                // a single citation, unless there is no paper to cite
                Assert.Equal(one.papers.Count > 0 ? 1 : 0, one.citations.Count);
            }
        }

        [Fact]
        public void SeismicWorldWithoutTimeOrStationsAndWithOneStation()
        {
            SeismicWorld empty = SeismicWorld.generate(new List<double[]>(), 0.0, new Random(8));
            Assert.Empty(empty.events);
            Assert.Empty(empty.detections);
            // no stations: the events happen, but nothing detects them
            SeismicWorld unobserved = SeismicWorld.generate(new List<double[]>(), 36000.0, new Random(9));
            Assert.Empty(unobserved.detections);
            SeismicWorld single = SeismicWorld.generate(new List<double[]> { new double[] { 0.0, 0.0 } }, 36000.0, new Random(10));
            Assert.NotEmpty(single.detections);
            Assert.All(single.detections, d => Assert.Equal(0, d.station));
        }

        [Fact]
        public void RadarWorldWithoutStepsAndWithCertainDetections()
        {
            RadarWorld empty = RadarWorld.generate(0, new Random(11));
            Assert.Empty(empty.aircraft);
            Assert.Empty(empty.blips);
            double[,] F = RadarWorld.DEFAULT_F, sigmaX = RadarWorld.DEFAULT_SIGMA_X;
            double[,] H = RadarWorld.DEFAULT_H, sigmaZ = RadarWorld.DEFAULT_SIGMA_Z;
            double[] region = { 0, 100, 0, 100 };
            // detection probability 0 and no false alarms: no blip at all
            RadarWorld blind = RadarWorld.generate(20, 0.5, 0.1, 0.0, F, sigmaX, H, sigmaZ, region, x => 0.0, new Random(12));
            Assert.NotEmpty(blind.aircraft);
            Assert.Empty(blind.blips);
            // detection probability 1, no exits and no false alarms: a blip
            // for each aircraft at each step since it entered
            RadarWorld sharp = RadarWorld.generate(20, 0.5, 0.0, 0.0, F, sigmaX, H, sigmaZ, region, x => 1.0, new Random(13));
            Assert.Equal(sharp.aircraft.Sum(a => 20 - a.entryTime), sharp.blips.Count);
            Assert.All(sharp.blips, b => Assert.NotNull(b.source));
        }

        [Fact]
        public void NoLettersRenderABlankImage()
        {
            Assert.Empty(GenerateImage.generateLetters(0, new Random(14)));
            double[,] blank = GenerateImage.render(new List<char>(), 32, 128, 10, 10);
            Assert.All(blank.Cast<double>(), v => Assert.Equal(0.0, v));
        }

        [Fact]
        public void MarkovLettersWithoutWordsAndOfASingleLetter()
        {
            GenerateMarkovLetters none = new GenerateMarkovLetters(new string[0]);
            Assert.Empty(none.markovInitial());
            Assert.Empty(none.generateMarkovLetters(0, new Random(15)));
            // a single one-letter word: every letter is that one
            GenerateMarkovLetters a = new GenerateMarkovLetters(new[] { "a" });
            Assert.Equal(1.0, a.markovInitial()['a']);
            Assert.Same(a.markovInitial(), a.markovTransition('a'));
            List<char> letters = a.generateMarkovLetters(10, new Random(16));
            Assert.NotEmpty(letters);
            Assert.All(letters, c => Assert.Equal('a', c));
        }
    }
}
