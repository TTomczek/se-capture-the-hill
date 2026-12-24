using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>Answers the capture progress LCD script and the bases chat command (requirement 0016).</summary>
    public class CaptureProgressRequestHandler : OwnerReportRequestHandler<CaptureProgressReport>
    {
        private readonly IGameStateAccessorProvider _gameStateAccessor;
        private readonly ModConfiguration _configuration;

        public CaptureProgressRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor,
            ModConfiguration configuration
        ) : base(apiGatewayProvider, MessageType.GetCaptureProgressRequest,
            MessageType.GetCaptureProgressReportRequest, MessageType.ShowCaptureProgressReport,
            "capture progress") {
            _gameStateAccessor = gameStateAccessor;
            _configuration = configuration;
        }

        protected override CaptureProgressReport BuildReport(
            long identityId
        ) {
            var faction = ApiGatewayProvider.TryGetPlayerFaction(identityId);
            if (faction == null)
            {
                return new CaptureProgressReport { Status = CaptureProgressStatus.NoFaction };
            }

            if (_gameStateAccessor.HasLoadFailed)
            {
                return CreateUnavailable();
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

        protected override CaptureProgressReport CreateUnavailable() {
            return new CaptureProgressReport { Status = CaptureProgressStatus.Unavailable };
        }

        protected override void SetOwner(
            CaptureProgressReport report,
            long ownerIdentityId
        ) {
            report.OwnerIdentityId = ownerIdentityId;
        }
    }
}