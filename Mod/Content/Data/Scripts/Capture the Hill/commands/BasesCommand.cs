using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.commands
{
    public class BasesCommand : IChatCommand
    {
        public string Name => "bases";

        public bool IsCommandResponsible(
            string messageText
        ) {
            return messageText.Equals("bases");
        }

        public void Execute(
            string messageText
        ) {
            var message = new CthMessage(MessageType.GetCaptureProgressRequest, "");
            var messageBytes = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer, messageBytes);
        }

        public string GetHelp() {
            return "bases - Displays the capture progress of the bases known to your faction.";
        }
    }
}