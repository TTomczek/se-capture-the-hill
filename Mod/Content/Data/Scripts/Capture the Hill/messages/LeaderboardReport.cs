using System;
using System.Collections.Generic;
using System.Linq;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    public enum LeaderboardStatus
    {
        Unavailable = 0,
        NoActiveRound = 1,
        Ok = 2
    }

    [ProtoContract]
    public class LeaderboardEntry
    {
        [ProtoMember(1)] public string FactionName;
        [ProtoMember(2)] public int Points;
        [ProtoMember(3)] public bool IsGridFaction;
    }

    /// <summary>The leaderboard as shown on an LCD panel (requirement 0014).</summary>
    [ProtoContract]
    public class LeaderboardReport : IOwnerReport
    {
        public const string NoActiveRoundText = "No active round";
        public const string NoScoresText = "No faction scores yet";
        public const string UnavailableText = "Leaderboard unavailable";

        [ProtoMember(1)] public long OwnerIdentityId;
        [ProtoMember(2)] public LeaderboardStatus Status;
        [ProtoMember(3)] public int RoundNumber;
        [ProtoMember(4)] public int PointsToWin;

        // Deserializes as null when empty.
        [ProtoMember(5)] public List<LeaderboardEntry> Entries;

        long IOwnerReport.OwnerIdentityId => OwnerIdentityId;

        public IList<string> GetDisplayRows() {
            switch (Status)
            {
                case LeaderboardStatus.NoActiveRound:
                    return new[] { NoActiveRoundText };
                case LeaderboardStatus.Ok:
                    return Entries == null || Entries.Count == 0
                        ? new[] { NoScoresText }
                        : Entries.Select(e => $"{e.FactionName}: {e.Points}").ToArray();
                default:
                    return new[] { UnavailableText };
            }
        }

        /// <param name="gridFactionId">Faction of the panel's grid, listed even without points; 0 for none.</param>
        /// <param name="getFactionName">Name of a faction, or null if it no longer exists.</param>
        public static LeaderboardReport ForRound(
            int roundNumber,
            int pointsToWin,
            Dictionary<long, int> pointsPerFaction,
            long gridFactionId,
            Func<long, string> getFactionName
        ) {
            var factionIds = pointsPerFaction.Where(p => p.Value > 0).Select(p => p.Key).ToList();
            if (gridFactionId != 0 && !factionIds.Contains(gridFactionId))
            {
                factionIds.Add(gridFactionId);
            }

            var entries = new List<LeaderboardEntry>();
            foreach (var factionId in factionIds)
            {
                var name = getFactionName(factionId);
                if (name == null)
                {
                    continue;
                }

                int points;
                pointsPerFaction.TryGetValue(factionId, out points);
                entries.Add(new LeaderboardEntry
                    { FactionName = name, Points = points, IsGridFaction = factionId == gridFactionId });
            }

            return new LeaderboardReport
            {
                Status = LeaderboardStatus.Ok,
                RoundNumber = roundNumber,
                PointsToWin = pointsToWin,
                Entries = entries.OrderByDescending(e => e.Points)
                    .ThenBy(e => e.FactionName, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };
        }
    }
}