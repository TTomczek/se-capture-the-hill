using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.round;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>Tells joining players about a running ceasefire (requirement 0013).</summary>
    public class RoundStatusRequestHandler : IMessageHandler
    {
        private readonly RoundService _roundService;

        public RoundStatusRequestHandler(
            RoundService roundService
        ) {
            _roundService = roundService;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == MessageType.GetRoundStatusRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                var status = _roundService.GetCeasefireStatusText();
                if (status == null)
                {
                    return;
                }

                apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                    new CthMessage(MessageType.ShowMessageToPlayer, status), senderPlayerId);
                CthLogger.Info($"Sent ceasefire status to {senderPlayerId}.");
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling round status request from {senderPlayerId}: {ex}");
            }
        }
    }
}