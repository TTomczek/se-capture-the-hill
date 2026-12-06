using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using VRage.Game;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client
{
    public class ShowNotificationToPlayerHandler : IMessageHandler
    {
        public bool IsResponsibleFor(MessageType type)
        {
            return type == MessageType.ShowNotificationToPlayer;
        }

        public void HandleMessage(IApiGatewayProvider apiGatewayProvider, CthMessage message, ulong senderPlayerId)
        {
            apiGatewayProvider.ShowNotification(message.Data, 5000, MyFontEnum.Blue);
        }
    }
}