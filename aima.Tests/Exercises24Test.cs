using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace aima.test
{
    /**
     * Tests of the exercises of chapter 24 (Perception).
     *
     * @author Donato Meoli
     */
    public class Exercises24Test
    {
        // 24-Perception/ex_5
        [Fact]
        public void Ch24Ex5DepthFromTheDisparityOfAStereoPair()
        {
            // in meters: the pixel, the focal length and the baseline
            double pixel = 0.1 / 512, f = 0.16, b = 1.0;
            Func<double, double> disparityPixels = Z => f * b / Z / pixel;
            Func<double, double> depth = d => f * b / (d * pixel);
            Assert.Equal(51.2, Math.Round(disparityPixels(16), 1)); // as in the community answer
            Assert.Equal(0.31, Math.Round(16 * 16 * pixel / (f * b), 2)); // as in the community answer
            Assert.Equal(16.32, Math.Round(depth(51.2 - 1), 2)); // as in the community answer
            Assert.Equal(819.2, Math.Round(depth(1), 1)); // as in the community answer
        }

        // 24-Perception/ex_8
        [Fact]
        public void Ch24Ex8TheBottleSeenByTwoCameras()
        {
            // the positions measured on the top view of the figure (bottle-stereo.svg)
            var cameras = new Dictionary<char, (double x, double y)> { ['X'] = (50.8, 895.6), ['Y'] = (50.8, 520.8) };
            var points = new Dictionary<char, (double x, double y)>
            {
                ['A'] = (1024.8, 862.2), ['B'] = (945.5, 704.5), ['C'] = (1026.9, 539.6), ['D'] = (2356.9, 1020.8),
                ['E'] = (2356.9, 367.3)
            };
            (double x, double y) center = (1149.5, 699.8);
            const double radius = 204;
            // the image coordinate with f = 1, positive toward the top of the figure
            Func<char, char, double> u = (camera, point) =>
                (points[point].y - cameras[camera].y) / (points[point].x - cameras[camera].x);
            Func<char, (double, double)> bottleInterval = camera =>
            {
                var (cx, cy) = cameras[camera];
                double d = Math.Sqrt((center.x - cx) * (center.x - cx) + (center.y - cy) * (center.y - cy));
                double a = Math.Atan2(center.y - cy, center.x - cx), h = Math.Asin(radius / d);
                return (Math.Tan(a - h), Math.Tan(a + h));
            };
            Func<char, char, bool> hidden = (camera, name) =>
            {
                var (lo, hi) = bottleInterval(camera);
                return "DE".Contains(name) && lo < u(camera, name) && u(camera, name) < hi;
            };
            Assert.Equal(new[] { 'E' }, points.Keys.Where(n => hidden('X', n))); // as in the community answer
            Assert.Equal(new[] { 'D' }, points.Keys.Where(n => hidden('Y', n))); // as in the community answer
            Assert.Equal(new[] { 0.05, -0.03, -0.21, -0.36 }, "DABC".Select(n => Math.Round(u('X', n), 2))); // as in the community answer
            Assert.Equal(new[] { 0.35, 0.21, 0.02, -0.07 }, "ABCE".Select(n => Math.Round(u('Y', n), 2))); // as in the community answer
            Dictionary<char, double> disparity = "ABC".ToDictionary(n => n, n => u('Y', n) - u('X', n));
            // as in the community answer
            Assert.Equal((0.385, 0.384), (Math.Round(disparity['A'], 3), Math.Round(disparity['C'], 3)));
            Assert.Equal(0.42, Math.Round(disparity['B'], 2)); // as in the community answer
            Assert.Equal('B', disparity.OrderByDescending(e => e.Value).First().Key); // as in the community answer
            Assert.Equal(0.09, Math.Round(disparity['B'] / disparity['A'] - 1, 2)); // as in the community answer: 9% farther
            double baseline = cameras['X'].y - cameras['Y'].y;
            Assert.Equal(0.34, Math.Round(baseline / (center.x - cameras['X'].x), 2)); // as in the community answer
        }
    }
}
