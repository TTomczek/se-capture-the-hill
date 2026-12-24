using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.spawner;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRage.Utils;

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
        public RoundService RoundService { get; private set; }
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

            RoundService = new RoundService(_apiGatewayProvider, _gameStateAccessor, configuration,
                () => CaptureBaseSpawner.CheckAndCreateBasesIfNeeded(_apiGatewayProvider.GetPlanets(),
                    _definitionManager, _apiGatewayProvider, _gameStateAccessor, configuration));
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
                new CaptureProgressRequestHandler(apiGatewayProvider, gameStateAccessor, configuration),
                new RoundStatusRequestHandler(RoundService),
                new EventRequestHandler(apiGatewayProvider, gameStateAccessor)
            });
        }

        public override void BeforeStart() {
            if (!IsServer)
            {
                return;
            }

            CthLogger.Info("Setting up server session...");

            try
            {
                RoundService.Start();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error starting the round: {ex}");
            }
        }

        // Saving together with the world keeps the state consistent with credit balances and base grids.
        public override void SaveData() {
            if (!IsServer)
            {
                return;
            }

            try
            {
                _gameStateAccessor.SaveState();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error saving game state: {ex}");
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