using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class CaptureBaseSpawnerTest
    {
        private const double PlanetSurfaceRadius = 30000;

        [TestInitialize]
        public void TestInitialize() {
            CthLogger.CthLoggerInstance = new TestCthLogger();
        }

        /**
         * Test that CheckAndCreateBasesIfNeeded does not attempt to create bases when the planets parameter is null or empty.
         */
        [TestMethod]
        public void TestCheckAndCreateBasesIfNeeded_WithEmptyOrNullPlanets() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(null, null, apiGatewayMock.Object,
                new Mock<IGameStateAccessorProvider>().Object);
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo>(), null, apiGatewayMock.Object,
                new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            Assert.IsFalse(apiGatewayMock.Invocations.Count > 0,
                "GetEntities should not be called when planets is null.");
        }

        /**
         * Test that CheckAndCreateBasesIfNeeded creates a base when there is one planet of radius 10km and no existing bases.
         */
        [TestMethod]
        public void TestCheckAndCreateBasesIfNeeded_WithOnePlanetAndNoExistingBases() {
            // Arrange
            List<CthPlanetInfo> planets = new List<CthPlanetInfo>();
            CthPlanetInfo planetBob = new CthPlanetInfo("Bob", 10000, new Vector3D(0, 0, 0),
                d => Vector3D.Normalize(d) * 10000);
            planets.Add(planetBob);

            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            Vector3D spawnedPosition = Vector3D.Zero;
            apiGatewayMock.Setup(pm => pm.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) => { });
            apiGatewayMock.Setup(pm => pm.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), It.IsAny<string>(),
                    It.IsAny<Vector3D>(), It.IsAny<Vector3D[]>(), It.IsAny<Action>()))
                .Callback<List<CthCubeGrid>, string, Vector3D, Vector3D[], Action>((grids, subtypeId, position,
                    orientation, callback) => spawnedPosition = position);

            var definitionManagerMock = new Mock<IDefinitionManagerProvider>();
            var cthGridCube = new CthGridCube(1);
            var mockCthCubeGrid = new CthCubeGrid(new List<CthGridCube> { cthGridCube }, "mockPrefab",
                "mockDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinition = new CthPrefabDefinition(new List<CthCubeGrid> { mockCthCubeGrid });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition(It.IsAny<string>())).Returns(mockPrefabDefinition);

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(planets, definitionManagerMock.Object,
                apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            apiGatewayMock.Verify(
                pm => pm.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-ground",
                    It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Once);
            Assert.AreEqual(10000, Vector3D.Distance(spawnedPosition, planetBob.PlanetPosition), 0.01,
                "Expected the generated base position to remain on the planet surface.");
        }

        /**
         * Test that CheckAndCreateBasesIfNeeded does not create a base when there is one planet of diameter 20km and all expected bases (2) already existing.
         */
        [TestMethod]
        public void TestCheckAndCreateBasesIfNeeded_WithOnePlanetAndAllBasesAlreadyExisting() {
            // Arrange
            List<CthPlanetInfo> planets = new List<CthPlanetInfo>();
            CthPlanetInfo planetBob = new CthPlanetInfo("Bob", 20000, new Vector3D(0, 0, 0),
                d => new Vector3D(d.X + 1, d.Y + 1, d.Z + 1));
            planets.Add(planetBob);

            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(pm => pm.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) =>
                {
                    entities.Add(new CthEntity("Bob-capture-base-ground", new Vector3D(1, 1, 1)));
                    entities.Add(new CthEntity("Bob-capture-base-atmosphere", new Vector3D(2, 2, 2)));
                });

            var definitionManagerMock = new Mock<IDefinitionManagerProvider>();

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(planets, definitionManagerMock.Object,
                apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            apiGatewayMock.Verify(
                pm => pm.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), It.IsAny<string>(), It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Never);
        }

        /**
         * Test that CheckAndCreateBasesIfNeeded creates a base when there is one planet of diameter 60km and only one of the expected three bases already existing.
         * The existing base is a space base, so the method should create a ground base and an atmosphere base.
         */
        [TestMethod]
        public void TestCheckAndCreateBasesIfNeeded_WithOnePlanetAndOneOfThreeBasesExisting() {
            // Arrange
            List<CthPlanetInfo> planets = new List<CthPlanetInfo>();
            CthPlanetInfo planetBob = new CthPlanetInfo("Bob", 60000, new Vector3D(1, 1, 1),
                d => new Vector3D(d.X + 1, d.Y + 1, d.Z + 1));
            planets.Add(planetBob);

            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) =>
                {
                    entities.Add(new CthEntity("Bob-capture-base-space", new Vector3D(3, 0, 0)));
                });
            var planetCenter = planetBob.PlanetPosition;
            apiGatewayMock.Setup(api =>
                    api.CalculateNaturalGravityAtPosition(It.IsAny<Vector3D>()))
                .Returns((Vector3D position) =>
                    (float)(9.81 * PlanetSurfaceRadius / (position - planetCenter).Length()));

            var definitionManagerMock = new Mock<IDefinitionManagerProvider>();

            var cthGridCubeGround = new CthGridCube(1);
            var mockCthCubeGridGround = new CthCubeGrid(new List<CthGridCube> { cthGridCubeGround }, "mockPrefabGround",
                "mockGroundDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinitionGround = new CthPrefabDefinition(new List<CthCubeGrid> { mockCthCubeGridGround });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition("cth-capture-base-ground"))
                .Returns(mockPrefabDefinitionGround);

            var cthGridCubeAtmo = new CthGridCube(1);
            var mockCthCubeGridAtmo = new CthCubeGrid(new List<CthGridCube> { cthGridCubeAtmo }, "mockPrefabAtmo",
                "mockAtmoDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinitionAtmo = new CthPrefabDefinition(new List<CthCubeGrid> { mockCthCubeGridAtmo });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition("cth-capture-base-atmo"))
                .Returns(mockPrefabDefinitionAtmo);

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(planets, definitionManagerMock.Object,
                apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            apiGatewayMock.Verify(
                api => api.CalculateNaturalGravityAtPosition(
                    It.IsAny<Vector3D>()),
                Times.AtLeastOnce);
            apiGatewayMock.Verify(
                api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-ground", It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Once);
            apiGatewayMock.Verify(
                api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-atmo", It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Once);
        }

        /// <summary>
        /// Missing required base types are spawned even when duplicate types already meet the expected total count.
        /// </summary>
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WhenExpectedCountHasDuplicateTypes_SpawnsMissingType() {
            // Arrange
            var planetCenter = new Vector3D(100, 100, 100);
            var planet = new CthPlanetInfo("Bob", 60000, planetCenter);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) =>
                {
                    entities.Add(new CthEntity("Bob-capture-base-ground", new Vector3D(60100, 100, 100)));
                    entities.Add(new CthEntity("Bob-capture-base-ground", new Vector3D(100, 60100, 100)));
                    entities.Add(new CthEntity("Bob-capture-base-atmosphere", new Vector3D(100, 100, 60100)));
                });
            apiGateway.Setup(api => api.CalculateNaturalGravityAtPosition(It.IsAny<Vector3D>()))
                .Returns((Vector3D position) =>
                    (float)(9.81 * PlanetSurfaceRadius / (position - planetCenter).Length()));

            var prefabGrid = new CthCubeGrid(new List<CthGridCube> { new CthGridCube(1) },
                "SpacePrefab", "SpacePrefab", new Vector3D());
            var definitionManager = new Mock<IDefinitionManagerProvider>();
            definitionManager.Setup(manager => manager.GetPrefabDefinition("cth-capture-base-space"))
                .Returns(new CthPrefabDefinition(new List<CthCubeGrid> { prefabGrid }));

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo> { planet },
                definitionManager.Object, apiGateway.Object, new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            apiGateway.Verify(api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-space",
                It.IsAny<Vector3D>(), It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Once);
            apiGateway.Verify(api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-ground",
                It.IsAny<Vector3D>(), It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Never);
            apiGateway.Verify(api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-atmo",
                It.IsAny<Vector3D>(), It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Never);
        }

        /**
         * Test that CheckAndCreateBasesIfNeeded creates the desired amount of bases for three planets of sizes 10km, 20km, and 30km, with no existing bases.
         */
        [TestMethod]
        public void TestCheckAndCreateBasesIfNeeded_WithThreePlanetOfSizes10and20and30() {
            // Arrange
            List<CthPlanetInfo> planets = new List<CthPlanetInfo>();
            CthPlanetInfo planetAlice = new CthPlanetInfo("Alice", 10000, new Vector3D(0, 0, 0),
                d => new Vector3D(d.X + 1, d.Y + 1, d.Z + 1));
            planets.Add(planetAlice);
            CthPlanetInfo planetCharlie = new CthPlanetInfo("Charlie", 20000, new Vector3D(1, 1, 1),
                d => new Vector3D(d.X + 1, d.Y + 1, d.Z + 1));
            planets.Add(planetCharlie);
            CthPlanetInfo planetBob = new CthPlanetInfo("Bob", 60000, new Vector3D(1, 1, 1),
                d => new Vector3D(d.X + 1, d.Y + 1, d.Z + 1));
            planets.Add(planetBob);

            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) => { });
            var planetCenter = planetBob.PlanetPosition;
            apiGatewayMock.Setup(api =>
                    api.CalculateNaturalGravityAtPosition(It.IsAny<Vector3D>()))
                .Returns((Vector3D position) =>
                    (float)(9.81 * PlanetSurfaceRadius / (position - planetCenter).Length()));

            var definitionManagerMock = new Mock<IDefinitionManagerProvider>();

            var cthGridCubeGround = new CthGridCube(1);
            var mockCthCubeGridGround = new CthCubeGrid(new List<CthGridCube> { cthGridCubeGround }, "mockPrefabGround",
                "mockGroundDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinitionGround = new CthPrefabDefinition(new List<CthCubeGrid> { mockCthCubeGridGround });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition("cth-capture-base-ground"))
                .Returns(mockPrefabDefinitionGround);

            var cthGridCubeAtmo = new CthGridCube(1);
            var mockCthCubeGridAtmo = new CthCubeGrid(new List<CthGridCube> { cthGridCubeAtmo }, "mockPrefabAtmo",
                "mockAtmoDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinitionAtmo = new CthPrefabDefinition(new List<CthCubeGrid> { mockCthCubeGridAtmo });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition("cth-capture-base-atmo"))
                .Returns(mockPrefabDefinitionAtmo);

            var cthGridCubeSpace = new CthGridCube(1);
            var mockCthCubeGridSpace = new CthCubeGrid(new List<CthGridCube> { cthGridCubeSpace }, "mockPrefabSpace",
                "mockSpaceDisplayName", new Vector3D(), false, MyCubeSize.Large, new List<long>());
            var mockPrefabDefinitionSpace = new CthPrefabDefinition(new List<CthCubeGrid>() { mockCthCubeGridSpace });
            definitionManagerMock.Setup(dm => dm.GetPrefabDefinition("cth-capture-base-space"))
                .Returns(mockPrefabDefinitionSpace);

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(planets, definitionManagerMock.Object,
                apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object);

            // Assert
            apiGatewayMock.Verify(
                api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-ground", It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Exactly(3));
            apiGatewayMock.Verify(
                api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-atmo", It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Exactly(2));
            apiGatewayMock.Verify(
                api => api.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), "cth-capture-base-space", It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()), Times.Exactly(1));
        }
    }
}