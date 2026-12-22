using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class CaptureProgressReportTest
    {
        private const ulong Steam = 555;
        private const long Player = 10;
        private const long Member = 11;
        private const long Faction = 1;

        private static CaptureBaseData Base(
            string name,
            int progress,
            long owner = 0,
            long dominating = 0
        ) {
            return new CaptureBaseData("A", name, name, name, CaptureBaseType.Ground, currentOwningFaction: owner,
                currentDominatingFaction: dominating, captureProgress: progress);
        }

        private static CaptureProgressReport Report(
            params CaptureBaseData[] bases
        ) {
            var configuration = new ModConfiguration { GroundBaseCaptureTimeInSeconds = 3000 };
            return CaptureProgressReport.ForFaction(Faction, new[] { Player }, name => new[] { Player },
                new Dictionary<string, List<CaptureBaseData>> { { "A", bases.ToList() } }, configuration);
        }

        /// <summary>
        /// Owned bases come first, both groups are sorted by name, and the action depends only on ownership.
        /// </summary>
        [TestMethod]
        public void ForFaction_ListsOwnedBasesFirstThenByName() {
            var report = Report(
                Base("delta", 1500, 2, Faction),
                Base("Charlie", 3000, Faction),
                Base("Bravo", 1000, 0, 2),
                Base("alpha", 1500, Faction, 2));

            CollectionAssert.AreEqual(new[]
            {
                "Defend alpha: 50.0%",
                "Defend Charlie: 100.0%",
                "Attack Bravo: 33.3%",
                "Attack delta: 50.0%"
            }, report.GetDisplayRows().ToArray());
        }

        /// <summary>
        /// A meter which displays as 0.0% is shown as not captured, even while a faction is in range.
        /// </summary>
        [TestMethod]
        public void ForFaction_WithEmptyMeter_ShowsNotCaptured() {
            var report = Report(Base("Empty", 0, 0, 2), Base("Tiny", 1));

            CollectionAssert.AreEqual(new[] { "Attack Empty: Not captured", "Attack Tiny: Not captured" },
                report.GetDisplayRows().ToArray());
        }

        private static CthMessage Handle(
            CthMessage request,
            bool hasFaction = true,
            bool broadcast = true,
            bool loadFailed = false,
            Action<CaptureProgressReport> onReport = null
        ) {
            CthMessage sent = null;
            var faction = new CthFaction
            {
                FactionId = Faction,
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = Player },
                    new CthFactionMember { PlayerId = Member }
                }
            };
            var gateway = new Mock<IApiGatewayProvider>();
            gateway.Setup(g => g.TryGetIdentityId(Steam)).Returns(Player);
            gateway.Setup(g => g.TryGetPlayerFaction(Player)).Returns(hasFaction ? faction : null);
            gateway.Setup(g => g.SerializeToBinary(It.IsAny<CaptureProgressReport>()))
                .Callback<CaptureProgressReport>(r => onReport?.Invoke(r)).Returns(new byte[] { 1 });
            gateway.Setup(g => g.SendMessageTo(NetworkChannels.ServerToClient, It.IsAny<CthMessage>(), Steam))
                .Callback<ushort, CthMessage, ulong>((id, message, steam) => sent = message);

            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.HasLoadFailed).Returns(loadFailed);
            state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
                { { "A", new List<CaptureBaseData> { Base("Mine", 0), Base("Shared", 0), Base("Hidden", 0) } } });
            state.Setup(s => s.GetPlayersWhoDiscoveredBase("Mine")).Returns(new List<long> { Player });
            state.Setup(s => s.GetPlayersWhoDiscoveredBase("Shared")).Returns(new List<long> { Member });
            state.Setup(s => s.GetPlayersWhoDiscoveredBase("Hidden")).Returns(new List<long> { 99 });

            new CaptureProgressRequestHandler(gateway.Object, state.Object,
                    new ModConfiguration { BroadcastBaseDiscoveryToFaction = broadcast })
                .HandleMessage(gateway.Object, request, Steam);
            return sent;
        }

        /// <summary>
        /// The chat command privately lists known bases in one message; member discoveries count only if broadcast.
        /// </summary>
        [TestMethod]
        public void HandleMessage_ChatCommand_ListsKnownBases() {
            var request = new CthMessage(MessageType.GetCaptureProgressRequest, "");

            var shared = Handle(request);
            var individual = Handle(request, broadcast: false);

            Assert.AreEqual(MessageType.ShowMessageToPlayer, shared.Type);
            Assert.AreEqual("\nAttack Mine: Not captured\nAttack Shared: Not captured", shared.Data);
            Assert.AreEqual("\nAttack Mine: Not captured", individual.Data);
        }

        /// <summary>
        /// Missing faction, unreadable save and no known bases are distinguished.
        /// </summary>
        [TestMethod]
        public void HandleMessage_DistinguishesNoFactionUnavailableAndNoBases() {
            var request = new CthMessage(MessageType.GetCaptureProgressRequest, "");

            var noFaction = Handle(request, hasFaction: false);
            var failed = Handle(request, loadFailed: true);

            StringAssert.Contains(noFaction.Data, CaptureProgressReport.JoinFactionText);
            StringAssert.Contains(failed.Data, CaptureProgressReport.UnavailableText);
            Assert.AreEqual(CaptureProgressReport.NoKnownBasesText, Report().GetDisplayRows().Single());
        }

        /// <summary>
        /// A panel request returns the report of the grid owner; a malformed one gets no answer.
        /// </summary>
        [TestMethod]
        public void HandleMessage_PanelRequest_AnswersWithOwnerReport() {
            CaptureProgressReport report = null;

            var sent = Handle(new CthMessage(MessageType.GetCaptureProgressReportRequest, Player.ToString()),
                onReport: r => report = r);
            var malformed = Handle(new CthMessage(MessageType.GetCaptureProgressReportRequest, "x"));

            Assert.AreEqual(MessageType.ShowCaptureProgressReport, sent.Type);
            Assert.AreEqual(Player, report.OwnerIdentityId);
            Assert.AreEqual(2, report.Rows.Count);
            Assert.IsNull(malformed);
        }
    }
}