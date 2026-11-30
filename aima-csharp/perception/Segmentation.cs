using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.perception
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 25.2.4
     * (3rd Edition: Section 24.2.4).<br>
     * <br>
     * Segmentation of images into regions: contours by the difference of the
     * intensities in the two halves of discs at each pixel, regions by
     * clustering the intensities with k-means, and a graph of the pixels
     * (each linked to the next one down and to the right, with weight 255
     * minus the difference of the intensities) with the minimum cut of
     * aima-python between two pixels.
     *
     * @author Donato Meoli
     */
    public static class Segmentation
    {
        /**
         * @return a size x size picture with the levels of gray, rising
         *         towards the lower right corner.
         */
        public static double[,] genGrayScalePicture(int size, int level = 3)
        {
            if (level <= 0)
            {
                throw new ArgumentException("There must be at least one level.");
            }
            double[,] image = new double[size, size];
            if (level == 1)
            {
                return image;
            }
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    image[x, y] = (250 / (level - 1)) * (Math.Max(x, y) * level / size);
                }
            }
            return image;
        }

        /**
         * @return pairs of half discs of each scale (the scale size growing by
         *         initScale each time): lower and upper, left and right, and
         *         the two pairs of diagonal halves, with 255 inside.
         */
        public static List<List<double[,]>> genDiscs(int initScale, int scales = 1)
        {
            List<List<double[,]>> discs = new List<List<double[,]>>();
            for (int m = 0; m < scales; m++)
            {
                int scale = initScale * (m + 1);
                double[,] white = new double[scale, scale];
                double center = (scale - 1) / 2.0;
                for (int i = 0; i < scale; i++)
                {
                    for (int j = 0; j < scale; j++)
                    {
                        if ((i - center) * (i - center) + (j - center) * (j - center) <= center * center)
                        {
                            white[i, j] = 255;
                        }
                    }
                }
                double[,] lower = map(white, scale, (i, j, v) => i < (scale - 1) / 2 ? 0 : v);
                double[,] upper = map(lower, scale, (i, j, v) => lower[scale - 1 - i, scale - 1 - j]);
                double[,] tril = map(white, scale, (i, j, v) => j <= i ? v : 0);
                double[,] triu = map(white, scale, (i, j, v) => j >= i ? v : 0);
                discs.Add(new List<double[,]>
                {
                    lower, upper, transpose(lower, scale), transpose(upper, scale),
                    tril, triu, map(tril, scale, (i, j, v) => tril[scale - 1 - i, j]),
                    map(triu, scale, (i, j, v) => triu[scale - 1 - i, j])
                });
            }
            return discs;
        }

        /**
         * @return the image of the contours: 255 at the center of each region
         *         where the difference of the intensities under some pair of
         *         half discs exceeds the threshold.
         */
        public static double[,] probabilityContourDetection(double[,] image, List<double[,]> discs, double threshold = 0)
        {
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            int step = discs[0].GetLength(0);
            double[,] result = new double[rows, cols];
            for (int x = 0; x + step <= rows; x++)
            {
                for (int y = 0; y + step <= cols; y++)
                {
                    double maxDiff = double.NegativeInfinity;
                    for (int d = 0; d + 1 < discs.Count; d += 2)
                    {
                        double diff = 0;
                        for (int i = 0; i < step; i++)
                        {
                            for (int j = 0; j < step; j++)
                            {
                                diff += image[x + i, y + j] * (discs[d][i, j] - discs[d + 1][i, j]);
                            }
                        }
                        maxDiff = Math.Max(maxDiff, diff);
                    }
                    if (maxDiff > threshold)
                    {
                        result[x + step / 2, y + step / 2] = 255;
                    }
                }
            }
            return result;
        }

        /**
         * Groups the intensities of the image into k clusters by k-means (the
         * centers starting at k distinct intensities chosen at random), as
         * the k-means of OpenCV in aima-python.
         *
         * @return the image with each pixel replaced by the center of its
         *         cluster, rounded.
         */
        public static double[,] groupContourDetection(double[,] image, int k, Random random, int maxIterations = 10)
        {
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            double[] values = image.Cast<double>().ToArray();
            List<double> distinct = values.Distinct().OrderBy(v => v).ToList();
            List<double> centers = distinct.OrderBy(v => random.Next()).Take(k).ToList();
            int[] labels = new int[values.Length];
            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                for (int p = 0; p < values.Length; p++)
                {
                    int best = 0;
                    for (int c = 1; c < centers.Count; c++)
                    {
                        if (Math.Abs(values[p] - centers[c]) < Math.Abs(values[p] - centers[best]))
                        {
                            best = c;
                        }
                    }
                    labels[p] = best;
                }
                bool moved = false;
                for (int c = 0; c < centers.Count; c++)
                {
                    List<double> members = values.Where((v, p) => labels[p] == c).ToList();
                    if (members.Count > 0 && members.Average() != centers[c])
                    {
                        centers[c] = members.Average();
                        moved = true;
                    }
                }
                if (!moved)
                {
                    break;
                }
            }
            double[,] result = new double[rows, cols];
            for (int p = 0; p < values.Length; p++)
            {
                result[p / cols, p % cols] = Math.Round(centers[labels[p]]);
            }
            return result;
        }

        /**
         * @return 255 minus the difference of the intensities of the pixels.
         */
        public static double generateEdgeWeight(double[,] image, (int x, int y) v1, (int x, int y) v2)
        {
            return 255 - Math.Abs(image[v1.x, v1.y] - image[v2.x, v2.y]);
        }

        /**
         * @return for each pixel, the next pixel down and the one to the
         *         right (null outside the image).
         */
        public static Dictionary<(int, int), (int, int)?[]> imageToGraph(double[,] image)
        {
            Dictionary<(int, int), (int, int)?[]> graph = new Dictionary<(int, int), (int, int)?[]>();
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            for (int x = 0; x < rows; x++)
            {
                for (int y = 0; y < cols; y++)
                {
                    graph[(x, y)] = new (int, int)?[]
                    {
                        x + 1 < rows ? (x + 1, y) : ((int, int)?)null,
                        y + 1 < cols ? (x, y + 1) : ((int, int)?)null
                    };
                }
            }
            return graph;
        }

        /**
         * @return the regions of interest pooled to pooledHeight x pooledWidth
         *         by their maxima, each roi given as the ratios [row min,
         *         column min, row max, column max] of the feature map
         *         (indexed [row, column, channel]).
         */
        public static List<double[,]> poolRois(double[,,] featureMap, double[][] rois, int pooledHeight, int pooledWidth)
        {
            return rois.Select(roi => poolRoi(featureMap, roi, pooledHeight, pooledWidth)).ToList();
        }

        public static double[,] poolRoi(double[,,] featureMap, double[] roi, int pooledHeight, int pooledWidth)
        {
            int height = featureMap.GetLength(0);
            int width = featureMap.GetLength(1);
            int channels = featureMap.GetLength(2);
            int hStart = (int)(height * roi[0]);
            int wStart = (int)(width * roi[1]);
            int hEnd = (int)(height * roi[2]);
            int wEnd = (int)(width * roi[3]);
            int regionHeight = hEnd - hStart;
            int regionWidth = wEnd - wStart;
            int hStep = regionHeight / pooledHeight;
            int wStep = regionWidth / pooledWidth;
            double[,] pooled = new double[pooledHeight, pooledWidth];
            for (int i = 0; i < pooledHeight; i++)
            {
                for (int j = 0; j < pooledWidth; j++)
                {
                    int r0 = i * hStep;
                    int c0 = j * wStep;
                    int r1 = i + 1 < pooledHeight ? (i + 1) * hStep : regionHeight;
                    int c1 = j + 1 < pooledWidth ? (j + 1) * wStep : regionWidth;
                    double max = double.NegativeInfinity;
                    for (int r = r0; r < r1; r++)
                    {
                        for (int c = c0; c < c1; c++)
                        {
                            for (int ch = 0; ch < channels; ch++)
                            {
                                max = Math.Max(max, featureMap[hStart + r, wStart + c, ch]);
                            }
                        }
                    }
                    pooled[i, j] = max;
                }
            }
            return pooled;
        }

        private static double[,] map(double[,] a, int n, Func<int, int, double, double> f)
        {
            double[,] r = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    r[i, j] = f(i, j, a[i, j]);
                }
            }
            return r;
        }

        private static double[,] transpose(double[,] a, int n)
        {
            return map(a, n, (i, j, v) => a[j, i]);
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 25.2.4
     * (3rd Edition: Section 24.2.4).<br>
     * <br>
     * The graph of the pixels of an image, with the flow of each edge
     * initially its weight, and the minimum cut of aima-python between two
     * pixels: while a breadth-first search from the source reaches the sink
     * over edges of positive flow, the smallest flow of the edges it
     * explored is subtracted from every edge that ends above and to the left
     * of the sink; the cut is the set of edges left with no flow.
     *
     * @author Donato Meoli
     */
    public class ImageGraph
    {
        private readonly double[,] image;
        private readonly Dictionary<(int, int), (int, int)?[]> graph;
        // the pixels in the order of the graph
        private readonly List<(int, int)> pixels;
        private readonly Dictionary<((int, int), (int, int)), double> flow = new Dictionary<((int, int), (int, int)), double>();

        public ImageGraph(double[,] image)
        {
            this.image = image;
            graph = Segmentation.imageToGraph(image);
            pixels = new List<(int, int)>();
            for (int x = 0; x < image.GetLength(0); x++)
            {
                for (int y = 0; y < image.GetLength(1); y++)
                {
                    pixels.Add((x, y));
                    foreach ((int, int)? t in graph.GetValueOrDefault((x, y)))
                    {
                        if (t.HasValue)
                        {
                            flow[((x, y), t.Value)] = Segmentation.generateEdgeWeight(image, (x, y), t.Value);
                        }
                    }
                }
            }
        }

        /**
         * Breadth-first search from s over the edges of positive flow.
         *
         * @param parent
         *            on return, the edges explored.
         * @return true if t is reached.
         */
        public bool bfs((int, int) s, (int, int) t, List<((int, int), (int, int))> parent)
        {
            Queue<(int, int)> queue = new Queue<(int, int)>();
            queue.Enqueue(s);
            List<(int, int)> visited = new List<(int, int)>();
            while (queue.Count > 0)
            {
                (int, int) u = queue.Dequeue();
                foreach ((int, int)? node in graph.GetValueOrDefault(u))
                {
                    if (node.HasValue && !visited.Contains(node.Value) && flow.GetValueOrDefault((u, node.Value)) > 0)
                    {
                        queue.Enqueue(node.Value);
                        visited.Add(node.Value);
                        parent.Add((u, node.Value));
                    }
                }
            }
            return visited.Contains(t);
        }

        /**
         * @return the edges of the cut between the source and the sink.
         */
        public List<((int, int), (int, int))> minCut((int x, int y) source, (int x, int y) sink)
        {
            List<((int, int), (int, int))> parent = new List<((int, int), (int, int))>();
            List<((int, int), (int, int))> edges = new List<((int, int), (int, int))>();
            foreach ((int, int) s in pixels)
            {
                foreach ((int, int)? t in graph.GetValueOrDefault(s))
                {
                    if (t.HasValue)
                    {
                        edges.Add((s, t.Value));
                    }
                }
            }
            while (bfs(source, sink, parent))
            {
                double pathFlow = parent.Min(e => flow.GetValueOrDefault(e));
                foreach (((int, int) s, (int, int) t) e in edges)
                {
                    if (e.t.Item1 <= sink.x && e.t.Item2 <= sink.y)
                    {
                        flow[e] = flow.GetValueOrDefault(e) - pathFlow;
                    }
                }
                parent = new List<((int, int), (int, int))>();
            }
            return edges.Where(e => flow.GetValueOrDefault(e) == 0
                && Segmentation.generateEdgeWeight(image, e.Item1, e.Item2) > 0).ToList();
        }

        public override string ToString()
        {
            return "ImageGraph(" + pixels.Count + " pixels)";
        }
    }
}
