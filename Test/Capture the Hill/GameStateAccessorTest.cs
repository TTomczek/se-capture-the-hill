using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class GameStateAccessorTest
    {
        /**
         * Test that adding points caps a faction at the win threshold and leaves an already capped score unchanged.
         */
        [TestMethod]
        public void AddPointsToFaction_WhenAwardExceedsWinThreshold_ClampsScoreToThreshold() {
            // Arrange
            var state = new GameStateStore
            {
                PointsPerFaction = new Dictionary<long, int> { { 1, 8 } }
            };
            var accessor = new GameStateAccessor(state);
            var configuration = new ModConfiguration(pointsForFactionToWin: 10);

            // Act
            accessor.AddPointsToFaction(1, 5, configuration);
            accessor.AddPointsToFaction(1, 1, configuration);

            // Assert
            Assert.AreEqual(10, accessor.GetPointsForFaction(1));
        }
    }
}