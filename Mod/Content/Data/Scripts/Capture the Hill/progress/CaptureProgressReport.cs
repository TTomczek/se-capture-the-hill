using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.progress
{
    public enum CaptureProgressStatus
    {
        Unavailable = 0,
        NoFaction = 1,
        Ok = 2
    }

    /// <summary>The capture progress of the bases known to one faction (requirement 0016).</summary>
    [ProtoContract]
    public class CaptureProgressReport : IOwnerReport
    {
        public const string NoKnownBasesText = "No known bases";
        public const string JoinFactionText = "Join a faction";
        public const string UnavailableText = "Capture progress unavailable";
        public const string NotCapturedText = "Not captured";

        [ProtoMember(1)] public long OwnerIdentityId;
        [ProtoMember(2)] public CaptureProgressStatus Status;

        // Deserializes as null when empty.
        [ProtoMember(3)] public List<string> Rows;

        long IOwnerReport.OwnerIdentityId => OwnerIdentityId;

        public IList<string> GetDisplayRows() {
            switch (Status)
            {
                case CaptureProgressStatus.NoFaction:
                    return new[] { JoinFactionText };
                case CaptureProgressStatus.Ok:
                    return Rows == null || Rows.Count == 0 ? (IList<string>)new[] { NoKnownBasesText } : Rows;
                default:
                    return new[] { UnavailableText };
            }
        }

        /// <param name="viewerIds">Identities whose discoveries are known to the faction.</param>
        /// <param name="getDiscoverers">Identities that discovered the base with the given name.</param>
        public static CaptureProgressReport ForFaction(
            long factionId,
            ICollection<long> viewerIds,
            Func<string, IEnumerable<long>> getDiscoverers,
            Dictionary<string, List<CaptureBaseData>> basesPerPlanet,
            ModConfiguration configuration
        ) {
            var rows = basesPerPlanet.Values.Where(bases => bases != null).SelectMany(bases => bases)
                .Where(b => b != null && getDiscoverers(b.BaseName).Any(viewerIds.Contains))
                .OrderBy(b => b.CurrentOwningFaction == factionId ? 0 : 1)
                .ThenBy(b => b.BaseDisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(b => Row(b, factionId, configuration))
                .ToList();

            return new CaptureProgressReport { Status = CaptureProgressStatus.Ok, Rows = rows };
        }

        private static string Row(
            CaptureBaseData captureBase,
            long factionId,
            ModConfiguration configuration
        ) {
            var action = captureBase.CurrentOwningFaction == factionId ? "Defend" : "Attack";
            var captureTime =
                ConfigByTypeHelper.GetCaptureTimeByBaseType(captureBase.CaptureBaseType, configuration);
            var percent = captureTime > 0
                ? Math.Round(captureBase.CaptureProgress * 100.0 / captureTime, 1)
                : 0;
            var progress = percent > 0
                ? percent.ToString("0.0", CultureInfo.InvariantCulture) + "%"
                : NotCapturedText;
            return $"{action} {captureBase.BaseDisplayName}: {progress}";
        }
    }
}