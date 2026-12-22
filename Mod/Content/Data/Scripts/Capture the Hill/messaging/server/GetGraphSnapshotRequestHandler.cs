using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>
    /// Answers the capture graph LCD script (requirement 0011). The request carries the identity of the grid owner
    /// the panel belongs to. Only the owner and the members of the owner's faction may request the owner's graph.
    /// </summary>
    public class GetGraphSnapshotRequestHandler : IMessageHandler
    {
        private readonly IGameStateAccessorProvider _gameStateAccessor;
        private readonly IApiGatewayProvider _apiGatewayProvider;
        private readonly ModConfiguration _configuration;
        private readonly GraphGeometryProvider _geometryProvider;

        public GetGraphSnapshotRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor,
            ModConfiguration configuration,
            GraphGeometryProvider geometryProvider
        ) {
            _apiGatewayProvider = apiGatewayProvider;
            _gameStateAccessor = gameStateAccessor;
            _configuration = configuration;
            _geometryProvider = geometryProvider;
        }

        public bool IsResponsibleFor(
            MessageType type
        ) {
            return type == MessageType.GetGraphSnapshotRequest;
        }

        public void HandleMessage(
            IApiGatewayProvider apiGatewayProvider,
            CthMessage message,
            ulong senderPlayerId
        ) {
            try
            {
                long ownerIdentityId;
                if (!long.TryParse(message.Data, out ownerIdentityId))
                {
                    CthLogger.Warning(
                        $"Ignoring graph request from {senderPlayerId}: invalid owner id '{message.Data}'.");
                    return;
                }

                var requesterIdentityId = apiGatewayProvider.TryGetIdentityId(senderPlayerId);
                if (!IsAllowedToView(requesterIdentityId, ownerIdentityId))
                {
                    CthLogger.Warning(
                        $"Ignoring graph request from {senderPlayerId}: identity {requesterIdentityId} may not view the graph of owner {ownerIdentityId}.");
                    return;
                }

                var snapshot = BuildSnapshot(ownerIdentityId);
                var payload = Convert.ToBase64String(apiGatewayProvider.SerializeToBinary(snapshot));
                apiGatewayProvider.SendMessageTo(NetworkChannels.ServerToClient,
                    new CthMessage(MessageType.ShowGraphSnapshot, payload), senderPlayerId);
                CthLogger.Debug($"Sent graph snapshot of owner {ownerIdentityId} to {senderPlayerId}.");
            }
            catch (Exception ex)
            {
                CthLogger.Error($"Error handling graph snapshot request: {ex.Message}");
                CthLogger.Error(ex.StackTrace);
            }
        }

        public GraphSnapshot BuildSnapshot(
            long ownerIdentityId
        ) {
            var faction = _apiGatewayProvider.TryGetPlayerFaction(ownerIdentityId);
            var viewerIds = new HashSet<long> { ownerIdentityId };
            if (faction != null && _configuration.BroadcastBaseDiscoveryToFaction && faction.Members != null)
            {
                foreach (var member in faction.Members)
                {
                    viewerIds.Add(member.PlayerId);
                }
            }

            return GraphSnapshotBuilder.Build(ownerIdentityId, faction?.FactionId ?? 0, viewerIds,
                _gameStateAccessor.GetPlayersWhoDiscoveredBase, _gameStateAccessor.GetAllBasesPerPlanet(),
                _gameStateAccessor.GetPlanetLinks(), _geometryProvider.GetGeometry());
        }

        private bool IsAllowedToView(
            long requesterIdentityId,
            long ownerIdentityId
        ) {
            if (requesterIdentityId == 0)
            {
                return false;
            }

            if (requesterIdentityId == ownerIdentityId)
            {
                return true;
            }

            var ownerFaction = _apiGatewayProvider.TryGetPlayerFaction(ownerIdentityId);
            return ownerFaction?.Members != null && ownerFaction.Members.Any(m => m.PlayerId == requesterIdentityId);
        }
    }
}