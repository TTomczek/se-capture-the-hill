using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client
{
    public class ShowMessageToPlayerHandler : IMessageHandler
    {
        public bool IsResponsibleFor(MessageType type)
        {
            return type == MessageType.ShowMessageToPlayer;
        }

        public void HandleMessage(IApiGatewayProvider apiGatewayProvider, CthMessage message, ulong senderPlayerId)
        {
            apiGatewayProvider.ShowMessage("CTH", message.Data);
        }
    }
}