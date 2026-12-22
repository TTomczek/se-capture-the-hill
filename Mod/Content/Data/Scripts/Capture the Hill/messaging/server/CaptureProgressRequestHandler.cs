using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>
    /// Answers the capture progress LCD script and the bases chat command (requirement 0016). An LCD request carries
    /// the identity of the grid owner; everyone who can see the panel may see this report.
    /// </summary>
    public class CaptureProgressRequestHandler : IMessageHandler
    {
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly IGameStateAccessorProvider _gameStateAccessor;
        private readonly ModConfiguration _configuration;

        public CaptureProgressRequestHandler(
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
            return type == MessageType.GetCaptureProgressReportRequest ||
                   type == MessageType.GetCaptureProgressRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                if (message.Type == MessageType.GetCaptureProgressRequest)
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
                CthLogger.Error($"Error handling capture progress request from {senderPlayerId}: {ex}");
            }
        }

        private void ReplyToChat(
            ulong senderPlayerId
        ) {
            CaptureProgressReport report;
            try
            {
                var identityId = _apiGatewayProvider.TryGetIdentityId(senderPlayerId);
                if (identityId == 0)
                {
                    CthLogger.Warning($"No identity found for bases command of {senderPlayerId}.");
                    report = Unavailable();
                }
                else
                {
                    report = BuildReport(identityId);
                }
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting capture progress for {senderPlayerId}: {ex}");
                report = Unavailable();
            }

            var text = "\n" + string.Join("\n", report.GetDisplayRows().ToArray());
            _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(MessageType.ShowMessageToPlayer, text), senderPlayerId);
            CthLogger.Info($"Sent capture progress to {senderPlayerId}, status {report.Status}.");
        }

        private void ReplyToPanel(
            string data,
            ulong senderPlayerId
        ) {
            long ownerIdentityId;
            if (!long.TryParse(data, out ownerIdentityId))
            {
                CthLogger.Warning(
                    $"Ignoring capture progress request from {senderPlayerId}: invalid owner id '{data}'.");
                return;
            }

            CaptureProgressReport report;
            try
            {
                report = BuildReport(ownerIdentityId);
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error collecting capture progress of owner {ownerIdentityId}: {ex}");
                report = Unavailable();
            }

            report.OwnerIdentityId = ownerIdentityId;
            var payload = Convert.ToBase64String(_apiGatewayProvider.SerializeToBinary(report));
            _apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                new CthMessage(MessageType.ShowCaptureProgressReport, payload), senderPlayerId);
            CthLogger.Debug($"Sent capture progress of owner {ownerIdentityId} to {senderPlayerId}.");
        }

        private static CaptureProgressReport Unavailable() {
            return new CaptureProgressReport { Status = CaptureProgressStatus.Unavailable };
        }

        private CaptureProgressReport BuildReport(
            long identityId
        ) {
            var faction = _apiGatewayProvider.TryGetPlayerFaction(identityId);
            if (faction == null)
            {
                return new CaptureProgressReport { Status = CaptureProgressStatus.NoFaction };
            }

            if (_gameStateAccessor.HasLoadFailed)
            {
                return Unavailable();
            }

            var viewerIds = new HashSet<long> { identityId };
            if (_configuration.BroadcastBaseDiscoveryToFaction && faction.Members != null)
            {
                viewerIds.UnionWith(faction.Members.Select(member => member.PlayerId));
            }

            return CaptureProgressReport.ForFaction(faction.FactionId, viewerIds,
                _gameStateAccessor.GetPlayersWhoDiscoveredBase, _gameStateAccessor.GetAllBasesPerPlanet(),
                _configuration);
        }
    }
}