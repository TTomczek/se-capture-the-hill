using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class CaptureBaseGameLogicServiceTest
    {
        [TestMethod]
        public void CheckCapturing_WhenCheckingMainGrids_UsesMechanicalConnectionData() {
            // Arrange: the subgrid has a mechanical connection whose top grid is itself.
            var logger = new Mock<ICthLogger>();
            CthLogger.CthLoggerInstance = logger.Object;
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground);
            var service = new CaptureBaseGameLogicService(
                captureBaseData,
                CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>());
            var mainGrid = CreateGrid(10, "Main Grid", false);
            var subgrid = CreateGrid(20, "Subgrid", false);
            var staticGrid = CreateGrid(30, "Static Grid", true);
            var grids = new List<CthCubeGrid> { mainGrid, subgrid, staticGrid };
            var checkedEntityIds = new List<long>();

            // Act
            service.CheckCapturing(grids, entityId =>
            {
                checkedEntityIds.Add(entityId);
                return entityId == subgrid.EntityId
                    ? new List<long> { subgrid.EntityId }
                    : new List<long>();
            });

            // Assert
            CollectionAssert.AreEqual(new List<long> { mainGrid.EntityId, subgrid.EntityId }, checkedEntityIds);
            logger.Verify(log => log.Debug("Vehicle Main Grid is owned by: 0"), Times.Once);
            logger.Verify(log => log.Debug("Vehicle Subgrid is owned by: 0"), Times.Never);
            logger.Verify(log => log.Debug("Vehicle Static Grid is owned by: 0"), Times.Never);
        }

        private static CthCubeGrid CreateGrid(
            long entityId,
            string displayName,
            bool isStatic
        ) {
            return new CthCubeGrid(new List<CthGridCube>(), displayName, displayName, new Vector3D(),
                isStatic, entityId: entityId);
        }
    }
}