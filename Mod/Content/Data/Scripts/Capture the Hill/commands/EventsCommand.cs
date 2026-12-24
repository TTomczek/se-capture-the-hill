using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.commands
{
    public class EventsCommand : IChatCommand
    {
        public string Name => "events";

        public bool IsCommandResponsible(
            string messageText
        ) {
            return messageText.Equals("events");
        }

        public void Execute(
            string messageText
        ) {
            var message = new CthMessage(MessageType.GetEventsRequest, "");
            var messageBytes = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer, messageBytes);
        }

        public string GetHelp() {
            return "events - Displays the latest gameplay events.";
        }
    }
}