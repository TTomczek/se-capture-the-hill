using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging
{
    public interface IMessageHandler
    {
        bool IsResponsibleFor(MessageType type);
        void HandleMessage(IApiGatewayProvider apiGatewayProvider, CthMessage message, ulong senderPlayerId);
    }
}