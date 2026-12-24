using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill
{
    public class CaptureBaseCaptureManager : ICaptureBaseCaptureManager
    {
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly ModConfiguration _configuration;
        private readonly PlanetSizeSettings _planetSizeSettings;
        private readonly HashSet<string> _reportedMissingPlanets = new HashSet<string>();

        private readonly Dictionary<string, string> _invalidScoringSettingWarnings =
            new Dictionary<string, string>();

        private readonly Dictionary<string, HashSet<ulong>> _notifiedInvalidPointSettings =
            new Dictionary<string, HashSet<ulong>>();

        private readonly HashSet<string> _reportedNotificationFailures = new HashSet<string>();
        private bool _administratorLookupFailureLogged;
        private readonly RoundService _roundService;
        private readonly GameEventLog _eventLog;

        public CaptureBaseCaptureManager(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateProvider,
            ModConfiguration configuration,
            RoundService roundService = null
        ) {
            _roundService = roundService ??
                            new RoundService(apiGatewayProvider, gameStateProvider, configuration, () => { });
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateProvider = gameStateProvider;
            _configuration = configuration;
            _eventLog = new GameEventLog(gameStateProvider);
            _planetSizeSettings = new PlanetSizeSettings(configuration);
            foreach (var issue in _planetSizeSettings.Issues)
            {
                _invalidScoringSettingWarnings[issue.Key] = issue.Value;
            }

            foreach (var issue in new SpecialBaseSettings(configuration).Issues)
            {
                _invalidScoringSettingWarnings[issue.Key] = issue.Value;
            }

            foreach (var issue in new RoundSettings(configuration).Issues)
            {
                _invalidScoringSettingWarnings[issue.Key] = issue.Value;
            }

            ValidateScoringSettings();
        }

        public void UpdateBaseCaptureProgress(
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet
        ) {
            var captureBases = GetAllBases(basesPerPlanet);
            var bonuses = FactionBonuses.FromBases(basesPerPlanet);

            foreach (var cp in captureBases)
            {
                if (cp == null)
                {
                    continue;
                }

                var baseCaptureTime =
                    ConfigByTypeHelper.GetCaptureTimeByBaseType(cp.CaptureBaseType, _configuration);

                // Nobody is capturing this base
                if (cp.CurrentDominatingFaction == 0)
                {
                    if (cp.CurrentOwningFaction == 0)
                    {
                        cp.CaptureProgress = 0;
                        cp.LastNotifiedFaction = 0;
                        cp.PendingProgressLoss = 0;
                    }

                    cp.PreviousDominatingFaction = 0;
                    continue;
                }

                // Base is already fully captured by the dominating faction
                if (cp.CurrentOwningFaction == cp.CurrentDominatingFaction && cp.CaptureProgress == baseCaptureTime)
                {
                    cp.PendingProgressLoss = 0;
                    continue;
                }

                // Base is being captured by a different faction than the owning faction, defending
                if (cp.CurrentOwningFaction != 0 && cp.CurrentOwningFaction != cp.CurrentDominatingFaction &&
                    cp.FightMode == CaptureBaseFightMode.Defending && cp.CaptureProgress > 0)
                {
                    if (cp.CurrentDominatingFaction != cp.PreviousDominatingFaction)
                    {
                        _eventLog.Record(() =>
                            $"{GetFactionName(cp.CurrentDominatingFaction)} attacks {cp.BaseDisplayName} of {GetFactionName(cp.CurrentOwningFaction)}");
                        SendToAllPlayerInFaction.SendToAllPlayersInFaction(_apiGatewayProvider,
                            cp.CurrentOwningFaction,
                            $"\n{cp.BaseDisplayName} is being attacked! Defend it!\n");
                        cp.LastNotifiedFaction = cp.CurrentOwningFaction;
                    }

                    // Progress is whole points; reduced losses accumulate until they add up to one.
                    cp.PendingProgressLoss +=
                        bonuses.GetFactor(cp.CurrentOwningFaction, SpecialBonusType.CaptureProgressLoss);
                    var lostProgress = (int)Math.Floor(cp.PendingProgressLoss + 0.0001);
                    cp.PendingProgressLoss -= lostProgress;
                    cp.CaptureProgress = Math.Max(0, cp.CaptureProgress - lostProgress);
                    CthLogger.Debug(
                        $"{cp.BaseName} is being defended by faction {cp.CurrentOwningFaction}. Capture progress: {cp.CaptureProgress}/{baseCaptureTime}");
                    if (cp.CaptureProgress == 0)
                    {
                        var previousOwningFaction = cp.CurrentOwningFaction;
                        _eventLog.Record(() =>
                            $"{cp.BaseDisplayName} neutralized, lost by {GetFactionName(previousOwningFaction)}");
                        SendToAllPlayerInFaction.SendToAllPlayersInFaction(_apiGatewayProvider, previousOwningFaction,
                            $"\n{cp.BaseDisplayName} has been lost.\n");

                        cp.FightMode = CaptureBaseFightMode.Attacking;
                        cp.CurrentOwningFaction = 0;
                        cp.LastNotifiedFaction = 0;
                        cp.PendingProgressLoss = 0;
                        CthLogger.Info($"{cp.BaseName} is now neutral");
                        continue;
                    }
                }

                // Base is being captured
                if (cp.FightMode == CaptureBaseFightMode.Attacking && cp.CaptureProgress < baseCaptureTime)
                {
                    if (cp.CurrentDominatingFaction != cp.PreviousDominatingFaction &&
                        cp.PreviousDominatingFaction != 0)
                    {
                        cp.CaptureProgress = 0;
                        cp.PreviousDominatingFaction = cp.CurrentDominatingFaction;
                        cp.LastNotifiedFaction = 0;
                        NotifyCaptureStarted(cp);
                        continue;
                    }

                    NotifyCaptureStarted(cp);

                    cp.CaptureProgress += 1;
                    CthLogger.Debug(
                        $"{cp.BaseName} is being attacked by faction {cp.CurrentDominatingFaction}. Capture progress: {cp.CaptureProgress}/{baseCaptureTime}");
                    if (cp.CaptureProgress >= baseCaptureTime)
                    {
                        cp.CurrentOwningFaction = cp.CurrentDominatingFaction;
                        cp.FightMode = CaptureBaseFightMode.Defending;
                        CthLogger.Info($"{cp.BaseName} has been captured by faction {cp.CurrentOwningFaction}");
                        _eventLog.Record(() =>
                            $"{GetFactionName(cp.CurrentOwningFaction)} captured {cp.BaseDisplayName}");

                        SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider,
                            $"\n{cp.BaseDisplayName} has been captured by {GetFactionName(cp.CurrentOwningFaction)}!\n");
                        cp.LastNotifiedFaction = cp.CurrentOwningFaction;
                    }
                }

                cp.PreviousDominatingFaction = cp.CurrentDominatingFaction;
            }
        }

        private void NotifyCaptureStarted(
            CaptureBaseData captureBase
        ) {
            if (captureBase.CurrentDominatingFaction == captureBase.LastNotifiedFaction)
            {
                return;
            }

            _eventLog.Record(() =>
                $"{GetFactionName(captureBase.CurrentDominatingFaction)} attacks {captureBase.BaseDisplayName}");
            SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider,
                $"\n{GetFactionName(captureBase.CurrentDominatingFaction)} is capturing {captureBase.BaseDisplayName}!\n");
            captureBase.LastNotifiedFaction = captureBase.CurrentDominatingFaction;
        }

        private string GetFactionName(
            long factionId
        ) {
            return FactionUtils.GetFactionNameById(_apiGatewayProvider, factionId);
        }

        public void UpdatePoints() {
            NotifyPendingAdministratorWarnings();
            if (!_roundService.IsRoundActive)
            {
                return;
            }

            var basesPerPlanet = _gameStateProvider.GetAllBasesPerPlanet();
            var planets = _apiGatewayProvider.GetPlanets() ?? new List<CthPlanetInfo>();
            foreach (var basesOfPlanetEntry in basesPerPlanet)
            {
                var planet = planets.FirstOrDefault(p => p != null &&
                                                         string.Equals(p.Name, basesOfPlanetEntry.Key,
                                                             StringComparison.OrdinalIgnoreCase));
                if (planet == null)
                {
                    if (_reportedMissingPlanets.Add(basesOfPlanetEntry.Key))
                    {
                        CthLogger.Warning(
                            $"Cannot award points for {basesOfPlanetEntry.Key}: planet information is unavailable.");
                    }

                    continue;
                }

                if (float.IsNaN(planet.Radius) || float.IsInfinity(planet.Radius) || planet.Radius < 0)
                {
                    CthLogger.Warning(
                        $"Cannot award points for {basesOfPlanetEntry.Key}: planet radius {planet.Radius} is invalid.");
                    continue;
                }

                var sizeCategory = GetPlanetSizeCategory(planet.Radius);
                var planetOwnedByFaction = IsPlanetOwnedBySingleFaction(basesOfPlanetEntry.Value);
                if (planetOwnedByFaction != 0)
                {
                    AwardPoints(planetOwnedByFaction,
                        GetPointsPerMinute(sizeCategory, true), _configuration);
                }
                else
                {
                    var dominatingFaction = GetDominatingFaction(basesOfPlanetEntry.Value);
                    if (dominatingFaction != 0)
                    {
                        AwardPoints(dominatingFaction,
                            GetPointsPerMinute(sizeCategory, false), _configuration);
                    }
                }
            }

            CheckWin();
        }

        public void PrintLeaderboard() {
            var leaderboardString = LeaderboardMessage.GetLeaderboardMessage(_apiGatewayProvider, _configuration,
                _gameStateProvider.GetPointsPerFaction(), _gameStateProvider.GetRoundState()?.RoundNumber ?? 0);
            SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider, leaderboardString);
        }

        private void CheckWin() {
            var allPointsOfFactions = _gameStateProvider.GetPointsPerFaction();
            if (allPointsOfFactions.Count == 0)
            {
                return;
            }

            var finishers = allPointsOfFactions
                .Where(entry => entry.Value >= _configuration.PointsForFactionToWin &&
                                FactionUtils.GetFactionNameById(_apiGatewayProvider, entry.Key) != "N/A")
                .ToList();

            if (finishers.Count == 0)
            {
                return;
            }

            var highest = finishers.Max(entry => entry.Value);
            var leaders = finishers.Where(entry => entry.Value == highest).ToList();
            _roundService.EndRound(leaders.Count == 1 ? leaders[0].Key : 0);
        }

        private void AwardPoints(
            long factionId,
            int points,
            ModConfiguration configuration
        ) {
            if (points > 0)
            {
                _gameStateProvider.AddPointsToFaction(factionId, points, configuration);
            }
        }

        private int GetPointsPerMinute(
            PlanetSizeCategory sizeCategory,
            bool fullControl
        ) {
            string settingName;
            int configuredPoints;
            int defaultPoints;
            switch (sizeCategory)
            {
                case PlanetSizeCategory.Small:
                    settingName = fullControl
                        ? nameof(_configuration.SmallPlanetFullControlPointsPerMinute)
                        : nameof(_configuration.SmallPlanetPluralityPointsPerMinute);
                    configuredPoints = fullControl
                        ? _configuration.SmallPlanetFullControlPointsPerMinute
                        : _configuration.SmallPlanetPluralityPointsPerMinute;
                    defaultPoints = fullControl ? 5 : 1;
                    break;
                case PlanetSizeCategory.Medium:
                    settingName = fullControl
                        ? nameof(_configuration.MediumPlanetFullControlPointsPerMinute)
                        : nameof(_configuration.MediumPlanetPluralityPointsPerMinute);
                    configuredPoints = fullControl
                        ? _configuration.MediumPlanetFullControlPointsPerMinute
                        : _configuration.MediumPlanetPluralityPointsPerMinute;
                    defaultPoints = fullControl ? 10 : 2;
                    break;
                case PlanetSizeCategory.Large:
                    settingName = fullControl
                        ? nameof(_configuration.LargePlanetFullControlPointsPerMinute)
                        : nameof(_configuration.LargePlanetPluralityPointsPerMinute);
                    configuredPoints = fullControl
                        ? _configuration.LargePlanetFullControlPointsPerMinute
                        : _configuration.LargePlanetPluralityPointsPerMinute;
                    defaultPoints = fullControl ? 15 : 3;
                    break;
                default:
                    settingName = fullControl
                        ? nameof(_configuration.ExtraLargePlanetFullControlPointsPerMinute)
                        : nameof(_configuration.ExtraLargePlanetPluralityPointsPerMinute);
                    configuredPoints = fullControl
                        ? _configuration.ExtraLargePlanetFullControlPointsPerMinute
                        : _configuration.ExtraLargePlanetPluralityPointsPerMinute;
                    defaultPoints = fullControl ? 20 : 4;
                    break;
            }

            var isMissing = _configuration.MissingScoringSettings.Contains(settingName);
            if (!isMissing && configuredPoints >= 0)
            {
                return configuredPoints;
            }

            var warning = isMissing
                ? $"Scoring setting {settingName} is missing; using default {defaultPoints}."
                : $"Invalid scoring setting {settingName}={configuredPoints}; using default {defaultPoints}.";
            if (!_invalidScoringSettingWarnings.ContainsKey(settingName))
            {
                CthLogger.Warning(warning);
                _invalidScoringSettingWarnings.Add(settingName, warning);
            }

            return defaultPoints;
        }

        private void ValidateScoringSettings() {
            foreach (PlanetSizeCategory category in Enum.GetValues(typeof(PlanetSizeCategory)))
            {
                GetPointsPerMinute(category, false);
                GetPointsPerMinute(category, true);
            }
        }

        private void NotifyPendingAdministratorWarnings() {
            foreach (var warning in _invalidScoringSettingWarnings)
            {
                NotifyAdministrators(warning.Key, warning.Value);
            }
        }

        private void NotifyAdministrators(
            string settingName,
            string message
        ) {
            var notification = new CthMessage(MessageType.ShowMessageToPlayer, message);
            List<CthPlayer> administrators;
            try
            {
                administrators = _apiGatewayProvider.GetAdministrators();
                _administratorLookupFailureLogged = false;
            }
            catch (Exception exception)
            {
                if (!_administratorLookupFailureLogged)
                {
                    CthLogger.Error($"Failed to find administrators for scoring setting {settingName}: {exception}");
                    _administratorLookupFailureLogged = true;
                }

                return;
            }

            if (administrators == null)
            {
                return;
            }

            foreach (var administrator in administrators)
            {
                if (administrator == null)
                {
                    continue;
                }

                HashSet<ulong> notifiedAdministrators;
                if (!_notifiedInvalidPointSettings.TryGetValue(settingName, out notifiedAdministrators))
                {
                    notifiedAdministrators = new HashSet<ulong>();
                    _notifiedInvalidPointSettings.Add(settingName, notifiedAdministrators);
                }

                if (notifiedAdministrators.Contains(administrator.SteamUserId))
                {
                    continue;
                }

                var failureKey = settingName + ":" + administrator.SteamUserId;
                try
                {
                    _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient, notification,
                        administrator.SteamUserId);
                    notifiedAdministrators.Add(administrator.SteamUserId);
                    _reportedNotificationFailures.Remove(failureKey);
                }
                catch (Exception exception)
                {
                    if (_reportedNotificationFailures.Add(failureKey))
                    {
                        CthLogger.Error(
                            $"Failed to notify administrator {administrator.SteamUserId} about scoring setting {settingName}: {exception}");
                    }
                }
            }
        }

        private PlanetSizeCategory GetPlanetSizeCategory(
            float radiusInMeters
        ) {
            return _planetSizeSettings.GetCategory(radiusInMeters);
        }

        private static long IsPlanetOwnedBySingleFaction(
            List<CaptureBaseData> basesOfPlanet
        ) {
            long owningFactionId = 0;
            foreach (var baseLogic in basesOfPlanet)
            {
                if (baseLogic == null)
                {
                    continue;
                }

                if (baseLogic.CurrentOwningFaction == 0)
                {
                    return 0;
                }

                if (owningFactionId == 0)
                {
                    owningFactionId = baseLogic.CurrentOwningFaction;
                }
                else if (baseLogic.CurrentOwningFaction != owningFactionId)
                {
                    return 0;
                }
            }

            return owningFactionId;
        }

        private static long GetDominatingFaction(
            List<CaptureBaseData> basesOfPlanet
        ) {
            Dictionary<long, int> factionBaseCount = new Dictionary<long, int>();
            foreach (var baseLogic in basesOfPlanet)
            {
                if (baseLogic != null && baseLogic.CurrentOwningFaction != 0)
                {
                    if (!factionBaseCount.ContainsKey(baseLogic.CurrentOwningFaction))
                    {
                        factionBaseCount[baseLogic.CurrentOwningFaction] = 0;
                    }

                    factionBaseCount[baseLogic.CurrentOwningFaction]++;
                }
            }

            if (factionBaseCount.Count == 0)
            {
                return 0;
            }

            var highestBaseCount = factionBaseCount.Values.Max();
            var factionsWithHighestCount = factionBaseCount
                .Where(entry => entry.Value == highestBaseCount)
                .ToList();
            return factionsWithHighestCount.Count == 1 ? factionsWithHighestCount[0].Key : 0;
        }

        private static List<CaptureBaseData> GetAllBases(
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet
        ) {
            var allBases = new List<CaptureBaseData>();
            foreach (var baseList in basesPerPlanet.Values)
            {
                allBases.AddRange(baseList);
            }

            return allBases;
        }
    }
}