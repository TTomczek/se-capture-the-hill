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
            return type == MessageType.GetLeaderboardRequest || type == MessageType.GetLeaderboardReportRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            if (message.Type == MessageType.GetLeaderboardReportRequest)
            {
                ReplyToPanel(message.Data, senderPlayerId);
                return;
            }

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

        // The request carries the identity of the grid owner; everyone who can see the panel may see the report.
        private void ReplyToPanel(
            string data,
            ulong senderPlayerId
        ) {
            try
            {
                long ownerIdentityId;
                if (!long.TryParse(data, out ownerIdentityId))
                {
                    CthLogger.Warning(
                        $"Ignoring leaderboard panel request from {senderPlayerId}: invalid owner id '{data}'.");
                    return;
                }

                LeaderboardReport report;
                try
                {
                    report = BuildReport(ownerIdentityId);
                }
                catch (Exception ex)
                {
                    CthLogger.Error($"Error collecting the leaderboard for owner {ownerIdentityId}: {ex}");
                    report = new LeaderboardReport { Status = LeaderboardStatus.Unavailable };
                }

                report.OwnerIdentityId = ownerIdentityId;
                var payload = Convert.ToBase64String(_apiGatewayProvider.SerializeToBinary(report));
                _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                    new CthMessage(MessageType.ShowLeaderboardReport, payload), senderPlayerId);
                CthLogger.Debug($"Sent leaderboard of owner {ownerIdentityId} to {senderPlayerId}.");
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling leaderboard panel request from {senderPlayerId}: {ex}");
            }
        }

        private LeaderboardReport BuildReport(
            long ownerIdentityId
        ) {
            if (_gameStateAccessor.HasLoadFailed)
            {
                return new LeaderboardReport { Status = LeaderboardStatus.Unavailable };
            }

            var round = _gameStateAccessor.GetRoundState();
            if (round == null || round.RoundNumber == 0 || round.CeasefireEndUtcTicks != 0)
            {
                return new LeaderboardReport { Status = LeaderboardStatus.NoActiveRound };
            }

            var gridFaction = _apiGatewayProvider.TryGetPlayerFaction(ownerIdentityId);
            return LeaderboardReport.ForRound(round.RoundNumber, _configuration.PointsForFactionToWin,
                _gameStateAccessor.GetPointsPerFaction(), gridFaction?.FactionId ?? 0,
                factionId => _apiGatewayProvider.TryGetFactionById(factionId)?.Name);
        }
    }
}