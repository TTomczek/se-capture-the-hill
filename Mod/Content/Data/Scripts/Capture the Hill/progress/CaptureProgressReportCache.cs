using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress
{
    public class CaptureProgressReportCache : OwnerReportCache<CaptureProgressReport>
    {
        protected override CaptureProgressReport CreateUnavailable(
            long ownerIdentityId
        ) {
            return new CaptureProgressReport
                { OwnerIdentityId = ownerIdentityId, Status = CaptureProgressStatus.Unavailable };
        }
    }

    public static class CthCaptureProgressClient
    {
        public static readonly CaptureProgressReportCache Cache = new CaptureProgressReportCache();
    }
}