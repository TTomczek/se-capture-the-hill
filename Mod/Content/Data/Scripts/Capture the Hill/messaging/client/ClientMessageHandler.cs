using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.client
{
    public class ClientMessageHandler
    {
        private readonly List<IMessageHandler> _handlers;
        private readonly IApiGatewayProvider _apiGatewayProvider;

        public ClientMessageHandler(IApiGatewayProvider apiGatewayProvider, List<IMessageHandler> handlers)
        {
            _apiGatewayProvider = apiGatewayProvider;
            _handlers = handlers;
        }

        public void HandleMessage(ushort msgId, byte[] data, ulong senderPlayerId, bool isArrivedFromServer)
        {
            var message = _apiGatewayProvider.SerializeFromBinary<CthMessage>(data);
            if (message == null)
            {
                CthLogger.Error("Error deserializing server sent message");
                return;
            }

            foreach (var handler in _handlers.Where(handler => handler.IsResponsibleFor(message.Type)))
            {
                handler.HandleMessage(_apiGatewayProvider, message, senderPlayerId);
                return;
            }
        }
    }
}