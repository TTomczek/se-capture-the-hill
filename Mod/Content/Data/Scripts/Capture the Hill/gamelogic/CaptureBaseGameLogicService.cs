using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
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
        private int _run10ThFrameCounter;

        public CaptureBaseGameLogicService(
            CaptureBaseData captureBaseData,
            CthCubeGrid captureBaseGrid,
            IGameStateAccessorProvider gameStateProvider,
            IApiGatewayProvider apiGatewayProvider,
            ModConfiguration modConfiguration,
            ICthLogger logger = null
        ) {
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
            var dominatingFaction = GetDominatingFaction(vehiclesInSphere);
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

        private long GetDominatingFaction(
            List<CthCubeGrid> vehiclesInSphere
        ) {
            if (vehiclesInSphere.Count == 0)
            {
                return 0;
            }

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
            }

            if (factionCount.Count == 0)
            {
                return 0;
            }

            _logger?.Debug($"Faction counts in {_captureBaseGrid.DisplayName}: " +
                           string.Join(", ", factionCount.Select(kv => $"{kv.Key}: {kv.Value}")));

            if (factionCount.Count == 0)
            {
                _logger?.Debug($"No factions present in {_captureBaseGrid.DisplayName}");
                return 0;
            }

            var dominatingFaction = factionCount.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
            _logger?.Debug(
                $"Dominating faction at {_captureBaseGrid.Name} is {dominatingFaction} with {factionCount[dominatingFaction]} vehicles");
            return dominatingFaction;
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