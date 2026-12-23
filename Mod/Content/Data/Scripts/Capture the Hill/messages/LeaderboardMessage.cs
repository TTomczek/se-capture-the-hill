using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    public static class LeaderboardMessage
    {
        public static string GetLeaderboardMessage(
            IApiGatewayProvider apiGatewayProvider,
            ModConfiguration configuration,
            Dictionary<long, int> leaderboard,
            int roundNumber
        ) {
            var leaderboardString = "\n### Leaderboard ###\n";
            leaderboardString += $"Round: {roundNumber}\n";
            leaderboardString += $"Points to win: {configuration.PointsForFactionToWin}\n";
            leaderboardString += "-------------------\n";

            if (leaderboard.Count == 0)
            {
                leaderboardString += "No points scored yet.\n";
            }
            else
            {
                foreach (var entry in leaderboard.OrderByDescending(e => e.Value))
                {
                    var factionName = FactionUtils.GetFactionNameById(apiGatewayProvider, entry.Key);
                    if (factionName != "N/A")
                    {
                        leaderboardString += $"{factionName}: {entry.Value} points\n";
                    }
                }
            }

            return leaderboardString;
        }
    }
}