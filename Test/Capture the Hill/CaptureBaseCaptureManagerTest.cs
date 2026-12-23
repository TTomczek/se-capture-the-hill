using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game.ModAPI;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class CaptureBaseCaptureManagerTest
    {
        private ModConfiguration _defaultConfiguration = new ModConfiguration(groundBaseCaptureTimeInSeconds: 3,
            atmosphereBaseCaptureTimeInSeconds: 5, spaceBaseCaptureTimeInSeconds: 10,
            pointsForFactionToWin: 5);

        [TestInitialize]
        public void ClassInitialize() {
            var loggerMock = new TestCthLogger();
            CthLogger.CthLoggerInstance = loggerMock;
        }

        /**
         * Test that when a base is unowned and being captured by a faction, the capture progress increases correctly, and the appropriate notifications are sent to the players in the dominating faction.
         */
        [TestMethod]
        public void TestCaptureProgressOfUnownedBase() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(m => m.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            CthPlayer player1 = new CthPlayer { SteamUserId = 1 };
            apiGatewayMock.Setup(m => m.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player1 });
            CthFaction faction1 = new CthFaction
            {
                FactionId = 1,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(m => m.TryGetFactionById(1)).Returns(faction1);

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 0,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 0,
                CaptureProgress = 0,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 0
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, base1.CaptureProgress); // Capture progress increased by 1
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Still unowned
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Should be set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being captured by faction 1
            Assert.AreEqual(1, base1.LastNotifiedFaction); // Notification sent to faction 1
            CthMessage expectedBeingAttackedMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\nTest Faction 1 is capturing {base1.BaseDisplayName}!\n");
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == expectedBeingAttackedMessage.Type &&
                    message.Data == expectedBeingAttackedMessage.Data),
                It.IsAny<ulong>()), Times.Once);
        }

        /**
         * Test that when a base is unowned and is completely captured by a faction, the capture progress reaches the maximum, and the appropriate notifications are sent to the players in the dominating faction.
         */
        [TestMethod]
        public void TestCapturingOfUnownedBase() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(m => m.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            CthPlayer player1 = new CthPlayer { SteamUserId = 1 };
            apiGatewayMock.Setup(m => m.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player1 });
            CthFaction faction1 = new CthFaction
            {
                FactionId = 2,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(m => m.TryGetFactionById(2)).Returns(faction1);

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 0,
                CurrentDominatingFaction = 2,
                PreviousDominatingFaction = 2,
                CaptureProgress = 4,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(5, base1.CaptureProgress); // Capture progress increased by
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Now owned by faction 2
            Assert.AreEqual(2, base1.PreviousDominatingFaction); // Should remain the same
            Assert.AreEqual(2, base1.CurrentDominatingFaction); // Still being captured
            Assert.AreEqual(CaptureBaseFightMode.Defending, base1.FightMode); // Now in defending mode
            CthMessage expectedBaseCapturedMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} has been captured by Test Faction 1!\n");
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == expectedBaseCapturedMessage.Type &&
                    message.Data == expectedBaseCapturedMessage.Data),
                It.IsAny<ulong>()), Times.Once);
        }

        /**
         * Test that when a base is already owned by a faction and is being captured by another faction, the capture progress updates correctly, and the appropriate notifications are sent to the players in the dominating faction.
         */
        [TestMethod]
        public void TestCaptureProgressOfOwnedBase() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(m => m.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            CthPlayer player1 = new CthPlayer { SteamUserId = 1 };
            apiGatewayMock.Setup(m => m.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player1 });
            CthFaction faction1 = new CthFaction
            {
                FactionId = 2,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(m => m.TryGetFactionById(2)).Returns(faction1);

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = 3,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(2, base1.CaptureProgress); // Capture progress decreased by 1
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Still owned by faction 2
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being attacked by faction 1
            CthMessage expectedBeingAttackedMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} is being attacked! Defend it!\n");
            apiGatewayMock.Verify(
                api => api.SendMessageTo(It.IsAny<ushort>(),
                    It.Is<CthMessage>(message =>
                        message.Type == expectedBeingAttackedMessage.Type &&
                        message.Data == expectedBeingAttackedMessage.Data), It.IsAny<ulong>()), Times.Never);
        }

        /**
         * Test that when a base is owned by a faction and there are no attackers, the capture progress remains unchanged, and no notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestCaptureProgressOfOwnedBaseWithNoAttackers() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 0,
                PreviousDominatingFaction = 2,
                CaptureProgress = 2,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(2, base1.CaptureProgress); // Capture progress remains the same
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Still owned by faction
            Assert.AreEqual(0, base1.PreviousDominatingFaction); // Previous dominating faction reset
            Assert.AreEqual(0, base1.CurrentDominatingFaction); // Still no attackers
        }

        /**
         * Test that when a base is owned by a faction and is being captured by another faction, the capture progress decreases correctly, and the appropriate notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestLossOfOwnedBase() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(m => m.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            CthFaction faction1 = new CthFaction
            {
                FactionId = 1,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(m => m.TryGetFactionById(2)).Returns(faction1);


            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = 1,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(0, base1.CaptureProgress); // Capture progress decreased to 0
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Now unowned
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Still set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being attacked by faction 1
            Assert.AreEqual(CaptureBaseFightMode.Attacking, base1.FightMode); // Now in attacking mode
            CthMessage expectedBaseLostMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} has been lost.\n");
            apiGatewayMock.Verify(
                api => api.SendMessageTo(NetworkChannels.ServerToClient,
                    It.Is<CthMessage>(msg =>
                        msg.Type == expectedBaseLostMessage.Type &&
                        msg.Data == expectedBaseLostMessage.Data), It.IsAny<ulong>()), Times.Once);
        }

        /**
         * Test that when a base is owned by a faction and there are no attackers, the capture progress remains unchanged, and no notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestNoChangeWhenNoOnePresent() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            apiGatewayMock.Setup(m => m.TryGetFactionById(It.IsAny<long>())).Returns(new CthFaction
            {
                FactionId = 2, Name = "Faction2",
                Members = new List<CthFactionMember> { new CthFactionMember { PlayerId = 1, IsLeader = true } }
            });

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Ground,
                CurrentOwningFaction = 1,
                CurrentDominatingFaction = 0,
                PreviousDominatingFaction = 2,
                CaptureProgress = 1,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, base1.CaptureProgress); // Capture progress remains the same
            Assert.AreEqual(1, base1.CurrentOwningFaction); // Not changed
            Assert.AreEqual(0, base1.PreviousDominatingFaction); // No previous dominating faction
            Assert.AreEqual(0, base1.CurrentDominatingFaction); // Still no attackers
            apiGatewayMock.Verify(
                api => api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()), Times.Never);
        }

        /**
         * Test that when a base is captured by faction a and then faction b, the capture progress resets to 0 and the appropriate notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestResetCaptureProgressWhenAttackersChange() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer>());
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            apiGatewayMock.Setup(m => m.TryGetFactionById(It.IsAny<long>())).Returns(new CthFaction
            {
                FactionId = 2, Name = "Faction2",
                Members = new List<CthFactionMember> { new CthFactionMember { PlayerId = 1, IsLeader = true } }
            });

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 0,
                CurrentDominatingFaction = 2,
                PreviousDominatingFaction = 1,
                CaptureProgress = 2,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 1
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(0, base1.CaptureProgress); // Capture progress reset to 0
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Still unowned
            Assert.AreEqual(2, base1.PreviousDominatingFaction); // Updated to current dominating faction
            Assert.AreEqual(2, base1.CurrentDominatingFaction); // Still being captured by faction 2
            apiGatewayMock.Verify(
                api => api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()), Times.Never);
        }

        /**
         * Test that a base gets neutral when the capture progress reaches 0, and the appropriate notifications are sent to the players in the previous owning faction.
         */
        [TestMethod]
        public void TestShouldHaveZeroCaptureProgressWhenChanging() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            CthPlayer player1 = new CthPlayer { SteamUserId = 1 };
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player1 });
            CthFaction faction1 = new CthFaction
            {
                FactionId = 1,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(api => api.TryGetFactionById(1)).Returns(faction1);
            CthFaction faction2 = new CthFaction
            {
                FactionId = 2,
                Tag = "TAG2",
                Name = "Test Faction 2",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1, IsLeader = true }
                }
            };
            apiGatewayMock.Setup(api => api.TryGetFactionById(2)).Returns(faction2);
            apiGatewayMock.Setup(api => api.TryGetSteamId(1)).Returns(1);

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Space,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = 1,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(0, base1.CaptureProgress); // Capture progress decreased to 0
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Now unowned
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Still set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being attacked by faction 1
            Assert.AreEqual(0, base1.LastNotifiedFaction);
            Assert.AreEqual(CaptureBaseFightMode.Attacking, base1.FightMode); // Now in attacking mode
            CthMessage expectedBaseLostMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} has been lost.\n");
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == expectedBaseLostMessage.Type && message.Data == expectedBaseLostMessage.Data),
                1), Times.Once);

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, base1.CaptureProgress); // Capture progress increased by 1
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Still unowned
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Should be set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being captured by faction 1
            Assert.AreEqual(1, base1.LastNotifiedFaction); // Notification sent to faction 1
            CthMessage expectedBeingAttackedMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\nTest Faction 1 is capturing {base1.BaseDisplayName}!\n");
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == expectedBeingAttackedMessage.Type &&
                    message.Data == expectedBeingAttackedMessage.Data),
                1), Times.Once);
        }

        /**
         * Test that when a null CaptureBaseData is present in the list, it is skipped and does not cause any exceptions or errors, and the valid CaptureBaseData is processed correctly.
         */
        [TestMethod]
        public void TestNullCaptureBaseData() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer>());

            CaptureBaseData validBaseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 0,
                CurrentDominatingFaction = 2,
                PreviousDominatingFaction = 0,
                CaptureProgress = 0,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 0
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { null, validBaseData }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, validBaseData.CaptureProgress);
        }

        /**
         * Test that when a base is already fully captured by the dominating faction, the capture progress remains unchanged, and no notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestNoCaptureProgressWhenAlreadyFullyCaptured() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 2,
                PreviousDominatingFaction = 2,
                CaptureProgress = 5,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(5, base1.CaptureProgress); // Capture progress remains at the configured maximum
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Still owned by faction
            Assert.AreEqual(2, base1.PreviousDominatingFaction); // Should remain the same
            Assert.AreEqual(2, base1.CurrentDominatingFaction); // Dominating faction remains the owner
            Assert.AreEqual(CaptureBaseFightMode.Defending, base1.FightMode); // Still in defending mode
        }

        /**
         * Test that when a base is owned by a faction and is being attacked by another faction, the appropriate notifications are sent to the players in the owning faction when the base is under attack.
         */
        [TestMethod]
        public void TestShouldNotifyWhenAttackedAfterCapture() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            List<CthFactionMember> members2 = new List<CthFactionMember>
            {
                new CthFactionMember { PlayerId = 1, IsLeader = true },
                new CthFactionMember { PlayerId = 2 }
            };
            CthFaction faction2 = new CthFaction
            {
                FactionId = 2,
                Tag = "TAG",
                Name = "Test Faction",
                Members = members2
            };
            apiGatewayMock.Setup(api => api.TryGetFactionById(2)).Returns(faction2);
            List<CthFactionMember> members1 = new List<CthFactionMember>
            {
                new CthFactionMember { PlayerId = 3, IsLeader = true },
                new CthFactionMember { PlayerId = 4 }
            };
            CthFaction faction1 = new CthFaction
            {
                FactionId = 1,
                Tag = "TAG1",
                Name = "Test Faction 1",
                Members = members1
            };
            apiGatewayMock.Setup(api => api.TryGetFactionById(1)).Returns(faction1);
            apiGatewayMock.Setup(api => api.TryGetSteamId(It.IsAny<long>()))
                .Returns((long identityId) => (ulong)identityId);

            var base1 = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                PlanetName = "PlanetA",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 2,
                CaptureProgress = 5,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };

            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData> { base1 }
                }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(4, base1.CaptureProgress); // Capture progress decreased by 1
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Still owned by faction
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being attacked by faction 1

            CthMessage expectedMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} is being attacked! Defend it!\n");
            apiGatewayMock.Verify(api =>
                    api.SendMessageTo(NetworkChannels.ServerToClient,
                        It.Is<CthMessage>(message =>
                            message.Type == expectedMessage.Type && message.Data == expectedMessage.Data),
                        1),
                Times.Once);
        }

        /**
         * Test that when a planet is fully owned by a faction, the appropriate points are awarded to that faction during the UpdatePoints method.
         */
        [TestMethod]
        public void UpdatePoints_AwardsPointsForEveryFullyOwnedPlanet() {
            // Arrange
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                },
                {
                    "PlanetB", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetB", "BaseB", "Base B", "Base B", CaptureBaseType.Ground,
                            currentOwningFaction: 2)
                    }
                }
            };
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(basesPerPlanet);
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero),
                new CthPlanetInfo("PlanetB", 5000, Vector3D.Zero)
            });

            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(1, 5, _defaultConfiguration), Times.Once);
            state.Verify(s => s.AddPointsToFaction(2, 5, _defaultConfiguration), Times.Once);
        }

        /**
         * Test that when a planet has a null base, it is ignored in the calculation of planet dominance, and the faction with the most bases receives the appropriate points during the UpdatePoints method.
         */
        [TestMethod]
        public void UpdatePoints_IgnoresNullBasesWhenCalculatingPlanetDominance() {
            // Arrange
            ModConfiguration configuration = new ModConfiguration(groundBaseCaptureTimeInSeconds: 3,
                atmosphereBaseCaptureTimeInSeconds: 5, spaceBaseCaptureTimeInSeconds: 10,
                pointsForFactionToWin: 5);
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA1", "Base A1", "Base A1", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA2", "Base A2", "Base A2", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA3", "Base A3", "Base A3", CaptureBaseType.Ground,
                            currentOwningFaction: 2),
                        null
                    }
                }
            };
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(basesPerPlanet);
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });

            var manager =
                new CaptureBaseCaptureManager(apiGateway.Object, state.Object, configuration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(1, 1, configuration),
                Times.Once);
            state.Verify(s => s.AddPointsToFaction(2, It.IsAny<int>(), It.IsAny<ModConfiguration>()), Times.Never);
        }

        /**
         * Test that when a planet has a tie in base ownership between factions, no dominance points are awarded to any faction during the UpdatePoints method.
         */
        [TestMethod]
        public void UpdatePoints_WhenBaseCountsAreTied_DoesNotAwardPlanetDominancePoints() {
            // Arrange
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA1", "Base A1", "Base A1", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA2", "Base A2", "Base A2", CaptureBaseType.Atmosphere,
                            currentOwningFaction: 2)
                    }
                }
            };
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(basesPerPlanet);
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(It.IsAny<long>(), It.IsAny<int>(),
                It.IsAny<ModConfiguration>()), Times.Never);
        }

        /**
         * Test that when a faction reaches the win threshold during the UpdatePoints method, the winner is recorded and a broadcast message is sent to all players.
         */
        [TestMethod]
        public void UpdatePoints_WhenOwnedPlanetReachesWinThreshold_SetsWinnerAndBroadcasts() {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 7)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int> { { 7, 5 } });
            state.Setup(s => s.GetRoundState()).Returns(new RoundState { RoundNumber = 1 });
            var player = new CthPlayer { SteamUserId = 123 };
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });
            apiGatewayMock.Setup(api => api.TryGetFactionById(7)).Returns(new CthFaction
            {
                FactionId = 7,
                Name = "Winning Faction"
            });
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player });
            apiGatewayMock.Setup(api => api.SendMessageTo(
                It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            var manager = new CaptureBaseCaptureManager(apiGatewayMock.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(7, 5, _defaultConfiguration), Times.Once);
            state.Verify(s => s.SetWinnerFactionId(7), Times.Once);
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data == "\n### Winning Faction wins round 1! ###\nPrize: 2000000 credits.\n"),
                123), Times.Once);
        }

        /**
         * Test that a planet without matching radius information is skipped rather than awarding points.
         */
        [TestMethod]
        public void UpdatePoints_WhenPlanetInformationIsMissing_DoesNotAwardPoints() {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>());
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(It.IsAny<long>(), It.IsAny<int>(),
                It.IsAny<ModConfiguration>()), Times.Never);
        }

        /**
         * Test that invalid planet radius data is skipped rather than awarding points.
         */
        [TestMethod]
        public void UpdatePoints_WhenPlanetRadiusIsInvalid_DoesNotAwardPoints() {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", float.NaN, Vector3D.Zero)
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(It.IsAny<long>(), It.IsAny<int>(),
                It.IsAny<ModConfiguration>()), Times.Never);
        }

        /**
         * Test that an invalid scoring setting is retried for administrators who connect after the first scoring cycle.
         */
        [TestMethod]
        public void UpdatePoints_WhenAdministratorJoinsLater_NotifiesThemAboutInvalidScoringSetting() {
            // Arrange
            var configuration = new ModConfiguration(smallPlanetFullControlPointsPerMinute: -1);
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });
            apiGateway.Setup(api => api.GetAdministrators()).Returns(new List<CthPlayer>());
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, configuration);
            apiGateway.Verify(api => api.GetAdministrators(), Times.Never);

            // Act
            manager.UpdatePoints();
            apiGateway.Setup(api => api.GetAdministrators()).Returns(new List<CthPlayer>
            {
                new CthPlayer { SteamUserId = 456 }
            });
            manager.UpdatePoints();

            // Assert
            apiGateway.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message => message.Data.Contains("SmallPlanetFullControlPointsPerMinute")),
                456), Times.Once);
        }

        /**
         * Test that size-category full-control settings award the configured default for the planet radius.
         */
        [TestMethod]
        [DataRow(5000, 5)]
        [DataRow(10000, 10)]
        [DataRow(15000, 10)]
        [DataRow(20000, 10)]
        [DataRow(20001, 15)]
        [DataRow(30000, 15)]
        [DataRow(40000, 15)]
        [DataRow(40001, 20)]
        [DataRow(50000, 20)]
        public void UpdatePoints_UsesSizeCategoryFullControlPoints(
            int radius,
            int expectedPoints
        ) {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", radius, Vector3D.Zero)
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(1, expectedPoints, _defaultConfiguration), Times.Once);
        }

        /**
         * Test that size-category plurality settings award the configured default for the planet radius.
         */
        [TestMethod]
        [DataRow(5000, 1)]
        [DataRow(15000, 2)]
        [DataRow(30000, 3)]
        [DataRow(50000, 4)]
        public void UpdatePoints_UsesSizeCategoryPluralityPoints(
            int radius,
            int expectedPoints
        ) {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA1", "Base A1", "Base A1", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA2", "Base A2", "Base A2", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA3", "Base A3", "Base A3", CaptureBaseType.Ground,
                            currentOwningFaction: 2)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", radius, Vector3D.Zero)
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, _defaultConfiguration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(1, expectedPoints, _defaultConfiguration), Times.Once);
        }

        /**
         * Test that a negative scoring setting uses its default value and notifies a connected administrator.
         */
        [TestMethod]
        public void UpdatePoints_WhenConfiguredPointsAreNegative_UsesDefaultAndNotifiesAdministrators() {
            // Arrange
            var configuration = new ModConfiguration(smallPlanetFullControlPointsPerMinute: -1);
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA", "Base A", "Base A", CaptureBaseType.Ground,
                            currentOwningFaction: 1)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });
            apiGateway.Setup(api => api.GetAdministrators()).Returns(new List<CthPlayer>
            {
                new CthPlayer { SteamUserId = 456 }
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, configuration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(1, 5, configuration), Times.Once);
            apiGateway.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message => message.Data.Contains("SmallPlanetFullControlPointsPerMinute") &&
                                             message.Data.Contains("using default 5")),
                456), Times.Once);
        }

        /**
         * Test that a zero-point plurality setting is valid and does not award points.
         */
        [TestMethod]
        public void UpdatePoints_WhenPluralityPointsAreZero_DoesNotAwardPoints() {
            // Arrange
            var configuration = new ModConfiguration(smallPlanetPluralityPointsPerMinute: 0);
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
            {
                {
                    "PlanetA", new List<CaptureBaseData>
                    {
                        new CaptureBaseData("PlanetA", "BaseA1", "Base A1", "Base A1", CaptureBaseType.Ground,
                            currentOwningFaction: 1),
                        new CaptureBaseData("PlanetA", "BaseA2", "Base A2", "Base A2", CaptureBaseType.Ground,
                            currentOwningFaction: 2)
                    }
                }
            });
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlanets()).Returns(new List<CthPlanetInfo>
            {
                new CthPlanetInfo("PlanetA", 5000, Vector3D.Zero)
            });
            var manager = new CaptureBaseCaptureManager(apiGateway.Object, state.Object, configuration);

            // Act
            manager.UpdatePoints();

            // Assert
            state.Verify(s => s.AddPointsToFaction(It.IsAny<long>(), It.IsAny<int>(),
                It.IsAny<ModConfiguration>()), Times.Never);
        }

        /**
         * Test that when the PrintLeaderboard method is called and there are existing scores, the leaderboard is sent to all players with the scores ordered by points and factions without a resolvable name are omitted.
         */
        [TestMethod]
        public void PrintLeaderboard_WhenScoresExist_SendsOrderedNamedFactionScoresToPlayers() {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>
            {
                { 1, 10 },
                { 2, 20 },
                { 3, 5 }
            });
            state.Setup(s => s.GetRoundState()).Returns(new RoundState { RoundNumber = 4 });

            var player = new CthPlayer { SteamUserId = 123 };
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.TryGetFactionById(1)).Returns(new CthFaction
            {
                FactionId = 1,
                Name = "First Faction"
            });
            apiGatewayMock.Setup(api => api.TryGetFactionById(2)).Returns(new CthFaction
            {
                FactionId = 2,
                Name = "Second Faction"
            });
            apiGatewayMock.Setup(api => api.TryGetFactionById(3)).Returns((CthFaction)null);
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player });
            apiGatewayMock.Setup(api => api.SendMessageTo(
                It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            var manager = new CaptureBaseCaptureManager(apiGatewayMock.Object, state.Object, _defaultConfiguration);

            // Act
            manager.PrintLeaderboard();

            // Assert
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data ==
                    "\n### Leaderboard ###\nRound: 4\nPoints to win: 5\n-------------------\n" +
                    "Second Faction: 20 points\nFirst Faction: 10 points\n"),
                123), Times.Once);
        }

        /**
         * Test that when the PrintLeaderboard method is called and there are no existing scores, an empty leaderboard message is sent to all players.
         */
        [TestMethod]
        public void PrintLeaderboard_WhenNoScoresExist_SendsEmptyLeaderboardToPlayers() {
            // Arrange
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());
            var player = new CthPlayer { SteamUserId = 123 };
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { player });
            apiGatewayMock.Setup(api => api.SendMessageTo(
                It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            var manager = new CaptureBaseCaptureManager(apiGatewayMock.Object, state.Object, _defaultConfiguration);

            // Act
            manager.PrintLeaderboard();

            // Assert
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data ==
                    "\n### Leaderboard ###\nRound: 0\nPoints to win: 5\n-------------------\nNo points scored yet.\n"),
                123), Times.Once);
        }

        /**
         * Test that when a base is one progress point below the required threshold for its type, the next update captures the base and updates the owning faction and fight mode accordingly.
         */
        [TestMethod]
        [DataRow(CaptureBaseType.Ground, 3)]
        [DataRow(CaptureBaseType.Atmosphere, 5)]
        [DataRow(CaptureBaseType.Space, 10)]
        public void UpdateBaseCaptureProgress_WhenOneBelowTypeThreshold_CapturesBase(
            CaptureBaseType captureBaseType,
            int requiredProgress
        ) {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer>());
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            var baseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                CaptureBaseType = captureBaseType,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = requiredProgress - 1,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 1
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                { "PlanetA", new List<CaptureBaseData> { baseData } }
            };

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(requiredProgress, baseData.CaptureProgress);
            Assert.AreEqual(1, baseData.CurrentOwningFaction);
            Assert.AreEqual(CaptureBaseFightMode.Defending, baseData.FightMode);
        }

        /**
         * Test that when a base is being captured by a faction and the last notified faction is the same as the current dominating faction, no duplicate capture messages are sent to the players in that faction.
         */
        [TestMethod]
        public void UpdateBaseCaptureProgress_WhenAttackerWasAlreadyNotified_DoesNotRepeatCaptureMessage() {
            // Arrange
            var apiGatewayMock = new Mock<IApiGatewayProvider>();
            apiGatewayMock.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer>());
            apiGatewayMock.Setup(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));

            var baseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                CaptureBaseType = CaptureBaseType.Ground,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = 0,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 1
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                { "PlanetA", new List<CaptureBaseData> { baseData } }
            };
            var manager =
                new CaptureBaseCaptureManager(apiGatewayMock.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration);

            // Act
            manager.UpdateBaseCaptureProgress(basesPerPlanet);
            manager.UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(2, baseData.CaptureProgress);
            apiGatewayMock.Verify(api =>
                api.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()), Times.Never);
        }

        /// <summary>
        /// An interruption on a neutral base clears partial progress so a later faction starts from zero.
        /// </summary>
        [TestMethod]
        public void UpdateBaseCaptureProgress_WhenNeutralCaptureIsInterrupted_ResetsProgressForNextFaction() {
            // Arrange
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer>());
            apiGateway.Setup(api => api.TryGetFactionById(2))
                .Returns(new CthFaction { FactionId = 2, Name = "Faction Two" });
            var baseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                CaptureBaseType = CaptureBaseType.Atmosphere,
                CurrentDominatingFaction = 0,
                PreviousDominatingFaction = 1,
                CaptureProgress = 2,
                FightMode = CaptureBaseFightMode.Attacking,
                LastNotifiedFaction = 1
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                { "PlanetA", new List<CaptureBaseData> { baseData } }
            };
            var manager = new CaptureBaseCaptureManager(apiGateway.Object,
                new Mock<IGameStateAccessorProvider>().Object, _defaultConfiguration);

            // Act
            manager.UpdateBaseCaptureProgress(basesPerPlanet);
            baseData.CurrentDominatingFaction = 2;
            manager.UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, baseData.CaptureProgress);
            Assert.AreEqual(2, baseData.PreviousDominatingFaction);
            Assert.AreEqual(2, baseData.LastNotifiedFaction);
        }

        /// <summary>
        /// Losing a base clears the prior capture announcement so its former owner is announced when recapturing.
        /// </summary>
        [TestMethod]
        public void UpdateBaseCaptureProgress_WhenFormerOwnerStartsRecapturing_AnnouncesNewCaptureAttempt() {
            // Arrange
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { new CthPlayer { SteamUserId = 300 } });
            apiGateway.Setup(api => api.TryGetFactionById(2))
                .Returns(new CthFaction
                {
                    FactionId = 2,
                    Name = "Former Owner",
                    Members = new List<CthFactionMember>
                    {
                        new CthFactionMember { PlayerId = 200, IsLeader = true }
                    }
                });
            apiGateway.Setup(api => api.TryGetSteamId(200)).Returns(200UL);
            apiGateway.Setup(api => api.SendMessageTo(
                It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            var baseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                CaptureBaseType = CaptureBaseType.Ground,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 1,
                CaptureProgress = 1,
                FightMode = CaptureBaseFightMode.Defending,
                LastNotifiedFaction = 2
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                { "PlanetA", new List<CaptureBaseData> { baseData } }
            };
            var manager = new CaptureBaseCaptureManager(apiGateway.Object,
                new Mock<IGameStateAccessorProvider>().Object, _defaultConfiguration);

            // Act: the base becomes neutral, then its former owner starts capturing it again.
            manager.UpdateBaseCaptureProgress(basesPerPlanet);
            baseData.CurrentDominatingFaction = 2;
            manager.UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(0, baseData.CurrentOwningFaction);
            Assert.AreEqual(0, baseData.CaptureProgress);
            Assert.AreEqual(2, baseData.LastNotifiedFaction);
            apiGateway.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data == "\nFormer Owner is capturing Alpha Base!\n"),
                300), Times.Once);
        }

        /// <summary>
        /// The defending faction receives an attack alert even when the attack immediately neutralizes the base.
        /// </summary>
        [TestMethod]
        public void UpdateBaseCaptureProgress_WhenAttackImmediatelyNeutralizesBase_NotifiesDefenderAndAllPlayers() {
            // Arrange
            var apiGateway = new Mock<IApiGatewayProvider>();
            apiGateway.Setup(api => api.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { new CthPlayer { SteamUserId = 300 } });
            apiGateway.Setup(api => api.TryGetFactionById(2))
                .Returns(new CthFaction
                {
                    FactionId = 2,
                    Members = new List<CthFactionMember>
                    {
                        new CthFactionMember { PlayerId = 200, IsLeader = true }
                    }
                });
            apiGateway.Setup(api => api.TryGetSteamId(200)).Returns(200UL);
            apiGateway.Setup(api => api.SendMessageTo(
                It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()));
            var baseData = new CaptureBaseData
            {
                BaseName = "Base1",
                BaseDisplayName = "Alpha Base",
                CaptureBaseType = CaptureBaseType.Ground,
                CurrentOwningFaction = 2,
                CurrentDominatingFaction = 1,
                PreviousDominatingFaction = 0,
                CaptureProgress = 1,
                FightMode = CaptureBaseFightMode.Defending
            };
            var basesPerPlanet = new Dictionary<string, List<CaptureBaseData>>
            {
                { "PlanetA", new List<CaptureBaseData> { baseData } }
            };

            // Act
            new CaptureBaseCaptureManager(apiGateway.Object, new Mock<IGameStateAccessorProvider>().Object,
                    _defaultConfiguration)
                .UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            apiGateway.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data == "\nAlpha Base is being attacked! Defend it!\n"),
                200), Times.Once);
            apiGateway.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == MessageType.ShowMessageToPlayer &&
                    message.Data == "\nAlpha Base has been lost.\n"),
                200), Times.Once);
        }
    }
}