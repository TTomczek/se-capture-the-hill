using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class LeaderboardReportTest
    {
        private const long Owner = 10;
        private static readonly string[] Names = { null, "delta", "Bravo", "alpha", "Own" };

        /// <summary>
        /// Factions are ordered by points, then name; zero-point and deleted factions are omitted,
        /// except the grid's faction which is listed without points.
        /// </summary>
        [TestMethod]
        public void ForRound_OrdersScoringFactionsAndAlwaysListsGridFaction() {
            var points = new Dictionary<long, int> { { 1, 5 }, { 2, 9 }, { 3, 5 }, { 5, 7 }, { 6, 0 } };

            var report = LeaderboardReport.ForRound(2, 100, points, 4,
                id => id < Names.Length ? Names[id] : id == 6 ? "Zero" : null);

            CollectionAssert.AreEqual(new[] { "Bravo: 9", "alpha: 5", "delta: 5", "Own: 0" },
                report.GetDisplayRows().ToArray());
            Assert.IsTrue(report.Entries.Single(e => e.IsGridFaction).FactionName == "Own");
        }

        private static LeaderboardReport Request(
            RoundState round,
            bool loadFailed = false
        ) {
            LeaderboardReport sentReport = null;
            var gateway = new Mock<IApiGatewayProvider>();
            gateway.Setup(g => g.TryGetPlayerFaction(Owner)).Returns(new CthFaction { FactionId = 4 });
            gateway.Setup(g => g.TryGetFactionById(4)).Returns(new CthFaction { FactionId = 4, Name = "Own" });
            gateway.Setup(g => g.SerializeToBinary(It.IsAny<LeaderboardReport>()))
                .Callback<LeaderboardReport>(r => sentReport = r).Returns(new byte[] { 1 });
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.HasLoadFailed).Returns(loadFailed);
            state.Setup(s => s.GetRoundState()).Returns(round);
            state.Setup(s => s.GetPointsPerFaction()).Returns(new Dictionary<long, int>());

            new GetLeaderboardRequestHandler(gateway.Object, state.Object,
                    new ModConfiguration { PointsForFactionToWin = 50 })
                .HandleMessage(gateway.Object,
                    new CthMessage(MessageType.GetLeaderboardReportRequest, Owner.ToString()), 555);

            gateway.Verify(g => g.SendMessageTo(NetworkChannels.ServerToClient,
                It.Is<CthMessage>(m => m.Type == MessageType.ShowLeaderboardReport), 555UL), Times.Once);
            return sentReport;
        }

        /// <summary>
        /// A panel request reports the active round, a ceasefire as no active round and a failed load as unavailable.
        /// </summary>
        [TestMethod]
        public void HandleMessage_PanelRequest_ReportsRoundStatus() {
            var active = Request(new RoundState { RoundNumber = 3 });
            var ceasefire = Request(new RoundState { RoundNumber = 3, CeasefireEndUtcTicks = 1 });
            var failed = Request(new RoundState { RoundNumber = 3 }, true);

            Assert.AreEqual(LeaderboardStatus.Ok, active.Status);
            Assert.AreEqual(Owner, active.OwnerIdentityId);
            Assert.AreEqual(3, active.RoundNumber);
            Assert.AreEqual(50, active.PointsToWin);
            Assert.AreEqual("Own", active.Entries.Single().FactionName);
            Assert.AreEqual(LeaderboardStatus.NoActiveRound, ceasefire.Status);
            Assert.AreEqual(LeaderboardStatus.Unavailable, failed.Status);
        }

        private static List<MySprite> Build(
            LeaderboardReport report,
            Vector2 size,
            RowScroller scroller = null,
            int frame = 0
        ) {
            return LeaderboardSpriteBuilder.Build(report, size, Color.White, scroller ?? new RowScroller(), frame,
                (text, scale) => text.Length * 18 * scale);
        }

        /// <summary>
        /// A round which has not started is inactive, a failing lookup is unavailable, a bad owner id is ignored.
        /// </summary>
        [TestMethod]
        public void HandleMessage_PanelRequest_HandlesUnstartedRoundAndFailures() {
            var unstarted = Request(new RoundState());
            var gateway = new Mock<IApiGatewayProvider>();
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.GetRoundState()).Throws(new InvalidOperationException());
            LeaderboardReport failed = null;
            gateway.Setup(g => g.SerializeToBinary(It.IsAny<LeaderboardReport>()))
                .Callback<LeaderboardReport>(r => failed = r).Returns(new byte[] { 1 });
            var handler = new GetLeaderboardRequestHandler(gateway.Object, state.Object, new ModConfiguration());

            handler.HandleMessage(gateway.Object,
                new CthMessage(MessageType.GetLeaderboardReportRequest, "x"), 555);
            handler.HandleMessage(gateway.Object,
                new CthMessage(MessageType.GetLeaderboardReportRequest, Owner.ToString()), 555);

            Assert.AreEqual(LeaderboardStatus.NoActiveRound, unstarted.Status);
            Assert.AreEqual(LeaderboardStatus.Unavailable, failed.Status);
            gateway.Verify(g => g.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()),
                Times.Once);
        }

        /// <summary>
        /// Long names are shortened to leave room for the points.
        /// </summary>
        [TestMethod]
        public void Build_WhenNameIsTooWide_ShortensIt() {
            var report = ReportWith(1);
            report.Entries[0].FactionName = new string('W', 100);

            var name = Texts(Build(report, new Vector2(512, 512))).Single(t => t.StartsWith("W"));

            StringAssert.EndsWith(name, "...");
            Assert.IsTrue(name.Length * 18 * 0.7f <= 512 - 30 - 2 * 18 * 0.7f);
        }

        /// <summary>
        /// On a short panel the layout shrinks so that a faction row is still inside the surface.
        /// </summary>
        [TestMethod]
        public void Build_OnShortPanel_KeepsAFactionRowVisible() {
            var row = Build(ReportWith(3), new Vector2(512, 64)).Single(s => s.Data == "F1");

            Assert.IsTrue(row.Position.Value.Y + 30 * row.RotationOrScale <= 64);
        }

        private static List<string> Texts(
            IEnumerable<MySprite> sprites
        ) {
            return sprites.Where(s => s.Type == SpriteType.TEXT).Select(s => s.Data).ToList();
        }

        private static LeaderboardReport ReportWith(
            int factions
        ) {
            return new LeaderboardReport
            {
                Status = LeaderboardStatus.Ok,
                RoundNumber = 1,
                PointsToWin = 100,
                Entries = Enumerable.Range(1, factions)
                    .Select(i => new LeaderboardEntry
                        { FactionName = "F" + i, Points = 100 - i, IsGridFaction = i == 4 })
                    .ToList()
            };
        }

        /// <summary>
        /// The top three names get medal colors and only the grid faction's name is drawn bold (twice).
        /// </summary>
        [TestMethod]
        public void Build_ColorsTopThreeAndBoldsGridFaction() {
            var sprites = Build(ReportWith(4), new Vector2(512, 512));

            var colors = new[] { "F1", "F2", "F3", "F4" }
                .Select(name => sprites.First(s => s.Data == name).Color.Value).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                LeaderboardSpriteBuilder.Gold, LeaderboardSpriteBuilder.Silver, LeaderboardSpriteBuilder.Bronze,
                Color.White
            }, colors);
            Assert.AreEqual(1, Texts(sprites).Count(t => t == "F1"));
            Assert.AreEqual(2, Texts(sprites).Count(t => t == "F4"));
        }

        /// <summary>
        /// Only the faction rows scroll when they do not fit below the divider; the header stays.
        /// </summary>
        [TestMethod]
        public void Build_WhenRowsOverflow_ScrollsOnlyFactionRows() {
            var report = ReportWith(5);
            var scroller = new RowScroller();
            var size = new Vector2(512, 160);

            var start = Texts(Build(report, size, scroller));
            var later = Texts(Build(report, size, scroller, 60));

            Assert.AreEqual(LeaderboardSpriteBuilder.HeadingText, later[0]);
            CollectionAssert.Contains(start, "F1");
            CollectionAssert.DoesNotContain(start, "F5");
            CollectionAssert.DoesNotContain(later, "F1");
            CollectionAssert.Contains(later, "F2");
        }

        /// <summary>
        /// Without an active round only the notice is shown; an active round without entries says so below
        /// the header.
        /// </summary>
        [TestMethod]
        public void Build_ShowsNoActiveRoundAndNoScoresNotices() {
            var size = new Vector2(512, 512);

            var inactive = Texts(Build(
                new LeaderboardReport { Status = LeaderboardStatus.NoActiveRound }, size));
            var empty = Texts(Build(ReportWith(0), size));

            CollectionAssert.AreEqual(new[] { LeaderboardReport.NoActiveRoundText }, inactive);
            CollectionAssert.AreEqual(new[]
            {
                LeaderboardSpriteBuilder.HeadingText, "Round: 1", "Points to win: 100", LeaderboardReport.NoScoresText
            }, empty);
        }
    }
}