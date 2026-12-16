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
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic
{
    public class CaptureBaseGameLogicService
    {
        private readonly CaptureBaseData _captureBaseData;
        private readonly CthCubeGrid _captureBaseGrid;
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly int _requiredCaptureTime;
        private int _run10ThFrameCounter;

        public CaptureBaseGameLogicService(
            CaptureBaseData captureBaseData,
            CthCubeGrid captureBaseGrid,
            IGameStateAccessorProvider gameStateProvider,
            IApiGatewayProvider apiGatewayProvider
        ) {
            _captureBaseData = captureBaseData;
            _captureBaseGrid = captureBaseGrid;
            _gameStateProvider = gameStateProvider;
            _apiGatewayProvider = apiGatewayProvider;

            _requiredCaptureTime = ConfigByTypeHelper.GetCaptureTimeByBaseType(_captureBaseData.CaptureBaseType);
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
            if (ModConfiguration.Instance.BroadcastBaseDiscoveryToFaction)
            {
                HashSet<IMyFaction> factionsOfPlayers = new HashSet<IMyFaction>();
                foreach (var playerId in playerIdsInSphere)
                {
                    var playerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(playerId);
                    if (playerFaction != null)
                    {
                        factionsOfPlayers.Add(playerFaction);
                    }
                    else
                    {
                        CthLogger.Info($"Player {playerId} has no faction, sending individual GPS");
                        CreateGps(basePosition, baseBasicDisplayName, playerId);
                    }
                }

                BroadcastBaseDiscoveryToFaction(factionsOfPlayers, basePosition, baseName, baseBasicDisplayName);
            }
            else
            {
                CthLogger.Info(
                    $"Player faction broadcast disabled, sending individual GPS to {playerIdsInSphere.Count} players");
                CreateGps(basePosition, baseBasicDisplayName, playerIdsInSphere);
            }

            _gameStateProvider.AddPlayersToBaseDiscovery(baseName, playerIdsInSphere);

            if (playerIdsInSphere.Count == 0)
            {
                return;
            }

            CthLogger.Debug($"Adding {playerIdsInSphere.Count} players to base discovery for {baseName}");
        }

        private void BroadcastBaseDiscoveryToFaction(
            HashSet<IMyFaction> factions,
            Vector3D basePosition,
            string baseName,
            string baseBasicDisplayName
        ) {
            foreach (var faction in factions)
            {
                var playersInFaction = faction.Members.Select(member => member.Key).ToList();
                var playersWhoKnowsThisBase =
                    _gameStateProvider.GetPlayersWhoDiscoveredBase(baseName);
                var playersWhoDontKnowThisBase = playersInFaction.Except(playersWhoKnowsThisBase).ToList();
                CreateGps(basePosition, baseBasicDisplayName, playersWhoDontKnowThisBase);
            }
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
            var gpsPoint = MyAPIGateway.Session.GPS.Create(
                name,
                name,
                position,
                true
            );

            CthLogger.Debug(
                $"Creating GPS for player {playerId} at {position} with name {name}, because they discovered {_captureBaseGrid.DisplayName}");
            MyAPIGateway.Session.GPS.AddGps(playerId, gpsPoint);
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
                CthLogger.Debug($"{_captureBaseGrid.DisplayName} is being captured by faction {dominatingFaction}");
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
                CthLogger.Debug($"Vehicle {vehicle.DisplayName} is owned by: {ownerId}");
                if (ownerId == 0)
                {
                    continue;
                }

                var playerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(ownerId);
                CthLogger.Debug($"Owner {ownerId} faction: {(playerFaction != null ? playerFaction.Name : "None")}");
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
                    ? ModConfiguration.Instance.DominanceStrengthLargeGrid
                    : ModConfiguration.Instance.DominanceStrengthSmallGrid;
            }

            if (factionCount.Count == 0)
            {
                return 0;
            }

            CthLogger.Debug($"Faction counts in {_captureBaseGrid.DisplayName}: " +
                            string.Join(", ", factionCount.Select(kv => $"{kv.Key}: {kv.Value}")));

            if (factionCount.Count == 0)
            {
                CthLogger.Debug($"No factions present in {_captureBaseGrid.DisplayName}");
                return 0;
            }

            var dominatingFaction = factionCount.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
            CthLogger.Debug(
                $"Dominating faction at {_captureBaseGrid.Name} is {dominatingFaction} with {factionCount[dominatingFaction]} vehicles");
            return dominatingFaction;
        }

        private void NotifyPlayerToJoinFaction(
            long playerId
        ) {
            var player = MyAPIGateway.Players.TryGetSteamId(playerId);
            var messageContent = "You need to join a faction to capture this.";
            var message = new CthMessage(MessageType.ShowMessageToPlayer, messageContent);
            var encodedMessage = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageTo(NetworkChannels.ServerToClient, encodedMessage, player);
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
                    CthLogger.Debug(
                        $"Reactor {reactor.DisplayName} at base {_captureBaseData.BaseName} doesn't have any inventory");
                    return;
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
                    CthLogger.Debug(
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