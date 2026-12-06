using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    public static class SendToAllPlayerInFaction
    {
        public static void SendToAllPlayersInFaction(IApiGatewayProvider apiGatewayProvider, long factionId,
            string messageText)
        {
            var cthMessage = new CthMessage(MessageType.ShowMessageToPlayer, messageText);

            var playersInFaction = FactionUtils.GetSteamIdsOfPlayersInFaction(apiGatewayProvider, factionId);

            foreach (var playerSteamId in playersInFaction)
            {
                apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient, cthMessage, playerSteamId);
            }
        }
    }
}