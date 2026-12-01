using System;
using System.Collections.Generic;

namespace aima.core.probability.programming
{
    /**
     * Artificial Intelligence A Modern Approach (4th Edition): Figure 15.6.<br>
     * <br>
     *
     * <pre>
     * #SeismicEvents ~ Poisson(T * &lambda;<sub>e</sub>)
     * Time(e) ~ UniformReal(0, T)
     * EarthQuake(e) ~ Boolean(0.999)
     * Location(e) ~ if Earthquake(e) then SpatialPrior() else UniformEarth()
     * Depth(e) ~ if Earthquake(e) then UniformReal(0, 700) else Exactly(0)
     * Magnitude(e) ~ Exponential(log(10))
     * Detected(e, p, s) ~ Logistic(weights(s, p), Magnitude(e), Depth(e), Dist(e, s))
     * #Detections(site = s) ~ Poisson(T * &lambda;<sub>f</sub>(s))
     * #Detections(event = e, phase = p, station = s) = if Detected(e, p, s) then 1 else 0
     * OnsetTime(a, s) if (event(a) = null) then ~ UniformReal(0, T)
     *     else = Time(event(a)) + GeoTT(Dist(event(a), s), Depth(event(a)), phase(a))
     *            + Laplace(&mu;<sub>t</sub>(s), &sigma;<sub>t</sub>(s))
     * Amplitude(a, s) if (event(a) = null) then ~ NoiseAmpModel(s)
     *     else = AmpModel(Magnitude(event(a)), Dist(event(a), s), Depth(event(a)), phase(a))
     * Azimuth(a, s) if (event(a) = null) then ~ UniformReal(0, 360)
     *     else = GeoAzimuth(Location(event(a)), Depth(event(a)), phase(a), Site(s))
     *            + Laplace(0, &sigma;<sub>a</sub>(s))
     * Slowness(a, s) if (event(a) = null) then ~ UniformReal(0, 20)
     *     else = GeoSlowness(Location(event(a)), Depth(event(a)), phase(a), Site(s))
     *            + Laplace(0, &sigma;<sub>s</sub>(s))
     * ObservedPhase(a, s) ~ CategoricalPhaseModel(phase(a))
     * </pre>
     *
     * Figure 15.6 A simplified version of the NET-VISA model (see text).<br>
     * <br>
     * <b>Note:</b> generate() samples one possible world of the model, with
     * further simplifications: one phase, a constant wave speed in place of
     * the travel-time model GeoTT, a fixed logistic detection model, and no
     * azimuth or slowness.
     *
     * @author Donato Meoli
     */
    public class SeismicWorld
    {
        public const double EARTH_RADIUS = 6371.0; // km
        // km/s, a single constant speed stands in for the travel-time model
        public const double P_WAVE_SPEED = 8.0;

        public class SeismicEvent
        {
            public readonly double time;
            public readonly bool earthquake;
            // (latitude, longitude), in degrees
            public readonly double[] location;
            public readonly double depth;
            public readonly double magnitude;

            public SeismicEvent(double time, bool earthquake, double[] location, double depth, double magnitude)
            {
                this.time = time;
                this.earthquake = earthquake;
                this.location = location;
                this.depth = depth;
                this.magnitude = magnitude;
            }

            public override string ToString()
            {
                return (earthquake ? "earthquake" : "explosion") + " at t=" + time + " (" + location[0] + ", " + location[1]
                    + "), depth " + depth + ", magnitude " + magnitude;
            }
        }

        public class Detection
        {
            public readonly int station;
            // null for a noise detection
            public readonly SeismicEvent evnt;
            public readonly double onsetTime;
            public readonly double amplitude;

            public Detection(int station, SeismicEvent evnt, double onsetTime, double amplitude)
            {
                this.station = station;
                this.evnt = evnt;
                this.onsetTime = onsetTime;
                this.amplitude = amplitude;
            }

            public override string ToString()
            {
                return "station " + station + " at t=" + onsetTime + ", amplitude " + amplitude + (null == evnt ? " (noise)" : "");
            }
        }

        public readonly List<SeismicEvent> events = new List<SeismicEvent>();
        public readonly List<Detection> detections = new List<Detection>();

        /**
         * @return the great-circle distance in km between two (latitude,
         *         longitude) points, in degrees.
         */
        public static double greatCircleDistance(double[] loc1, double[] loc2)
        {
            double lat1 = loc1[0] * Math.PI / 180, lon1 = loc1[1] * Math.PI / 180;
            double lat2 = loc2[0] * Math.PI / 180, lon2 = loc2[1] * Math.PI / 180;
            double c = Math.Sin(lat1) * Math.Sin(lat2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Cos(lon1 - lon2);
            return EARTH_RADIUS * Math.Acos(Math.Max(-1.0, Math.Min(1.0, c)));
        }

        /**
         * UniformEarth(): a point uniformly distributed on the surface of the
         * earth.
         */
        public static double[] uniformEarth(Random rng)
        {
            double latitude = Math.Asin(Distributions.uniformReal(-1, 1, rng)) * 180 / Math.PI;
            return new double[] { latitude, Distributions.uniformReal(-180, 180, rng) };
        }

        /**
         * Sample a world of NET-VISA over T seconds: #SeismicEvents ~
         * Poisson(T * eventRate) events, each an earthquake with probability
         * 0.999, located by spatialPrior if so (uniformEarth if null) and
         * anywhere otherwise, with an Exponential(log 10) magnitude; each
         * station detects an event with a logistic probability in magnitude,
         * depth and distance, and also records #Detections ~ Poisson(T *
         * noiseRate) noise detections. A detection of an event has as onset
         * time the time of the event plus the travel time plus Laplace noise.
         *
         * @param stations
         *            the (latitude, longitude) of each station.
         */
        public static SeismicWorld generate(IList<double[]> stations, double T, double eventRate, double noiseRate,
            Func<Random, double[]> spatialPrior, Random rng)
        {
            if (null == spatialPrior)
            {
                spatialPrior = uniformEarth;
            }
            SeismicWorld world = new SeismicWorld();
            int nEvents = Distributions.poisson(T * eventRate, rng);
            for (int i = 0; i < nEvents; i++)
            {
                double time = Distributions.uniformReal(0, T, rng);
                bool earthquake = Distributions.boolean(0.999, rng);
                double[] location = earthquake ? spatialPrior(rng) : uniformEarth(rng);
                double depth = earthquake ? Distributions.uniformReal(0, 700, rng) : 0.0;
                double magnitude = Distributions.exponential(Math.Log(10), rng);
                world.events.Add(new SeismicEvent(time, earthquake, location, depth, magnitude));
            }
            for (int s = 0; s < stations.Count; s++)
            {
                foreach (SeismicEvent e in world.events)
                {
                    double dist = greatCircleDistance(e.location, stations[s]);
                    double pDetect = 1 / (1 + Math.Exp(-(2.0 * e.magnitude - 0.001 * e.depth - 0.0005 * dist)));
                    if (Distributions.boolean(pDetect, rng))
                    {
                        double onsetTime = e.time + dist / P_WAVE_SPEED + Distributions.laplace(0, 1, rng);
                        double amplitude = Math.Exp(e.magnitude - dist / 5000 + Distributions.normal(0, 0.5, rng));
                        world.detections.Add(new Detection(s, e, onsetTime, amplitude));
                    }
                }
                int nNoise = Distributions.poisson(T * noiseRate, rng);
                for (int i = 0; i < nNoise; i++)
                {
                    world.detections.Add(new Detection(s, null, Distributions.uniformReal(0, T, rng),
                        Math.Exp(Distributions.normal(-1, 0.5, rng))));
                }
            }
            return world;
        }

        /**
         * generate() with an event every 1800 seconds and a noise detection
         * every 600 seconds on average, and events uniform on the earth.
         */
        public static SeismicWorld generate(IList<double[]> stations, double T, Random rng)
        {
            return generate(stations, T, 1.0 / 1800, 1.0 / 600, null, rng);
        }
    }
}
