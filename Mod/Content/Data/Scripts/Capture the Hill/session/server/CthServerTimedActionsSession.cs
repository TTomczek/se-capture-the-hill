using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using VRage.Game.Components;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.session.server
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class CthServerTimedActionsSession : MySessionComponentBase
    {
        private uint _ticks;
        private uint _managerInitializationRetryTicks;

        private readonly IGameStateAccessorProvider _gameStateAccessor = StaticApiProvider.GameStateAccessorProvider;
        private readonly IApiGatewayProvider _apiGatewayProvider = StaticApiProvider.ApiGatewayProvider;
        private ICaptureBaseCaptureManager _captureBaseCaptureManager;

        public override void UpdateAfterSimulation() {
            var serverSession = CthServerSession.Instance;
            if (serverSession == null || !serverSession.IsServer)
            {
                return;
            }

            if (_captureBaseCaptureManager == null)
            {
                if (_managerInitializationRetryTicks > 0)
                {
                    _managerInitializationRetryTicks--;
                    return;
                }

                ModConfiguration configuration;
                if (!ModConfiguration.TryGetLoaded(out configuration))
                {
                    return;
                }

                try
                {
                    _captureBaseCaptureManager = new CaptureBaseCaptureManager(
                        _apiGatewayProvider, _gameStateAccessor, configuration, serverSession.RoundService);
                }
                catch (Exception ex)
                {
                    CthLogger.Error($"Error initializing capture base capture manager: {ex}");
                    _managerInitializationRetryTicks = 60;
                    return;
                }
            }

            if (_ticks == 0)
            {
                _ticks++;
                return;
            }

            UpdateRound(serverSession, _ticks);
            RunEverySecond(_ticks);
            RunEveryMinute(_ticks);
            RunEvery30Minutes(_ticks);

            // Reset ticks every 60 minutes (216000 ticks)
            if (_ticks == 216000)
            {
                _ticks = 0;
                CthLogger.Debug("Resetting tick counter to 0");
            }
            else
            {
                _ticks++;
            }
        }

        private static void UpdateRound(
            CthServerSession serverSession,
            uint ticks
        ) {
            if (ticks % 60 != 0)
            {
                return;
            }

            try
            {
                serverSession.RoundService.Update();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error updating the round: {ex}");
            }
        }

        private void RunEverySecond(
            uint ticks
        ) {
            if (ticks % 60 != 0)
            {
                return;
            }

            CthLogger.Debug($"Running 1 second checks at tick {ticks}");

            try
            {
                var basesPerPlanet = _gameStateAccessor.GetAllBasesPerPlanet();
                _captureBaseCaptureManager.UpdateBaseCaptureProgress(basesPerPlanet);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error saving game state: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }

        private void RunEveryMinute(
            uint ticks
        ) {
            if (ticks % 3600 != 0)
            {
                return;
            }

            CthLogger.Debug($"Running 1 minute checks at tick {ticks}");

            try
            {
                _captureBaseCaptureManager.UpdatePoints();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error updating capture bases: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }

        private void RunEvery30Minutes(
            uint ticks
        ) {
            if (ticks % 108000 != 0)
            {
                return;
            }

            CthLogger.Debug($"Running 30 minute checks at tick {ticks}");

            try
            {
                _captureBaseCaptureManager.PrintLeaderboard();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error checking for win condition: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }
    }
}