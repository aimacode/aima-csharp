using System;
using System.Collections.Generic;
using System.Linq;

namespace aima.core.perception
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Section 25.2
     * (3rd Edition: Section 24.2).<br>
     * <br>
     * Early image-processing operators on gray-scale images (arrays of
     * intensities indexed [row, column]): edge detection by convolution with
     * the gradient filters, with the derivatives of a Gaussian, or with the
     * Laplacian, the result normalized to [0, 255]; the histogram of oriented
     * gradients of Dalal and Triggs (Section 25.4.1), the descriptor of the
     * book; and the sum of squared differences for optical flow (Section
     * 25.2.3).
     *
     * @author Donato Meoli
     */
    public static class ImageProcessing
    {
        /**
         * @return the values moved and scaled to the range [rangeMin,
         *         rangeMax], all rangeMin if the values are all equal.
         */
        public static double[] arrayNormalization(double[] array, double rangeMin, double rangeMax)
        {
            double min = array.Min();
            double max = array.Max() - min;
            if (max == 0)
            {
                return array.Select(v => rangeMin).ToArray();
            }
            return array.Select(v => (v - min) * (rangeMax - rangeMin) / max + rangeMin).ToArray();
        }

        public static double[,] arrayNormalization(double[,] image, double rangeMin, double rangeMax)
        {
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            double[] flat = image.Cast<double>().ToArray();
            double[] normalized = arrayNormalization(flat, rangeMin, rangeMax);
            double[,] result = new double[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    result[i, j] = normalized[i * cols + j];
                }
            }
            return result;
        }

        /**
         * The convolution of equation (21.8) along both dimensions, i.e.,
         * z_{i,j} = sum_{p,q} k_{p,q} x_{p+i-(P+1)/2, q+j-(Q+1)/2} for a
         * kernel of P rows and Q columns, with the conventions of
         * ConvLayer1D.convolve: the kernel is not flipped, the image is padded
         * with zeros, and the extra element of an even side of the kernel lies
         * below and to the right.
         *
         * @return the two-dimensional convolution of the image with the
         *         kernel, of the size of the image.
         */
        public static double[,] convolve2D(double[,] image, double[,] kernel)
        {
            int M = image.GetLength(0);
            int N = image.GetLength(1);
            int P = kernel.GetLength(0);
            int Q = kernel.GetLength(1);
            int top = (P - 1) / 2;
            int left = (Q - 1) / 2;
            double[,] result = new double[M, N];
            for (int i = 0; i < M; i++)
            {
                for (int j = 0; j < N; j++)
                {
                    double sum = 0;
                    for (int p = 0; p < P; p++)
                    {
                        for (int q = 0; q < Q; q++)
                        {
                            int r = i + p - top;
                            int c = j + q - left;
                            if (r >= 0 && r < M && c >= 0 && c < N)
                            {
                                sum += kernel[p, q] * image[r, c];
                            }
                        }
                    }
                    result[i, j] = sum;
                }
            }
            return result;
        }

        // the full two-dimensional convolution, of size (M + P - 1) x (N + Q - 1)
        private static double[,] convolveFull(double[,] image, double[,] kernel)
        {
            int M = image.GetLength(0);
            int N = image.GetLength(1);
            int P = kernel.GetLength(0);
            int Q = kernel.GetLength(1);
            double[,] result = new double[M + P - 1, N + Q - 1];
            for (int i = 0; i < M; i++)
            {
                for (int j = 0; j < N; j++)
                {
                    for (int p = 0; p < P; p++)
                    {
                        for (int q = 0; q < Q; q++)
                        {
                            result[i + p, j + q] += image[i, j] * kernel[p, q];
                        }
                    }
                }
            }
            return result;
        }

        /**
         * @return the edges as the sum of the convolutions with the gradient
         *         filters [1, -1] and its transpose, normalized to [0, 255].
         */
        public static double[,] gradientEdgeDetector(double[,] image)
        {
            double[,] yEdges = convolve2D(image, new double[,] { { 1, -1 } });
            double[,] xEdges = convolve2D(image, new double[,] { { 1 }, { -1 } });
            return arrayNormalization(add(xEdges, yEdges), 0, 255);
        }

        /**
         * @return the edges by convolution with the derivatives of a 3 x 3
         *         Gaussian kernel of deviation 0.5, normalized to [0, 255]. The
         *         derivatives are the full convolutions of the Gaussian with
         *         [1, -1] and its transpose, whose entries sum to 0, so that a
         *         region of constant intensity gives no response.
         */
        public static double[,] gaussianDerivativeEdgeDetector(double[,] image)
        {
            double[,] gaussian = gaussianKernel2D(3, 0.5);
            double[,] xFilter = convolveFull(gaussian, new double[,] { { 1, -1 } });
            double[,] yFilter = convolveFull(gaussian, new double[,] { { 1 }, { -1 } });
            double[,] yEdges = convolve2D(image, xFilter);
            double[,] xEdges = convolve2D(image, yFilter);
            return arrayNormalization(add(xEdges, yEdges), 0, 255);
        }

        /**
         * @return the edges by convolution with the Laplacian filter,
         *         normalized to [0, 255].
         */
        public static double[,] laplacianEdgeDetector(double[,] image)
        {
            double[,] laplacian = { { 0, -1, 0 }, { -1, 4, -1 }, { 0, -1, 0 } };
            return arrayNormalization(convolve2D(image, laplacian), 0, 255);
        }

        /**
         * @return the size x size Gaussian kernel of the deviation, normalized
         *         to sum to 1.
         */
        public static double[,] gaussianKernel2D(int size = 3, double sigma = 0.5)
        {
            double[,] g = new double[size, size];
            int start = -size / 2 + 1;
            if (size % 2 == 1)
            {
                start = -(size / 2);
            }
            double total = 0;
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    double x = start + i;
                    double y = start + j;
                    g[i, j] = Math.Exp(-(x * x + y * y) / (2 * sigma * sigma));
                    total += g[i, j];
                }
            }
            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    g[i, j] /= total;
                }
            }
            return g;
        }

        /**
         * The histogram of oriented gradients: the magnitude and the unsigned
         * orientation (0 to 180 degrees) of the gradient of each pixel; for
         * each cell of cellSize x cellSize pixels, a histogram of the
         * orientations over the bins weighted by the magnitudes; the
         * histograms of each block of blockSize x blockSize cells normalized
         * in L<sup>2</sup> and concatenated.
         *
         * @return the feature vector.
         */
        public static double[] hog(double[,] image, int cellSize = 8, int bins = 9, int blockSize = 2)
        {
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            double[,] gy = gradient(image, true);
            double[,] gx = gradient(image, false);
            int cellsY = rows / cellSize;
            int cellsX = cols / cellSize;
            double binWidth = 180.0 / bins;
            double[,,] histograms = new double[cellsY, cellsX, bins];
            for (int cy = 0; cy < cellsY; cy++)
            {
                for (int cx = 0; cx < cellsX; cx++)
                {
                    for (int r = cy * cellSize; r < (cy + 1) * cellSize; r++)
                    {
                        for (int c = cx * cellSize; c < (cx + 1) * cellSize; c++)
                        {
                            double magnitude = Math.Sqrt(gx[r, c] * gx[r, c] + gy[r, c] * gy[r, c]);
                            double orientation = Math.Atan2(gy[r, c], gx[r, c]) * 180 / Math.PI;
                            orientation = ((orientation % 180) + 180) % 180;
                            int bin = ((int)Math.Floor(orientation / binWidth)) % bins;
                            histograms[cy, cx, bin] += magnitude;
                        }
                    }
                }
            }
            double eps = 1e-5;
            List<double> features = new List<double>();
            for (int by = 0; by + blockSize <= cellsY; by++)
            {
                for (int bx = 0; bx + blockSize <= cellsX; bx++)
                {
                    List<double> block = new List<double>();
                    for (int y = by; y < by + blockSize; y++)
                    {
                        for (int x = bx; x < bx + blockSize; x++)
                        {
                            for (int k = 0; k < bins; k++)
                            {
                                block.Add(histograms[y, x, k]);
                            }
                        }
                    }
                    double norm = Math.Sqrt(block.Sum(v => v * v) + eps * eps);
                    features.AddRange(block.Select(v => v / norm));
                }
            }
            if (features.Count == 0)
            {
                return histograms.Cast<double>().ToArray();
            }
            return features.ToArray();
        }

        /**
         * The sum of squared differences for optical flow: the shift (dx, dy)
         * of the second frame, cyclic and between -maxShift and maxShift in
         * each direction, that best matches the first one, the smallest such
         * shift when several match equally well.
         *
         * @param ssd
         *            on return, the sum of squared differences of the best
         *            shift.
         * @param maxShift
         *            the largest shift tried in each direction, 30 by
         *            default; with 0 only the frames as they are compared.
         * @return the best shift, by rows and columns.
         */
        public static (int dx, int dy) sumSquaredDifference(double[,] pic1, double[,] pic2, out double ssd,
            int maxShift = 30)
        {
            if (maxShift < 0)
            {
                throw new ArgumentException("The largest shift cannot be negative.");
            }
            int rows = pic1.GetLength(0);
            int cols = pic1.GetLength(1);
            if (rows != pic2.GetLength(0) || cols != pic2.GetLength(1))
            {
                throw new ArgumentException("The frames must have the same size.");
            }
            ssd = double.PositiveInfinity;
            (int, int) best = (0, 0);
            for (int dx = -maxShift; dx <= maxShift; dx++)
            {
                for (int dy = -maxShift; dy <= maxShift; dy++)
                {
                    double diff = 0;
                    for (int i = 0; i < rows; i++)
                    {
                        for (int j = 0; j < cols; j++)
                        {
                            // np.roll: the value at i comes from i - dx
                            double shifted = pic2[mod(i - dx, rows), mod(j - dy, cols)];
                            diff += (pic1[i, j] - shifted) * (pic1[i, j] - shifted);
                        }
                    }
                    // among equal differences the smallest shift, so that
                    // frames without motion (e.g. flat ones) have no flow
                    if (diff < ssd || (diff == ssd && dx * dx + dy * dy < best.Item1 * best.Item1 + best.Item2 * best.Item2))
                    {
                        ssd = diff;
                        best = (dx, dy);
                    }
                }
            }
            return best;
        }

        // the gradient along the rows (vertical) or the columns, with central
        // differences inside and one-sided ones at the borders, as numpy
        private static double[,] gradient(double[,] image, bool alongRows)
        {
            int rows = image.GetLength(0);
            int cols = image.GetLength(1);
            int n = alongRows ? rows : cols;
            double[,] g = new double[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    int k = alongRows ? i : j;
                    Func<int, double> at = m => alongRows ? image[m, j] : image[i, m];
                    if (n == 1)
                    {
                        g[i, j] = 0;
                    }
                    else if (k == 0)
                    {
                        g[i, j] = at(1) - at(0);
                    }
                    else if (k == n - 1)
                    {
                        g[i, j] = at(n - 1) - at(n - 2);
                    }
                    else
                    {
                        g[i, j] = (at(k + 1) - at(k - 1)) / 2;
                    }
                }
            }
            return g;
        }

        private static double[,] add(double[,] a, double[,] b)
        {
            int rows = a.GetLength(0);
            int cols = a.GetLength(1);
            double[,] c = new double[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    c[i, j] = a[i, j] + b[i, j];
                }
            }
            return c;
        }

        private static int mod(int a, int n)
        {
            return ((a % n) + n) % n;
        }
    }
}
