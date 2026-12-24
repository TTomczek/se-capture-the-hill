using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game.ModAPI;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class EventHistoryTest
    {
        private Mock<IApiGatewayProvider> _api;
        private GameStateStore _store;
        private GameStateAccessor _state;
        private DateTime _now;

        [TestInitialize]
        public void Initialize() {
            CthLogger.CthLoggerInstance = new TestCthLogger();
            _now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            _store = new GameStateStore();
            _state = new GameStateAccessor(_store);
            _api = new Mock<IApiGatewayProvider>();
            _api.Setup(a => a.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>())).Returns(new List<CthPlayer>());
            _api.Setup(a => a.GetGrids()).Returns(new List<CthEntity>());
            _api.Setup(a => a.GetIdentityIds()).Returns(new List<long>());
            _api.Setup(a => a.TryGetFactionById(1)).Returns(new CthFaction
                { FactionId = 1, Name = "Red", Members = new List<CthFactionMember>() });
            _api.Setup(a => a.TryGetFactionById(2)).Returns(new CthFaction
                { FactionId = 2, Name = "Blue", Members = new List<CthFactionMember>() });
        }

        private List<string> EventTexts() {
            return _state.GetEvents().Select(e => e.Text).ToList();
        }

        private void AddEvents(
            int count
        ) {
            for (var i = 1; i <= count; i++)
            {
                _state.AddEvent(new GameEvent { UtcTicks = _now.AddMinutes(i).Ticks, Text = "Event " + i });
            }
        }

        private RoundService CreateRoundService(
            string ceasefireMinutes = "30"
        ) {
            var configuration = new ModConfiguration
                { CeasefireDurationMinutes = ceasefireMinutes, RoundPrizeCredits = "0" };
            return new RoundService(_api.Object, _state, configuration, () => { }, () => _now);
        }

        // The history keeps the latest 50 events and discards the oldest.
        [TestMethod]
        public void AddEvent_BeyondLimit_DiscardsOldest() {
            AddEvents(52);

            Assert.AreEqual(50, _state.GetEvents().Count);
            Assert.AreEqual("Event 3", _state.GetEvents().First().Text);
            Assert.AreEqual("Event 52", _state.GetEvents().Last().Text);
        }

        // Saves from before requirement 0017 deserialize without events.
        [TestMethod]
        public void GetEvents_OfOlderSave_IsEmptyAndRecords() {
            var older = new GameStateAccessor(new GameStateStore { Events = null });

            Assert.AreEqual(0, older.GetEvents().Count);
            older.AddEvent(new GameEvent { Text = "Event" });

            Assert.AreEqual(1, older.GetEvents().Count);
        }

        // Rows are newest first with a server-local time, limited to the requested count.
        [TestMethod]
        public void ForEvents_ListsNewestFirstWithLocalTime() {
            AddEvents(3);

            var rows = EventReport.ForEvents(_state.GetEvents(), 2).GetDisplayRows();

            var time = _now.AddMinutes(3).ToLocalTime().ToString("MM-dd HH:mm",
                CultureInfo.InvariantCulture);
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("Latest Events", rows[0]);
            Assert.AreEqual(time + " Event 3", rows[1]);
            StringAssert.EndsWith(rows[2], "Event 2");
        }

        // The chat command answers only the sender with the latest ten events.
        [TestMethod]
        public void EventsCommand_RepliesPrivatelyWithTenEvents() {
            AddEvents(12);

            new EventRequestHandler(_api.Object, _state).HandleMessage(_api.Object,
                new CthMessage(MessageType.GetEventsRequest, ""), 5);

            _api.Verify(a => a.SendMessageTo(NetworkChannels.ServerToClient,
                It.Is<CthMessage>(m => m.Type == MessageType.ShowMessageToPlayer &&
                                       m.Data.StartsWith("\nLatest Events\n") &&
                                       m.Data.Split('\n').Length == 12 && m.Data.Contains("Event 3") &&
                                       !m.Data.EndsWith("Event 2")), 5), Times.Once);
            _api.Verify(a => a.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()),
                Times.Once);
        }

        // Without events the reply shows the heading and a placeholder.
        [TestMethod]
        public void EventsCommand_WithoutEvents_SaysNoEventsYet() {
            new EventRequestHandler(_api.Object, _state).HandleMessage(_api.Object,
                new CthMessage(MessageType.GetEventsRequest, ""), 5);

            _api.Verify(a => a.SendMessageTo(NetworkChannels.ServerToClient,
                It.Is<CthMessage>(m => m.Data == "\nLatest Events\nNo events yet"), 5), Times.Once);
        }

        // A saved state which could not be read is reported as unavailable, not as an empty history.
        [TestMethod]
        public void EventsCommand_AfterFailedLoad_SaysUnavailable() {
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.HasLoadFailed).Returns(true);

            new EventRequestHandler(_api.Object, state.Object).HandleMessage(_api.Object,
                new CthMessage(MessageType.GetEventsRequest, ""), 5);

            _api.Verify(a => a.SendMessageTo(NetworkChannels.ServerToClient,
                It.Is<CthMessage>(m => m.Data == "\nEvents unavailable"), 5), Times.Once);
        }

        // A failing event history must not interrupt the gameplay which caused the event.
        [TestMethod]
        public void Record_WhenStoringFails_DoesNotThrow() {
            var state = new Mock<IGameStateAccessorProvider>();
            state.Setup(s => s.AddEvent(It.IsAny<GameEvent>())).Throws(new InvalidOperationException());

            new GameEventLog(state.Object).Record(() => "Event");

            state.Verify(s => s.AddEvent(It.IsAny<GameEvent>()), Times.Once);
        }

        // Panel requests receive the whole history for their owner; invalid owners are ignored.
        [TestMethod]
        public void EventPanelRequest_SendsWholeHistory() {
            AddEvents(12);
            EventReport sent = null;
            _api.Setup(a => a.SerializeToBinary(It.IsAny<EventReport>()))
                .Callback<EventReport>(report => sent = report).Returns(new byte[0]);
            var handler = new EventRequestHandler(_api.Object, _state);

            handler.HandleMessage(_api.Object, new CthMessage(MessageType.GetEventReportRequest, "x"), 5);
            handler.HandleMessage(_api.Object, new CthMessage(MessageType.GetEventReportRequest, "9"), 5);

            Assert.AreEqual(9, sent.OwnerIdentityId);
            Assert.AreEqual(12, sent.Events.Count);
            _api.Verify(a => a.SendMessageTo(NetworkChannels.ServerToClient,
                It.Is<CthMessage>(m => m.Type == MessageType.ShowEventReport), 5), Times.Once);
        }

        // The panel shows only complete events that fit, but cuts off a newest event that is too tall.
        [TestMethod]
        public void Fit_KeepsNewestCompleteEvents() {
            var rows = new[] { "Latest Events", "newest one", "a much longer older event", "old" };

            CollectionAssert.AreEqual(new[] { "Latest Events", "newest one" },
                EventRowLayout.Fit(rows, 13, 3));
            CollectionAssert.AreEqual(new[] { "Latest Events", "newest one" },
                EventRowLayout.Fit(new[] { "Latest Events", "newest one two" }, 13, 2));
        }

        // Round start, result and a positive ceasefire are recorded in order; updates add nothing.
        [TestMethod]
        public void Round_RecordsStartResultAndCeasefire() {
            var service = CreateRoundService();

            service.Start();
            service.EndRound(1);
            service.Update();
            _now = _now.AddMinutes(30);
            service.Update();

            CollectionAssert.AreEqual(new[]
            {
                "Round 1 started", "Round 1 won by Red", "Ceasefire after round 1 started (30 minutes)",
                "Ceasefire after round 1 ended", "Round 2 started"
            }, EventTexts());
        }

        // A draw with a zero-duration ceasefire records no ceasefire events.
        [TestMethod]
        public void Round_WithoutCeasefire_RecordsNoCeasefire() {
            var service = CreateRoundService("0");

            service.Start();
            service.EndRound(0);

            CollectionAssert.AreEqual(new[] { "Round 1 started", "Round 1 ended in a draw", "Round 2 started" },
                EventTexts());
        }

        // Attack starts, neutralization and capture are recorded once each, not per progress tick.
        [TestMethod]
        public void CaptureProgress_RecordsAttacksNeutralizationAndCapture() {
            var captureBase = new CaptureBaseData("Earth", "b", "Alpha", "Alpha", CaptureBaseType.Ground)
                { CurrentDominatingFaction = 1 };
            _state.AddBaseToPlanet(captureBase);
            var manager = new CaptureBaseCaptureManager(_api.Object, _state,
                new ModConfiguration(groundBaseCaptureTimeInSeconds: 3));

            Run(manager, 3);
            captureBase.CurrentDominatingFaction = 2;
            Run(manager, 3);

            CollectionAssert.AreEqual(new[]
            {
                "Red attacks Alpha", "Red captured Alpha", "Blue attacks Alpha of Red",
                "Alpha neutralized, lost by Red"
            }, EventTexts());

            // The attacker continues on the now neutral base, which is announced like any neutral capture.
            Run(manager, 3);
            CollectionAssert.AreEqual(new[] { "Blue attacks Alpha", "Blue captured Alpha" },
                EventTexts().Skip(4).ToArray());
        }

        private void Run(
            CaptureBaseCaptureManager manager,
            int seconds
        ) {
            for (var i = 0; i < seconds; i++)
            {
                manager.UpdateBaseCaptureProgress(_state.GetAllBasesPerPlanet());
            }
        }
    }
}