using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    public class GetLeaderboardRequestHandler : IMessageHandler
    {
        private readonly IGameStateAccessorProvider _gameStateAccessor;
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly ModConfiguration _configuration;

        public GetLeaderboardRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor,
            ModConfiguration configuration
        ) {
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateAccessor = gameStateAccessor;
            _configuration = configuration;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == MessageType.GetLeaderboardRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                CthLogger.Info($"Handling leaderboard request from senderPlayerId: {senderPlayerId}");

                var leaderboardString = LeaderboardMessage.GetLeaderboardMessage(_apiGatewayProvider, _configuration,
                    _gameStateAccessor.GetPointsPerFaction(), _gameStateAccessor.GetRoundState().RoundNumber);

                var responseMessage = new CthMessage(MessageType.ShowMessageToPlayer, leaderboardString);
                apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                    responseMessage, senderPlayerId);
                CthLogger.Info(
                    $"Sent leaderboard response to senderPlayerId: {senderPlayerId}");
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling leaderboard request: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }
    }
}