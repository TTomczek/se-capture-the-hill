using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class CaptureBaseSpawnerTest
    {
        private const string GroundPrefab = "cth-capture-base-ground";
        private const string AtmospherePrefab = "cth-capture-base-atmo";
        private const string SpacePrefab = "cth-capture-base-space";

        private const float SmallRadius = 5000;
        private const float LargeRadius = 30000;
        private const double GravityBoundary = 50000;

        private sealed class SpawnedBase
        {
            public string Prefab;
            public Vector3D Position;
        }

        [TestInitialize]
        public void TestInitialize() {
            CthLogger.CthLoggerInstance = new TestCthLogger();
        }

        private static Mock<IApiGatewayProvider> CreateApiGateway(
            Vector3D planetCenter,
            List<SpawnedBase> spawned,
            double gravityBoundary = GravityBoundary,
            params string[] existingBaseNames
        ) {
            var api = new Mock<IApiGatewayProvider>();
            api.Setup(a => a.GetEntities(It.IsAny<List<CthEntity>>(), It.IsAny<Func<IMyEntity, bool>>()))
                .Callback<List<CthEntity>, Func<IMyEntity, bool>>((entities, collect) =>
                {
                    foreach (var name in existingBaseNames)
                    {
                        entities.Add(new CthEntity(name, planetCenter));
                    }
                });
            api.Setup(a => a.CalculateNaturalGravityAtPosition(It.IsAny<Vector3D>()))
                .Returns((Vector3D position) =>
                {
                    var distance = (position - planetCenter).Length();
                    return distance <= gravityBoundary ? (float)(9.81 * 10000 / distance) : 0f;
                });
            api.Setup(a => a.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), It.IsAny<string>(), It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()))
                .Callback<List<CthCubeGrid>, string, Vector3D, Vector3D[], Action>((grids, prefab, position,
                    orientation, callback) => spawned.Add(new SpawnedBase { Prefab = prefab, Position = position }));
            return api;
        }

        private static Mock<IDefinitionManagerProvider> CreateDefinitions(
            params string[] missingPrefabs
        ) {
            var definitions = new Mock<IDefinitionManagerProvider>();
            foreach (var prefab in new[] { GroundPrefab, AtmospherePrefab, SpacePrefab }
                         .Except(missingPrefabs))
            {
                var grid = new CthCubeGrid(new List<CthGridCube> { new CthGridCube(1) }, prefab, prefab,
                    new Vector3D());
                definitions.Setup(d => d.GetPrefabDefinition(prefab))
                    .Returns(new CthPrefabDefinition(new List<CthCubeGrid> { grid }));
            }

            return definitions;
        }

        private static CthPlanetInfo CreatePlanet(
            string name,
            float radius,
            float atmosphereRadius = 0
        ) {
            return new CthPlanetInfo(name, radius, Vector3D.Zero, d => Vector3D.Normalize(d) * radius,
                atmosphereRadius);
        }

        private static ModConfiguration CreateConfiguration(
            int ground,
            int atmosphere,
            int space,
            double bandMin = 55,
            double bandMax = 65
        ) {
            var configuration = new ModConfiguration();
            foreach (var category in new[]
                     {
                         configuration.SmallPlanet, configuration.MediumPlanet, configuration.LargePlanet,
                         configuration.ExtraLargePlanet
                     })
            {
                category.MinGroundBases = category.MaxGroundBases = ground;
                category.MinAtmosphereBases = category.MaxAtmosphereBases = atmosphere;
                category.MinSpaceBases = category.MaxSpaceBases = space;
                category.AtmosphereBandMinPercent = bandMin;
                category.AtmosphereBandMaxPercent = bandMax;
            }

            return configuration;
        }

        private static void Spawn(
            CthPlanetInfo planet,
            Mock<IApiGatewayProvider> api,
            Mock<IDefinitionManagerProvider> definitions,
            ModConfiguration configuration = null
        ) {
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo> { planet }, definitions.Object,
                api.Object, new Mock<IGameStateAccessorProvider>().Object, configuration, new Random(7));
        }

        /// Null or empty planet lists must not touch the game API.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithNullOrEmptyPlanets_DoesNothing() {
            // Arrange
            var api = new Mock<IApiGatewayProvider>();
            var state = new Mock<IGameStateAccessorProvider>().Object;

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(null, null, api.Object, state);
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo>(), null, api.Object, state);

            // Assert
            Assert.AreEqual(0, api.Invocations.Count);
        }

        /// A small planet without atmosphere spawns only ground bases within the default 1-2 range.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_SmallPlanetWithDefaults_SpawnsOnlyGroundBases() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", SmallRadius), api, CreateDefinitions());

            // Assert
            Assert.IsTrue(spawned.Count >= 1 && spawned.Count <= 2);
            Assert.IsTrue(spawned.All(s => s.Prefab == GroundPrefab));
            Assert.IsTrue(spawned.All(s => Math.Abs(s.Position.Length() - SmallRadius) < 0.01));
        }

        /// Counts come from the configured size category range for each base type independently.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithFixedCountRanges_SpawnsExactCountPerType() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, 40000), api, CreateDefinitions(), CreateConfiguration(3, 2, 1));

            // Assert
            Assert.AreEqual(3, spawned.Count(s => s.Prefab == GroundPrefab));
            Assert.AreEqual(2, spawned.Count(s => s.Prefab == AtmospherePrefab));
            Assert.AreEqual(1, spawned.Count(s => s.Prefab == SpacePrefab));
        }

        /// A configured count range of 0-0 spawns no bases of that type.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithZeroCount_SpawnsNoBasesOfThatType() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, 40000), api, CreateDefinitions(), CreateConfiguration(1, 0, 0));

            // Assert
            Assert.AreEqual(1, spawned.Count);
            Assert.AreEqual(GroundPrefab, spawned[0].Prefab);
        }

        /// Atmosphere bases are skipped when the atmosphere is thinner than 2 km, regardless of the minimum count.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithAtmosphereThinnerThan2Km_SpawnsNoAtmosphereBases() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, LargeRadius + 1999), api, CreateDefinitions(),
                CreateConfiguration(1, 2, 0));

            // Assert
            Assert.AreEqual(0, spawned.Count(s => s.Prefab == AtmospherePrefab));
        }

        /// An atmosphere exactly 2 km thick is eligible.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithAtmosphereExactly2KmThick_SpawnsAtmosphereBases() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, LargeRadius + 2000), api, CreateDefinitions(),
                CreateConfiguration(0, 2, 0));

            // Assert
            Assert.AreEqual(2, spawned.Count(s => s.Prefab == AtmospherePrefab));
        }

        /// Atmosphere bases are placed within the configured band of the atmosphere thickness.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_AtmosphereBases_AreInsideConfiguredBand() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);
            var configuration = CreateConfiguration(0, 3, 0, 20, 30);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, 40000), api, CreateDefinitions(), configuration);

            // Assert
            Assert.AreEqual(3, spawned.Count);
            foreach (var spawnedBase in spawned)
            {
                var altitude = spawnedBase.Position.Length() - LargeRadius;
                Assert.IsTrue(altitude >= 2000 - 0.01 && altitude <= 3000 + 0.01, "Altitude was " + altitude);
            }
        }

        /// Space bases are placed at the point where planetary gravity ends.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_SpaceBases_AreAtGravityBoundary() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius), api, CreateDefinitions(), CreateConfiguration(0, 0, 2));

            // Assert
            Assert.AreEqual(2, spawned.Count);
            Assert.IsTrue(spawned.All(s => Math.Abs(s.Position.Length() - GravityBoundary) <= 1.0));
        }

        /// Placed bases keep a large straight-line distance instead of being clustered.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithTwoGroundBases_PlacesThemFarApart() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius), api, CreateDefinitions(), CreateConfiguration(2, 0, 0));

            // Assert
            Assert.AreEqual(2, spawned.Count);
            Assert.IsTrue(Vector3D.Distance(spawned[0].Position, spawned[1].Position) > 1.9 * LargeRadius);
        }

        /// Planets without gravity get no bases.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithoutPlanetaryGravity_SpawnsNothing() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned, 0);

            // Act
            Spawn(CreatePlanet("Moon", SmallRadius), api, CreateDefinitions());

            // Assert
            Assert.AreEqual(0, spawned.Count);
        }

        /// A planet that already has capture bases (for example after a reload) is not populated again.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WhenPlanetAlreadyHasBases_SpawnsNothing() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned, GravityBoundary, "Bob-capture-base-Ground-1");

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, 40000), api, CreateDefinitions(), CreateConfiguration(2, 2, 2));

            // Assert
            Assert.AreEqual(0, spawned.Count);
        }

        /// When a base cannot be created (missing prefab) the remaining bases are still spawned.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WhenPrefabIsMissing_SpawnsRemainingBases() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);

            // Act
            Spawn(CreatePlanet("Bob", LargeRadius, 40000), api, CreateDefinitions(SpacePrefab),
                CreateConfiguration(1, 1, 2));

            // Assert
            Assert.AreEqual(1, spawned.Count(s => s.Prefab == GroundPrefab));
            Assert.AreEqual(1, spawned.Count(s => s.Prefab == AtmospherePrefab));
            Assert.AreEqual(0, spawned.Count(s => s.Prefab == SpacePrefab));
        }

        /// An invalid count range falls back to the default range of only that type and category.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithInvalidCountRange_UsesDefaultRange() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);
            var configuration = CreateConfiguration(0, 0, 0);
            configuration.SmallPlanet.MinGroundBases = 5;
            configuration.SmallPlanet.MaxGroundBases = 2;

            // Act
            Spawn(CreatePlanet("Bob", SmallRadius), api, CreateDefinitions(), configuration);

            // Assert
            Assert.IsTrue(spawned.Count >= 1 && spawned.Count <= 2, "Default 1-2 ground bases expected.");
        }

        /// Every spawned base gets a unique name so several bases of one type can coexist.
        [TestMethod]
        public void CheckAndCreateBasesIfNeeded_WithSeveralBasesOfOneType_NamesThemUniquely() {
            // Arrange
            var spawned = new List<SpawnedBase>();
            var api = CreateApiGateway(Vector3D.Zero, spawned);
            var callbacks = new List<Action>();
            api.Setup(a => a.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), It.IsAny<string>(), It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()))
                .Callback<List<CthCubeGrid>, string, Vector3D, Vector3D[], Action>((grids, prefab, position,
                    orientation, callback) =>
                {
                    grids.Add(new CthCubeGrid(new List<CthGridCube>(), prefab, prefab, position));
                    callbacks.Add(callback);
                });
            var state = new Mock<IGameStateAccessorProvider>();
            var baseNames = new List<string>();
            state.Setup(s => s.AddBaseToPlanet(It.IsAny<CaptureBaseData>()))
                .Callback<CaptureBaseData>(data => baseNames.Add(data.BaseName));

            // Act
            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo> { CreatePlanet("Bob", LargeRadius) },
                CreateDefinitions().Object, api.Object, state.Object, CreateConfiguration(3, 0, 0), new Random(1));
            callbacks.ForEach(c => c());

            // Assert
            Assert.AreEqual(3, baseNames.Count);
            Assert.AreEqual(3, baseNames.Distinct().Count());
            Assert.IsTrue(baseNames.All(n => n.StartsWith("Bob-capture-base-Ground-")));
        }
    }
}