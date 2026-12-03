using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class PositionToolsTest
    {
        const double DegreeTolerance = 10.0;

        /**
         * Test whether the GenerateMaxDistanceSurfacePoints method generates the expected number of points (2)
         * and that they are positioned correctly on the surface of the sphere with an angle of 180 degree.
         */
        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_WithNoExistingPoints()
        {
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                2);
            Assert.AreEqual(2, generatedPoints.Count, "Expected 2 points to be generated.");
            var degrees = Vector3D.Angle(generatedPoints[0], generatedPoints[1]) * (180 / Math.PI);
            Assert.AreEqual(180, degrees, DegreeTolerance, "Expected the two points to be positioned at 180 degrees.");
        }

        /**
         * Test whether the GenerateMaxDistanceSurfacePoints method generates the expected number of points (3)
         * and that they are positioned correctly on the surface of the sphere with an angle of 120 degree.
         */
        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_WithExistingPoints()
        {
            var vectorA = new Vector3D(0, 60, 0);
            var vectorB = new Vector3D(51, -30, 0);
            List<Vector3D> existingPoints = new List<Vector3D>
            {
                vectorA,
                vectorB,
            };
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                60,
                existingPoints,
                3);
            Assert.AreEqual(1, generatedPoints.Count, "Expected 1 new point to be generated.");
            var vectorC = generatedPoints[0];
            var angleAb = Vector3D.Angle(vectorA, vectorB) * (180 / Math.PI);
            var angleAc = Vector3D.Angle(vectorA, vectorC) * (180 / Math.PI);
            var angleBc = Vector3D.Angle(vectorB, vectorC) * (180 / Math.PI);
            Assert.AreEqual(120, angleAb, DegreeTolerance,
                "Expected the angle between vectorA and vectorB to be 120 degrees.");
            Assert.AreEqual(120, angleAc, DegreeTolerance,
                "Expected the angle between vectorA and vectorC to be 120 degrees.");
            Assert.AreEqual(120, angleBc, DegreeTolerance,
                "Expected the angle between vectorB and vectorC to be 120 degrees.");
        }

        /**
         * Test whether the GenerateMaxDistanceSurfacePoints method generates points in a randomized manner
         * when called multiple times and it does not always return the same points.
         * The points of the first and second call should differ in at least 10 degrees in angle.
         */
        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_Randomization_MultiplePoints()
        {
            List<Vector3D> generatedPoints1 = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                2);
            List<Vector3D> generatedPoints2 = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                2);

            Assert.AreNotEqual(generatedPoints1[0], generatedPoints2[0],
                "Expected the first points of the two generated point sets to differ.");
            Assert.AreNotEqual(generatedPoints1[1], generatedPoints2[1],
                "Expected the second points of the two generated point sets to differ.");
            var angle1 = Vector3D.Angle(generatedPoints1[0], generatedPoints2[0]) * (180 / Math.PI);
            var angle2 = Vector3D.Angle(generatedPoints1[1], generatedPoints2[1]) * (180 / Math.PI);
            Assert.AreNotEqual(0, angle1, DegreeTolerance,
                "Expected the angle between the first points of the two generated point sets to differ by at least 10 degrees.");
            Assert.AreNotEqual(0, angle2, DegreeTolerance,
                "Expected the angle between the second points of the two generated point sets to differ by at least 10 degrees.");
        }

        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_Randomization_SinglePoint()
        {
            List<Vector3D> generatedPoints1 = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                1);
            List<Vector3D> generatedPoints2 = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                1);

            Assert.AreNotEqual(generatedPoints1[0], generatedPoints2[0],
                "Expected the first points of the two generated point sets to differ.");
            var angle = Vector3D.Angle(generatedPoints1[0], generatedPoints2[0]) * (180 / Math.PI);
            Assert.AreNotEqual(0, angle, DegreeTolerance,
                "Expected the angle between the first points of the two generated point sets to differ by at least 10 degrees.");
        }

        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_ExistingPointsExceedDesiredCount()
        {
            var vectorA = new Vector3D(0, 60, 0);
            var vectorB = new Vector3D(51, -30, 0);
            List<Vector3D> existingPoints = new List<Vector3D>
            {
                vectorA,
                vectorB,
            };
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                60,
                existingPoints,
                1);
            Assert.AreEqual(0, generatedPoints.Count,
                "Expected no new points to be generated when existing points exceed desired count.");
        }

        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_ZeroDesiredCount()
        {
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                21000,
                new List<Vector3D>(),
                0);
            Assert.AreEqual(0, generatedPoints.Count, "Expected no points to be generated when desired count is zero.");
        }
    }
}