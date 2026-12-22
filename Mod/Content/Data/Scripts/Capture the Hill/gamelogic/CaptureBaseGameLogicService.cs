using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.access;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using VRage.Game;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic
{
    public class CaptureBaseGameLogicService
    {
        private readonly CaptureBaseData _captureBaseData;
        private readonly CthCubeGrid _captureBaseGrid;
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly ModConfiguration _modConfiguration;
        private readonly ICthLogger _logger;
        private readonly int _requiredCaptureTime;
        private readonly Random _random;

        private Dictionary<long, CaptureAccessDenial> _notifiedBlockedPlayers =
            new Dictionary<long, CaptureAccessDenial>();

        private int _run10ThFrameCounter;

        public CaptureBaseGameLogicService(
            CaptureBaseData captureBaseData,
            CthCubeGrid captureBaseGrid,
            IGameStateAccessorProvider gameStateProvider,
            IApiGatewayProvider apiGatewayProvider,
            ModConfiguration modConfiguration,
            ICthLogger logger = null,
            Random random = null
        ) {
            _random = random ?? new Random();
            _captureBaseData = captureBaseData;
            _captureBaseGrid = captureBaseGrid;
            _gameStateProvider = gameStateProvider;
            _apiGatewayProvider = apiGatewayProvider;
            _modConfiguration = modConfiguration;
            _logger = logger ?? CthLogger.CthLoggerInstance;

            _requiredCaptureTime =
                ConfigByTypeHelper.GetCaptureTimeByBaseType(_captureBaseData.CaptureBaseType, _modConfiguration);
        }

        public void RunEvery10ThFrame() {
            _run10ThFrameCounter++;
            if (_captureBaseData.CaptureProgress != 0 && _run10ThFrameCounter % 6 == 0)
            {
                var controlPercentage =
                    Math.Round((float)_captureBaseData.CaptureProgress / _requiredCaptureTime * 100, 1);

                if (_captureBaseData.CurrentOwningFaction == 0)
                {
                    _captureBaseGrid.SetDisplayName(
                        $"{_captureBaseData.BasicDisplayName} - Control: {controlPercentage}%");
                }
                else
                {
                    _captureBaseGrid.SetDisplayName(
                        $"[{FactionUtils.GetFactionTagById(_apiGatewayProvider, _captureBaseData.CurrentOwningFaction)}] - {_captureBaseData.BaseDisplayName} - Control: {controlPercentage}%");
                }

                _run10ThFrameCounter = 0;
            }
        }

        public void CheckPlayerDiscovery(
            List<CthCharacter> charactersInSphere
        ) {
            var playerIdsInSphere = charactersInSphere
                .Where(character => character.IsPlayer && !character.IsDead)
                .Select(character => character.ControllingIdentityId).ToList();
            var playersNotKnowingThisBase = playerIdsInSphere
                .Except(_gameStateProvider.GetPlayersWhoDiscoveredBase(_captureBaseGrid.Name)).ToList();
            HandleBaseDiscovery(playersNotKnowingThisBase, _captureBaseGrid.Position,
                _captureBaseData.BaseName,
                _captureBaseData.BasicDisplayName);
        }

        private void HandleBaseDiscovery(
            List<long> playerIdsInSphere,
            Vector3D basePosition,
            string baseName,
            string baseBasicDisplayName
        ) {
            var discoveredPlayerIds = new HashSet<long>(playerIdsInSphere);

            if (_modConfiguration.BroadcastBaseDiscoveryToFaction)
            {
                var factionIds = new HashSet<long>();
                var factionsOfPlayers = new List<CthFaction>();
                foreach (var playerId in playerIdsInSphere)
                {
                    var playerFaction = _apiGatewayProvider.TryGetPlayerFaction(playerId);
                    if (playerFaction == null)
                    {
                        _logger?.Info($"Player {playerId} has no faction, sending individual GPS");
                        CreateGps(basePosition, baseBasicDisplayName, playerId);
                    }
                    else if (factionIds.Add(playerFaction.FactionId))
                    {
                        factionsOfPlayers.Add(playerFaction);
                    }
                }

                discoveredPlayerIds.UnionWith(BroadcastBaseDiscoveryToFaction(factionsOfPlayers, basePosition,
                    baseName, baseBasicDisplayName));
            }
            else
            {
                _logger?.Info(
                    $"Player faction broadcast disabled, sending individual GPS to {playerIdsInSphere.Count} players");
                CreateGps(basePosition, baseBasicDisplayName, playerIdsInSphere);
            }

            _gameStateProvider.AddPlayersToBaseDiscovery(baseName, discoveredPlayerIds.ToList());

            if (playerIdsInSphere.Count == 0)
            {
                return;
            }

            _logger?.Debug($"Adding {playerIdsInSphere.Count} players to base discovery for {baseName}");
        }

        private List<long> BroadcastBaseDiscoveryToFaction(
            List<CthFaction> factions,
            Vector3D basePosition,
            string baseName,
            string baseBasicDisplayName
        ) {
            var newlyDiscoveredPlayerIds = new List<long>();
            foreach (var faction in factions)
            {
                var playersInFaction = faction.Members.Select(member => member.PlayerId).ToList();
                var playersWhoKnowsThisBase =
                    _gameStateProvider.GetPlayersWhoDiscoveredBase(baseName);
                var playersWhoDontKnowThisBase = playersInFaction.Except(playersWhoKnowsThisBase).ToList();
                CreateGps(basePosition, baseBasicDisplayName, playersWhoDontKnowThisBase);
                newlyDiscoveredPlayerIds.AddRange(playersWhoDontKnowThisBase);
            }

            return newlyDiscoveredPlayerIds;
        }

        private void CreateGps(
            Vector3D position,
            string name,
            List<long> playerIds
        ) {
            foreach (var playerId in playerIds)
            {
                CreateGps(position, name, playerId);
            }
        }

        private void CreateGps(
            Vector3D position,
            string name,
            long playerId
        ) {
            _logger?.Debug(
                $"Creating GPS for player {playerId} at {position} with name {name}, because they discovered {_captureBaseGrid.DisplayName}");
            _apiGatewayProvider.AddGps(playerId, name, position);
        }

        // Capturing logic

        public void CheckCapturing(
            List<CthCubeGrid> entitiesInSphere,
            Func<long, List<long>> getTopGridEntityIds
        ) {
            if (getTopGridEntityIds == null)
            {
                throw new ArgumentNullException(nameof(getTopGridEntityIds));
            }

            var vehiclesInSphere = FilterForMainGrids(entitiesInSphere, getTopGridEntityIds);
            var shipFactions = new List<KeyValuePair<CthCubeGrid, long>>();
            var factionStrength = CollectShipFactions(vehiclesInSphere, shipFactions);
            var denials = EvaluateAccess(shipFactions);
            NotifyBlockedPlayers(shipFactions, denials);
            foreach (var denied in denials.Where(entry => entry.Value != CaptureAccessDenial.None))
            {
                ResetCaptureProgress(denied.Key, denied.Value);
            }

            var dominatingFaction = GetDominatingFaction(factionStrength, denials);

            if (dominatingFaction != 0 && dominatingFaction != _captureBaseData.CurrentOwningFaction)
            {
                _logger?.Debug($"{_captureBaseGrid.DisplayName} is being captured by faction {dominatingFaction}");
                _captureBaseData.CurrentDominatingFaction = dominatingFaction;
            }
            else
            {
                _captureBaseData.CurrentDominatingFaction = 0;
            }
        }

        private List<CthCubeGrid> FilterForMainGrids(
            List<CthCubeGrid> entities,
            Func<long, List<long>> getTopGridEntityIds
        ) {
            var gridsInSphere = entities.Where(grid => !grid.IsStatic).ToList();
            return gridsInSphere
                .Where(grid => IsMainGrid(grid, getTopGridEntityIds))
                .ToList();
        }

        private bool IsMainGrid(
            CthCubeGrid grid,
            Func<long, List<long>> getTopGridEntityIds
        ) {
            return !getTopGridEntityIds(grid.EntityId).Contains(grid.EntityId);
        }

        private Dictionary<long, int> CollectShipFactions(
            List<CthCubeGrid> vehiclesInSphere,
            List<KeyValuePair<CthCubeGrid, long>> shipFactions
        ) {
            var factionCount = new Dictionary<long, int>();
            foreach (var vehicle in vehiclesInSphere)
            {
                var ownerId = vehicle.OwnerIds.FirstOrDefault();
                _logger?.Debug($"Vehicle {vehicle.DisplayName} is owned by: {ownerId}");
                if (ownerId == 0)
                {
                    continue;
                }

                var playerFaction = _apiGatewayProvider.TryGetPlayerFaction(ownerId);
                _logger?.Debug($"Owner {ownerId} faction: {(playerFaction != null ? playerFaction.Name : "None")}");
                if (playerFaction == null)
                {
                    NotifyPlayerToJoinFaction(ownerId);
                    continue;
                }

                if (!factionCount.ContainsKey(playerFaction.FactionId))
                {
                    factionCount[playerFaction.FactionId] = 0;
                }

                factionCount[playerFaction.FactionId] += vehicle.GridSize == MyCubeSize.Large
                    ? _modConfiguration.DominanceStrengthLargeGrid
                    : _modConfiguration.DominanceStrengthSmallGrid;
                shipFactions.Add(new KeyValuePair<CthCubeGrid, long>(vehicle, playerFaction.FactionId));
            }

            return factionCount;
        }

        private long GetDominatingFaction(
            Dictionary<long, int> factionCount,
            Dictionary<long, CaptureAccessDenial> denials
        ) {
            if (factionCount.Count == 0)
            {
                _logger?.Debug($"No factions present in {_captureBaseGrid.DisplayName}");
                return 0;
            }

            _logger?.Debug($"Faction counts in {_captureBaseGrid.DisplayName}: " +
                           string.Join(", ", factionCount.Select(kv => $"{kv.Key}: {kv.Value}")));

            var dominatingFaction = factionCount.Where(entry => !IsDenied(denials, entry.Key))
                .Aggregate(default(KeyValuePair<long, int>), (l, r) => r.Value > l.Value ? r : l).Key;
            if (dominatingFaction == 0)
            {
                _logger?.Debug($"All factions in {_captureBaseGrid.DisplayName} are denied access");
                return 0;
            }

            _logger?.Debug(
                $"Dominating faction at {_captureBaseGrid.Name} is {dominatingFaction} with {factionCount[dominatingFaction]} vehicles");
            return dominatingFaction;
        }

        private static bool IsDenied(
            Dictionary<long, CaptureAccessDenial> denials,
            long factionId
        ) {
            CaptureAccessDenial denial;
            return denials.TryGetValue(factionId, out denial) && denial != CaptureAccessDenial.None;
        }

        private Dictionary<long, CaptureAccessDenial> EvaluateAccess(
            List<KeyValuePair<CthCubeGrid, long>> shipFactions
        ) {
            var denials = new Dictionary<long, CaptureAccessDenial>();
            var factionIds = shipFactions.Select(entry => entry.Value).Distinct()
                .Where(factionId => factionId != _captureBaseData.CurrentOwningFaction).ToList();
            if (factionIds.Count == 0)
            {
                return denials;
            }

            var basesPerPlanet = _gameStateProvider.GetAllBasesPerPlanet();
            var planetLinks = _gameStateProvider.GetPlanetLinks();
            if (planetLinks != null)
            {
                var planets = _apiGatewayProvider.GetPlanets();
                if (planets != null && basesPerPlanet != null)
                {
                    var planetsWithBases = planets.Where(p => p != null && basesPerPlanet.Keys.Any(name =>
                        string.Equals(name, p.Name, StringComparison.OrdinalIgnoreCase)));
                    PlanetLinkGraph.EnsureLinks(planetsWithBases, planetLinks, _random);
                }
            }

            foreach (var factionId in factionIds)
            {
                denials[factionId] =
                    CaptureAccessRules.Evaluate(factionId, _captureBaseData, basesPerPlanet, planetLinks);
            }

            return denials;
        }

        private void ResetCaptureProgress(
            long blockedFactionId,
            CaptureAccessDenial denial
        ) {
            if (_captureBaseData.PreviousDominatingFaction != blockedFactionId &&
                _captureBaseData.CurrentDominatingFaction != blockedFactionId)
            {
                return;
            }

            if (_captureBaseData.CurrentOwningFaction == 0)
            {
                _captureBaseData.CaptureProgress = 0;
                _captureBaseData.LastNotifiedFaction = 0;
            }
            else if (_captureBaseData.FightMode == CaptureBaseFightMode.Defending)
            {
                // The attacker's progress is the owner's lost progress; resetting it restores the base.
                _captureBaseData.CaptureProgress = _requiredCaptureTime;
            }

            _captureBaseData.PendingProgressLoss = 0;

            _captureBaseData.PreviousDominatingFaction = 0;
            _logger?.Info(
                $"Faction {blockedFactionId} lost capture access to {_captureBaseData.BaseName} ({denial}), capture progress reset.");
        }

        private void NotifyBlockedPlayers(
            List<KeyValuePair<CthCubeGrid, long>> shipFactions,
            Dictionary<long, CaptureAccessDenial> denials
        ) {
            var currentlyBlocked = new Dictionary<long, CaptureAccessDenial>();
            foreach (var ship in shipFactions)
            {
                CaptureAccessDenial denial;
                if (!denials.TryGetValue(ship.Value, out denial) || denial == CaptureAccessDenial.None)
                {
                    continue;
                }

                var recipients = new List<long>();
                var ownerId = ship.Key.OwnerIds.FirstOrDefault();
                if (ownerId != 0)
                {
                    recipients.Add(ownerId);
                }

                foreach (var pilotId in ship.Key.PilotIdentityIds ?? new List<long>())
                {
                    var pilotFaction = _apiGatewayProvider.TryGetPlayerFaction(pilotId);
                    if (pilotFaction != null && pilotFaction.FactionId == ship.Value)
                    {
                        recipients.Add(pilotId);
                    }
                }

                foreach (var recipient in recipients)
                {
                    currentlyBlocked[recipient] = denial;
                }
            }

            var previouslyNotified = _notifiedBlockedPlayers;
            _notifiedBlockedPlayers = new Dictionary<long, CaptureAccessDenial>();
            foreach (var entry in currentlyBlocked)
            {
                CaptureAccessDenial previousDenial;
                if (previouslyNotified.TryGetValue(entry.Key, out previousDenial) && previousDenial == entry.Value)
                {
                    _notifiedBlockedPlayers[entry.Key] = entry.Value;
                    continue;
                }

                if (SendBlockedNotification(entry.Key, entry.Value))
                {
                    _notifiedBlockedPlayers[entry.Key] = entry.Value;
                }
            }
        }

        private bool SendBlockedNotification(
            long playerId,
            CaptureAccessDenial denial
        ) {
            try
            {
                var message = new CthMessage(MessageType.ShowMessageToPlayer, GetDenialText(denial));
                _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient, message,
                    _apiGatewayProvider.TryGetSteamId(playerId));
                _logger?.Debug($"Notified player {playerId} that {_captureBaseData.BaseName} is blocked: {denial}");
                return true;
            }
            catch (Exception exception)
            {
                _logger?.Error(
                    $"Failed to notify player {playerId} about blocked capture of {_captureBaseData.BaseName}: {exception}");
                return false;
            }
        }

        private string GetDenialText(
            CaptureAccessDenial denial
        ) {
            var baseName = _captureBaseData.BasicDisplayName;
            var planetName = _captureBaseData.PlanetName;
            switch (denial)
            {
                case CaptureAccessDenial.AtmosphereNotEligible:
                    return
                        $"\nYou cannot capture {baseName}: your faction owns no capture base, so only ground and space bases can be captured.\n";
                case CaptureAccessDenial.NoAdjacentBase:
                    return
                        $"\nYou cannot capture {baseName}: your faction lacks an adjacent owned base on {planetName}.\n";
                case CaptureAccessDenial.NoSpaceBase:
                    return
                        $"\nYou cannot capture {baseName}: your faction lacks an owned space base for interplanetary expansion.\n";
                case CaptureAccessDenial.PlanetNotReachable:
                    return
                        $"\nYou cannot capture {baseName}: {planetName} is not reachable from your space bases.\n";
                default:
                    return
                        $"\nYou cannot capture {baseName}: capture the highest available base type on {planetName} first as the entry base.\n";
            }
        }

        private void NotifyPlayerToJoinFaction(
            long playerId
        ) {
            var player = _apiGatewayProvider.TryGetSteamId(playerId);
            var messageContent = "You need to join a faction to capture this.";
            var message = new CthMessage(MessageType.ShowMessageToPlayer, messageContent);
            _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient, message, player);
        }

        public void CheckUranium(
            List<CthReactor> reactors,
            MyObjectBuilder_PhysicalObject uraniumDefinition
        ) {
            foreach (var reactor in reactors)
            {
                var inventory = reactor.Inventory;
                if (inventory == null)
                {
                    _logger?.Debug(
                        $"Reactor {reactor.DisplayName} at base {_captureBaseData.BaseName} doesn't have any inventory");
                    continue;
                }

                var items = inventory.Items;

                double totalAmountOfAvailableUranium = 0;
                foreach (var item in items)
                {
                    if (item.SubtypeId == "Uranium")
                    {
                        totalAmountOfAvailableUranium += item.Amount;
                    }
                }

                if (totalAmountOfAvailableUranium < 10)
                {
                    _logger?.Debug(
                        $"Reactor at base {_captureBaseData.BaseName} has low uranium ({totalAmountOfAvailableUranium}), adding more.");

                    inventory.AddItems(10, uraniumDefinition);
                }
            }
        }

        public void SetFactionLogoToBaseLcds(
            IApiGatewayProvider apiGatewayProvider,
            List<CthTextPanel> cthTextPanels
        ) {
            if (cthTextPanels.Count == 0)
            {
                return;
            }

            var currentOwningFactionId = _captureBaseData.CurrentOwningFaction;

            foreach (var lcd in cthTextPanels)
            {
                if (currentOwningFactionId == 0)
                {
                    _captureBaseGrid.ChangeGridOwner(0, MyOwnershipShareModeEnum.None);
                    lcd.WriteText("");
                    lcd.SetContentType(ContentType.TEXT_AND_IMAGE);
                    lcd.SetScript("");
                }
                else
                {
                    var factionLeaderId =
                        FactionUtils.GetOneFactionLeaderId(apiGatewayProvider, currentOwningFactionId);
                    _captureBaseGrid.ChangeGridOwner(factionLeaderId, MyOwnershipShareModeEnum.Faction);
                    lcd.SetContentType(ContentType.SCRIPT);
                    lcd.SetScript("TSS_FactionIcon");
                }

                lcd.SetEnabled(true);
            }
        }
    }
}