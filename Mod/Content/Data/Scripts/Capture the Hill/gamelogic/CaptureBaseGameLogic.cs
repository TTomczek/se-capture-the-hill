using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.session.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.gamelogic
{
    [MyEntityComponentDescriptor(typeof(MyObjectBuilder_CubeGrid), false, "cth-capture-base")]
    public class CaptureBaseGameLogic : MyGameLogicComponent
    {
        private CaptureBaseData _captureBaseData;
        private readonly IApiGatewayProvider _apiGatewayProvider = StaticApiProvider.ApiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateProvider = StaticApiProvider.GameStateAccessorProvider;
        private ModConfiguration _modConfiguration;
        private MyCubeGrid CaptureBaseGrid { get; set; }
        private BoundingSphereD _captureSphere;
        private BoundingSphereD _discoverySphere;

        private CaptureBaseGameLogicService _captureBaseGameLogicService;

        public override void Init(
            MyObjectBuilder_EntityBase captureBaseGrid
        ) {
            base.Init(captureBaseGrid);
            CaptureBaseGrid = (MyCubeGrid)Entity;
            NeedsUpdate = MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        public override void UpdateOnceBeforeFrame() {
            var serverSession = CthServerSession.Instance;
            if (serverSession != null && !serverSession.IsServer)
            {
                NeedsUpdate = MyEntityUpdateEnum.NONE;
                return;
            }

            if (!TryInitialize())
            {
                NeedsUpdate = MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
                return;
            }

            NeedsUpdate = MyEntityUpdateEnum.EACH_10TH_FRAME | MyEntityUpdateEnum.EACH_100TH_FRAME;
            CthLogger.Debug("CaptureBaseGameLogic initialized for " + CaptureBaseGrid.DisplayName);
        }

        private bool TryInitialize() {
            if (_captureBaseGameLogicService != null)
            {
                return true;
            }

            ModConfiguration configuration;
            if (CthServerSession.Instance == null || !ModConfiguration.TryGetLoaded(out configuration))
            {
                return false;
            }

            _gameStateProvider.GetBaseDataByBaseName(CaptureBaseGrid.Name, ref _captureBaseData);
            if (_captureBaseData == null)
            {
                CthLogger.Debug(
                    $"CaptureBaseData is null for {CaptureBaseGrid.Name} in Init, will retry in next frame.");
                NeedsUpdate = MyEntityUpdateEnum.EACH_FRAME;
                return false;
            }

            _modConfiguration = configuration;
            var cthCubeGrid = CthCubeGrid.FromMyCubeGrid(CaptureBaseGrid);
            var captureRadius = ConfigByTypeHelper.GetCaptureRadiusByBaseType(
                _captureBaseData.CaptureBaseType, _modConfiguration);
            var discoveryRadius = ConfigByTypeHelper.GetDiscoveryRadiusByBaseType(
                _captureBaseData.CaptureBaseType, _modConfiguration);
            var position = CaptureBaseGrid.PositionComp.GetPosition();
            _captureBaseData.SetPosition(position);
            _captureSphere = new BoundingSphereD(position, captureRadius);
            _discoverySphere = new BoundingSphereD(position, discoveryRadius);

            _captureBaseGameLogicService = new CaptureBaseGameLogicService(
                _captureBaseData, cthCubeGrid, _gameStateProvider, _apiGatewayProvider, _modConfiguration);
            return true;
        }

        public override void UpdateAfterSimulation10() {
            _captureBaseGameLogicService.RunEvery10ThFrame();
        }

        public override void UpdateAfterSimulation100() {
            CheckPlayerDiscovery();

            CheckCapturing();

            SetFactionLogoToBaseLcds();

            CheckUranium();
        }

        private void CheckPlayerDiscovery() {
            var entitiesInSphere = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInSphere(ref _discoverySphere, entitiesInSphere,
                MyEntityQueryType.Dynamic);
            var charactersInSphere = entitiesInSphere.OfType<IMyCharacter>().ToList();
            var cthCharactersInSphere = CthCharacter.FromIMyCharacters(charactersInSphere);
            _captureBaseGameLogicService.CheckPlayerDiscovery(cthCharactersInSphere);
        }

        private void CheckCapturing() {
            var entitiesInSphere = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInSphere(ref _captureSphere, entitiesInSphere,
                MyEntityQueryType.Dynamic);
            var gridsInSphere = entitiesInSphere.OfType<MyCubeGrid>().ToList();
            var cthEntitiesInSphere = CthCubeGrid.FromMyCubeGrids(gridsInSphere);
            var gridsById = gridsInSphere.ToDictionary(grid => grid.EntityId);

            _captureBaseGameLogicService.CheckCapturing(cthEntitiesInSphere,
                entityId =>
                {
                    var grid = gridsById[entityId];
                    var mechanicalBlocks = new List<IMyMechanicalConnectionBlock>();
                    MyAPIGateway.TerminalActionsHelper.GetTerminalSystemForGrid(grid)
                        .GetBlocksOfType(mechanicalBlocks);
                    return mechanicalBlocks
                        .Where(block => block.CubeGrid.EntityId == entityId && block.TopGrid != null)
                        .Select(block => block.TopGrid.EntityId)
                        .ToList();
                });
        }

        private void SetFactionLogoToBaseLcds() {
            var blocks = new List<IMyTerminalBlock>();
            MyAPIGateway.TerminalActionsHelper.GetTerminalSystemForGrid(CaptureBaseGrid)
                .GetBlocksOfType<IMyTextPanel>(blocks, b => b.CustomName.Contains("[cp-lcd]"));
            var cthTextPanels = CthTextPanel.FromIMyTextPanels(blocks.OfType<IMyTextPanel>());
            _captureBaseGameLogicService.SetFactionLogoToBaseLcds(_apiGatewayProvider, cthTextPanels);
        }

        private void CheckUranium() {
            List<CthReactor> reactors = CthReactor.FromMyReactors(CaptureBaseGrid.GetFatBlocks<MyReactor>());
            var itemId = new MyDefinitionId(typeof(MyObjectBuilder_Ingot), "Uranium");
            var uraniumIngot =
                (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializer.CreateNewObject(itemId);
            _captureBaseGameLogicService.CheckUranium(reactors, uraniumIngot);
        }

        public override bool IsSerialized() {
            return true;
        }
    }
}