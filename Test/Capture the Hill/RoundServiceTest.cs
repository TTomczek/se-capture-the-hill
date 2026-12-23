using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRage.Game.ModAPI;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public sealed class RoundServiceTest
    {
        private Mock<IApiGatewayProvider> _api;
        private GameStateAccessor _state;
        private List<string> _messages;
        private Dictionary<long, long> _credited;
        private DateTime _now;
        private int _spawnCount;

        [TestInitialize]
        public void Initialize() {
            CthLogger.CthLoggerInstance = new TestCthLogger();
            _now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            _spawnCount = 0;
            _messages = new List<string>();
            _credited = new Dictionary<long, long>();
            _state = new GameStateAccessor(new GameStateStore());
            _api = new Mock<IApiGatewayProvider>();
            _api.Setup(a => a.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>()))
                .Returns(new List<CthPlayer> { new CthPlayer { SteamUserId = 1 } });
            _api.Setup(a => a.SendMessageTo(It.IsAny<ushort>(), It.IsAny<CthMessage>(), It.IsAny<ulong>()))
                .Callback<ushort, CthMessage, ulong>((id, message, player) => _messages.Add(message.Data));
            _api.Setup(a => a.TryGetSteamId(It.IsAny<long>())).Returns(1);
            _api.Setup(a => a.RequestChangeBalance(It.IsAny<long>(), It.IsAny<long>()))
                .Callback<long, long>(Credit);
            _api.Setup(a => a.GetGrids()).Returns(new List<CthEntity>());
            _api.Setup(a => a.GetIdentityIds()).Returns(new List<long>());
            _api.Setup(a => a.TryGetFactionById(7)).Returns(new CthFaction
            {
                FactionId = 7,
                Name = "Red",
                Members = new List<CthFactionMember>
                {
                    new CthFactionMember { PlayerId = 1 },
                    new CthFactionMember { PlayerId = 2, IsLeader = true },
                    new CthFactionMember { PlayerId = 3 }
                }
            });
        }

        private void Credit(
            long identityId,
            long amount
        ) {
            long current;
            _credited.TryGetValue(identityId, out current);
            _credited[identityId] = current + amount;
        }

        private RoundService CreateService(
            string ceasefireMinutes = "30",
            string prize = "100"
        ) {
            var configuration = new ModConfiguration
            {
                CeasefireDurationMinutes = ceasefireMinutes,
                RoundPrizeCredits = prize
            };
            return new RoundService(_api.Object, _state, configuration, () => _spawnCount++, () => _now);
        }

        private void AddOwnedSpecialBase(
            string name,
            long factionId
        ) {
            _state.AddBaseToPlanet(new CaptureBaseData("Earth", name, name, name, CaptureBaseType.Space)
            {
                CurrentOwningFaction = factionId,
                SpecialBase = SpecialBaseType.SolarFarm
            });
        }

        // Without saved round state, round 1 starts with fresh bases and no points.
        [TestMethod]
        public void Start_WithoutSavedRound_BeginsRoundOne() {
            _state.AddPointsToFaction(7, 10, new ModConfiguration());
            AddOwnedSpecialBase("Old", 7);

            CreateService().Start();

            Assert.AreEqual(1, _state.GetRoundState().RoundNumber);
            Assert.AreEqual(0, _state.GetPointsPerFaction().Count);
            Assert.AreEqual(0, _state.GetAllBasesPerPlanet().Count);
            _api.Verify(a => a.GetGrids(), Times.Once);
            Assert.AreEqual(1, _spawnCount);
        }

        // A saved active round keeps its number, points and bases.
        [TestMethod]
        public void Start_WithActiveRound_ResumesIt() {
            _state.GetRoundState().RoundNumber = 3;
            _state.AddPointsToFaction(7, 10, new ModConfiguration());
            AddOwnedSpecialBase("Kept", 7);

            CreateService().Start();

            Assert.AreEqual(3, _state.GetRoundState().RoundNumber);
            Assert.AreEqual(10, _state.GetPointsForFaction(7));
            Assert.AreEqual(1, _state.GetAllBasesPerPlanet().Count);
            _api.Verify(a => a.GetGrids(), Times.Never);
        }

        // A ceasefire that ran out while the server was offline starts the next round on restart.
        [TestMethod]
        public void Start_AfterCeasefireExpiredOffline_BeginsNextRound() {
            _state.GetRoundState().RoundNumber = 2;
            _state.GetRoundState().CeasefireEndUtcTicks = _now.AddMinutes(-1).Ticks;

            CreateService().Start();

            Assert.AreEqual(3, _state.GetRoundState().RoundNumber);
            Assert.IsTrue(CreateService().IsRoundActive);
        }

        // A running ceasefire survives a restart without spawning bases.
        [TestMethod]
        public void Start_DuringCeasefire_KeepsWaiting() {
            _state.GetRoundState().RoundNumber = 2;
            _state.GetRoundState().CeasefireEndUtcTicks = _now.AddMinutes(10).Ticks;

            var service = CreateService();
            service.Start();

            Assert.IsFalse(service.IsRoundActive);
            Assert.AreEqual(0, _spawnCount);
            StringAssert.Contains(service.GetCeasefireStatusText(), "Round 3 starts in 10 minutes");
        }

        // Round end removes bases, pays the split prize with the remainder to the leader and keeps winner bonuses.
        [TestMethod]
        public void EndRound_WithWinner_PaysPrizeAndRetainsOnlyWinnerBonuses() {
            var service = CreateService();
            service.Start();
            AddOwnedSpecialBase("Winner", 7);
            AddOwnedSpecialBase("Loser", 8);

            service.EndRound(7);

            Assert.IsFalse(service.IsRoundActive);
            Assert.AreEqual(0, _state.GetAllBasesPerPlanet().Count);
            Assert.AreEqual(33, _credited[1]);
            Assert.AreEqual(34, _credited[2]);
            Assert.AreEqual(33, _credited[3]);
            var bonuses = FactionBonuses.FromBases(BonusBases.Get(_state));
            Assert.IsTrue(bonuses.Get(7, SpecialBonusType.SolarPanelPower) > 0);
            Assert.AreEqual(0, bonuses.Get(8, SpecialBonusType.SolarPanelPower));
            Assert.AreEqual(1, _spawnCount);
        }

        [TestMethod]
        public void EndRound_WithDraw_AwardsNothingAndDropsBonuses() {
            var service = CreateService();
            service.Start();
            AddOwnedSpecialBase("Base", 7);

            service.EndRound(0);

            Assert.AreEqual(0, _credited.Count);
            Assert.AreEqual(0, _state.GetRoundState().RetainedBonusBases.Count);
            Assert.IsTrue(_messages.Any(m => m.Contains("draw")));
        }

        // The reminder is sent once, five minutes before the next round; afterwards bonuses are reset.
        [TestMethod]
        public void Update_DuringCeasefire_RemindsOnceThenStartsNextRound() {
            var service = CreateService();
            service.Start();
            AddOwnedSpecialBase("Winner", 7);
            service.EndRound(7);
            _messages.Clear();

            _now = _now.AddMinutes(24);
            service.Update();
            Assert.AreEqual(0, _messages.Count);
            _now = _now.AddMinutes(1);
            service.Update();
            service.Update();
            Assert.AreEqual(1, _messages.Count(m => m.Contains("Reminder") && m.Contains("5 minutes")));
            _now = _now.AddMinutes(5);
            service.Update();

            Assert.AreEqual(2, _state.GetRoundState().RoundNumber);
            Assert.AreEqual(0, _state.GetRoundState().RetainedBonusBases.Count);
            Assert.IsTrue(_messages.Any(m => m.Contains("Round 2 has begun")));
        }

        [TestMethod]
        public void EndRound_WithShortCeasefire_RemindsImmediatelyWithActualTime() {
            var service = CreateService("2");
            service.Start();

            service.EndRound(0);

            Assert.IsTrue(_messages.Any(m => m.Contains("Reminder") && m.Contains("2 minutes")));
        }

        // Zero and invalid durations start the next round at once without ceasefire messages.
        [TestMethod]
        [DataRow("0")]
        [DataRow("-5")]
        [DataRow("abc")]
        public void EndRound_WithoutCeasefire_StartsNextRoundImmediately(
            string minutes
        ) {
            var service = CreateService(minutes);
            service.Start();

            service.EndRound(7);

            Assert.AreEqual(2, _state.GetRoundState().RoundNumber);
            Assert.IsTrue(service.IsRoundActive);
            Assert.IsFalse(_messages.Any(m => m.Contains("Ceasefire") || m.Contains("Reminder")));
        }

        // Failed shares stay saved, are retried until credited and never credited twice.
        [TestMethod]
        public void Update_WithFailedPrizeShare_RetriesUntilCreditedOnce() {
            var fail = true;
            _api.Setup(a => a.TryGetSteamId(It.IsAny<long>()))
                .Returns<long>(id => fail && id == 1 ? 0UL : 1UL);
            var service = CreateService();
            service.Start();
            service.EndRound(7);
            Assert.AreEqual(33, _state.GetRoundState().PendingPrizeShares[1]);

            fail = false;
            var restarted = CreateService();
            restarted.Start();
            restarted.Start();

            Assert.AreEqual(33, _credited[1]);
            Assert.AreEqual(34, _credited[2]);
            Assert.AreEqual(0, _state.GetRoundState().PendingPrizeShares.Count);
        }

        // An online share only counts as paid if the balance actually increased.
        [TestMethod]
        [DataRow(true, 0)]
        [DataRow(false, 1)]
        public void EndRound_WithOnlineMember_VerifiesBalanceChange(
            bool balanceChanges,
            int expectedPending
        ) {
            _api.Setup(a => a.GetPlayers(It.IsAny<Func<IMyPlayer, bool>>())).Returns(new List<CthPlayer>
            {
                new CthPlayer
                {
                    IdentityId = 2,
                    GetBalance = () => balanceChanges && _credited.ContainsKey(2) ? _credited[2] : 0
                }
            });
            var service = CreateService();
            service.Start();

            service.EndRound(7);

            Assert.AreEqual(expectedPending, _state.GetRoundState().PendingPrizeShares.Count);
        }

        // Only capture base grids and their discovery markers are removed.
        [TestMethod]
        public void EndRound_RemovesOnlyCaptureBaseGridsAndMarkers() {
            var service = CreateService();
            service.Start();
            var closed = new List<string>();
            _api.Setup(a => a.GetGrids()).Returns(new List<CthEntity>
            {
                new CthEntity("Earth-capture-base-Ground-1", Vector3D.Zero, () => closed.Add("base")),
                new CthEntity("Miner", Vector3D.Zero, () => closed.Add("ship"))
            });
            const string baseName = "Earth Capture Base (Ground 1)";
            _api.Setup(a => a.GetIdentityIds()).Returns(new List<long> { 5 });
            _api.Setup(a => a.GetGpsList(5)).Returns(new List<CthGps>
            {
                new CthGps { Hash = 1, Name = baseName, Description = baseName },
                new CthGps { Hash = 2, Name = "Home", Description = "Home" }
            });

            service.EndRound(0);

            CollectionAssert.AreEqual(new[] { "base" }, closed);
            _api.Verify(a => a.RemoveGps(5, 1), Times.Once);
            _api.Verify(a => a.RemoveGps(It.IsAny<long>(), It.IsAny<int>()), Times.Once);
        }

        [TestMethod]
        [DataRow("", 2000000L)]
        [DataRow("0", 0L)]
        [DataRow("-1", 0L)]
        [DataRow("many", 0L)]
        public void RoundSettings_ResolvesPrize(
            string configured,
            long expected
        ) {
            var settings = new RoundSettings(new ModConfiguration { RoundPrizeCredits = configured });

            Assert.AreEqual(expected, settings.PrizeCredits);
        }

        // The highest total wins when several factions reach the threshold; equal totals are a draw.
        [TestMethod]
        [DataRow(12, 11, 7L)]
        [DataRow(12, 12, 0L)]
        public void UpdatePoints_WhenSeveralFactionsReachThreshold_DecidesByHighestTotal(
            int redPoints,
            int bluePoints,
            long expectedWinner
        ) {
            _api.Setup(a => a.TryGetFactionById(8)).Returns(new CthFaction { FactionId = 8, Name = "Blue" });
            var configuration = new ModConfiguration(pointsForFactionToWin: 10);
            var service = CreateService();
            service.Start();
            _state.AddPointsToFaction(8, bluePoints, configuration);
            _state.AddPointsToFaction(7, redPoints, configuration);

            new CaptureBaseCaptureManager(_api.Object, _state, configuration, service).UpdatePoints();

            Assert.IsFalse(service.IsRoundActive);
            Assert.AreEqual(expectedWinner, _state.GetWinnerFactionId());
        }
    }
}