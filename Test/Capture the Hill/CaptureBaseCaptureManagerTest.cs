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

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class CaptureBaseCaptureManagerTest
    {
        [TestInitialize]
        public void ClassInitialize()
        {
            ModConfiguration.Instance = new ModConfiguration(groundBaseCaptureTimeInSeconds: 3,
                atmosphereBaseCaptureTimeInSeconds: 5, spaceBaseCaptureTimeInSeconds: 10);
            var loggerMock = new TestCthLogger();
            CthLogger.CthLoggerInstance = loggerMock;
        }

        /**
         * Test that when a base is unowned and being captured by a faction, the capture progress increases correctly, and the appropriate notifications are sent to the players in the dominating faction.
         */
        [TestMethod]
        public void TestCaptureProgressOfUnownedBase()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestCapturingOfUnownedBase()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestCaptureProgressOfOwnedBase()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestCaptureProgressOfOwnedBaseWithNoAttackers()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestLossOfOwnedBase()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestNoChangeWhenNoOnePresent()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestResetCaptureProgressWhenAttackersChange()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestShouldHaveZeroCaptureProgressWhenChanging()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(0, base1.CaptureProgress); // Capture progress decreased to 0
            Assert.AreEqual(0, base1.CurrentOwningFaction); // Now unowned
            Assert.AreEqual(1, base1.PreviousDominatingFaction); // Still set to current dominating faction
            Assert.AreEqual(1, base1.CurrentDominatingFaction); // Still being attacked by faction 1
            Assert.AreEqual(2, base1.LastNotifiedFaction);
            Assert.AreEqual(CaptureBaseFightMode.Attacking, base1.FightMode); // Now in attacking mode
            CthMessage expectedBaseLostMessage = new CthMessage(MessageType.ShowMessageToPlayer,
                $"\n{base1.BaseDisplayName} has been lost.\n");
            apiGatewayMock.Verify(api => api.SendMessageTo(
                NetworkChannels.ServerToClient,
                It.Is<CthMessage>(message =>
                    message.Type == expectedBaseLostMessage.Type && message.Data == expectedBaseLostMessage.Data),
                1), Times.Once);

            // Act
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
        public void TestNullCaptureBaseData()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(1, validBaseData.CaptureProgress);
        }

        /**
         * Test that when a base is already fully captured by the dominating faction, the capture progress remains unchanged, and no notifications are sent to the players in the owning faction.
         */
        [TestMethod]
        public void TestNoCaptureProgressWhenAlreadyFullyCaptured()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

            // Assert
            Assert.AreEqual(3, base1.CaptureProgress); // Capture progress remains the same
            Assert.AreEqual(2, base1.CurrentOwningFaction); // Still owned by faction
            Assert.AreEqual(2, base1.PreviousDominatingFaction); // Should remain the same
            Assert.AreEqual(2, base1.CurrentDominatingFaction); // Still being captured by faction 2
            Assert.AreEqual(CaptureBaseFightMode.Defending, base1.FightMode); // Still in defending mode
        }

        /**
         * Test that when a base is owned by a faction and is being attacked by another faction, the appropriate notifications are sent to the players in the owning faction when the base is under attack.
         */
        [TestMethod]
        public void TestShouldNotifyWhenAttackedAfterCapture()
        {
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
            new CaptureBaseCaptureManager(apiGatewayMock.Object).UpdateBaseCaptureProgress(basesPerPlanet);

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
    }
}