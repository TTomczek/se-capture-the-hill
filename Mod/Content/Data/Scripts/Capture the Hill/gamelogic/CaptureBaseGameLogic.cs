using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic
{
    [MyEntityComponentDescriptor(typeof(MyObjectBuilder_CubeGrid), false, "cth-capture-base")]
    public class CaptureBaseGameLogic : MyGameLogicComponent
    {
        private BoundingSphereD _captureSphere;
        private BoundingSphereD _discoverySphere;
        private int _run;
        private CaptureBaseData _captureBaseData;
        private readonly IApiGatewayProvider _apiGatewayProvider = StaticApiProvider.ApiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateProvider = StaticApiProvider.GameStateAccessorProvider;
        public MyCubeGrid CaptureBaseGrid { get; private set; }

        public override void Init(MyObjectBuilder_EntityBase captureBaseGrid)
        {
            base.Init(captureBaseGrid);
            CaptureBaseGrid = (MyCubeGrid)Entity;

            _gameStateProvider.GetBaseDataByBaseName(CaptureBaseGrid.Name, ref _captureBaseData);
            if (_captureBaseData == null)
            {
                CthLogger.Info(
                    $"CaptureBaseData is null for {CaptureBaseGrid.Name} in Init, will retry in next frame.");
                NeedsUpdate = MyEntityUpdateEnum.EACH_FRAME;
                return;
            }

            NeedsUpdate = MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        public override void UpdateOnceBeforeFrame()
        {
            _captureSphere = new BoundingSphereD(CaptureBaseGrid.PositionComp.GetPosition(), GetCaptureRadius());
            _discoverySphere = new BoundingSphereD(CaptureBaseGrid.PositionComp.GetPosition(),
                ConfigByTypeHelper.GetDiscoveryRadiusByBaseType(_captureBaseData.CaptureBaseType));

            NeedsUpdate = MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME;
            CthLogger.Debug("CaptureBaseGameLogic initialized for " + CaptureBaseGrid.DisplayName);
        }

        public override void UpdateBeforeSimulation()
        {
            _gameStateProvider.GetBaseDataByBaseName(CaptureBaseGrid.Name, ref _captureBaseData);

            if (_captureBaseData == null)
            {
                return;
            }

            CthLogger.Info(
                $"Successfully fetched CaptureBaseData for {CaptureBaseGrid.Name} in UpdateBeforeSimulation. Setting NeedsUpdate.");
            NeedsUpdate = MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        public override void UpdateAfterSimulation10()
        {
            _run++;
            if (_captureBaseData.CaptureProgress != 0 && _run % 6 == 0)
            {
                var requiredCaptureTime = ConfigByTypeHelper.GetCaptureTimeByBaseType(_captureBaseData.CaptureBaseType);
                var controlPercentage =
                    Math.Round((float)_captureBaseData.CaptureProgress / requiredCaptureTime * 100, 1);

                if (_captureBaseData.CurrentOwningFaction == 0)
                {
                    CaptureBaseGrid.DisplayName =
                        $"{_captureBaseData.BaseDisplayName} - Control: {controlPercentage}%";
                }
                else
                {
                    CaptureBaseGrid.DisplayName =
                        $"[{FactionUtils.GetFactionTagById(_apiGatewayProvider, _captureBaseData.CurrentOwningFaction)}] - {_captureBaseData.BaseDisplayName} - Control: {controlPercentage}%";
                }

                _run = 0;
            }
        }

        public override void UpdateAfterSimulation100()
        {
            CheckPlayerDiscovery();
            CheckCapturing();
            SetFactionLogoToBaseLcds();
            CheckUranium();
        }

        public override bool IsSerialized()
        {
            return true;
        }

        private float GetCaptureRadius()
        {
            switch (_captureBaseData.CaptureBaseType)
            {
                case CaptureBaseType.Ground:
                    return ModConfiguration.Instance.GroundBaseCaptureRadius;
                case CaptureBaseType.Atmosphere:
                    return ModConfiguration.Instance.AtmosphereBaseCaptureRadius;
                case CaptureBaseType.Space:
                    return ModConfiguration.Instance.SpaceBaseCaptureRadius;
                default:
                    CthLogger.Error($"Unknown capture base type: {_captureBaseData.CaptureBaseType}");
                    return ModConfiguration.Instance.SpaceBaseCaptureRadius;
            }
        }

        // Base discovery logic

        private void CheckPlayerDiscovery()
        {
            var entitiesInSphere = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInSphere(ref _discoverySphere, entitiesInSphere,
                MyEntityQueryType.Dynamic);
            var playerIdsInSphere = entitiesInSphere.OfType<IMyCharacter>()
                .Where(character => character.IsPlayer && !character.IsDead)
                .Select(character => character.ControllerInfo.ControllingIdentityId).ToList();
            var playersNotKnowingThisBase = playerIdsInSphere
                .Except(_gameStateProvider.GetPlayersWhoDiscoveredBase(CaptureBaseGrid.Name)).ToList();
            HandleBaseDiscovery(playersNotKnowingThisBase, CaptureBaseGrid.PositionComp.GetPosition(),
                _captureBaseData.BaseName,
                _captureBaseData.BasicDisplayName);
        }

        private void HandleBaseDiscovery(List<long> playerIdsInSphere, Vector3D basePosition, string baseName,
            string baseBasicDisplayName)
        {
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

                BroadcastBaseDiscoveryToFaction(factionsOfPlayers);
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

        private void BroadcastBaseDiscoveryToFaction(HashSet<IMyFaction> factions)
        {
            foreach (var faction in factions)
            {
                var playersInFaction = faction.Members.Select(member => member.Key).ToList();
                var playersWhoKnowsThisBase =
                    _gameStateProvider.GetPlayersWhoDiscoveredBase(CaptureBaseGrid.DisplayName);
                var playersWhoDontKnowThisBase = playersInFaction.Except(playersWhoKnowsThisBase).ToList();
                CreateGps(CaptureBaseGrid.PositionComp.GetPosition(), CaptureBaseGrid.DisplayName,
                    playersWhoDontKnowThisBase);
            }
        }

        private void CreateGps(Vector3D position, string name, List<long> playerIds)
        {
            foreach (var playerId in playerIds)
            {
                CreateGps(position, name, playerId);
            }
        }

        private void CreateGps(Vector3D position, string name, long playerId)
        {
            var gpsPoint = MyAPIGateway.Session.GPS.Create(
                name,
                name,
                position,
                true
            );

            CthLogger.Debug(
                $"Creating GPS for player {playerId} at {position} with name {name}, because they discovered {CaptureBaseGrid.DisplayName}");
            MyAPIGateway.Session.GPS.AddGps(playerId, gpsPoint);
        }

        // Capturing logic

        private void CheckCapturing()
        {
            var entitiesInSphere = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInSphere(ref _captureSphere, entitiesInSphere,
                MyEntityQueryType.Dynamic);
            var vehiclesInSphere = FilterForMainGrids(entitiesInSphere);
            var dominatingFaction = GetDominatingFaction(vehiclesInSphere);
            if (dominatingFaction != 0 && dominatingFaction != _captureBaseData.CurrentOwningFaction)
            {
                CthLogger.Debug($"{CaptureBaseGrid.DisplayName} is being captured by faction {dominatingFaction}");
                _captureBaseData.CurrentDominatingFaction = dominatingFaction;
            }
            else
            {
                _captureBaseData.CurrentDominatingFaction = 0;
            }
        }

        private List<MyCubeGrid> FilterForMainGrids(List<MyEntity> entities)
        {
            var gridsInSphere = entities.OfType<MyCubeGrid>().Where(grid => !grid.IsStatic).ToList();
            var vehiclesInSphere = gridsInSphere.Where(IsMainGrid).ToList();
            return vehiclesInSphere;
        }

        private bool IsMainGrid(MyCubeGrid grid)
        {
            List<IMyMechanicalConnectionBlock> allMechBlocks = new List<IMyMechanicalConnectionBlock>();
            MyAPIGateway.TerminalActionsHelper.GetTerminalSystemForGrid(grid).GetBlocksOfType(allMechBlocks);

            foreach (var mechBlock in allMechBlocks)
            {
                if (mechBlock.TopGrid == grid)
                {
                    return false;
                }
            }

            return true;
        }

        private long GetDominatingFaction(List<MyCubeGrid> vehiclesInSphere)
        {
            if (vehiclesInSphere.Count == 0)
            {
                return 0;
            }

            var factionCount = new Dictionary<long, int>();
            foreach (var vehicle in vehiclesInSphere)
            {
                var ownerId = vehicle.BigOwners.FirstOrDefault();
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

                factionCount[playerFaction.FactionId] += vehicle.GridSizeEnum == MyCubeSize.Large
                    ? ModConfiguration.Instance.DominanceStrengthLargeGrid
                    : ModConfiguration.Instance.DominanceStrengthSmallGrid;
            }

            if (factionCount.Count == 0)
            {
                return 0;
            }

            CthLogger.Debug($"Faction counts in {CaptureBaseGrid.DisplayName}: " +
                            string.Join(", ", factionCount.Select(kv => $"{kv.Key}: {kv.Value}")));

            if (factionCount.Count == 0)
            {
                CthLogger.Debug($"No factions present in {CaptureBaseGrid.DisplayName}");
                return 0;
            }

            var dominatingFaction = factionCount.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
            CthLogger.Debug(
                $"Dominating faction at {CaptureBaseGrid.Name} is {dominatingFaction} with {factionCount[dominatingFaction]} vehicles");
            return dominatingFaction;
        }

        private void NotifyPlayerToJoinFaction(long playerId)
        {
            var player = MyAPIGateway.Players.TryGetSteamId(playerId);
            var messageContent = "You need to join a faction to capture this.";
            var message = new CthMessage(MessageType.ShowMessageToPlayer, messageContent);
            var encodedMessage = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageTo(NetworkChannels.ServerToClient, encodedMessage, player);
        }

        private void CheckUranium()
        {
            foreach (var block in CaptureBaseGrid.GetFatBlocks())
            {
                var reactor = block as MyReactor;
                if (reactor != null)
                {
                    var inventory = reactor.GetInventory();
                    if (inventory == null)
                    {
                        CthLogger.Debug(
                            $"Reactor {reactor.DisplayName} at base {_captureBaseData.BaseName} doesn't have any inventory");
                        return;
                    }

                    var items = inventory.GetItems();

                    double totalAmountOfAvailableUranium = 0;
                    foreach (var item in items)
                    {
                        if (item.Content.SubtypeId.String == "Uranium")
                        {
                            totalAmountOfAvailableUranium += (double)item.Amount;
                        }
                    }

                    if (totalAmountOfAvailableUranium < 10)
                    {
                        CthLogger.Debug(
                            $"Reactor at base {_captureBaseData.BaseName} has low uranium ({totalAmountOfAvailableUranium}), adding more.");

                        var itemId = new MyDefinitionId(typeof(MyObjectBuilder_Ingot), "Uranium");
                        var uraniumIngot =
                            (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializer.CreateNewObject(itemId);
                        inventory.AddItems(10, uraniumIngot);
                    }
                }
            }
        }

        private void SetFactionLogoToBaseLcds()
        {
            var blocks = new List<IMyTerminalBlock>();
            MyAPIGateway.TerminalActionsHelper.GetTerminalSystemForGrid(CaptureBaseGrid)
                .GetBlocksOfType<IMyTextPanel>(blocks, b => b.CustomName.Contains("[cp-lcd]"));

            if (blocks.Count == 0)
            {
                return;
            }

            var currentOwningFactionId = _captureBaseData.CurrentOwningFaction;

            foreach (var lcd in blocks.OfType<IMyTextPanel>())
            {
                if (currentOwningFactionId == 0)
                {
                    CaptureBaseGrid.ChangeGridOwner(0, MyOwnershipShareModeEnum.None);
                    lcd.WriteText("");
                    lcd.ContentType = ContentType.TEXT_AND_IMAGE;
                    lcd.Script = "";
                }
                else
                {
                    var factionLeaderId =
                        FactionUtils.GetOneFactionLeaderId(_apiGatewayProvider, currentOwningFactionId);
                    CaptureBaseGrid.ChangeGridOwner(factionLeaderId, MyOwnershipShareModeEnum.None);
                    lcd.ContentType = ContentType.SCRIPT;
                    lcd.Script = "TSS_FactionIcon";
                }

                lcd.Enabled = true;
            }
        }
    }
}