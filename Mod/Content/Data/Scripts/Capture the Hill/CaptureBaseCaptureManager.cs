using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill
{
    public class CaptureBaseCaptureManager : ICaptureBaseCaptureManager
    {
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly ModConfiguration _configuration;

        public CaptureBaseCaptureManager(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateProvider,
            ModConfiguration configuration
        ) {
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateProvider = gameStateProvider;
            _configuration = configuration;
        }

        public void UpdateBaseCaptureProgress(
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet
        ) {
            var captureBases = GetAllBases(basesPerPlanet);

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
                    }

                    cp.PreviousDominatingFaction = 0;
                    continue;
                }

                // Base is already fully captured by the dominating faction
                if (cp.CurrentOwningFaction == cp.CurrentDominatingFaction && cp.CaptureProgress == baseCaptureTime)
                {
                    continue;
                }

                // Base is being captured by a different faction than the owning faction, defending
                if (cp.CurrentOwningFaction != 0 && cp.CurrentOwningFaction != cp.CurrentDominatingFaction &&
                    cp.FightMode == CaptureBaseFightMode.Defending && cp.CaptureProgress > 0)
                {
                    if (cp.CurrentDominatingFaction != cp.PreviousDominatingFaction)
                    {
                        SendToAllPlayerInFaction.SendToAllPlayersInFaction(_apiGatewayProvider,
                            cp.CurrentOwningFaction,
                            $"\n{cp.BaseDisplayName} is being attacked! Defend it!\n");
                        cp.LastNotifiedFaction = cp.CurrentOwningFaction;
                    }

                    cp.CaptureProgress -= 1;
                    CthLogger.Debug(
                        $"{cp.BaseName} is being defended by faction {cp.CurrentOwningFaction}. Capture progress: {cp.CaptureProgress}/{baseCaptureTime}");
                    if (cp.CaptureProgress == 0)
                    {
                        var previousOwningFaction = cp.CurrentOwningFaction;
                        SendToAllPlayerInFaction.SendToAllPlayersInFaction(_apiGatewayProvider, previousOwningFaction,
                            $"\n{cp.BaseDisplayName} has been lost.\n");

                        cp.FightMode = CaptureBaseFightMode.Attacking;
                        cp.CurrentOwningFaction = 0;
                        cp.LastNotifiedFaction = 0;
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

                        SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider,
                            $"\n{cp.BaseDisplayName} has been captured by {FactionUtils.GetFactionNameById(_apiGatewayProvider, cp.CurrentOwningFaction)}!\n");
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

            SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider,
                $"\n{FactionUtils.GetFactionNameById(_apiGatewayProvider, captureBase.CurrentDominatingFaction)} is capturing {captureBase.BaseDisplayName}!\n");
            captureBase.LastNotifiedFaction = captureBase.CurrentDominatingFaction;
        }

        public void UpdatePoints() {
            var basesPerPlanet = _gameStateProvider.GetAllBasesPerPlanet();
            foreach (var basesOfPlanetEntry in basesPerPlanet)
            {
                var planetOwnedByFaction = IsPlanetOwnedBySingleFaction(basesOfPlanetEntry.Value);
                if (planetOwnedByFaction != 0)
                {
                    _gameStateProvider.AddPointsToFaction(planetOwnedByFaction,
                        _configuration.PointsPerOwnedPlanet, _configuration);
                }
                else
                {
                    var dominatingFaction = GetDominatingFaction(basesOfPlanetEntry.Value);
                    if (dominatingFaction != 0)
                    {
                        _gameStateProvider.AddPointsToFaction(dominatingFaction,
                            _configuration.PointsForPlanetDominance, _configuration);
                    }
                }

                CheckWin();
            }
        }

        public void PrintLeaderboard() {
            var leaderboardString = LeaderboardMessage.GetLeaderboardMessage(_apiGatewayProvider, _configuration,
                _gameStateProvider.GetPointsPerFaction());
            SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider, leaderboardString);
        }

        private void CheckWin() {
            var allPointsOfFactions = _gameStateProvider.GetPointsPerFaction();
            if (allPointsOfFactions.Count == 0)
            {
                return;
            }

            var winningFaction = allPointsOfFactions
                .Where((l, r) => l.Value >= _configuration.PointsForFactionToWin)
                .Select((entry) => entry.Key)
                .FirstOrDefault(factionId => FactionUtils.GetFactionNameById(_apiGatewayProvider, factionId) != "N/A");

            if (winningFaction == 0)
            {
                return;
            }

            var factionName = FactionUtils.GetFactionNameById(_apiGatewayProvider, winningFaction);

            _gameStateProvider.SetWinnerFactionId(winningFaction);
            var winMessage = $"\n### {factionName} wins the game! ###\n";
            SendToAllPlayer.SendToAllPlayers(_apiGatewayProvider, winMessage);
            CthLogger.Info($"{factionName} wins");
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