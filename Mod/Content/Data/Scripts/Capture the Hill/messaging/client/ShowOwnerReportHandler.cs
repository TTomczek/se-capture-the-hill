using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client
{
    /// <summary>Stores a report sent by the server for an LCD script.</summary>
    public class ShowOwnerReportHandler<TReport> : IMessageHandler where TReport : class, IOwnerReport
    {
        private readonly MessageType _messageType;
        private readonly OwnerReportCache<TReport> _cache;
        private readonly Func<int> _currentFrame;

        public ShowOwnerReportHandler(
            MessageType messageType,
            OwnerReportCache<TReport> cache,
            Func<int> currentFrame
        ) {
            _messageType = messageType;
            _cache = cache;
            _currentFrame = currentFrame;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == _messageType;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                var report =
                    apiGatewayProvider.SerializeFromBinary<TReport>(Convert.FromBase64String(message.Data));
                if (report == null)
                {
                    CthLogger.Warning($"Received an unreadable {_messageType} message.");
                    return;
                }

                _cache.Store(report, _currentFrame());
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling {_messageType} message: {ex}");
            }
        }
    }
}