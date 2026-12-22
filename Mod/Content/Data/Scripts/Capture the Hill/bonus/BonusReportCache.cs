using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    public class BonusReportCache : OwnerReportCache<BonusReport>
    {
        protected override BonusReport CreateUnavailable(
            long ownerIdentityId
        ) {
            return new BonusReport { OwnerIdentityId = ownerIdentityId, Status = BonusReportStatus.Unavailable };
        }
    }

    public static class CthBonusClient
    {
        public static readonly BonusReportCache Cache = new BonusReportCache();
    }
}