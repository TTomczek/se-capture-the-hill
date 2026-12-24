using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server
{
    /// <summary>Answers the bonus LCD script and the bonuses chat command (requirement 0015).</summary>
    public class BonusRequestHandler : OwnerReportRequestHandler<BonusReport>
    {
        private readonly IGameStateAccessorProvider _gameStateAccessor;

        public BonusRequestHandler(
            IApiGatewayProvider apiGatewayProvider,
            IGameStateAccessorProvider gameStateAccessor
        ) : base(apiGatewayProvider, MessageType.GetBonusesRequest, MessageType.GetBonusReportRequest,
            MessageType.ShowBonusReport, "bonus") {
            _gameStateAccessor = gameStateAccessor;
        }

        protected override BonusReport BuildReport(
            long identityId
        ) {
            var faction = ApiGatewayProvider.TryGetPlayerFaction(identityId);
            if (faction == null)
            {
                return new BonusReport { Status = BonusReportStatus.NoFaction };
            }

            return _gameStateAccessor.HasLoadFailed
                ? CreateUnavailable()
                : BonusReport.ForFaction(faction.FactionId, BonusBases.Get(_gameStateAccessor));
        }

        protected override BonusReport CreateUnavailable() {
            return new BonusReport { Status = BonusReportStatus.Unavailable };
        }

        protected override void SetOwner(
            BonusReport report,
            long ownerIdentityId
        ) {
            report.OwnerIdentityId = ownerIdentityId;
        }
    }
}