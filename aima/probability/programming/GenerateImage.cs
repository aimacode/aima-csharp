using System;
using System.Collections.Generic;

namespace aima.core.probability.programming
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 15.11.<br>
     * <br>
     *
     * <pre>
     * function GENERATE-IMAGE() returns an image with some letters
     *   letters &lt;- GENERATE-LETTERS(10)
     *   return RENDER-NOISY-IMAGE(letters, 32, 128)
     *
     * function GENERATE-LETTERS(&lambda;) returns a vector of letters
     *   n ~ Poisson(&lambda;)
     *   letters &lt;- [ ]
     *   for i = 1 to n do
     *       letters[i] ~ UniformChoice({a, b, c, ...})
     *   return letters
     *
     * function RENDER-NOISY-IMAGE(letters, width, height) returns a noisy image of the letters
     *   clean_image &lt;- RENDER(letters, width, height, text_top = 10, text_left = 10)
     *   noisy_image &lt;- [ ]
     *   noise_variance ~ UniformReal(0.1, 1)
     *   for row = 1 to width do
     *       for col = 1 to height do
     *           noisy_image[row, col] ~ N(clean_image[row, col], noise_variance)
     *   return noisy_image
     * </pre>
     *
     * Figure 15.11 Generative program for an open-universe probability model
     * for optical character recognition. The generative program produces
     * degraded images containing sequences of letters by generating each
     * sequence, rendering it into a 2D image, and incorporating additive noise
     * at each pixel.<br>
     * <br>
     * <b>Note:</b> RENDER draws the letters with a 3 * 5 pixel font, one
     * letter every 4 columns; the image has width rows and height columns, as
     * the names of the book have it.
     *
     * @author Donato Meoli
     */
    public class GenerateImage
    {
        public const string ALPHABET = "abcdefghijklmnopqrstuvwxyz";

        /**
         * A 3 * 5 pixel font for the lowercase letters, one string of 15 bits
         * per letter, row by row.
         */
        public static readonly Dictionary<char, string> FONT = createFont();

        // function GENERATE-IMAGE() returns an image with some letters
        /**
         * @return the letters and the noisy 32 * 128 image of them; the
         *         letters are returned too, so that inference can be checked
         *         against them.
         */
        public static Tuple<List<char>, double[,]> generateImage(Random rng)
        {
            // letters <- GENERATE-LETTERS(10)
            List<char> letters = generateLetters(10, rng);
            // return RENDER-NOISY-IMAGE(letters, 32, 128)
            return Tuple.Create(letters, renderNoisyImage(letters, 32, 128, rng));
        }

        // function GENERATE-LETTERS(lambda) returns a vector of letters
        public static List<char> generateLetters(double lambda, Random rng)
        {
            // n ~ Poisson(lambda)
            int n = Distributions.poisson(lambda, rng);
            // letters <- [ ]
            List<char> letters = new List<char>();
            // for i = 1 to n do
            for (int i = 0; i < n; i++)
            {
                // letters[i] ~ UniformChoice({a, b, c, ...})
                letters.Add(ALPHABET[rng.Next(ALPHABET.Length)]);
            }
            return letters;
        }

        // function RENDER-NOISY-IMAGE(letters, width, height) returns a noisy
        // image of the letters
        public static double[,] renderNoisyImage(List<char> letters, int width, int height, Random rng)
        {
            // clean_image <- RENDER(letters, width, height, text_top = 10,
            // text_left = 10)
            double[,] cleanImage = render(letters, width, height, 10, 10);
            // noisy_image <- [ ]
            double[,] noisyImage = new double[width, height];
            // noise_variance ~ UniformReal(0.1, 1)
            double noiseVariance = Distributions.uniformReal(0.1, 1, rng);
            // for row = 1 to width do
            for (int row = 0; row < width; row++)
            {
                // for col = 1 to height do
                for (int col = 0; col < height; col++)
                {
                    // noisy_image[row, col] ~ N(clean_image[row, col],
                    // noise_variance)
                    noisyImage[row, col] = Distributions.normal(cleanImage[row, col], Math.Sqrt(noiseVariance), rng);
                }
            }
            return noisyImage;
        }

        /**
         * RENDER: a clean image with width rows and height columns, 1.0 where
         * a letter of the font is drawn and 0.0 elsewhere; letters that do not
         * fit are cut.
         */
        public static double[,] render(List<char> letters, int width, int height, int textTop, int textLeft)
        {
            double[,] image = new double[width, height];
            for (int k = 0; k < letters.Count; k++)
            {
                string glyph = FONT.GetValueOrDefault(letters[k]);
                int left = textLeft + 4 * k;
                for (int r = 0; r < 5; r++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        int row = textTop + r, col = left + c;
                        if (row < width && col < height && glyph[3 * r + c] == '1')
                        {
                            image[row, col] = 1.0;
                        }
                    }
                }
            }
            return image;
        }

        private static Dictionary<char, string> createFont()
        {
            string[] glyphs =
            {
                "010101111101101", "110101110101110", "011100100100011", "110101101101110", "111100110100111",
                "111100110100100", "011100101101011", "101101111101101", "111010010010111", "001001001101010",
                "101101110101101", "100100100100111", "101111111101101", "110101101101101", "010101101101010",
                "110101110100100", "010101101011001", "110101110101101", "011100010001110", "111010010010010",
                "101101101101111", "101101101101010", "101101111111101", "101101010101101", "101101010010010",
                "111001010100111"
            };
            Dictionary<char, string> font = new Dictionary<char, string>();
            for (int i = 0; i < ALPHABET.Length; i++)
            {
                font[ALPHABET[i]] = glyphs[i];
            }
            return font;
        }
    }
}
