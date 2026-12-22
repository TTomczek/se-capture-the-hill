using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using VRage.Game.Components;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.session.server
{
    /// <summary>
    /// Applies special base bonuses on the server. Separate from the timed actions because bonuses stay in effect
    /// after the game has been won.
    /// </summary>
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class CthServerBonusSession : MySessionComponentBase
    {
        private const int UpdateIntervalTicks = 300;

        private readonly IBonusBlockProvider _blockProvider = new GameBonusBlockProvider();
        private SpecialBonusService _bonusService;
        private int _ticks;

        public override void UpdateAfterSimulation() {
            var serverSession = CthServerSession.Instance;
            if (serverSession == null || !serverSession.IsServer || ++_ticks < UpdateIntervalTicks)
            {
                return;
            }

            _ticks = 0;
            if (_bonusService == null)
            {
                _bonusService = new SpecialBonusService(StaticApiProvider.ApiGatewayProvider,
                    StaticApiProvider.GameStateAccessorProvider, _blockProvider);
            }

            try
            {
                _bonusService.Update();
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error applying special base bonuses: {ex}");
            }
        }

        protected override void UnloadData() {
            _blockProvider.Reset();
            _bonusService = null;
        }
    }
}