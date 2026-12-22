using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client
{
    /// <summary>
    /// Stores the capture graph snapshot sent by the server for the LCD script.
    /// </summary>
    public class ShowGraphSnapshotHandler : IMessageHandler
    {
        private readonly GraphSnapshotCache _cache;

        public ShowGraphSnapshotHandler(
            GraphSnapshotCache cache
        ) {
            _cache = cache;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == MessageType.ShowGraphSnapshot;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                var snapshot =
                    apiGatewayProvider.SerializeFromBinary<GraphSnapshot>(Convert.FromBase64String(message.Data));
                if (snapshot == null)
                {
                    CthLogger.Warning("Received an unreadable capture graph snapshot.");
                    return;
                }

                _cache.Store(snapshot);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling capture graph snapshot: {ex.Message}");
            }
        }
    }
}