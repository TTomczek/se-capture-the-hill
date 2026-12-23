namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    public class LeaderboardReportCache : OwnerReportCache<LeaderboardReport>
    {
        protected override LeaderboardReport CreateUnavailable(
            long ownerIdentityId
        ) {
            return new LeaderboardReport
                { OwnerIdentityId = ownerIdentityId, Status = LeaderboardStatus.Unavailable };
        }
    }

    public static class CthLeaderboardClient
    {
        public static readonly LeaderboardReportCache Cache = new LeaderboardReportCache();
    }
}