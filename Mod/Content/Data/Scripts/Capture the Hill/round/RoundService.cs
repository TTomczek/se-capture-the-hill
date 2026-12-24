using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round
{
    /// <summary>
    /// Server-side round loop (requirement 0013): active round, ceasefire, prize payout and the start of the next
    /// round. All times are real UTC time, so a ceasefire also runs while the server is offline.
    /// </summary>
    public class RoundService
    {
        private const int PrizeRetryIntervalUpdates = 60;
        private static readonly TimeSpan ReminderLeadTime = TimeSpan.FromMinutes(5);

        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly RoundSettings _settings;
        private readonly Action _spawnBases;
        private readonly Func<DateTime> _utcNow;
        private readonly GameEventLog _eventLog;
        private readonly HashSet<long> _reportedFailedShares = new HashSet<long>();
        private int _updatesSincePrizeRetry;

        public RoundService(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateProvider,
            ModConfiguration configuration,
            Action spawnBases,
            Func<DateTime> utcNow = null
        ) {
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateProvider = gameStateProvider;
            _settings = new RoundSettings(configuration);
            _spawnBases = spawnBases;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _eventLog = new GameEventLog(gameStateProvider, _utcNow);

            foreach (var issue in _settings.Issues.Values)
            {
                CthLogger.Warning(issue);
            }
        }

        public bool IsRoundActive
        {
            get
            {
                var state = _gameStateProvider.GetRoundState();
                return state == null || state.CeasefireEndUtcTicks == 0;
            }
        }

        public void Start() {
            var state = _gameStateProvider.GetRoundState();
            if (state.RoundNumber == 0)
            {
                StartNextRound();
            }
            else if (state.CeasefireEndUtcTicks == 0)
            {
                CthLogger.Info($"Resuming round {state.RoundNumber}.");
                SpawnBases();
            }
            else if (GetRemainingCeasefire(state) <= TimeSpan.Zero)
            {
                StartNextRound();
            }
            else
            {
                CthLogger.Info(
                    $"Resuming ceasefire after round {state.RoundNumber}, {FormatDuration(GetRemainingCeasefire(state))} remaining.");
            }

            PayPendingPrizes();
        }

        /// <summary>Expected to be called once per second.</summary>
        public void Update() {
            if (++_updatesSincePrizeRetry >= PrizeRetryIntervalUpdates)
            {
                PayPendingPrizes();
            }

            var state = _gameStateProvider.GetRoundState();
            if (state == null || state.CeasefireEndUtcTicks == 0)
            {
                return;
            }

            var remaining = GetRemainingCeasefire(state);
            if (remaining <= TimeSpan.Zero)
            {
                StartNextRound();
            }
            else if (!state.CeasefireReminderSent && remaining <= ReminderLeadTime)
            {
                SendReminder(state, remaining);
            }
        }

        /// <param name="winnerFactionId">The winning faction, or 0 for a draw.</param>
        public void EndRound(
            long winnerFactionId
        ) {
            var state = _gameStateProvider.GetRoundState();
            if (state == null || state.CeasefireEndUtcTicks != 0)
            {
                CthLogger.Warning($"Cannot end a round for faction {winnerFactionId}: no round is active.");
                return;
            }

            var duration = _settings.CeasefireDuration;
            var retainedBases = winnerFactionId != 0 && duration > TimeSpan.Zero
                ? GetSpecialBasesOf(winnerFactionId)
                : new List<CaptureBaseData>();

            // Leave the active round first so that a failure below cannot end the same round twice
            _gameStateProvider.SetWinnerFactionId(winnerFactionId);
            state.RetainedBonusBases = retainedBases;
            if (duration > TimeSpan.Zero)
            {
                state.CeasefireEndUtcTicks = _utcNow().Add(duration).Ticks;
                state.CeasefireReminderSent = false;
            }

            RemoveBases();
            CthLogger.Info($"Round {state.RoundNumber} ended, winning faction: {winnerFactionId}.");
            _eventLog.Record(() => winnerFactionId == 0
                ? $"Round {state.RoundNumber} ended in a draw"
                : $"Round {state.RoundNumber} won by {FactionUtils.GetFactionNameById(_apiGatewayProvider, winnerFactionId)}");
            if (duration > TimeSpan.Zero)
            {
                _eventLog.Record(() =>
                    $"Ceasefire after round {state.RoundNumber} started ({FormatDuration(duration)})");
            }

            AnnounceResult(state.RoundNumber, winnerFactionId);

            if (winnerFactionId != 0)
            {
                AwardPrize(winnerFactionId);
            }

            if (duration <= TimeSpan.Zero)
            {
                StartNextRound();
                return;
            }

            Broadcast(
                $"\nCeasefire for {FormatDuration(duration)}. The next round starts in {FormatDuration(duration)}.\n");
            if (duration <= ReminderLeadTime)
            {
                SendReminder(state, duration);
            }
        }

        /// <summary>Status text for joining players, or null if no ceasefire is running.</summary>
        public string GetCeasefireStatusText() {
            var state = _gameStateProvider.GetRoundState();
            if (state == null || state.CeasefireEndUtcTicks == 0)
            {
                return null;
            }

            var remaining = GetRemainingCeasefire(state);
            return remaining <= TimeSpan.Zero
                ? null
                : $"\nCeasefire in progress. Round {state.RoundNumber + 1} starts in {FormatDuration(remaining)}.\n";
        }

        private void StartNextRound() {
            var state = _gameStateProvider.GetRoundState();
            if (state.CeasefireEndUtcTicks != 0)
            {
                _eventLog.Record(() => $"Ceasefire after round {state.RoundNumber} ended");
            }

            state.RoundNumber++;
            state.CeasefireEndUtcTicks = 0;
            state.CeasefireReminderSent = false;
            state.RetainedBonusBases = new List<CaptureBaseData>();
            _gameStateProvider.GetPointsPerFaction().Clear();
            _gameStateProvider.SetWinnerFactionId(0);

            RemoveBases();
            SpawnBases();

            CthLogger.Info($"Round {state.RoundNumber} started.");
            _eventLog.Record(() => $"Round {state.RoundNumber} started");
            Broadcast($"\n### Round {state.RoundNumber} has begun! ###\n");
        }

        private TimeSpan GetRemainingCeasefire(
            RoundState state
        ) {
            return TimeSpan.FromTicks(state.CeasefireEndUtcTicks - _utcNow().Ticks);
        }

        private List<CaptureBaseData> GetSpecialBasesOf(
            long factionId
        ) {
            return _gameStateProvider.GetAllBasesPerPlanet().Values
                .Where(bases => bases != null)
                .SelectMany(bases => bases)
                .Where(b => b != null && b.CurrentOwningFaction == factionId &&
                            SpecialBaseCatalog.Find(b.SpecialBase) != null)
                .ToList();
        }

        private void RemoveBases() {
            try
            {
                RemoveBaseGrids();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to remove capture bases: {ex}");
            }

            try
            {
                RemoveBaseGps();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to remove capture base GPS markers: {ex}");
            }

            _gameStateProvider.GetAllBasesPerPlanet().Clear();
            _gameStateProvider.ClearBaseDiscoveries();
        }

        private void RemoveBaseGrids() {
            var baseGrids = _apiGatewayProvider.GetGrids()
                .Where(grid => grid.Name != null && grid.Name.Contains("-capture-base-"));
            foreach (var grid in baseGrids)
            {
                grid.Close();
            }
        }

        private void RemoveBaseGps() {
            foreach (var identityId in _apiGatewayProvider.GetIdentityIds())
            {
                // Discovery markers use the base display name as both name and description
                var markers = _apiGatewayProvider.GetGpsList(identityId)
                    .Where(gps => gps.Name != null && gps.Name == gps.Description &&
                                  gps.Name.Contains(" Capture Base ("));
                foreach (var gps in markers)
                {
                    _apiGatewayProvider.RemoveGps(identityId, gps.Hash);
                }
            }
        }

        private bool TryAddCredits(
            long identityId,
            long amount
        ) {
            var player = _apiGatewayProvider.GetPlayers(p => true).FirstOrDefault(p => p.IdentityId == identityId);
            if (player == null)
            {
                // The balance of offline players cannot be read; their account exists with their identity.
                if (_apiGatewayProvider.TryGetSteamId(identityId) == 0)
                {
                    return false;
                }

                _apiGatewayProvider.RequestChangeBalance(identityId, amount);
                return true;
            }

            var before = player.GetBalance();
            if (before == null)
            {
                return false;
            }

            _apiGatewayProvider.RequestChangeBalance(identityId, amount);
            return player.GetBalance() > before;
        }

        private void SpawnBases() {
            try
            {
                _spawnBases();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to spawn capture bases: {ex}");
            }
        }

        private void AnnounceResult(
            int roundNumber,
            long winnerFactionId
        ) {
            if (winnerFactionId == 0)
            {
                Broadcast($"\n### Round {roundNumber} ends in a draw! ###\n");
                return;
            }

            var name = TryGetFaction(winnerFactionId)?.Name ?? "N/A";
            var prize = _settings.PrizeCredits > 0 ? $"Prize: {_settings.PrizeCredits} credits.\n" : "";
            Broadcast($"\n### {name} wins round {roundNumber}! ###\n{prize}");
        }

        private CthFaction TryGetFaction(
            long factionId
        ) {
            try
            {
                return _apiGatewayProvider.TryGetFactionById(factionId);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to look up faction {factionId}: {ex}");
                return null;
            }
        }

        private void AwardPrize(
            long factionId
        ) {
            var prize = _settings.PrizeCredits;
            if (prize <= 0)
            {
                return;
            }

            var members = TryGetFaction(factionId)?.Members;
            if (members == null || members.Count == 0)
            {
                CthLogger.Error($"Cannot award {prize} credits: faction {factionId} has no members.");
                return;
            }

            var share = prize / members.Count;
            var leader = members.FirstOrDefault(m => m.IsLeader) ?? members[0];
            var pending = _gameStateProvider.GetRoundState().PendingPrizeShares;
            foreach (var member in members)
            {
                var amount = member == leader ? share + prize % members.Count : share;
                if (amount == 0)
                {
                    continue;
                }

                long owed;
                pending.TryGetValue(member.PlayerId, out owed);
                pending[member.PlayerId] = owed + amount;
            }

            PayPendingPrizes();
        }

        private void PayPendingPrizes() {
            _updatesSincePrizeRetry = 0;
            var pending = _gameStateProvider.GetRoundState()?.PendingPrizeShares;
            if (pending == null)
            {
                return;
            }

            foreach (var share in pending.ToList())
            {
                var credited = false;
                try
                {
                    credited = TryAddCredits(share.Key, share.Value);
                }
                catch (Exception ex)
                {
                    CthLogger.Error($"Failed to credit {share.Value} credits to player {share.Key}: {ex}");
                }

                if (credited)
                {
                    pending.Remove(share.Key);
                    _reportedFailedShares.Remove(share.Key);
                    CthLogger.Info($"Credited prize of {share.Value} credits to player {share.Key}.");
                }
                else if (_reportedFailedShares.Add(share.Key))
                {
                    CthLogger.Warning(
                        $"Could not credit {share.Value} credits to player {share.Key}; will retry.");
                }
            }
        }

        private void SendReminder(
            RoundState state,
            TimeSpan remaining
        ) {
            state.CeasefireReminderSent = true;
            Broadcast($"\nReminder: the next round starts in {FormatDuration(remaining)}.\n");
        }

        private void Broadcast(
            string message
        ) {
            try
            {
                SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider, message);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to announce round event: {ex}");
            }
        }

        private static string FormatDuration(
            TimeSpan duration
        ) {
            var totalSeconds = (long)Math.Ceiling(duration.TotalSeconds);
            var minutes = totalSeconds / 60;
            var seconds = totalSeconds % 60;
            var minutesText = minutes == 1 ? "1 minute" : $"{minutes} minutes";
            var secondsText = seconds == 1 ? "1 second" : $"{seconds} seconds";

            if (minutes == 0)
            {
                return secondsText;
            }

            return seconds == 0 ? minutesText : $"{minutesText} {secondsText}";
        }
    }
}