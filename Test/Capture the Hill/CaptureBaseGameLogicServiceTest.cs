using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class CaptureBaseGameLogicServiceTest
    {
        /// <summary>
        /// Static grids are ignored and clear the current dominating faction.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenOnlyStaticGridsArePresent_ClearsDominatingFaction() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground, currentDominatingFaction: 2);
            var apiGateway = new Mock<IApiGatewayProvider>();
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object, new ModConfiguration());
            var staticGrid = CreateGrid(30, "Static Grid", true, new List<long> { 202 });
            var topGridLookupCount = 0;

            // Act
            service.CheckCapturing(new List<CthCubeGrid> { staticGrid }, entityId =>
            {
                topGridLookupCount++;
                return new List<long>();
            });

            // Assert
            Assert.AreEqual(0, topGridLookupCount);
            Assert.AreEqual(0L, captureBaseData.CurrentDominatingFaction);
            apiGateway.Verify(api => api.TryGetPlayerFaction(It.IsAny<long>()), Times.Never);
        }

        /// <summary>
        /// CheckCapturing rejects a missing top-grid lookup.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenTopGridLookupIsNull_ThrowsArgumentNullException() {
            // Arrange
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration());

            // Act and Assert
            try
            {
                service.CheckCapturing(new List<CthCubeGrid>(), null);
            }
            catch (ArgumentNullException)
            {
                return;
            }

            Assert.Fail("Expected a null top-grid lookup to throw an ArgumentNullException.");
        }

        /// <summary>
        /// Main grids contribute to dominance while static grids and attached top grids are ignored.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenMainGridIsOwned_SetsItsFactionAsDominating() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101))
                .Returns(new CthFaction { FactionId = 7, Name = "Faction Seven" });
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object, new ModConfiguration());
            var mainGrid = CreateGrid(10, "Main Grid", false, new List<long> { 101 });
            var attachedGrid = CreateGrid(20, "Attached Grid", false, new List<long> { 202 });
            var staticGrid = CreateGrid(30, "Static Grid", true, new List<long> { 303 });
            var checkedEntityIds = new List<long>();

            // Act
            service.CheckCapturing(new List<CthCubeGrid> { mainGrid, attachedGrid, staticGrid }, entityId =>
            {
                checkedEntityIds.Add(entityId);
                return new List<long> { attachedGrid.EntityId };
            });

            // Assert
            CollectionAssert.AreEqual(new List<long> { mainGrid.EntityId, attachedGrid.EntityId }, checkedEntityIds);
            Assert.AreEqual(7L, captureBaseData.CurrentDominatingFaction);
            apiGateway.Verify(api => api.TryGetPlayerFaction(101), Times.Once);
            apiGateway.Verify(api => api.TryGetPlayerFaction(202), Times.Never);
            apiGateway.Verify(api => api.TryGetPlayerFaction(303), Times.Never);
        }

        /// <summary>
        /// Large-grid dominance strength outweighs a greater number of small grids.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenFactionHasGreaterWeightedStrength_SetsItAsDominating() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101))
                .Returns(new CthFaction { FactionId = 1, Name = "Faction One" });
            apiGateway.Setup(api => api.TryGetPlayerFaction(102))
                .Returns(new CthFaction { FactionId = 1, Name = "Faction One" });
            apiGateway.Setup(api => api.TryGetPlayerFaction(201))
                .Returns(new CthFaction { FactionId = 2, Name = "Faction Two" });
            apiGateway.Setup(api => api.TryGetPlayerFaction(202))
                .Returns(new CthFaction { FactionId = 2, Name = "Faction Two" });
            apiGateway.Setup(api => api.TryGetPlayerFaction(203))
                .Returns(new CthFaction { FactionId = 2, Name = "Faction Two" });
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object,
                new ModConfiguration(dominanceStrengthLargeGrid: 2, dominanceStrengthSmallGrid: 1));
            var grids = new List<CthCubeGrid>
            {
                CreateGrid(10, "Large Grid One", false, new List<long> { 101 }, MyCubeSize.Large),
                CreateGrid(11, "Large Grid Two", false, new List<long> { 102 }, MyCubeSize.Large),
                CreateGrid(20, "Small Grid One", false, new List<long> { 201 }),
                CreateGrid(21, "Small Grid Two", false, new List<long> { 202 }),
                CreateGrid(22, "Small Grid Three", false, new List<long> { 203 })
            };

            // Act
            service.CheckCapturing(grids, entityId => new List<long>());

            // Assert
            Assert.AreEqual(1L, captureBaseData.CurrentDominatingFaction);
        }

        /// <summary>
        /// A faction that already owns the base is not treated as capturing it.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenOwningFactionDominates_ClearsDominatingFaction() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground, currentOwningFaction: 7, currentDominatingFaction: 9);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101))
                .Returns(new CthFaction { FactionId = 7, Name = "Faction Seven" });
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object, new ModConfiguration());

            // Act
            service.CheckCapturing(
                new List<CthCubeGrid> { CreateGrid(10, "Owned Grid", false, new List<long> { 101 }) },
                entityId => new List<long>());

            // Assert
            Assert.AreEqual(0L, captureBaseData.CurrentDominatingFaction);
        }

        /// <summary>
        /// An owner outside a faction receives the join-faction message instead of capture dominance.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenGridOwnerHasNoFaction_NotifiesOwnerToJoinFaction() {
            // Arrange
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetSteamId(101)).Returns(501UL);
            CthMessage sentMessage = null;
            ulong recipient = 0;
            apiGateway.Setup(api => api.SendMessageTo(
                    NetworkChannels.ServerToClient, It.IsAny<CthMessage>(), It.IsAny<ulong>()))
                .Callback<ushort, CthMessage, ulong>((channel, message, steamId) =>
                {
                    sentMessage = message;
                    recipient = steamId;
                });
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground);
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object, new ModConfiguration());

            // Act
            service.CheckCapturing(
                new List<CthCubeGrid> { CreateGrid(10, "Unfactioned Grid", false, new List<long> { 101 }) },
                entityId => new List<long>());

            // Assert
            Assert.AreEqual(501UL, recipient);
            Assert.IsNotNull(sentMessage);
            Assert.AreEqual(MessageType.ShowMessageToPlayer, sentMessage.Type);
            Assert.AreEqual("You need to join a faction to capture this.", sentMessage.Data);
            Assert.AreEqual(0L, captureBaseData.CurrentDominatingFaction);
        }

        /// <summary>
        /// When no players are in range, discovery records an empty player list and sends no GPS.
        /// </summary>
        [TestMethod]
        public void CheckPlayerDiscovery_WhenNoPlayersAreInRange_RecordsNoDiscoveries() {
            // Arrange
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetPlayersWhoDiscoveredBase("Capture Base"))
                .Returns(new List<long>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                gameState.Object,
                apiGateway.Object,
                new ModConfiguration());

            // Act
            service.CheckPlayerDiscovery(new List<CthCharacter>());

            // Assert
            apiGateway.Verify(api => api.AddGps(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<Vector3D>()),
                Times.Never);
            gameState.Verify(state => state.AddPlayersToBaseDiscovery(
                "Base",
                It.Is<List<long>>(playerIds => playerIds.Count == 0)), Times.Once);
        }

        /// <summary>
        /// New members of a discovered faction receive a GPS once, while known faction members do not.
        /// </summary>
        [TestMethod]
        public void CheckPlayerDiscovery_WhenFactionBroadcastEnabled_SendsGpsToUnknownFactionMembersOnce() {
            // Arrange
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetPlayersWhoDiscoveredBase("Capture Base"))
                .Returns(new List<long> { 103 });
            gameState.Setup(state => state.GetPlayersWhoDiscoveredBase("Base"))
                .Returns(new List<long> { 103 });
            var faction = new CthFaction
            {
                FactionId = 7,
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 101 },
                    new CthFactionMember { PlayerId = 102 },
                    new CthFactionMember { PlayerId = 103 },
                    new CthFactionMember { PlayerId = 104 }
                }
            };
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101)).Returns(faction);
            apiGateway.Setup(api => api.TryGetPlayerFaction(102)).Returns(faction);
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                gameState.Object,
                apiGateway.Object,
                new ModConfiguration(broadcastBaseDiscoveryToFaction: true));

            // Act
            service.CheckPlayerDiscovery(new List<CthCharacter>
            {
                new CthCharacter(false, true, 101),
                new CthCharacter(false, true, 102),
                new CthCharacter(false, true, 103),
                new CthCharacter(true, true, 104),
                new CthCharacter(false, false, 105)
            });

            // Assert
            apiGateway.Verify(api => api.AddGps(101, "Basic Base", It.IsAny<Vector3D>()), Times.Once);
            apiGateway.Verify(api => api.AddGps(102, "Basic Base", It.IsAny<Vector3D>()), Times.Once);
            apiGateway.Verify(api => api.AddGps(104, "Basic Base", It.IsAny<Vector3D>()), Times.Once);
            apiGateway.Verify(api => api.AddGps(103, It.IsAny<string>(), It.IsAny<Vector3D>()), Times.Never);
            apiGateway.Verify(api => api.AddGps(105, It.IsAny<string>(), It.IsAny<Vector3D>()), Times.Never);
            gameState.Verify(state => state.AddPlayersToBaseDiscovery(
                "Base",
                It.Is<List<long>>(playerIds => playerIds.Count == 3 &&
                                               playerIds.Contains(101) && playerIds.Contains(102) &&
                                               playerIds.Contains(104))), Times.Once);
        }

        /// <summary>
        /// Disabling faction broadcast sends a GPS only to each newly discovering player.
        /// </summary>
        [TestMethod]
        public void CheckPlayerDiscovery_WhenFactionBroadcastDisabled_SendsGpsToNewPlayersIndividually() {
            // Arrange
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetPlayersWhoDiscoveredBase("Capture Base"))
                .Returns(new List<long> { 102 });
            var apiGateway = new Mock<IApiGatewayProvider>();
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                gameState.Object,
                apiGateway.Object,
                new ModConfiguration(broadcastBaseDiscoveryToFaction: false),
                Mock.Of<ICthLogger>());

            // Act
            service.CheckPlayerDiscovery(new List<CthCharacter>
            {
                new CthCharacter(false, true, 101),
                new CthCharacter(false, true, 102)
            });

            // Assert
            apiGateway.Verify(api => api.AddGps(101, "Basic Base", It.IsAny<Vector3D>()), Times.Once);
            apiGateway.Verify(api => api.AddGps(102, It.IsAny<string>(), It.IsAny<Vector3D>()), Times.Never);
            gameState.Verify(state => state.AddPlayersToBaseDiscovery(
                "Base",
                It.Is<List<long>>(playerIds => playerIds.Count == 1 && playerIds[0] == 101)), Times.Once);
        }

        /// <summary>
        /// A player without a faction receives an individual GPS when faction broadcast is enabled.
        /// </summary>
        [TestMethod]
        public void CheckPlayerDiscovery_WhenPlayerHasNoFaction_SendsIndividualGps() {
            // Arrange
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetPlayersWhoDiscoveredBase("Capture Base"))
                .Returns(new List<long>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101)).Returns((CthFaction)null);
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                gameState.Object,
                apiGateway.Object,
                new ModConfiguration(broadcastBaseDiscoveryToFaction: true),
                Mock.Of<ICthLogger>());

            // Act
            service.CheckPlayerDiscovery(new List<CthCharacter> { new CthCharacter(false, true, 101) });

            // Assert
            apiGateway.Verify(api => api.AddGps(101, "Basic Base", It.IsAny<Vector3D>()), Times.Once);
            gameState.Verify(state => state.AddPlayersToBaseDiscovery(
                "Base",
                It.Is<List<long>>(playerIds => playerIds.Count == 1 && playerIds[0] == 101)), Times.Once);
        }

        /// <summary>
        /// Capture progress display updates every sixth call using the injected capture duration.
        /// </summary>
        [TestMethod]
        public void RunEvery10ThFrame_WhenCaptureProgressIsNonzero_UpdatesDisplayEverySixCalls() {
            // Arrange
            var displayNames = new List<string>();
            var captureBaseData = new CaptureBaseData(
                "Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground, captureProgress: 30);
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(), setDisplayNameOnMyGridObj: displayNames.Add);
            var service = CreateService(captureBaseData, captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(), Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration(groundBaseCaptureTimeInSeconds: 60));

            // Act
            for (var i = 0; i < 5; i++)
            {
                service.RunEvery10ThFrame();
            }

            // Assert
            Assert.AreEqual(0, displayNames.Count);

            // Act
            service.RunEvery10ThFrame();

            // Assert
            CollectionAssert.AreEqual(new List<string> { "Basic Base - Control: 50%" }, displayNames);
        }

        /// <summary>
        /// An owned base's progress display includes its faction tag and base display name.
        /// </summary>
        [TestMethod]
        public void RunEvery10ThFrame_WhenFactionOwnsBase_IncludesFactionTagInDisplay() {
            // Arrange
            var displayNames = new List<string>();
            var captureBaseData = new CaptureBaseData(
                "Planet", "Base", "Display Base", "Basic Base", CaptureBaseType.Ground,
                currentOwningFaction: 7, captureProgress: 30);
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(), setDisplayNameOnMyGridObj: displayNames.Add);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetFactionById(7))
                .Returns(new CthFaction { FactionId = 7, Tag = "TAG" });
            var service = CreateService(captureBaseData, captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(), apiGateway.Object,
                new ModConfiguration(groundBaseCaptureTimeInSeconds: 60));

            // Act
            for (var i = 0; i < 6; i++)
            {
                service.RunEvery10ThFrame();
            }

            // Assert
            CollectionAssert.AreEqual(new List<string> { "[TAG] - Display Base - Control: 50%" }, displayNames);
        }

        /// <summary>
        /// A zero capture progress does not update the grid display.
        /// </summary>
        [TestMethod]
        public void RunEvery10ThFrame_WhenCaptureProgressIsZero_DoesNotUpdateDisplay() {
            // Arrange
            var displayNames = new List<string>();
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(), setDisplayNameOnMyGridObj: displayNames.Add);
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration());

            // Act
            for (var i = 0; i < 12; i++)
            {
                service.RunEvery10ThFrame();
            }

            // Assert
            Assert.AreEqual(0, displayNames.Count);
        }

        /// <summary>
        /// A reactor with at least ten units of uranium receives no additional uranium.
        /// </summary>
        [TestMethod]
        public void CheckUranium_WhenInventoryHasAtLeastTenUnits_DoesNotAddMore() {
            // Arrange
            var addedAmounts = new List<long>();
            var inventory = new CthInventory(
                new List<CthPhysicalInventoryItem> { new CthPhysicalInventoryItem("Uranium", 10) },
                (amount, item) => addedAmounts.Add(amount));
            var reactor = new CthReactor("Reactor", inventory);
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration());

            // Act
            service.CheckUranium(new List<CthReactor> { reactor }, null);

            // Assert
            Assert.AreEqual(0, addedAmounts.Count);
            Assert.AreEqual(10L, inventory.Items[0].Amount);
        }

        /// <summary>
        /// A reactor with less than ten units of uranium receives ten additional units.
        /// </summary>
        [TestMethod]
        public void CheckUranium_WhenInventoryHasLessThanTenUnits_AddsTenUnits() {
            // Arrange
            var addedAmounts = new List<long>();
            var inventory = new CthInventory(
                new List<CthPhysicalInventoryItem>
                {
                    new CthPhysicalInventoryItem("Uranium", 4),
                    new CthPhysicalInventoryItem("Iron", 100)
                },
                (amount, item) => addedAmounts.Add(amount));
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration());

            // Act
            service.CheckUranium(
                new List<CthReactor> { new CthReactor("Reactor", inventory) },
                new MyObjectBuilder_Ingot());

            // Assert
            CollectionAssert.AreEqual(new List<long> { 10 }, addedAmounts);
            Assert.AreEqual(3, inventory.Items.Count);
            Assert.AreEqual(10L, inventory.Items[2].Amount);
        }

        /// <summary>
        /// A reactor without inventory does not prevent later reactors from receiving uranium.
        /// </summary>
        [TestMethod]
        public void CheckUranium_WhenReactorHasNoInventory_ContinuesToNextReactor() {
            // Arrange
            var addedAmounts = new List<long>();
            var laterInventory = new CthInventory(
                new List<CthPhysicalInventoryItem>(),
                (amount, item) => addedAmounts.Add(amount));
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                CreateGrid(1, "Capture Base", false),
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration(),
                Mock.Of<ICthLogger>());

            // Act
            service.CheckUranium(
                new List<CthReactor>
                {
                    new CthReactor("Unavailable Reactor", null),
                    new CthReactor("Reactor With Inventory", laterInventory)
                },
                new MyObjectBuilder_Ingot());

            // Assert
            CollectionAssert.AreEqual(new List<long> { 10 }, addedAmounts);
            Assert.AreEqual(1, laterInventory.Items.Count);
            Assert.AreEqual(10L, laterInventory.Items[0].Amount);
        }

        /// <summary>
        /// An unowned base clears LCD scripts and resets grid ownership.
        /// </summary>
        [TestMethod]
        public void SetFactionLogoToBaseLcds_WhenBaseIsUnowned_ClearsLcdAndGridOwnership() {
            // Arrange
            var ownerChanges = new List<long>();
            var contentTypes = new List<ContentType>();
            var scripts = new List<string>();
            var writtenText = new List<string>();
            var enabledValues = new List<bool>();
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(), changeGridOwnerOnMyGridObj: (playerId, shareMode) => ownerChanges.Add(playerId));
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground),
                captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(),
                Mock.Of<IApiGatewayProvider>(),
                new ModConfiguration());
            var lcd = new CthTextPanel(writtenText.Add, contentTypes.Add, scripts.Add, enabledValues.Add);

            // Act
            service.SetFactionLogoToBaseLcds(Mock.Of<IApiGatewayProvider>(), new List<CthTextPanel> { lcd });

            // Assert
            CollectionAssert.AreEqual(new List<long> { 0 }, ownerChanges);
            CollectionAssert.AreEqual(new List<string> { "" }, writtenText);
            CollectionAssert.AreEqual(new List<ContentType> { ContentType.TEXT_AND_IMAGE }, contentTypes);
            CollectionAssert.AreEqual(new List<string> { "" }, scripts);
            CollectionAssert.AreEqual(new List<bool> { true }, enabledValues);
        }

        /// <summary>
        /// An owned base assigns grid ownership to its faction leader and enables the faction icon script.
        /// </summary>
        [TestMethod]
        public void SetFactionLogoToBaseLcds_WhenFactionOwnsBase_UsesFactionLeaderAndScript() {
            // Arrange
            var ownerChanges = new List<Tuple<long, MyOwnershipShareModeEnum>>();
            var contentTypes = new List<ContentType>();
            var scripts = new List<string>();
            var writtenText = new List<string>();
            var enabledValues = new List<bool>();
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(),
                changeGridOwnerOnMyGridObj: (playerId, shareMode) =>
                    ownerChanges.Add(new Tuple<long, MyOwnershipShareModeEnum>(playerId, shareMode)));
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetFactionById(7))
                .Returns(new CthFaction
                {
                    FactionId = 7,
                    Members = new List<CthFactionMember>
                    {
                        new CthFactionMember { PlayerId = 101, IsLeader = true }
                    }
                });
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground,
                    currentOwningFaction: 7),
                captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(),
                apiGateway.Object,
                new ModConfiguration());
            var lcd = new CthTextPanel(writtenText.Add, contentTypes.Add, scripts.Add, enabledValues.Add);

            // Act
            service.SetFactionLogoToBaseLcds(apiGateway.Object, new List<CthTextPanel> { lcd });

            // Assert
            Assert.AreEqual(1, ownerChanges.Count);
            Assert.AreEqual(101L, ownerChanges[0].Item1);
            Assert.AreEqual(MyOwnershipShareModeEnum.Faction, ownerChanges[0].Item2);
            Assert.AreEqual(0, writtenText.Count);
            CollectionAssert.AreEqual(new List<ContentType> { ContentType.SCRIPT }, contentTypes);
            CollectionAssert.AreEqual(new List<string> { "TSS_FactionIcon" }, scripts);
            CollectionAssert.AreEqual(new List<bool> { true }, enabledValues);
        }

        /// <summary>
        /// With no marked LCDs, ownership and faction lookups are not performed.
        /// </summary>
        [TestMethod]
        public void SetFactionLogoToBaseLcds_WhenNoPanelsAreProvided_DoesNothing() {
            // Arrange
            var apiGateway = new Mock<IApiGatewayProvider>();
            var ownerChanges = new List<long>();
            var captureBaseGrid = new CthCubeGrid(new List<CthGridCube>(), "Capture Base", "Capture Base",
                new Vector3D(), changeGridOwnerOnMyGridObj: (playerId, shareMode) => ownerChanges.Add(playerId));
            var service = CreateService(
                new CaptureBaseData("Planet", "Base", "Base", "Base", CaptureBaseType.Ground,
                    currentOwningFaction: 7),
                captureBaseGrid,
                Mock.Of<IGameStateAccessorProvider>(),
                apiGateway.Object,
                new ModConfiguration());

            // Act
            service.SetFactionLogoToBaseLcds(apiGateway.Object, new List<CthTextPanel>());

            // Assert
            Assert.AreEqual(0, ownerChanges.Count);
            apiGateway.Verify(api => api.TryGetFactionById(It.IsAny<long>()), Times.Never);
        }

        /// <summary>
        /// A faction that cannot capture the base does not become dominating and its in-progress capture is reset.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenFactionLosesAccess_ResetsProgressAndDoesNotDominate() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Atmosphere, captureProgress: 50) { PreviousDominatingFaction = 7 };
            var service = CreateAccessService(captureBaseData, new Mock<IApiGatewayProvider>(), 7);

            // Act
            service.CheckCapturing(new List<CthCubeGrid> { CreateGrid(10, "Ship", false, new List<long> { 101 }) },
                id => new List<long>());

            // Assert
            Assert.AreEqual(0L, captureBaseData.CurrentDominatingFaction);
            Assert.AreEqual(0, captureBaseData.CaptureProgress);
            Assert.AreEqual(0L, captureBaseData.PreviousDominatingFaction);
        }

        /// <summary>
        /// An attacker blocked by the access rules restores the defending owner's full progress.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenAttackerLosesAccessOnOwnedBase_RestoresOwnerProgress() {
            // Arrange
            var configuration = new ModConfiguration();
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Atmosphere, currentOwningFaction: 3, captureProgress: 5,
                fightMode: CaptureBaseFightMode.Defending) { PreviousDominatingFaction = 7 };
            var service = CreateAccessService(captureBaseData, new Mock<IApiGatewayProvider>(), 7);

            // Act
            service.CheckCapturing(new List<CthCubeGrid> { CreateGrid(10, "Ship", false, new List<long> { 101 }) },
                id => new List<long>());

            // Assert
            Assert.AreEqual(
                ConfigByTypeHelper.GetCaptureTimeByBaseType(CaptureBaseType.Atmosphere, configuration),
                captureBaseData.CaptureProgress);
            Assert.AreEqual(0L, captureBaseData.CurrentDominatingFaction);
        }

        /// <summary>
        /// A blocked player is notified once per episode, again when the reason changes or after leaving range.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenFactionIsBlocked_NotifiesOncePerEpisode() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Atmosphere);
            var apiGateway = new Mock<IApiGatewayProvider>();
            var service = CreateAccessService(captureBaseData, apiGateway, 7);
            var ship = new List<CthCubeGrid> { CreateGrid(10, "Ship", false, new List<long> { 101 }) };

            // Act
            service.CheckCapturing(ship, id => new List<long>());
            service.CheckCapturing(ship, id => new List<long>());
            service.CheckCapturing(new List<CthCubeGrid>(), id => new List<long>());
            service.CheckCapturing(ship, id => new List<long>());

            // Assert
            apiGateway.Verify(api => api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), 555UL),
                Times.Exactly(2));
        }

        /// <summary>
        /// A faction that may capture the base is not notified and becomes dominating.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenFactionHasAccess_DominatesWithoutNotification() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Ground);
            var apiGateway = new Mock<IApiGatewayProvider>();
            var service = CreateAccessService(captureBaseData, apiGateway, 7);

            // Act
            service.CheckCapturing(new List<CthCubeGrid> { CreateGrid(10, "Ship", false, new List<long> { 101 }) },
                id => new List<long>());

            // Assert
            Assert.AreEqual(7L, captureBaseData.CurrentDominatingFaction);
            apiGateway.Verify(api => api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()),
                Times.Never);
        }

        /// <summary>
        /// A blocked faction with greater strength does not prevent an eligible faction from capturing.
        /// </summary>
        [TestMethod]
        public void CheckCapturing_WhenStrongerFactionIsBlocked_EligibleFactionDominates() {
            // Arrange
            var captureBaseData = new CaptureBaseData("Planet", "Base", "Base", "Base",
                CaptureBaseType.Atmosphere);
            var ownedGround = new CaptureBaseData("Planet", "Ground", "Ground", "Ground",
                CaptureBaseType.Ground, currentOwningFaction: 8);
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.TryGetPlayerFaction(101))
                .Returns(new CthFaction { FactionId = 7, Name = "Blocked" });
            apiGateway.Setup(api => api.TryGetPlayerFaction(102))
                .Returns(new CthFaction { FactionId = 8, Name = "Eligible" });
            apiGateway.Setup(api => api.TryGetSteamId(It.IsAny<long>())).Returns(555UL);
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>());
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetAllBasesPerPlanet()).Returns(
                new Dictionary<string, List<CaptureBaseData>>
                {
                    { "Planet", new List<CaptureBaseData> { captureBaseData, ownedGround } }
                });
            gameState.Setup(state => state.GetPlanetLinks()).Returns(new Dictionary<string, List<string>>());
            var service = CreateService(captureBaseData, CreateGrid(1, "Capture Base", false), gameState.Object,
                apiGateway.Object, new ModConfiguration());
            var ships = new List<CthCubeGrid>
            {
                CreateGrid(10, "Big", false, new List<long> { 101 }, MyCubeSize.Large),
                CreateGrid(11, "Small", false, new List<long> { 102 })
            };

            // Act
            service.CheckCapturing(ships, id => new List<long>());

            // Assert
            Assert.AreEqual(8L, captureBaseData.CurrentDominatingFaction);
        }

        private static CaptureBaseGameLogicService CreateAccessService(
            CaptureBaseData captureBaseData,
            Mock<IApiGatewayProvider> apiGateway,
            long shipFactionId
        ) {
            apiGateway.Setup(api => api.TryGetPlayerFaction(101))
                .Returns(new CthFaction { FactionId = shipFactionId, Name = "Ship Faction" });
            apiGateway.Setup(api => api.TryGetSteamId(101)).Returns(555UL);
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>());
            var gameState = new Mock<IGameStateAccessorProvider>();
            gameState.Setup(state => state.GetAllBasesPerPlanet()).Returns(
                new Dictionary<string, List<CaptureBaseData>>
                    { { "Planet", new List<CaptureBaseData> { captureBaseData } } });
            gameState.Setup(state => state.GetPlanetLinks()).Returns(new Dictionary<string, List<string>>());
            return CreateService(captureBaseData, CreateGrid(1, "Capture Base", false), gameState.Object,
                apiGateway.Object, new ModConfiguration());
        }

        private static CthCubeGrid CreateGrid(
            long entityId,
            string displayName,
            bool isStatic,
            List<long> ownerIds = null,
            MyCubeSize gridSize = MyCubeSize.Small
        ) {
            return new CthCubeGrid(new List<CthGridCube>(), displayName, displayName, new Vector3D(),
                isStatic, gridSize, ownerIds, entityId);
        }

        private static CaptureBaseGameLogicService CreateService(
            CaptureBaseData captureBaseData,
            CthCubeGrid captureBaseGrid,
            IGameStateAccessorProvider gameStateProvider,
            IApiGatewayProvider apiGatewayProvider,
            ModConfiguration modConfiguration,
            ICthLogger logger = null
        ) {
            return new CaptureBaseGameLogicService(captureBaseData, captureBaseGrid, gameStateProvider,
                apiGatewayProvider, modConfiguration, logger);
        }
    }
}