using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    public class SendToAllPlayer
    {
        public static void SendToAllPlayers(IApiGatewayProvider apiGatewayProvider, string messageText,
            List<ulong> exclude = null)
        {
            if (exclude == null)
            {
                exclude = new List<ulong>();
            }

            var cthMessage = new CthMessage(MessageType.ShowMessageToPlayer, messageText);

            var players = apiGatewayProvider.GetPlayers((player) => !exclude.Contains(player.SteamUserId));

            foreach (var player in players)
            {
                apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient, cthMessage,
                    player.SteamUserId);
            }
        }
    }
}