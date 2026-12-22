using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class BonusReportTest
    {
        private const ulong Steam = 555;
        private const long Player = 10;
        private const long Faction = 1;

        private static CaptureBaseData Base(
            string name,
            SpecialBaseType special,
            long owner = Faction
        ) {
            return new CaptureBaseData("A", name, name, name, CaptureBaseType.Ground, currentOwningFaction: owner)
                { SpecialBase = special };
        }

        private static Dictionary<string, List<CaptureBaseData>> Bases(
            params CaptureBaseData[] bases
        ) {
            return new Dictionary<string, List<CaptureBaseData>> { { "A", bases.ToList() } };
        }

        /// <summary>
        /// Own special bases are listed with signed contributions and stacked totals; other bases are ignored.
        /// </summary>
        [TestMethod]
        public void ForFaction_ListsOwnBasesAndAggregatedSignedTotals() {
            var report = BonusReport.ForFaction(Faction, Bases(
                Base("Mine 2", SpecialBaseType.MineralMine),
                Base("Mine 1", SpecialBaseType.MineralMine),
                Base("Station", SpecialBaseType.PlanetaryDefenseStation),
                Base("Enemy", SpecialBaseType.SolarFarm, 2),
                Base("Normal", SpecialBaseType.None)));

            CollectionAssert.AreEqual(new[]
            {
                "Mine 1", "  +5% mined resources",
                "Mine 2", "  +5% mined resources",
                "Station", "  -10% capture progress loss",
                "Total", "  +10% mined resources", "  -10% capture progress loss"
            }, report.GetDisplayRows().ToArray());
        }

        /// <summary>
        /// Missing bonuses, missing faction and missing data are distinguished.
        /// </summary>
        [TestMethod]
        public void GetDisplayRows_DistinguishesEmptyNoFactionAndUnavailable() {
            Assert.AreEqual(BonusReport.NoActiveBonusesText,
                BonusReport.ForFaction(Faction, Bases()).GetDisplayRows().Single());
            Assert.AreEqual(BonusReport.UnavailableText,
                BonusReport.ForFaction(Faction, null).GetDisplayRows().Single());
            Assert.AreEqual(BonusReport.JoinFactionText,
                new BonusReport { Status = BonusReportStatus.NoFaction }.GetDisplayRows().Single());
        }

        private static CthMessage Handle(
            CthMessage request,
            CthFaction faction,
            Action<Mock<IGameStateAccessorProvider>> setupState = null,
            Action<BonusReport> onReport = null
        ) {
            CthMessage sent = null;
            var gateway = new Mock<IApiGatewayProvider>();
            gateway.Setup(g => g.TryGetIdentityId(Steam)).Returns(Player);
            gateway.Setup(g => g.TryGetPlayerFaction(Player)).Returns(faction);
            gateway.Setup(g => g.TryGetPlayerFaction(20)).Returns(new CthFaction
                { FactionId = 2, Members = new List<CthFactionMember>() });
            gateway.Setup(g => g.SerializeToBinary(It.IsAny<BonusReport>()))
                .Callback<BonusReport>(r => onReport?.Invoke(r)).Returns(new byte[] { 1 });
            gateway.Setup(g => g.SendMessageTo(NetworkChannels.ServerToClient, It.IsAny<CthMessage>(), Steam))
                .Callback<ushort, CthMessage, ulong>((id, message, steam) => sent = message);
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetAllBasesPerPlanet())
                .Returns(Bases(Base("Mine", SpecialBaseType.MineralMine)));
            setupState?.Invoke(state);

            new BonusRequestHandler(gateway.Object, state.Object).HandleMessage(gateway.Object, request, Steam);
            return sent;
        }

        private static CthFaction OwnFaction() {
            return new CthFaction
                { FactionId = Faction, Members = new List<CthFactionMember>() };
        }

        /// <summary>
        /// The chat command is answered privately, including the no-faction and failure cases.
        /// </summary>
        [TestMethod]
        public void HandleMessage_ChatCommand_RepliesToSender() {
            var request = new CthMessage(MessageType.GetBonusesRequest, "");

            var ok = Handle(request, OwnFaction());
            var noFaction = Handle(request, null);
            var failed = Handle(request, OwnFaction(),
                state => state.Setup(s => s.GetAllBasesPerPlanet()).Throws(new InvalidOperationException()));

            Assert.AreEqual(MessageType.ShowMessageToPlayer, ok.Type);
            StringAssert.Contains(ok.Data, "+5% mined resources");
            StringAssert.Contains(noFaction.Data, BonusReport.JoinFactionText);
            StringAssert.Contains(failed.Data, BonusReport.UnavailableText);
        }

        /// <summary>
        /// A panel request returns the report of the grid owner, also to viewers of other factions.
        /// </summary>
        [TestMethod]
        public void HandleMessage_PanelRequest_AnswersAnyViewerWithOwnerReport() {
            BonusReport report = null;

            var sent = Handle(new CthMessage(MessageType.GetBonusReportRequest, "20"), OwnFaction(),
                onReport: r => report = r);

            Assert.AreEqual(MessageType.ShowBonusReport, sent.Type);
            Assert.AreEqual(20, report.OwnerIdentityId);
            Assert.AreEqual(BonusReportStatus.Ok, report.Status);
        }

        /// <summary>
        /// A failed collection or a failed save load is reported as unavailable, not as no bonuses.
        /// </summary>
        [TestMethod]
        public void HandleMessage_WhenDataCannotBeObtained_ReportsUnavailable() {
            var request = new CthMessage(MessageType.GetBonusReportRequest, Player.ToString());
            var reports = new List<BonusReport>();

            Handle(request, OwnFaction(),
                state => state.Setup(s => s.GetAllBasesPerPlanet()).Throws(new InvalidOperationException()),
                reports.Add);
            Handle(request, OwnFaction(), state => state.Setup(s => s.HasLoadFailed).Returns(true), reports.Add);

            CollectionAssert.AreEqual(new[] { BonusReportStatus.Unavailable, BonusReportStatus.Unavailable },
                reports.Select(r => r.Status).ToArray());
        }

        /// <summary>
        /// Unreadable payloads are ignored, so the panel keeps waiting instead of showing wrong data.
        /// </summary>
        [TestMethod]
        public void ShowBonusReportHandler_WithBadPayload_StoresNothing() {
            var cache = new BonusReportCache();
            cache.ShouldRequest(Player, 0);
            var gateway = new Mock<IApiGatewayProvider>();
            var handler = new ShowOwnerReportHandler<BonusReport>(MessageType.ShowBonusReport, cache, () => 0);

            handler.HandleMessage(gateway.Object, new CthMessage(MessageType.ShowBonusReport, "%"), 0);
            handler.HandleMessage(gateway.Object, new CthMessage(MessageType.ShowBonusReport, "AQID"), 0);

            Assert.IsNull(cache.Get(Player, 0));
        }

        /// <summary>
        /// Data is requested every 10 seconds; missing or outdated answers are reported as unavailable.
        /// </summary>
        [TestMethod]
        public void Cache_ThrottlesRequestsAndExpiresReports() {
            var cache = new BonusReportCache();

            Assert.IsTrue(cache.ShouldRequest(Player, 0));
            Assert.IsFalse(cache.ShouldRequest(Player, 599));
            Assert.IsTrue(cache.ShouldRequest(Player, 600));
            Assert.IsNull(cache.Get(Player, 300));
            Assert.AreEqual(BonusReportStatus.Unavailable, cache.Get(Player, 301).Status);

            cache.Store(new BonusReport { OwnerIdentityId = Player, Status = BonusReportStatus.Ok }, 600);

            Assert.AreEqual(BonusReportStatus.Ok, cache.Get(Player, 1500).Status);
            Assert.AreEqual(BonusReportStatus.Unavailable, cache.Get(Player, 1501).Status);

            // A panel which was not rendered for a while is loading again.
            Assert.IsTrue(cache.ShouldRequest(Player, 5000));
            Assert.IsNull(cache.Get(Player, 5000));
        }

        /// <summary>
        /// Malformed panel requests get no answer; a chat sender without identity is told data is unavailable.
        /// </summary>
        [TestMethod]
        public void HandleMessage_WithInvalidInput_DoesNotReportBonuses() {
            var malformed = Handle(new CthMessage(MessageType.GetBonusReportRequest, "x"), OwnFaction());
            CthMessage unknown = null;
            var gateway = new Mock<IApiGatewayProvider>();
            gateway.Setup(g => g.SendMessageTo(NetworkChannels.ServerToClient, It.IsAny<CthMessage>(), Steam))
                .Callback<ushort, CthMessage, ulong>((id, message, steam) => unknown = message);

            new BonusRequestHandler(gateway.Object, new Mock<IGameStateAccessorProvider>().Object)
                .HandleMessage(gateway.Object, new CthMessage(MessageType.GetBonusesRequest, ""), Steam);

            Assert.IsNull(malformed);
            StringAssert.Contains(unknown.Data, BonusReport.UnavailableText);
        }

        /// <summary>
        /// Overflowing rows scroll one row per second and bounce; fitting rows stay.
        /// </summary>
        [TestMethod]
        public void RowScroller_BouncesOnlyWhenRowsOverflow() {
            var scroller = new RowScroller();

            var offsets = Enumerable.Range(0, 6).Select(second => scroller.GetOffset(5, 3, 100 + second * 60));

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1, 0, 1 }, offsets.ToArray());
            Assert.AreEqual(0, scroller.GetOffset(3, 3, 1000));
        }

        /// <summary>
        /// Long rows wrap at word boundaries and keep their indentation.
        /// </summary>
        [TestMethod]
        public void Wrap_SplitsLongRowsKeepingIndentation() {
            var rows = TextRowLayout.Wrap(new[] { "  +5% mined resources", "abcdefghijkl" }, 10);

            CollectionAssert.AreEqual(new[] { "  +5%", "  mined", "  resource", "  s", "abcdefghij", "kl" }, rows);
        }
    }
}