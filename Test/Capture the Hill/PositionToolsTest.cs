using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class PositionToolsTest
    {
        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_WithNoExistingPoints()
        {
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                60,
                new List<Vector3D>(),
                3);
            Assert.AreEqual(3, generatedPoints.Count, "Expected 3 points to be generated.");
            Assert.AreEqual(new Vector3D(0, 60, 0), generatedPoints[0],
                "First point should be at the north pole.");
            Assert.AreEqual(new Vector3D(51, -30, 0), generatedPoints[1],
                "Second point should be at the south-east.");
            Assert.AreEqual(new Vector3D(-51, -30, 0), generatedPoints[2],
                "Third point should be at the south-west.");
        }

        [TestMethod]
        public void GenerateMaxDistanceSurfacePointsTest_WithExistingPoints()
        {
            List<Vector3D> existingPoints = new List<Vector3D>
            {
                new Vector3D(0, 60, 0), // North pole
                new Vector3D(51, -30, 0) // South-east
            };
            List<Vector3D> generatedPoints = PositionTools.GenerateMaxDistanceSurfacePoints(
                new Vector3D(0, 0, 0),
                60,
                existingPoints,
                3);
            Assert.AreEqual(1, generatedPoints.Count, "Expected 1 point to be generated.");
            Assert.AreEqual(new Vector3D(-51, -30, 0), generatedPoints[0],
                "Third point should be at the south-west.");
        }
    }
}