using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.perception;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class PerceptionTest
    {
        private static double[] Row(double[,] image, int r)
        {
            return Enumerable.Range(0, image.GetLength(1)).Select(c => image[r, c]).ToArray();
        }

        [Fact]
        public void ArrayNormalization()
        {
            Assert.Equal(new[] { 0, 0.25, 0.5, 0.75, 1 }, ImageProcessing.arrayNormalization(new double[] { 1, 2, 3, 4, 5 }, 0, 1));
            Assert.Equal(new[] { 1, 1.25, 1.5, 1.75, 2 }, ImageProcessing.arrayNormalization(new double[] { 1, 2, 3, 4, 5 }, 1, 2));
        }

        [Fact]
        public void Convolution()
        {
            // equation (21.8) along both dimensions, the kernel not flipped:
            // the extra column of [1, -1] lies to the right, z_{i,j} = x_{i,j} -
            // x_{i,j+1}
            double[,] image = { { 1, 2, 3 }, { 4, 5, 6 } };
            double[,] c = ImageProcessing.convolve2D(image, new double[,] { { 1, -1 } });
            Assert.Equal(new double[] { -1, -1, 3 }, Row(c, 0));
            Assert.Equal(new double[] { -1, -1, 6 }, Row(c, 1));
            // an impulse gives the kernel rotated by 180 degrees
            double[,] box = ImageProcessing.convolve2D(new double[,] { { 0, 0, 0 }, { 0, 1, 0 }, { 0, 0, 0 } },
                new double[,] { { 1, 2, 3 }, { 4, 5, 6 }, { 7, 8, 9 } });
            Assert.Equal(new double[] { 9, 8, 7 }, Row(box, 0));
            Assert.Equal(new double[] { 3, 2, 1 }, Row(box, 2));
            // a kernel larger than the image: the result has the size of the
            // image
            double[,] big = ImageProcessing.convolve2D(new double[,] { { 1, 2 } },
                new double[,] { { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 } });
            Assert.Equal(new double[] { 3, 3 }, Row(big, 0));
            Assert.Equal(1, big.GetLength(0));
            double[,] g = ImageProcessing.gaussianKernel2D();
            Assert.Equal(1, g.Cast<double>().Sum(), 12);
            Assert.True(g[1, 1] > g[0, 1] && g[0, 1] > g[0, 0]);
        }

        [Fact]
        public void EdgeDetectors()
        {
            // a vertical step: the edges are where the intensity changes
            double[,] image = new double[6, 6];
            for (int r = 0; r < 6; r++)
            {
                for (int col = 3; col < 6; col++)
                {
                    image[r, col] = 100;
                }
            }
            foreach (Func<double[,], double[,]> detector in new Func<double[,], double[,]>[]
            {
                ImageProcessing.gradientEdgeDetector, ImageProcessing.gaussianDerivativeEdgeDetector,
                ImageProcessing.laplacianEdgeDetector
            })
            {
                double[,] edges = detector(image);
                double[] values = edges.Cast<double>().ToArray();
                Assert.Equal(0, values.Min(), 9);
                Assert.Equal(255, values.Max(), 9);
                // the rows inside are the same, and the response at the step
                // differs from the one in the flat region (at column 2, the
                // last before the step: the kernel [1, -1], not flipped, gives
                // x_{i,2} - x_{i,3} there)
                Assert.Equal(Row(edges, 2), Row(edges, 3));
                Assert.NotEqual(edges[2, 0], edges[2, 2]);
            }
        }

        [Fact]
        public void HistogramOfOrientedGradients()
        {
            double[,] image = new double[16, 16];
            for (int r = 0; r < 16; r++)
            {
                for (int col = 8; col < 16; col++)
                {
                    image[r, col] = 255;
                }
            }
            double[] features = ImageProcessing.hog(image, 8, 9, 2);
            Assert.Equal(2 * 2 * 9, features.Length);
            Assert.All(features, f => Assert.False(double.IsNaN(f) || double.IsInfinity(f)));
            Assert.Equal(1, Math.Sqrt(features.Sum(f => f * f)), 3);
            // a vertical edge has horizontal gradients, in the first bin
            Assert.True(features[0] > 0);
            Assert.Equal(0, features[4], 9);
        }

        [Fact]
        public void SumSquaredDifference()
        {
            // larger than the shifts tried, so that no two shifts are the same
            double[,] pic1 = new double[64, 64];
            pic1[20, 30] = 10;
            pic1[40, 50] = 20;
            Assert.Equal((0, 0), ImageProcessing.sumSquaredDifference(pic1, pic1, out double ssd));
            Assert.Equal(0, ssd);
            // the second frame is the first moved down by 1 and left by 2
            double[,] pic2 = new double[64, 64];
            pic2[21, 28] = 10;
            pic2[41, 48] = 20;
            Assert.Equal((-1, 2), ImageProcessing.sumSquaredDifference(pic1, pic2, out ssd));
            Assert.Equal(0, ssd);
            Assert.Throws<ArgumentException>(() => ImageProcessing.sumSquaredDifference(pic1, new double[2, 2], out ssd));
        }

        [Fact]
        public void GrayScalePicture()
        {
            double[,] image = Segmentation.genGrayScalePicture(3, 3);
            Assert.Equal(new double[] { 0, 125, 250 }, Row(image, 0));
            Assert.Equal(new double[] { 125, 125, 250 }, Row(image, 1));
            Assert.Equal(new double[] { 250, 250, 250 }, Row(image, 2));
            image = Segmentation.genGrayScalePicture(2, 2);
            Assert.Equal(new double[] { 0, 250 }, Row(image, 0));
            Assert.Equal(new double[] { 250, 250 }, Row(image, 1));
        }

        [Fact]
        public void EdgeWeightsAndGraph()
        {
            double[,] gray = Segmentation.genGrayScalePicture(3);
            Assert.Equal(5, Segmentation.generateEdgeWeight(gray, (0, 0), (2, 2)));
            Assert.Equal(255, Segmentation.generateEdgeWeight(gray, (1, 0), (0, 1)));

            ImageGraph graph = new ImageGraph(gray);
            Assert.False(graph.bfs((1, 1), (0, 0), new List<((int, int), (int, int))>()));
            List<((int, int), (int, int))> parents = new List<((int, int), (int, int))>();
            Assert.True(graph.bfs((0, 0), (2, 2), parents));
            Assert.Equal(8, parents.Count);
        }

        [Fact]
        public void MinimumCut()
        {
            Assert.Equal(4, new ImageGraph(Segmentation.genGrayScalePicture(3, 2)).minCut((0, 0), (2, 2)).Count);
            Assert.Equal(10, new ImageGraph(Segmentation.genGrayScalePicture(10, 2)).minCut((0, 0), (9, 9)).Count);
        }

        [Fact]
        public void DiscsAndContours()
        {
            List<List<double[,]>> discs = Segmentation.genDiscs(100, 2);
            Assert.Equal(2, discs.Count);
            Assert.Equal(8, discs[0].Count);
            Assert.Equal(8, discs[1].Count);
            Assert.Equal(200, discs[1][0].GetLength(0));

            // a picture split into a dark left half and a bright right half:
            // the contour is the band of the centers of the regions across the
            // boundary, as in aima-python
            double[,] image = new double[16, 16];
            for (int r = 0; r < 16; r++)
            {
                for (int col = 8; col < 16; col++)
                {
                    image[r, col] = 255;
                }
            }
            double[,] contours = Segmentation.probabilityContourDetection(image, Segmentation.genDiscs(6)[0], 0);
            double[] expected = new double[16];
            expected[7] = expected[8] = expected[9] = 255;
            Assert.Equal(expected, Row(contours, 8));
        }

        [Fact]
        public void GroupContours()
        {
            double[,] image = Segmentation.genGrayScalePicture(6, 3);
            double[,] grouped = Segmentation.groupContourDetection(image, 3, new Random(0));
            Assert.Equal(image.Cast<double>().Distinct().OrderBy(v => v), grouped.Cast<double>().Distinct().OrderBy(v => v));
            double[,] two = Segmentation.groupContourDetection(image, 2, new Random(0));
            Assert.Equal(2, two.Cast<double>().Distinct().Count());
        }

        [Fact]
        public void RegionOfInterestPooling()
        {
            double[,,] featureMap = new double[200, 100, 1];
            for (int r = 0; r < 200; r++)
            {
                for (int c = 0; c < 100; c++)
                {
                    featureMap[r, c, 0] = 1;
                }
            }
            featureMap[199, 97, 0] = 50;
            List<double[,]> pooled = Segmentation.poolRois(featureMap,
                new[] { new[] { 0.5, 0.2, 0.7, 0.4 }, new[] { 0.0, 0.0, 1.0, 1.0 } }, 3, 7);
            Assert.All(pooled[0].Cast<double>(), v => Assert.Equal(1, v));
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 7; j++)
                {
                    Assert.Equal(i == 2 && j == 6 ? 50 : 1, pooled[1][i, j]);
                }
            }
        }

        // Edge cases

        [Fact]
        public void NormalizationOfAConstantArray()
        {
            // no range to scale: every value goes to the lower bound
            Assert.Equal(new double[] { 0, 0, 0 }, ImageProcessing.arrayNormalization(new double[] { 7, 7, 7 }, 0, 1));
            Assert.Equal(new double[] { 2 }, ImageProcessing.arrayNormalization(new double[] { 5 }, 2, 3));
        }

        [Fact]
        public void EdgesOfAFlatImage()
        {
            // a black image has no edges
            double[,] image = new double[4, 4];
            foreach (Func<double[,], double[,]> detector in new Func<double[,], double[,]>[]
            {
                ImageProcessing.gradientEdgeDetector, ImageProcessing.gaussianDerivativeEdgeDetector,
                ImageProcessing.laplacianEdgeDetector
            })
            {
                Assert.All(detector(image).Cast<double>(), v => Assert.Equal(0, v));
            }
            // two flat regions of different gray levels, 50 and 100: a filter
            // whose entries sum to 0 responds with 0 inside both, so they
            // look the same after the normalization, while a filter which
            // does not sum to 0 responds in proportion to the intensity
            double[,] gray = new double[12, 12];
            for (int r = 0; r < 12; r++)
            {
                for (int c = 0; c < 12; c++)
                {
                    gray[r, c] = c < 6 ? 50 : 100;
                }
            }
            foreach (Func<double[,], double[,]> detector in new Func<double[,], double[,]>[]
            {
                ImageProcessing.gradientEdgeDetector, ImageProcessing.gaussianDerivativeEdgeDetector,
                ImageProcessing.laplacianEdgeDetector
            })
            {
                double[,] edges = detector(gray);
                Assert.Equal(edges[5, 2], edges[5, 9], 9);
                Assert.Equal(edges[5, 2], edges[6, 3], 9);
                // at column 5, the last before the step (eq. 21.8, the kernel
                // not flipped)
                Assert.NotEqual(edges[5, 2], edges[5, 5], 9);
            }
            // the 1 x 1 identity kernel leaves the image as it is
            double[,] picture = { { 1, 2 }, { 3, 4 } };
            Assert.Equal(picture.Cast<double>(), ImageProcessing.convolve2D(picture, new double[,] { { 1 } }).Cast<double>());
        }

        [Fact]
        public void EdgesOfASinglePixel()
        {
            double[,] pixel = { { 7 } };
            foreach (Func<double[,], double[,]> detector in new Func<double[,], double[,]>[]
            {
                ImageProcessing.gradientEdgeDetector, ImageProcessing.gaussianDerivativeEdgeDetector,
                ImageProcessing.laplacianEdgeDetector
            })
            {
                Assert.Equal(0, Assert.Single(detector(pixel).Cast<double>()));
            }
        }

        [Fact]
        public void NoFlowBetweenFramesWithoutMotion()
        {
            // small frames repeat under the cyclic shifts, and flat ones match
            // under any shift: the smallest shift, no motion, is the flow
            double[,] small = { { 1, 2 }, { 3, 4 } };
            Assert.Equal((0, 0), ImageProcessing.sumSquaredDifference(small, small, out double ssd));
            Assert.Equal(0, ssd);
            double[,] flat = new double[8, 8];
            Assert.Equal((0, 0), ImageProcessing.sumSquaredDifference(flat, flat, out ssd));
            Assert.Equal(0, ssd);
            // a shift of a pattern of period 2 is found at its smallest
            double[,] moved = { { 2, 1 }, { 4, 3 } };
            (int dx, int dy) flow = ImageProcessing.sumSquaredDifference(small, moved, out ssd);
            Assert.Equal(0, ssd);
            Assert.Equal(0, flow.dx);
            Assert.Equal(1, Math.Abs(flow.dy));
        }

        [Fact]
        public void OpticalFlowWithNoShiftAllowed()
        {
            // with a largest shift of 0 only the frames as they are compared,
            // as the test of sum_squared_difference with max_shift=0 in
            // aima-julia: a moved frame has no flow and the difference it
            // leaves
            Random random = new Random(4);
            double[,] pic = new double[6, 6];
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    pic[i, j] = random.Next(256);
                }
            }
            Assert.Equal((0, 0), ImageProcessing.sumSquaredDifference(pic, pic, out double ssd, 0));
            Assert.Equal(0, ssd);
            double[,] moved = new double[6, 6];
            double expected = 0;
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    moved[i, j] = pic[(i + 5) % 6, j];
                    expected += (pic[i, j] - moved[i, j]) * (pic[i, j] - moved[i, j]);
                }
            }
            Assert.Equal((0, 0), ImageProcessing.sumSquaredDifference(pic, moved, out ssd, 0));
            Assert.Equal(expected, ssd);
            Assert.True(ssd > 0);
            // with a shift of 1 allowed the motion of one row is found
            Assert.Equal((-1, 0), ImageProcessing.sumSquaredDifference(pic, moved, out ssd, 1));
            Assert.Equal(0, ssd);
            Assert.Throws<ArgumentException>(() => ImageProcessing.sumSquaredDifference(pic, pic, out ssd, -1));
        }

        [Fact]
        public void SegmentationOfASinglePixelAndOfAConstantImage()
        {
            double[,] pixel = { { 42 } };
            Assert.Equal(42, Segmentation.groupContourDetection(pixel, 1, new Random(0))[0, 0]);
            // a constant image has a single group, whatever k, and no contour
            double[,] constant = new double[16, 16];
            for (int r = 0; r < 16; r++)
            {
                for (int c = 0; c < 16; c++)
                {
                    constant[r, c] = 100;
                }
            }
            Assert.All(Segmentation.groupContourDetection(constant, 3, new Random(0)).Cast<double>(), v => Assert.Equal(100, v));
            Assert.All(Segmentation.probabilityContourDetection(constant, Segmentation.genDiscs(6)[0], 0).Cast<double>(),
                v => Assert.Equal(0, v));
        }

        [Fact]
        public void RegionOfInterestPoolingOfOneCellAndOfNoRegions()
        {
            double[,,] featureMap = new double[4, 4, 1];
            featureMap[1, 2, 0] = 9;
            Assert.Empty(Segmentation.poolRois(featureMap, new double[0][], 2, 2));
            // the region of the single cell (1, 2), pooled to one value
            double[,] one = Segmentation.poolRoi(featureMap, new[] { 0.25, 0.5, 0.5, 0.75 }, 1, 1);
            Assert.Equal(9, one[0, 0]);
        }

        [Fact]
        public void HistogramOfOrientedGradientsOfAFlatImageAndOfASinglePixel()
        {
            // no gradient: every bin is 0, and the normalization does not
            // divide by 0
            double[,] flat = new double[16, 16];
            double[] features = ImageProcessing.hog(flat, 8, 9, 2);
            Assert.Equal(2 * 2 * 9, features.Length);
            Assert.All(features, f => Assert.Equal(0, f));
            // a single pixel is a single cell without a block: its histogram
            features = ImageProcessing.hog(new double[,] { { 5 } }, 1, 9, 2);
            Assert.Equal(9, features.Length);
            Assert.All(features, f => Assert.Equal(0, f));
        }
    }
}
