using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRage.Utils;
using IMyEntity = VRage.ModAPI.IMyEntity;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.session.server
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class CthServerSession : MySessionComponentBase
    {
        private readonly IApiGatewayProvider _apiGatewayProvider = StaticApiProvider.ApiGatewayProvider;
        private readonly IDefinitionManagerProvider _definitionManager = StaticApiProvider.DefinitionManagerProvider;
        private readonly IGameStateAccessorProvider _gameStateAccessor = StaticApiProvider.GameStateAccessorProvider;

        private ServerMessageHandler _serverMessageHandler;

        public bool IsServer { get; private set; }
        public static CthServerSession Instance { get; private set; }

        public override void LoadData() {
            IsServer = MyAPIGateway.Multiplayer.IsServer || !MyAPIGateway.Multiplayer.MultiplayerActive ||
                       MyAPIGateway.Utilities.IsDedicated;
            Instance = this;
            CthLogger.Info($"Server session LoadData, isServer: {IsServer}");
            CthLogger.StartLogging();

            if (!IsServer)
            {
                return;
            }

            CthLogger.Info("Loading server session...");

            ModConfiguration.LoadConfiguration();
            ModConfiguration configuration;
            if (!ModConfiguration.TryGetLoaded(out configuration))
            {
                throw new InvalidOperationException("Mod configuration was not available after loading.");
            }

            InstantiateMessageHandler(_apiGatewayProvider, _gameStateAccessor, configuration);
            _gameStateAccessor.LoadState();
            _apiGatewayProvider.RegisterSecureMessageHandler(NetworkChannels.ClientToServer,
                _serverMessageHandler.HandleMessage);
        }

        private void InstantiateMessageHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor,
            ModConfiguration configuration
        ) {
            _serverMessageHandler = new ServerMessageHandler(apiGatewayProvider, new List<IMessageHandler>
            {
                new GetLeaderboardRequestHandler(apiGatewayProvider, gameStateAccessor, configuration),
                new GetGraphSnapshotRequestHandler(apiGatewayProvider, gameStateAccessor, configuration,
                    new GraphGeometryProvider(apiGatewayProvider)),
                new BonusRequestHandler(apiGatewayProvider, gameStateAccessor),
                new CaptureProgressRequestHandler(apiGatewayProvider, gameStateAccessor, configuration)
            });
        }

        public override void BeforeStart() {
            if (!IsServer)
            {
                return;
            }

            CthLogger.Info("Setting up server session...");

            var planets = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(planets, e => e is MyPlanet);

            try
            {
                ModConfiguration configuration;
                ModConfiguration.TryGetLoaded(out configuration);
                List<CthPlanetInfo> planetInfos = CthPlanetInfo.FromIMyEntities(new List<IMyEntity>(planets));
                CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(planetInfos, _definitionManager, _apiGatewayProvider,
                    _gameStateAccessor, configuration);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error checking and creating capture bases: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }

        protected override void UnloadData() {
            if (!IsServer)
            {
                if (Instance == this)
                {
                    Instance = null;
                }

                return;
            }

            try
            {
                ModConfiguration.SaveConfiguration();
                _gameStateAccessor.SaveState();
                _apiGatewayProvider.UnregisterSecureMessageHandler(NetworkChannels.ClientToServer,
                    _serverMessageHandler.HandleMessage);
                CthLogger.Info("Unloaded Capture the Hill Session...");
                CthLogger.CloseLogger();
            }
            catch (Exception ex)
            {
                MyLog.Default.Error("Error during Capture the Hill session unload: " + ex.Message);
                MyLog.Default.Error(ex.StackTrace);
            }
            finally
            {
                if (Instance == this)
                {
                    Instance = null;
                }

                ModConfiguration.ResetConfiguration();
            }
        }
    }
}