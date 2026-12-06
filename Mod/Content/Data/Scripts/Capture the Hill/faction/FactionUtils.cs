using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.faction
{
    public static class FactionUtils
    {
        public static string GetFactionTagById(IApiGatewayProvider apiGatewayProvider, long factionId)
        {
            var faction = GetFactionById(apiGatewayProvider, factionId);
            return faction?.Tag ?? "N/A";
        }

        public static string GetFactionNameById(IApiGatewayProvider apiGatewayProvider, long factionId)
        {
            var faction = GetFactionById(apiGatewayProvider, factionId);
            return faction?.Name ?? "N/A";
        }

        public static List<ulong> GetSteamIdsOfPlayersInFaction(IApiGatewayProvider apiGatewayProvider, long factionId)
        {
            var faction = GetFactionById(apiGatewayProvider, factionId);
            if (faction == null)
            {
                CthLogger.Warning($"Could not find faction with Id {factionId}");
                return new List<ulong>();
            }

            var factionMembers = faction.Members;
            if (factionMembers == null || factionMembers.Count == 0)
            {
                CthLogger.Warning($"Faction with Id {factionId} has no members.");
                return new List<ulong>();
            }

            var playerIds = factionMembers.ConvertAll(member => member.PlayerId);

            return playerIds.Select(apiGatewayProvider.TryGetSteamId).ToList();
        }

        public static long GetOneFactionLeaderId(IApiGatewayProvider apiGatewayProvider, long factionId)
        {
            var faction = GetFactionById(apiGatewayProvider, factionId);
            return faction?.Members.FirstOrDefault(m => m.IsLeader)?.PlayerId ?? 0;
        }

        private static CthFaction GetFactionById(IApiGatewayProvider apiGatewayProvider, long factionId)
        {
            return apiGatewayProvider.TryGetFactionById(factionId);
        }
    }
}