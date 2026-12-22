using System;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>
    /// Answers the bonus LCD script and the bonuses chat command (requirement 0015). An LCD request carries the
    /// identity of the grid owner; everyone who can see the panel may see these bonuses.
    /// </summary>
    public class BonusRequestHandler : IMessageHandler
    {
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateAccessor;

        public BonusRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor
        ) {
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateAccessor = gameStateAccessor;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == MessageType.GetBonusReportRequest || type == MessageType.GetBonusesRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                if (message.Type == MessageType.GetBonusesRequest)
                {
                    ReplyToChat(senderPlayerId);
                }
                else
                {
                    ReplyToPanel(message.Data, senderPlayerId);
                }
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling bonus request from {senderPlayerId}: {ex}");
            }
        }

        private void ReplyToChat(
            ulong senderPlayerId
        ) {
            BonusReport report;
            try
            {
                var identityId = _apiGatewayProvider.TryGetIdentityId(senderPlayerId);
                if (identityId == 0)
                {
                    CthLogger.Warning($"No identity found for bonus command of {senderPlayerId}.");
                    report = new BonusReport { Status = BonusReportStatus.Unavailable };
                }
                else
                {
                    report = BuildReport(identityId);
                }
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting bonuses for {senderPlayerId}: {ex}");
                report = new BonusReport { Status = BonusReportStatus.Unavailable };
            }

            var text = "\n" + string.Join("\n", report.GetDisplayRows().ToArray());
            _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(MessageType.ShowMessageToPlayer, text), senderPlayerId);
            CthLogger.Info($"Sent bonuses to {senderPlayerId}, status {report.Status}.");
        }

        private void ReplyToPanel(
            string data,
            ulong senderPlayerId
        ) {
            long ownerIdentityId;
            if (!long.TryParse(data, out ownerIdentityId))
            {
                CthLogger.Warning($"Ignoring bonus request from {senderPlayerId}: invalid owner id '{data}'.");
                return;
            }

            BonusReport report;
            try
            {
                report = BuildReport(ownerIdentityId);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting bonuses of owner {ownerIdentityId}: {ex}");
                report = new BonusReport { Status = BonusReportStatus.Unavailable };
            }

            report.OwnerIdentityId = ownerIdentityId;
            var payload = Convert.ToBase64String(_apiGatewayProvider.SerializeToBinary(report));
            _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(MessageType.ShowBonusReport, payload), senderPlayerId);
            CthLogger.Debug($"Sent bonus report of owner {ownerIdentityId} to {senderPlayerId}.");
        }

        private BonusReport BuildReport(
            long identityId
        ) {
            var faction = _apiGatewayProvider.TryGetPlayerFaction(identityId);
            if (faction == null)
            {
                return new BonusReport { Status = BonusReportStatus.NoFaction };
            }

            return _gameStateAccessor.HasLoadFailed
                ? new BonusReport { Status = BonusReportStatus.Unavailable }
                : BonusReport.ForFaction(faction.FactionId, _gameStateAccessor.GetAllBasesPerPlanet());
        }
    }
}