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
     * Tests of the exercises of chapter 25 (3rd edition), Robotics.
     *
     * @author Donato Meoli
     */
    public class Exercises25Test
    {
        // 25-Robotics/ex_2
        [Fact]
        public void Ch25Ex2GlobalLocalizationWithRangeSensors()
        {
            Random random = new Random(7);
            // a room of 10 x 6 with an obstacle that breaks its symmetries
            RoomMap map = new RoomMap(10.0, 6.0, 1.0, random).addObstacle(6.0, 1.0, 8.0, 3.0);
            MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading> mcl =
                new MonteCarloLocalization<Pose2D, Angle, Move2D, RangeReading>(map, random);
            // the robot does not know where it is: the samples cover the room
            List<Pose2D> samples = mcl.generateCloud(1000);

            // it starts in (8.5, 4.5) heading left, goes left 4 and down 3
            Pose2D robot = new Pose2D(8.5, 4.5, Math.PI);
            List<Move2D> moves = new List<Move2D>();
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 4));
            moves.Add(new Move2D(Math.PI / 2, 1.0, 0.05, 0.1, random));
            moves.AddRange(Enumerable.Repeat(new Move2D(0.0, 1.0, 0.05, 0.1, random), 2));
            foreach (Move2D move in moves)
            {
                robot = robot.applyMovement(new Move2D(move.getRotation(), move.getDistance()));
                Assert.True(map.isPoseValid(robot));
                RangeReading[] readings = new RangeReading[8];
                for (int j = 0; j < 8; j++)
                {
                    Angle angle = Angle.degreeAngle(45 * j);
                    readings[j] = new RangeReading(map.rayCast(robot.addAngle(angle)).getValue(), angle, 1.0);
                }
                samples = mcl.localize(samples, move, readings);
            }
            Assert.Equal(4.5, robot.getX(), 9);
            Assert.Equal(1.5, robot.getY(), 9);
            // most of the samples are near the robot
            double near = samples.Count(sample => sample.distanceTo(robot) < 1.0) / 1000.0;
            Assert.True(near > 0.5, near + " of the samples are near the robot");
        }
    }
}
