using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    /// <summary>Records gameplay events (requirement 0017) without ever interrupting the gameplay causing them.</summary>
    public class GameEventLog
    {
        private readonly IGameStateAccessorProvider _gameStateProvider;
        private readonly Func<DateTime> _utcNow;

        public GameEventLog(
            IGameStateAccessorProvider gameStateProvider,
            Func<DateTime> utcNow = null
        ) {
            _gameStateProvider = gameStateProvider;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public void Record(
            Func<string> createText
        ) {
            try
            {
                var text = createText();
                if (_gameStateProvider.AddEvent(new GameEvent { UtcTicks = _utcNow().Ticks, Text = text }))
                {
                    CthLogger.Debug($"Recorded event: {text}");
                }
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Failed to record a gameplay event: {ex}");
            }
        }
    }
}