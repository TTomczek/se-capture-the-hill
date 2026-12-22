using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.commands
{
    public class BonusesCommand : IChatCommand
    {
        public string Name => "bonuses";

        public bool IsCommandResponsible(
            string messageText
        ) {
            return messageText.Equals("bonuses");
        }

        public void Execute(
            string messageText
        ) {
            var message = new CthMessage(MessageType.GetBonusesRequest, "");
            var messageBytes = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageToServer(NetworkChannels.ClientToServer, messageBytes);
        }

        public string GetHelp() {
            return "bonuses - Displays your faction's special capture base bonuses.";
        }
    }
}