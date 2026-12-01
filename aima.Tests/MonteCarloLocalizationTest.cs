using System;
using System.Collections.Generic;
using System.Linq;
using aima.core.robotics;
using aima.core.robotics.impl.datatypes;
using aima.core.robotics.impl.map;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class MonteCarloLocalizationTest
    {
        // a room of 10 x 6 with an obstacle that breaks its symmetries
        private static RoomMap createRoom(Random random)
        {
            return new RoomMap(10.0, 6.0, 1.0, random).addObstacle(6.0, 1.0, 8.0, 3.0);
        }

        // the range scan of 8 rays, every 45 degrees from the heading
        private static RangeReading[] scan(RoomMap map, Pose2D pose)
        {
            RangeReading[] readings = new RangeReading[8];
            for (int j = 0; j < 8; j++)
            {
                Angle angle = Angle.degreeAngle(45 * j);
                readings[j] = new RangeReading(map.rayCast(pose.addAngle(angle)).getValue(), angle, 1.0);
            }
            return readings;
        }

        [Fact]
        public void RoomMapCastsRays()
        {
            RoomMap map = createRoom(new Random(1));
            Pose2D pose = new Pose2D(1.5, 1.5, 0.0);
            Assert.True(map.isPoseValid(pose));
            Assert.False(map.isPoseValid(new Pose2D(7.0, 2.0, 0.0)));
            Assert.False(map.isPoseValid(new Pose2D(11.0, 1.0, 0.0)));
            // the obstacle on the right, the walls up, on the left and down
            Assert.Equal(4.5, map.rayCast(pose).getValue(), 9);
            Assert.Equal(4.5, map.rayCast(pose.addAngle(Angle.degreeAngle(90))).getValue(), 9);
            Assert.Equal(1.5, map.rayCast(pose.addAngle(Angle.degreeAngle(180))).getValue(), 9);
            Assert.Equal(1.5, map.rayCast(pose.addAngle(Angle.degreeAngle(270))).getValue(), 9);
            // from (5, 4.5) down right onto the top of the obstacle
            Assert.Equal(1.5 * Math.Sqrt(2), map.rayCast(new Pose2D(5.0, 4.5, -Math.PI / 4)).getValue(), 9);
            for (int i = 0; i < 100; i++)
            {
                Assert.True(map.isPoseValid(map.randomPose()));
            }

            Pose2D moved = pose.applyMovement(new Move2D(Math.PI / 2, 1.0));
            Assert.Equal(1.5, moved.getX(), 9);
            Assert.Equal(2.5, moved.getY(), 9);
            Assert.Equal(1.0, pose.distanceTo(moved), 9);
            RangeReading reading = new RangeReading(2.0, 1.0);
            Assert.Equal(1.0, reading.calculateWeight(new RangeReading(2.0, 1.0)), 9);
            Assert.Equal(Math.Exp(-0.5), reading.calculateWeight(new RangeReading(3.0, 1.0)), 9);
        }

        // MONTE-CARLO-LOCALIZATION (Figure 26.6)

        [Fact]
        public void MonteCarloLocalizationFindsTheRobot()
        {
            Random random = new Random(42);
            RoomMap map = createRoom(random);
            MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading> mcl =
                    new MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading>(map, random);
            List<Pose2D> samples = mcl.generateCloud(1000);
            Assert.Equal(1000, samples.Count);
            Assert.True(samples.All(map.isPoseValid));

            // the robot, which does not know where it is, starts in (1.3, 1.7)
            // heading right, and its moves are known up to the noise
            Pose2D robot = new Pose2D(1.3, 1.7, 0.0);
            List<Move2D> moves = new List<Move2D>();
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 3));
            moves.Add(new Move2D(Math.PI / 2, 1.0, 0.05, 0.1, random));
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 2));
            moves.Add(new Move2D(-Math.PI / 2, 1.0, 0.05, 0.1, random));
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 2));
            foreach (Move2D move in moves)
            {
                robot = robot.applyMovement(new Move2D(move.getRotation(), move.getDistance()));
                samples = mcl.localize(samples, move, scan(map, robot));
                Assert.Equal(1000, samples.Count);
            }

            // the robot is in (7.3, 4.7), above the obstacle
            Assert.Equal(7.3, robot.getX(), 9);
            Assert.Equal(4.7, robot.getY(), 9);
            double near = samples.Count(sample => sample.distanceTo(robot) < 1.0) / 1000.0;
            Assert.True(near >= 0.8, near + " of the samples are near the robot");
            Assert.Null(mcl.localize(null, moves[0], scan(map, robot)));
        }

        // Edge cases

        [Fact]
        public void LocalizationWithNoSamplesAndWhenLost()
        {
            Random random = new Random(1);
            RoomMap map = createRoom(random);
            MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading> mcl =
                    new MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading>(map, random);
            Pose2D robot = new Pose2D(1.5, 1.5, 0.0);
            Move2D stay = new Move2D(0.0, 0.0, 0.0, 0.0, random);
            Assert.Empty(mcl.generateCloud(0));
            Assert.Empty(mcl.localize(new List<Pose2D>(), stay, scan(map, robot)));
            // all the samples in the obstacle weigh 0: the robot is lost, and
            // a new cloud of as many samples is drawn
            List<Pose2D> lost = Enumerable.Repeat(new Pose2D(7.0, 2.0, 0.0), 10).ToList();
            List<Pose2D> samples = mcl.localize(lost, stay, scan(map, robot));
            Assert.Equal(10, samples.Count);
            Assert.True(samples.All(map.isPoseValid));
        }

        // the configuration space of two sliding blocks (Exercises 25.3 and 25.4)
        [Fact]
        public void ConfigurationSpaceOfTwoSlidingBlocks()
        {
            SlidingManipulatorsProblem problem = new SlidingManipulatorsProblem((-0.5, 7), (-0.5, -7));
            Assert.True(SlidingManipulatorsProblem.free((0, 2)));
            Assert.False(SlidingManipulatorsProblem.free((1.5, -1.5)));
            Assert.Equal(5.0, SlidingManipulatorsProblem.blocksDistance((-0.5, 7)));
            Assert.Equal(5.0, SlidingManipulatorsProblem.blocksDistance((5, 6)));
            Assert.Equal(double.PositiveInfinity, problem.defaultPotential((0, 2)));
            Assert.Equal(-1.0 / 25, problem.value((-0.5, -7)), 12);
            Assert.Equal(1.0 / 25, problem.h((-0.5, -7.0)), 12);
            // B cannot go down into A
            Assert.True(problem.actions((-0.5, 2.0)).SetEquals(new aima.core.agent.Action[]
            {
                new SlidingManipulatorsProblem.Move(-0.5, 0), new SlidingManipulatorsProblem.Move(0, 0.5),
                new SlidingManipulatorsProblem.Move(0.5, 0)
            }));
            Assert.Equal(new List<aima.core.agent.Action>
            {
                new SlidingManipulatorsProblem.Move(-0.5, 0), new SlidingManipulatorsProblem.Move(0, -0.5)
            }, problem.actions((10.0, 10.0)).ToList());
            Assert.Equal((0.0, 2.5),
                ((double, double))problem.result((-0.5, 2.5), new SlidingManipulatorsProblem.Move(0.5, 0)));
            Assert.True(problem.getGoalTest().isGoalState((-0.5, -7.0)));
        }

        [Fact]
        public void LocalizationWithASingleSample()
        {
            // one sample at the pose of the robot, which stays: the scan
            // matches it, and it is resampled as it is
            Random random = new Random(2);
            RoomMap map = createRoom(random);
            var mcl = new MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading>(map, random);
            Pose2D robot = new Pose2D(1.5, 1.5, 0.0);
            Move2D stay = new Move2D(0.0, 0.0, 0.0, 0.0, random);
            List<Pose2D> samples = mcl.localize(new List<Pose2D> { robot }, stay, scan(map, robot));
            Pose2D sample = Assert.Single(samples);
            Assert.Equal(0.0, sample.distanceTo(robot), 9);
            Assert.Single(mcl.generateCloud(1));
        }
    }
}
