using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    [DoNotParallelize]
    public sealed class SpecialBaseTest
    {
        private const string GroundPrefab = "cth-capture-base-ground";
        private const string MinePrefab = "cth-capture-base-ground-mineral-mine";

        private ICthLogger _previousLogger;

        [TestInitialize]
        public void TestInitialize() {
            _previousLogger = CthLogger.CthLoggerInstance;
            CthLogger.CthLoggerInstance = new TestCthLogger();
        }

        [TestCleanup]
        public void TestCleanup() {
            CthLogger.CthLoggerInstance = _previousLogger;
        }

        /// Even absurdly stacked reductions never reach zero, so the block value can be restored.
        [TestMethod]
        public void FactionBonuses_StackedReductions_StayAboveZero() {
            // Arrange
            var bases = Enumerable.Range(0, 25)
                .Select(i => Base("z" + i, SpecialBaseType.ZeroGLaboratory, 1))
                .ToArray();

            // Act
            var factor = FactionBonuses.FromBases(Planet(bases))
                .GetFactor(1, SpecialBonusType.IonThrusterConsumption);

            // Assert
            Assert.AreEqual(0.01f, factor, 0.0001f);
        }

        private static CaptureBaseData Base(
            string name,
            SpecialBaseType special,
            long owner
        ) {
            var data = new CaptureBaseData("Bob", name, name, name, CaptureBaseType.Ground,
                currentOwningFaction: owner);
            data.SpecialBase = special;
            return data;
        }

        private static Dictionary<string, List<CaptureBaseData>> Planet(
            params CaptureBaseData[] bases
        ) {
            return new Dictionary<string, List<CaptureBaseData>> { { "Bob", bases.ToList() } };
        }

        /// Unset probabilities use 30%, the bounds are valid, and invalid values are reported and replaced by 30%.
        [TestMethod]
        public void SpecialBaseSettings_Probabilities_AreValidated() {
            // Arrange
            var configuration = new ModConfiguration
            {
                GroundSpecialBaseProbabilityPercent = null,
                AtmosphereSpecialBaseProbabilityPercent = "100",
                SpaceSpecialBaseProbabilityPercent = "100.5"
            };

            // Act
            var settings = new SpecialBaseSettings(configuration);

            // Assert
            Assert.AreEqual(30, settings.GetProbabilityPercent(CaptureBaseType.Ground));
            Assert.AreEqual(100, settings.GetProbabilityPercent(CaptureBaseType.Atmosphere));
            Assert.AreEqual(30, settings.GetProbabilityPercent(CaptureBaseType.Space));
            Assert.AreEqual("SpaceSpecialBaseProbabilityPercent", settings.Issues.Keys.Single());
        }

        /// Unknown names and specials of another base type are ignored and reported; no list means all specials.
        [TestMethod]
        public void SpecialBaseSettings_ConfiguredNames_AreFiltered() {
            // Arrange
            var configuration = new ModConfiguration
            {
                GroundSpecialBases = new List<string> { " mineral mine ", "Solar Farm", "Moon Base" }
            };

            // Act
            var settings = new SpecialBaseSettings(configuration);

            // Assert
            Assert.AreEqual(SpecialBaseType.MineralMine, settings.GetOptions(CaptureBaseType.Ground).Single().Type);
            Assert.AreEqual(3, settings.GetOptions(CaptureBaseType.Space).Count);
            var issue = settings.Issues["GroundSpecialBases"];
            StringAssert.Contains(issue, "Solar Farm");
            StringAssert.Contains(issue, "Moon Base");
        }

        private static List<CaptureBaseData> SpawnOneGroundBase(
            string probability,
            List<string> specials,
            string[] availablePrefabs,
            List<string> spawnedPrefabs,
            string prefabFailingToSpawn = null,
            string prefabSpawningNoGrid = null
        ) {
            var definitions = new Mock<IDefinitionManagerProvider>();
            foreach (var prefab in availablePrefabs)
            {
                var grid = new CthCubeGrid(new List<CthGridCube> { new CthGridCube(1) }, prefab, prefab,
                    new Vector3D());
                definitions.Setup(d => d.GetPrefabDefinition(prefab))
                    .Returns(new CthPrefabDefinition(new List<CthCubeGrid> { grid }));
            }

            var api = new Mock<IApiGatewayProvider>();
            api.Setup(a => a.CalculateNaturalGravityAtPosition(It.IsAny<Vector3D>()))
                .Returns((Vector3D position) => position.Length() <= 50000 ? 1f : 0f);
            api.Setup(a => a.SpawnPrefab(It.IsAny<List<CthCubeGrid>>(), It.IsAny<string>(), It.IsAny<Vector3D>(),
                    It.IsAny<Vector3D[]>(), It.IsAny<Action>()))
                .Callback<List<CthCubeGrid>, string, Vector3D, Vector3D[], Action>((grids, prefab, position,
                    orientation, callback) =>
                {
                    if (prefab == prefabFailingToSpawn)
                    {
                        throw new InvalidOperationException("spawn failed");
                    }

                    spawnedPrefabs.Add(prefab);
                    if (prefab != prefabSpawningNoGrid)
                    {
                        grids.Add(new CthCubeGrid(new List<CthGridCube>(), prefab, prefab, position));
                    }

                    callback();
                });
            var state = new Mock<IGameStateAccessorProvider>();
            var added = new List<CaptureBaseData>();
            state.Setup(s => s.AddBaseToPlanet(It.IsAny<CaptureBaseData>()))
                .Callback<CaptureBaseData>(added.Add);

            var configuration = new ModConfiguration
            {
                GroundSpecialBaseProbabilityPercent = probability,
                GroundSpecialBases = specials
            };
            configuration.SmallPlanet.MinGroundBases = configuration.SmallPlanet.MaxGroundBases = 1;
            configuration.SmallPlanet.MaxAtmosphereBases = 0;
            var planet = new CthPlanetInfo("Bob", 5000, Vector3D.Zero, d => Vector3D.Normalize(d) * 5000, 0);

            CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(new List<CthPlanetInfo> { planet }, definitions.Object,
                api.Object, state.Object, configuration, new Random(3));
            return added;
        }

        /// A successful roll spawns the special prefab; a probability of zero spawns a normal base.
        [TestMethod]
        [DataRow("100", SpecialBaseType.MineralMine, MinePrefab)]
        [DataRow("0", SpecialBaseType.None, GroundPrefab)]
        public void Spawner_Probability_DecidesSpecialBase(
            string probability,
            SpecialBaseType expectedType,
            string expectedPrefab
        ) {
            // Arrange
            var spawned = new List<string>();

            // Act
            var bases = SpawnOneGroundBase(probability, new List<string> { "Mineral Mine" },
                new[] { GroundPrefab, MinePrefab }, spawned);

            // Assert
            Assert.AreEqual(expectedType, bases.Single().SpecialBase);
            Assert.AreEqual(expectedPrefab, spawned.Single());
        }

        /// A missing or failing special prefab is replaced by the default prefab; the base stays special.
        [TestMethod]
        [DataRow(false, null, null)]
        [DataRow(true, MinePrefab, null)]
        [DataRow(true, null, MinePrefab)]
        public void Spawner_WhenSpecialPrefabIsUnusable_SpawnsDefaultPrefabAsSpecialBase(
            bool specialPrefabExists,
            string failing,
            string spawningNoGrid
        ) {
            // Arrange
            var spawned = new List<string>();
            var prefabs = specialPrefabExists ? new[] { GroundPrefab, MinePrefab } : new[] { GroundPrefab };

            // Act
            var bases = SpawnOneGroundBase("100", new List<string> { "Mineral Mine" }, prefabs, spawned, failing,
                spawningNoGrid);

            // Assert
            Assert.AreEqual(SpecialBaseType.MineralMine, bases.Single().SpecialBase);
            Assert.AreEqual(GroundPrefab, spawned.Last());
        }

        /// Without any valid special option a normal base is spawned.
        [TestMethod]
        public void Spawner_WithoutValidSpecialOptions_SpawnsNormalBase() {
            // Arrange
            var spawned = new List<string>();

            // Act
            var bases = SpawnOneGroundBase("100", new List<string> { "Solar Farm" }, new[] { GroundPrefab }, spawned);

            // Assert
            Assert.AreEqual(SpecialBaseType.None, bases.Single().SpecialBase);
        }

        /// Bonuses stack additively and only apply to the current owner; neutral bases grant nothing.
        [TestMethod]
        public void FactionBonuses_StackAdditivelyForTheOwningFactionOnly() {
            // Arrange
            var bases = Planet(
                Base("a", SpecialBaseType.MineralMine, 1),
                Base("b", SpecialBaseType.MineralMine, 1),
                Base("c", SpecialBaseType.OrbitalElevator, 2),
                Base("d", SpecialBaseType.SolarFarm, 0));

            // Act
            var bonuses = FactionBonuses.FromBases(bases);

            // Assert
            Assert.AreEqual(1.10f, bonuses.GetFactor(1, SpecialBonusType.MinedResources), 0.0001f);
            Assert.AreEqual(1f, bonuses.GetFactor(2, SpecialBonusType.MinedResources));
            Assert.AreEqual(0.95f,
                bonuses.GetFactor(2, SpecialBonusType.AtmosphericAndHydrogenThrusterConsumption), 0.0001f);
            Assert.AreEqual(1f, bonuses.GetFactor(0, SpecialBonusType.SolarPanelPower));
        }

        /// Blocks of the owning faction get the bonus and lose it again when the base is lost.
        [TestMethod]
        public void SpecialBonusService_AppliesAndRemovesBlockBonus() {
            // Arrange
            var mine = Base("a", SpecialBaseType.MineralMine, 1);
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(Planet(mine));
            var api = new Mock<IApiGatewayProvider>();
            api.Setup(a => a.TryGetPlayerFaction(10))
                .Returns(new CthFaction { FactionId = 1, Name = "A" });
            var ownFactor = 1f;
            var foreignFactor = 1f;
            var blocks = new Mock<IBonusBlockProvider>();
            blocks.Setup(b => b.GetBonusBlocks()).Returns(new List<CthBonusBlock>
            {
                new CthBonusBlock(100, SpecialBonusType.MinedResources, 10, f => ownFactor = f),
                new CthBonusBlock(101, SpecialBonusType.MinedResources, 20, f => foreignFactor = f)
            });
            var service = new SpecialBonusService(api.Object, state.Object, blocks.Object);

            // Act
            service.Update();
            var captured = ownFactor;
            mine.CurrentOwningFaction = 0;
            service.Update();
            service.Update();

            // Assert
            Assert.AreEqual(1.05f, captured, 0.0001f);
            Assert.AreEqual(1f, ownFactor);
            Assert.AreEqual(1f, foreignFactor);
            // Once everything is restored, grids are no longer scanned
            blocks.Verify(b => b.GetBonusBlocks(), Times.Exactly(2));
        }

        /// A composed factor keeps multiplicative changes made by others, such as yield modules.
        [TestMethod]
        public void ComposedValue_PreservesOtherMultiplicativeChanges() {
            // Arrange
            var value = 1f;
            var composed = new ComposedValue(() => value, v => value = v);

            // Act
            composed.SetFactor(1.5f);
            composed.SetFactor(1.5f);
            value *= 2;
            composed.SetFactor(1);

            // Assert
            Assert.AreEqual(2f, value, 0.0001f);
        }

        /// A value recalculated by the game is boosted again without compounding and can be restored.
        [TestMethod]
        public void OverwrittenValue_ReappliesWithoutCompounding() {
            // Arrange
            var value = 10f;
            OverwrittenValue scaled = null;
            scaled = new OverwrittenValue(() => value, v =>
            {
                value = v;
                scaled.Reapply();
            });

            // Act
            scaled.SetFactor(1.5f);
            scaled.SetFactor(2f);
            var boosted = value;
            value = 4f;
            scaled.Reapply();
            var reapplied = value;
            scaled.SetFactor(1);

            // Assert
            Assert.AreEqual(20f, boosted);
            Assert.AreEqual(8f, reapplied);
            Assert.AreEqual(4f, value);
        }

        /// A defense station reduces the progress lost to attacks by 10%.
        [TestMethod]
        public void UpdateBaseCaptureProgress_WithDefenseStation_LosesTenPercentLessProgress() {
            // Arrange
            var attacked = Base("a", SpecialBaseType.None, 1);
            attacked.FightMode = CaptureBaseFightMode.Defending;
            attacked.CaptureProgress = 100;
            attacked.CurrentDominatingFaction = attacked.PreviousDominatingFaction = 2;
            var station = Base("station", SpecialBaseType.PlanetaryDefenseStation, 1);
            var manager = new CaptureBaseCaptureManager(new Mock<IApiGatewayProvider>().Object,
                new Mock<IGameStateAccessorProvider>().Object, new ModConfiguration());
            var bases = Planet(attacked, station);

            // Act
            for (var i = 0; i < 20; i++)
            {
                manager.UpdateBaseCaptureProgress(bases);
            }

            // Assert
            Assert.AreEqual(82, attacked.CaptureProgress);
        }

        /// The LCD draws a category icon for special bases without changing the node color.
        [TestMethod]
        public void Graph_SpecialBase_ShowsCategoryIconAndKeepsNodeColor() {
            // Arrange
            var special = Base("Bob-capture-base-Ground-1", SpecialBaseType.MineralMine, 1);
            var snapshot = GraphSnapshotBuilder.Build(10, 1, new long[] { 10 }, name => new long[] { 10 },
                Planet(special), null, null);
            var view = new GraphViewState { Layer = GraphLayer.Ground, PlanetName = "Bob" };

            // Act
            var sprites = GraphSpriteBuilder.Build(snapshot, view, new Vector2(512, 512), Color.White);

            // Assert
            Assert.IsTrue(sprites.Any(s =>
                s.Data == GraphSpriteBuilder.GetCategoryIcon(SpecialBaseCategory.Production)));
            Assert.IsTrue(sprites.Any(s => s.Data == "Circle" && s.Color == GraphColors.Own));
        }
    }
}